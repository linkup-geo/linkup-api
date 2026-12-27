# LinkUp API

Backend of LinkUp, a geo-social network: posts with photos and a location, comments, likes,
follows, a heatmap, clusters and user routes on a map.

ASP.NET Core minimal APIs on .NET 10, EF Core + NetTopologySuite on PostgreSQL + PostGIS,
ASP.NET Identity + JWT + Google OAuth, Cloudinary (images), LocationIQ (geocoding), MailKit (SMTP).

## Layout

```
src/Domain          entities with small invariants, GeoPoint, constants, enums
src/Application     Features/<Feature>/<UseCase>.cs, Common (Results, Behaviors, Interfaces, Options, Paging)
src/Infrastructure  EF Core (Persistence/), Identity, adapters and hosted services (Services/)
src/Web             Endpoints/, Contracts/ (request bodies), Infrastructure/ (HTTP concerns), Program.cs
src/Tests           xUnit + Moq + EF InMemory
```

Dependency rule: Domain ← Application ← Infrastructure / Web. Application must not reference a
database provider (no Npgsql types).

## Conventions

- One file per use case: request, validator, handler and response DTO together.
- Handlers own the use case and use `IApplicationDbContext` directly. No service or repository layers.
- Ports (`Application/Common/Interfaces`) exist only for external systems: identity, tokens, image
  storage and validation, email, geocoding, raw PostGIS SQL, current user. The clock is `TimeProvider`.
- Join to authors through `IApplicationDbContext.UserViews`.
- Expected failures return `Result` / `Result<T>` with an `Error`; exceptions are for bugs and
  infrastructure failures. The one exception: `ValidationBehavior` throws `ValidationException`.
- `Web/Infrastructure/ResultExtensions.cs` is the only place mapping `ErrorType` to a status code.
  Errors are RFC 7807 ProblemDetails with a `code` extension.
- Endpoints are thin: map the request, `sender.Send(..., ct)`, `ToHttpResult()`. A new group derives
  from `EndpointGroupBase` and is discovered automatically.
- Always pass the request's `CancellationToken` down. Use `TimeProvider`, not `DateTime.UtcNow`.
- An entity with rules about its own state has private setters and changes only through its methods
  (`Post`, `VerificationToken`); an entity without rules stays a plain class (`PostReaction`).
  FluentValidation checks the request, so entities don't repeat those checks.
- Entity configuration goes in `Infrastructure/Persistence/Configurations`.

## Libraries

- Messaging is [martinothamar/Mediator](https://github.com/martinothamar/Mediator) (source-generated,
  MIT). Do not add MediatR or AutoMapper: current versions need a paid licence.
- Mapping is hand-written `Select` projections.
- Central Package Management: versions live only in `Directory.Packages.props`.

## Configuration and secrets

Secrets come from environment variables, user secrets or a git-ignored `appsettings.json` / `.env`.
Never commit them. Options are validated at startup.

The browser reaches the API through the UI's server. `UiServer:Secret` (the UI's `API_PROXY_SECRET`) makes the
API trust the client address that server sends, which the login rate limit counts by, and build Google's callback
on `Client:Url`. Without it every user behind the UI's server shares one limit.

Photos never pass through the API: `POST /api/posts/photo-uploads` hands out signed permits, the browser uploads to
Cloudinary and sends Cloudinary's signed answer along with the post. `IImageStorage.VerifyUpload` checks it.

## Commands

```bash
dotnet build -c Release          # warnings are errors in Release
dotnet test                      # set LINKUP_TEST_DB to a PostGIS connection string to run the DB tests
dotnet run --project src/Web --launch-profile http    # http://localhost:5000, API docs at /scalar/v1
docker compose up --build        # PostGIS + API, variables are listed in .env.example
dotnet ef migrations add <Name> -p src/Infrastructure -s src/Web -o Persistence/Migrations
dotnet ef migrations has-pending-model-changes -p src/Infrastructure -s src/Web
```

`migrations add` and `has-pending-model-changes` never connect to the database and need no configuration;
`database update` needs a connection (your configuration, or `--connection`). In Development the API applies migrations on startup (`Database:MigrateOnStartup`).
Every change to the model ships with its migration in the same PR.

## Frontend and the API contract

The client is `linkup-ui` (React), checked out next to this repo as `../linkup-ui`. It depends on
routes, query parameter names, camelCase JSON fields and response shapes. Change the contract only
deliberately: check `src/api`, `src/types` and `src/hooks` there first, and mirror the change.

## Testing

- EF InMemory covers handlers with plain LINQ. It can't run spatial queries, raw SQL, transactions or
  `ExecuteUpdate`.
- Those handlers are to be covered later with Testcontainers + PostGIS. Today only refresh token
  rotation has tests against a real database (`LINKUP_TEST_DB`, set in CI).

## Direction

Feature slices are meant to be split into services later, so keep features independent of each other.
