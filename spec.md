# Spec

Requirements implemented:
- Endpoints:
  - GET /hotels/search
  - POST /hotels/book
  - GET /hotels/booking/{reference}
- Provider abstraction with stubs
- Validation rules including document rules
- Boutique provider added
- Caching, rate limit, swagger, global exception handling
- Unit tests for providers

Notes:
- This is a minimal implementation for demonstration. Provider calls are deterministic stubs.
