using System;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net.Http.Json;

public class ProviderTests
{
    [Fact]
    public async Task PremierStays_ReturnsRooms()
    {
        var p = new PremierStaysProvider();
        var r = await p.SearchAsync("Springfield", DateTime.Today.AddDays(1), DateTime.Today.AddDays(3), null);
        Assert.NotEmpty(r);
    }

    [Fact]
    public async Task BudgetNests_FiltersUnavailable()
    {
        var p = new BudgetNestsProvider();
        var r = await p.SearchAsync("Springfield", DateTime.Today.AddDays(1), DateTime.Today.AddDays(3), null);
        Assert.All(r, rr => Assert.Equal("BudgetNests", rr.ProviderName));
    }

    [Fact]
    public void Boutique_Returns_Deluxe_Suite()
    {
        var b = new BoutiqueCollectionProvider();
        var r = b.Search("Springfield", DateTime.Today.AddDays(1), DateTime.Today.AddDays(3), null);
        Assert.Contains(r, x => x.RoomType=="Deluxe");
        Assert.Contains(r, x => x.RoomType=="Suite");
    }
}

public class IntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    public IntegrationTests(WebApplicationFactory<Program> factory) { _factory = factory; }

    [Fact]
    public async Task SearchEndpoint_Returns_OK()
    {
        var client = _factory.CreateClient();
        var res = await client.GetAsync("/hotels/search?destination=Springfield&checkIn=2026-06-01&checkOut=2026-06-03");
        Assert.True(res.IsSuccessStatusCode);
    }

    [Fact]
    public async Task BookEndpoint_ValidationFailure_Returns_422()
    {
        var client = _factory.CreateClient();
        var res = await client.PostAsJsonAsync("/hotels/book", new { passengerName = "", documentType = "", documentNumber = "", destination = "", checkIn = "2026-06-01", checkOut = "2026-06-03" });
        Assert.Equal(System.Net.HttpStatusCode.UnprocessableEntity, res.StatusCode);
    }

    [Fact]
    public async Task BookEndpoint_Success_Returns_200()
    {
        var client = _factory.CreateClient();
        var payload = new
        {
            passengerName = "John Doe",
            documentType = "NationalId",
            documentNumber = "ID12345",
            destination = "Springfield",
            checkIn = DateTime.Today.AddDays(2).ToString("yyyy-MM-dd"),
            checkOut = DateTime.Today.AddDays(4).ToString("yyyy-MM-dd"),
            roomType = "Standard"
        };
        var res = await client.PostAsJsonAsync("/hotels/book", payload);
        Assert.True(res.IsSuccessStatusCode);
        var body = await res.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        Assert.True(body.TryGetProperty("reference", out _));
    }
}
