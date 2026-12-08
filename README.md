# Basket API

An ASP.NET Core interview exercise. The application uses an external challenge catalog at runtime; integration tests replace it with an in-memory fixture. Run with the .NET 10 SDK:

```sh
dotnet test IntegrationTests/IntegrationTests.csproj
dotnet run --project BasketApi
```

Basket storage is in memory and lasts only for the process lifetime. A concurrent dictionary protects the basket index, and each basket is locked for updates and copied on read; this is a single-process concurrency model, not durable or shared across instances. Quantities must be positive, prices non-negative, and monetary values use `decimal`. Added products retain the price from their first addition. Creation accepts client-supplied lines and recomputes their totals; a production system should price these from a trusted catalog.

For basket endpoints, invalid quantities and overflows return 400, missing baskets or products return 404, and catalog failures return 502. Product endpoint handling is still incomplete for collection endpoints. The upstream challenge service and its credentials are historical dependencies; the integration tests do not require them.
