using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Linq.Expressions;
using FluentValidation;
using FluentValidation.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
// Ensure the app binds to the expected local URLs so https://localhost:53204 works when running
// This complements launchSettings.json and is helpful when running via `dotnet run`.
builder.WebHost.UseUrls("https://localhost:53204","http://localhost:53205");

// Register services/DI in a single place to improve readability
RegisterServices(builder);

var app = builder.Build();

// Configure middleware, routes and app initialization
ConfigureApp(app);

app.Run();

static void RegisterServices(WebApplicationBuilder builder)
{
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen();
    builder.Services.AddMemoryCache();

    // Rate limiting
    builder.Services.AddRateLimiter(options =>
    {
        options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
        {
            var id = httpContext.Connection.RemoteIpAddress?.ToString() ?? "anon";
            return RateLimitPartition.GetFixedWindowLimiter(id, _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 100,
                Window = TimeSpan.FromMinutes(1),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            });
        });
        options.RejectionStatusCode = 429;
    });

    // Providers & booking store
    builder.Services.AddSingleton<IHotelProvider, PremierStaysProvider>();
    builder.Services.AddSingleton<IHotelProvider, BudgetNestsProvider>();
    builder.Services.AddSingleton<IBoutiqueCollectionProvider, BoutiqueCollectionProvider>();
    var bookingStore = new ConcurrentDictionary<string, BookingRecord>();
    builder.Services.AddSingleton(bookingStore as IDictionary<string, BookingRecord>);

    // EF Core DbContext (in-memory for demo)
    var sqliteConn = builder.Configuration.GetConnectionString("HotelStaySqlite");
    if (!string.IsNullOrWhiteSpace(sqliteConn))
    {
        builder.Services.AddDbContext<HotelStayDbContext>(opts => opts.UseSqlite(sqliteConn));
    }
    else
    {
        builder.Services.AddDbContext<HotelStayDbContext>(opts => opts.UseInMemoryDatabase("HotelStay"));
    }

    builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(EfRepository<>));
    // Use an in-memory unit of work for local/testing scenarios
    builder.Services.AddScoped<IUnitOfWork, InMemoryUnitOfWork>();

    // FluentValidation
    builder.Services.AddFluentValidationAutoValidation();
    builder.Services.AddScoped<IValidator<BookingRequestDto>, BookingRequestValidator>();
}

static void ConfigureApp(WebApplication app)
{
    app.UseRateLimiter();

    // Ensure database created
    using (var scope = app.Services.CreateScope())
    {
        var ctx = scope.ServiceProvider.GetRequiredService<HotelStayDbContext>();
        ctx.Database.EnsureCreated();
    }

    app.UseSwagger();
    app.UseSwaggerUI();

    // Redirect root to Swagger UI so hitting https://localhost:53204/ shows the API docs instead of 404
    app.MapGet("/", () => Results.Redirect("/swagger"));

    app.UseExceptionHandler(errorApp =>
    {
        errorApp.Run(async context =>
        {
            context.Response.ContentType = "application/json";
            var ex = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;
            var problem = new { error = ex?.Message ?? "An error occurred" };
            await context.Response.WriteAsJsonAsync(problem);
        });
    });

    // Endpoints
    app.MapGet("/hotels/search", async (
        [FromQuery] string? destination,
        [FromQuery] DateTime? checkIn,
        [FromQuery] DateTime? checkOut,
        [FromQuery] string? roomType,
        IEnumerable<IHotelProvider> providers,
        IBoutiqueCollectionProvider boutique,
        IMemoryCache cache) =>
    {
        // Validation
        if (string.IsNullOrWhiteSpace(destination) || checkIn == null || checkOut == null)
            return Results.BadRequest("destination, checkIn and checkOut are required");
        if (checkOut <= checkIn)
            return Results.BadRequest("checkOut must be after checkIn");

        // Cache key
        var cacheKey = $"search:{destination}:{checkIn:yyyy-MM-dd}:{checkOut:yyyy-MM-dd}:{roomType}";
        if (cache.TryGetValue(cacheKey, out List<HotelRoom>? cached))
            return Results.Ok(cached);

        var results = new List<HotelRoom>();
        foreach (var p in providers)
        {
            var r = await p.SearchAsync(destination, checkIn.Value, checkOut.Value, roomType);
            results.AddRange(r);
        }
        // Boutique provider
        var bResults = await boutique.SearchAsync(destination, checkIn.Value, checkOut.Value, roomType);
        results.AddRange(bResults);

        // Cache
        cache.Set(cacheKey, results, TimeSpan.FromMinutes(5));

        return Results.Ok(results);
    });

    app.MapPost("/hotels/book", async (
        [FromBody] BookingRequestDto reqDto,
        IEnumerable<IHotelProvider> providers,
        IBoutiqueCollectionProvider boutique,
        IValidator<BookingRequestDto> validator,
        IGenericRepository<BookingEntity> bookingRepository,
        IUnitOfWork uow) =>
    {
        // DTO validation
        var validation = await validator.ValidateAsync(reqDto);
        if (!validation.IsValid)
            return Results.UnprocessableEntity(new { errors = validation.Errors.Select(e => e.ErrorMessage) });

        if (!Enum.TryParse<DocumentType>(reqDto.DocumentType, true, out var docType))
            return Results.UnprocessableEntity(new { error = "Invalid document type" });

        var isInternational = !DocumentHelper.DomesticCities.Contains(reqDto.Destination, StringComparer.OrdinalIgnoreCase);
        // Document rules
        if (isInternational && docType != DocumentType.Passport)
            return Results.UnprocessableEntity(new { error = "Passport required for international destinations" });
        if (!isInternational && docType != DocumentType.NationalId)
            return Results.UnprocessableEntity(new { error = "National ID required for domestic destinations" });

        // Confirm with provider stub - pick first provider that has the room
        HotelRoom? selected = null;
        IHotelProvider? selectedProvider = null;
        foreach (var p in providers)
        {
            var rooms = await p.SearchAsync(reqDto.Destination, reqDto.CheckIn, reqDto.CheckOut, reqDto.RoomType);
            selected = rooms.FirstOrDefault();
            if (selected != null)
            {
                selectedProvider = p;
                break;
            }
        }
        if (selected == null)
        {
            // check boutique
            var brooms = await boutique.SearchAsync(reqDto.Destination, reqDto.CheckIn, reqDto.CheckOut, reqDto.RoomType);
            selected = brooms.FirstOrDefault();
            if (selected != null) selectedProvider = boutique as IHotelProvider;
        }

        if (selected == null)
            return Results.BadRequest(new { error = "No rooms available" });

        // create booking
        var reference = Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
        var record = new BookingRecord
        {
            Reference = reference,
            Provider = selected.ProviderName,
            TotalPrice = selected.TotalPrice,
            CancellationPolicy = selected.CancellationPolicy,
            Status = "Confirmed"
        };

        // persist booking
        var entity = new BookingEntity
        {
            Reference = reference,
            Provider = record.Provider,
            TotalPrice = record.TotalPrice,
            CancellationPolicy = record.CancellationPolicy,
            Status = record.Status
        };
        await bookingRepository.AddAsync(entity);
        await uow.CommitAsync();

        return Results.Ok(new { reference, provider = record.Provider, totalPrice = record.TotalPrice, cancellationPolicy = record.CancellationPolicy });
    });

    app.MapGet("/hotels/booking/{reference}", async (string reference, IGenericRepository<BookingEntity> bookingRepository) =>
    {
        var e = await bookingRepository.GetAsync(b => b.Reference == reference);
        if (e == null) return Results.NotFound();
        var r = new BookingRecord
        {
            Reference = e.Reference,
            Provider = e.Provider,
            TotalPrice = e.TotalPrice,
            CancellationPolicy = e.CancellationPolicy,
            Status = e.Status
        };
        return Results.Ok(r);
    });
}

public partial class Program { }

// Models and providers
public record BookingRequest(string PassengerName, string DocumentType, string DocumentNumber, string Destination, DateTime CheckIn, DateTime CheckOut, string? RoomType);
public record BookingRequestDto(string PassengerName, string DocumentType, string DocumentNumber, string Destination, DateTime CheckIn, DateTime CheckOut, string? RoomType);
public record BookingRecord
{
    public string Reference { get; init; } = "";
    public string Provider { get; init; } = "";
    public decimal TotalPrice { get; init; }
    public string CancellationPolicy { get; init; } = "";
    public string Status { get; init; } = "";
}

public enum DocumentType { Passport, NationalId }

public static class DocumentHelper
{
    public static readonly string[] DomesticCities = new[] { "Springfield", "Hometown", "Metro City" };
    public static readonly string[] InternationalCities = new[] { "Paris", "London", "Berlin" };
}

public record HotelRoom
{
    public string RoomType { get; init; } = "Standard"; // Standard, Deluxe, Suite
    public decimal PerNightRate { get; init; }
    public decimal TotalPrice { get; init; }
    public string CancellationPolicy { get; init; } = "";
    public string ProviderName { get; init; } = "";
    public string[]? Amenities { get; init; }
    public int? StarRating { get; init; }
}

public interface IHotelProvider
{
    Task<IEnumerable<HotelRoom>> SearchAsync(string destination, DateTime checkIn, DateTime checkOut, string? roomType);
}

public interface IBoutiqueCollectionProvider : IHotelProvider
{
}


public static class JsonOptions
{
    public static readonly JsonSerializerOptions Default = new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };
}

// Generic repository & Unit of Work (simple in-memory)

public interface IGenericRepository<T> where T : class
{
    Task AddAsync(T entity);
    Task<T?> GetAsync(Expression<Func<T, bool>> predicate);
}

public interface IUnitOfWork
{
    Task CommitAsync();
}

public class InMemoryRepository<T> : IGenericRepository<T> where T : class
{
    private readonly List<T> _store = new();
    public Task AddAsync(T entity)
    {
        _store.Add(entity);
        return Task.CompletedTask;
    }

    public Task<T?> GetAsync(Expression<Func<T, bool>> predicate)
    {
        var func = predicate.Compile();
        return Task.FromResult(_store.FirstOrDefault(func));
    }
}

public class InMemoryUnitOfWork : IUnitOfWork
{
    public Task CommitAsync() => Task.CompletedTask;
}

// EF Core entities and implementations
public class BookingEntity
{
    public int Id { get; set; }
    public string Reference { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public decimal TotalPrice { get; set; }
    public string CancellationPolicy { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}

public class HotelStayDbContext : DbContext
{
    public HotelStayDbContext(DbContextOptions<HotelStayDbContext> opts) : base(opts) { }
    public DbSet<BookingEntity> Bookings => Set<BookingEntity>();
}

public class EfRepository<T> : IGenericRepository<T> where T : class
{
    private readonly HotelStayDbContext _ctx;
    public EfRepository(HotelStayDbContext ctx) { _ctx = ctx; }
    public async Task AddAsync(T entity)
    {
        _ctx.Add(entity!);
        await _ctx.SaveChangesAsync();
    }

    public Task<T?> GetAsync(Expression<Func<T, bool>> predicate)
    {
        // allow EF to translate when possible
        return _ctx.Set<T>().FirstOrDefaultAsync(predicate);
    }
}

public class EfUnitOfWork : IUnitOfWork
{
    private readonly HotelStayDbContext _ctx;
    public EfUnitOfWork(HotelStayDbContext ctx) { _ctx = ctx; }
    public Task CommitAsync() => _ctx.SaveChangesAsync();
}

// FluentValidation for BookingRequest
public class BookingRequestValidator : AbstractValidator<BookingRequestDto>
{
    public BookingRequestValidator()
    {
        RuleFor(x => x.PassengerName).NotEmpty();
        RuleFor(x => x.DocumentType).NotEmpty();
        RuleFor(x => x.DocumentNumber).NotEmpty();
        RuleFor(x => x.Destination).NotEmpty();
        RuleFor(x => x.CheckIn).LessThan(x => x.CheckOut);
    }
}

// Provider-specific DTOs and mapping
public class PremierRoomDto
{
    public string RoomType { get; set; } = "Standard";
    public decimal PerNightRate { get; set; }
    public decimal TotalPrice { get; set; }
    public string CancellationPolicy { get; set; } = string.Empty;
    public string ProviderName { get; set; } = string.Empty;
    public string[]? Amenities { get; set; }
    public int? StarRating { get; set; }
}

public class BudgetRoomDto
{
    [JsonPropertyName("room_type")] public string RoomType { get; set; } = "Standard";
    [JsonPropertyName("per_night_rate")] public decimal PerNightRate { get; set; }
    [JsonPropertyName("total_price")] public decimal TotalPrice { get; set; }
    [JsonPropertyName("cancellation_policy")] public string CancellationPolicy { get; set; } = string.Empty;
    [JsonPropertyName("provider_name")] public string ProviderName { get; set; } = string.Empty;
    [JsonPropertyName("available")] public bool Available { get; set; }
    [JsonPropertyName("amenities")] public string[]? Amenities { get; set; }
    [JsonPropertyName("star_rating")] public int? StarRating { get; set; }
}

// Update providers to simulate provider JSON and mapping
public class PremierStaysProvider : IHotelProvider
{
    public Task<IEnumerable<HotelRoom>> SearchAsync(string destination, DateTime checkIn, DateTime checkOut, string? roomType)
    {
        var nights = (checkOut - checkIn).Days;
        var raw = new List<PremierRoomDto>
        {
            new() { RoomType = "Standard", PerNightRate = 100, TotalPrice = 100 * nights, CancellationPolicy = "FreeCancellation up to 48h", ProviderName = "PremierStays", Amenities = new[] { "WiFi", "Breakfast" }, StarRating = 4 },
            new() { RoomType = "Deluxe", PerNightRate = 150, TotalPrice = 150 * nights, CancellationPolicy = "NonRefundable", ProviderName = "PremierStays", Amenities = new[] { "WiFi", "Breakfast", "Pool" }, StarRating = 5 }
        };

        // simulate PascalCase JSON roundtrip
        var json = JsonSerializer.Serialize(raw); // property names as declared (PascalCase)
        var parsed = JsonSerializer.Deserialize<List<PremierRoomDto>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new List<PremierRoomDto>();

        var list = parsed.Select(r => new HotelRoom
        {
            RoomType = r.RoomType,
            PerNightRate = r.PerNightRate,
            TotalPrice = r.TotalPrice,
            CancellationPolicy = r.CancellationPolicy,
            ProviderName = r.ProviderName,
            Amenities = r.Amenities,
            StarRating = r.StarRating
        }).ToList();

        if (roomType is not null)
            list = list.Where(x => x.RoomType.Equals(roomType, StringComparison.OrdinalIgnoreCase)).ToList();

        return Task.FromResult<IEnumerable<HotelRoom>>(list);
    }
}

public class BoutiqueCollectionProvider : IBoutiqueCollectionProvider
{
    public Task<IEnumerable<HotelRoom>> SearchAsync(string destination, DateTime checkIn, DateTime checkOut, string? roomType)
    {
        var nights = (checkOut - checkIn).Days;
        var list = new List<HotelRoom>
        {
            new HotelRoom
            {
                RoomType = "Deluxe",
                PerNightRate = 180 + 15,
                TotalPrice = (180 + 15) * nights,
                CancellationPolicy = "FreeCancellation up to 72h",
                ProviderName = "BoutiqueCollection",
                Amenities = new[] { "WiFi", "Breakfast", "Spa" },
                StarRating = 5
            },
            new HotelRoom
            {
                RoomType = "Suite",
                PerNightRate = 300 + 15,
                TotalPrice = (300 + 15) * nights,
                CancellationPolicy = "FreeCancellation up to 72h",
                ProviderName = "BoutiqueCollection",
                Amenities = new[] { "WiFi", "Breakfast", "Spa", "Butler" },
                StarRating = 5
            }
        };
        if (roomType is not null)
            list = list.Where(x => x.RoomType.Equals(roomType, StringComparison.OrdinalIgnoreCase)).ToList();
        return Task.FromResult<IEnumerable<HotelRoom>>(list);
    }

    // Backwards-compatible synchronous API used by tests.
    public IEnumerable<HotelRoom> Search(string destination, DateTime checkIn, DateTime checkOut, string? roomType)
    {
        // Reuse async implementation to avoid duplicating logic and ensure consistent behavior.
        return SearchAsync(destination, checkIn, checkOut, roomType).GetAwaiter().GetResult();
    }
}

public class BudgetNestsProvider : IHotelProvider
{
    public Task<IEnumerable<HotelRoom>> SearchAsync(string destination, DateTime checkIn, DateTime checkOut, string? roomType)
    {
        var nights = (checkOut - checkIn).Days;
        var raw = new List<BudgetRoomDto>
        {
            new() { RoomType = "Standard", PerNightRate = 60m, TotalPrice = 60m * nights, CancellationPolicy = "FreeCancellation up to 24h", ProviderName = "BudgetNests", Available = true, Amenities = new []{"WiFi"}, StarRating = 3 },
            new() { RoomType = "Suite", PerNightRate = 200m, TotalPrice = 200m * nights, CancellationPolicy = "NonRefundable", ProviderName = "BudgetNests", Available = false, Amenities = new []{"WiFi","Breakfast"}, StarRating = 5 }
        };

        var json = JsonSerializer.Serialize(raw, new JsonSerializerOptions { PropertyNamingPolicy = null });
        var parsed = JsonSerializer.Deserialize<List<BudgetRoomDto>>(json) ?? new List<BudgetRoomDto>();

        var list = parsed.Where(r => r.Available).Select(r => new HotelRoom
        {
            RoomType = r.RoomType,
            PerNightRate = r.PerNightRate,
            TotalPrice = r.TotalPrice,
            CancellationPolicy = r.CancellationPolicy,
            ProviderName = r.ProviderName,
            Amenities = r.Amenities,
            StarRating = r.StarRating
        }).ToList();

        if (roomType is not null)
            list = list.Where(x => x.RoomType.Equals(roomType, StringComparison.OrdinalIgnoreCase)).ToList();

        return Task.FromResult<IEnumerable<HotelRoom>>(list);
    }
}
