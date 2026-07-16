# 247Labs Backend Service Template

A vertical-slice-architecture ASP.NET Core template, distilled from `CommunityApi`.
Use it as the starting point for any new backend service (this template itself is
also the starting point for the new auth service).

- [Architecture](#architecture)
- [No auth in this template — by design](#no-auth-in-this-template--by-design)
- [Getting started with a new service](#getting-started-with-a-new-service)
- [Adding a feature slice](#adding-a-feature-slice)
- [Using MediatR (commands & queries)](#using-mediatr-commands--queries)
- [Using the response envelope](#using-the-response-envelope)
- [Using the error library (Labs247.Errors)](#using-the-error-library-labs247errors)
- [Using validation (FluentValidation)](#using-validation-fluentvalidation)
- [Using the database (EF Core / AppDbContext)](#using-the-database-ef-core--appdbcontext)
- [Using Redis (ICacheService)](#using-redis-icacheservice)
- [Using remote configuration (Labs247.Configuration)](#using-remote-configuration-labs247configuration)
- [Using audit logging (Labs247.AuditLog)](#using-audit-logging-labs247auditlog)
- [Logging (Serilog)](#logging-serilog)
- [API versioning & Swagger](#api-versioning--swagger)
- [Health checks & metrics](#health-checks--metrics)
- [Adding infrastructure a specific service needs](#adding-infrastructure-a-specific-service-needs)
- [Conventions worth keeping](#conventions-worth-keeping)

## Architecture

Each feature is a self-contained vertical slice under `Feature/<Name>/`:

```
Feature/<Name>/
  Api/                    controllers — thin, just map HTTP <-> MediatR
  Application/
    Commands/<Verb+Noun>/ one folder per write operation
      <Name>Command.cs           the MediatR request (a record)
      <Name>CommandHandler.cs    the only place business logic lives
      <Name>CommandValidator.cs  FluentValidation rules (optional)
    Queries/<Verb+Noun>/  same shape, one folder per read operation
    Dtos/                 request/response records shared within the feature
  Infrastructure/         external clients, non-EF stores (add when needed)
  Domain/                 value objects / domain-only types (add when needed)
```

Cross-cutting code lives outside `Feature/`:

- `Common/` — `RequestResponse<T>` envelope, `PagedResponse<T>`, `QueryParameters`,
  `BaseController`, `Exceptions/` (Labs247.Errors integration), `Caching/` (Redis).
- `Entities/` — EF Core entities, `BaseEntity` (audit fields), `ShortGuid` +
  `EntityPrefixes` for typed string IDs (e.g. `EXM01ABCDEF...`).
- `Database/` — `AppDbContext` (one `OnModelCreating` block per entity) and the
  design-time factory used by `dotnet ef`.
- `Pipelines/` — the MediatR `ValidationPipelineBehaviour` that runs every
  registered `IValidator<TRequest>` before a handler executes and short-circuits
  with a 422 envelope on failure.
- `Configuration/` — DI wiring (`DependencyInjection.cs`), CORS, Swagger versioning.
- `Middleware/` — `RequestContextEnricher` (Serilog structured-logging context).

The `Feature/Example` slice is a full CRUD reference (Create/Update/Delete/Get/GetAll)
demonstrating every piece of the pattern end to end. Copy that folder to start a new
feature, then delete it once you have a couple of real slices to imitate instead.

## No auth in this template — by design

This service assumes requests arrive already authenticated (via an API gateway or a
dedicated auth service — this template is what that auth service itself is built
from). There's no JWT/`[Authorize]` wiring here. If a service built from this
template needs to know who the caller is, read whatever header/claim the upstream
gateway injects and add an accessor to `Common/BaseController.cs` once that contract
is defined.

## Getting started with a new service

1. Copy this repo, rename `ServiceTemplate.csproj`, and find-replace
   `ServiceTemplate` → `YourServiceName` across all files (namespace, project name,
   Swagger title, Docker image, etc).
2. Generate a fresh `UserSecretsId` in the `.csproj` (`dotnet user-secrets init`).
3. `docker compose up -d` to get local Postgres and Redis instances.
4. Update `appsettings.Development.json` → `ConnectionStrings:DefaultConnection`
   if you changed the database name.
5. `dotnet ef migrations add InitialCreate` then `dotnet run` (migrations run
   automatically on startup outside the `Test` environment).
6. Swagger UI is at `/swagger`, health check at `/health`, Prometheus metrics at
   `/metrics`.
7. Delete `Feature/Example` and `Entities/Example.cs` once real features exist.

## Adding a feature slice

1. `mkdir -p Feature/<Name>/Api Feature/<Name>/Application/{Commands,Queries,Dtos}`
2. Add the entity to `Entities/`, a prefix to `EntityPrefixes`, and a
   `modelBuilder.Entity<T>()` block to `AppDbContext.OnModelCreating`.
3. Add response strings to `ResponseMessages` under a nested static class named for
   the feature.
4. One folder per command/query, following `Feature/Example`'s shape (see the next
   section for the exact wiring).
5. `dotnet ef migrations add <Name>` to capture the schema change.

## Using MediatR (commands & queries)

Every HTTP action maps to exactly one MediatR request, handled by exactly one
handler. There's no service layer in between — the handler *is* the business logic.
Four files, copied from `Feature/Example/Application/Commands/CreateExample/`:

**1. The request** (a record implementing `IRequest<TResponse>`):

```csharp
public sealed record CreateWidgetCommand(
    string Name,
    string? Description
) : IRequest<RequestResponse<WidgetResponse>>;
```

**2. The validator** (optional — only add one when a command has rules beyond
what EF Core's column constraints enforce; FluentValidation auto-discovers it via
`AddValidatorsFromAssemblyContaining<Program>()` in `Program.cs`):

```csharp
public sealed class CreateWidgetCommandValidator : AbstractValidator<CreateWidgetCommand>
{
    public CreateWidgetCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Name is required.")
            .MaximumLength(100).WithMessage("Name must not exceed 100 characters.");
    }
}
```

**3. The handler** (constructor-inject `AppDbContext`, `ICacheService`, or any other
registered service; talk to the database directly — no repository abstraction):

```csharp
public sealed class CreateWidgetCommandHandler(AppDbContext db)
    : IRequestHandler<CreateWidgetCommand, RequestResponse<WidgetResponse>>
{
    public async Task<RequestResponse<WidgetResponse>> Handle(
        CreateWidgetCommand command, CancellationToken cancellationToken)
    {
        Widget widget = new() { Name = command.Name.Trim(), Description = command.Description };
        db.Widgets.Add(widget);
        await db.SaveChangesAsync(cancellationToken);

        return new RequestResponse<WidgetResponse>
        {
            ResponseCode = 201,
            ResponseMessage = ResponseMessages.Widget.Created,
            ResponseData = new WidgetResponse(widget.Id, widget.Name, widget.Description),
        };
    }
}
```

**4. The controller action** (inject `ISender`, send the request, forward the
envelope's own status code):

```csharp
[HttpPost]
public async Task<IActionResult> Create([FromBody] CreateWidgetRequest request, CancellationToken cancellationToken)
{
    RequestResponse<WidgetResponse> result = await sender.Send(
        new CreateWidgetCommand(request.Name, request.Description), cancellationToken);
    return StatusCode(result.ResponseCode, result);
}
```

Every request also passes through `Pipelines/ValidationPipelineBehaviour.cs`
automatically (registered once, globally, in `Program.cs` via
`cfg.AddOpenBehavior(typeof(ValidationPipelineBehaviour<,>))`) — you never call
validators yourself.

## Using the response envelope

Every handler returns `RequestResponse<T>` (`Common/RequestResponse.cs`), never a
bare DTO or a thrown-away `ActionResult`. The controller's only job is
`StatusCode(result.ResponseCode, result)`. This keeps the JSON shape identical
across every endpoint in every service:

```json
{
  "responseCode": 200,
  "responseMessage": "Successful",
  "responseData": { "...": "..." },
  "errors": null
}
```

Use `Common/PagedResponse<T>` as the `ResponseData` type for list endpoints that
paginate, and `Common/QueryParameters` as a base class for query-string-bound
paging/sorting parameters.

## Using the error library (Labs247.Errors)

`Common/Exceptions/ServiceException.cs` wraps `Labs247ApiException` with ready-made
exception types. Throw them from inside a handler when something goes wrong that
should immediately end the request with a specific HTTP status — `Labs247.Errors`
(registered via `.AddLabs247Errors()` in `Program.cs`) catches them at the edge and
turns them into the same envelope shape used everywhere else, so you never
hand-roll an error `RequestResponse` yourself:

```csharp
if (widget is null)
    throw NotFoundException.For("Widget", command.WidgetId).DumpLocation();

if (nameConflict)
    throw ConflictException.For($"A widget named '{trimmedName}' already exists.").DumpLocation();
```

| Exception               | Status | Use for |
|--------------------------|--------|---------|
| `NotFoundException`      | 404    | `NotFoundException.For("Widget", id)` |
| `ConflictException`      | 409    | `ConflictException.For(message)` — duplicate/unique-constraint clashes |
| `ValidationException`    | 422    | Business-rule validation *inside* a handler (structural request validation belongs in a FluentValidation validator instead) |
| `ForbiddenException`     | 403    | `ForbiddenException.Default()` or `.For(message)` — caller identified but not permitted |
| `UnauthorizedException`  | 401    | `UnauthorizedException.Default()` — caller identity missing/invalid |
| `BadRequestException`    | 400    | `BadRequestException.For(message)` — malformed input that isn't a validator's job |

Always call `.DumpLocation()` when throwing — it's a `Labs247.Errors` extension that
attaches the throw-site file/line to the logged exception, which is the difference
between "NotFoundException: Widget 'X' was not found" and actually knowing which
handler threw it when you're staring at aggregated logs. Add new exception types to
`ServiceException.cs` only when the six above don't fit; keep the static factory
method pattern (`For(...)`/`Default()`) rather than public constructors.

## Using validation (FluentValidation)

Structural request validation (required fields, length limits, format) belongs in a
`<Name>CommandValidator : AbstractValidator<TCommand>` next to the command — see
[Using MediatR](#using-mediatr-commands--queries) above. It runs automatically
before the handler via the global pipeline behavior and short-circuits with a 422
envelope populated from `ValidationResult.Errors`. You don't need to register
individual validators — `AddValidatorsFromAssemblyContaining<Program>()` in
`Program.cs` scans the whole assembly.

Business-rule validation that requires a database round-trip (uniqueness, existence
checks, cross-entity rules) belongs in the handler itself using the
`Labs247.Errors` exceptions above — FluentValidation validators shouldn't query the
database.

## Using the database (EF Core / AppDbContext)

1. Add the entity under `Entities/`, inheriting `BaseEntity` (audit fields) and
   implementing `IDbEntity`, with a typed ID from `ShortGuid`:

   ```csharp
   public sealed class Widget : BaseEntity, IDbEntity
   {
       public string Id { get; init; } = ShortGuid.NewId(EntityPrefixes.Widget);
       public required string Name { get; set; }
       public string? Description { get; set; }
   }
   ```

   Add `Widget = "WGT"` to `Entities/Utilities/EntityPrefixes.cs`.

2. Add a `DbSet<Widget>` and an `OnModelCreating` block to `Database/AppDbContext.cs`
   (explicit key, max lengths, indexes — see the `Example` entity's block for the
   pattern):

   ```csharp
   modelBuilder.Entity<Widget>(entity =>
   {
       entity.HasKey(w => w.Id);
       entity.Property(w => w.Id).HasMaxLength(22);
       entity.Property(w => w.Name).HasMaxLength(100).IsRequired();
       entity.HasIndex(w => w.Name).IsUnique();
   });
   ```

3. `dotnet ef migrations add AddWidget` then `dotnet ef database update` (or just
   `dotnet run` — `Program.cs` calls `db.Database.Migrate()` on startup outside the
   `Test` environment).

4. Query handlers project straight to the response DTO inside the LINQ `Select` and
   use `AsNoTracking()` for reads — never load the entity and manually map after
   the fact:

   ```csharp
   IReadOnlyList<WidgetResponse> widgets = await db.Widgets
       .AsNoTracking()
       .OrderBy(w => w.Name)
       .Select(w => new WidgetResponse(w.Id, w.Name, w.Description))
       .ToListAsync(cancellationToken);
   ```

`Database/AppDbContextFactory.cs` is only used by the `dotnet ef` CLI at design
time (it builds a minimal context outside the app's normal DI container) — you
won't touch it day to day.

## Using Redis (ICacheService)

Redis is already wired — `docker compose up -d` starts it, and
`Configuration/DependencyInjection.cs` registers both `IConnectionMultiplexer` and
`Common/Caching/ICacheService` (a thin JSON-serializing wrapper). Inject
`ICacheService` into a handler, never `IConnectionMultiplexer` directly — that
keeps key naming and serialization consistent instead of scattered across features:

```csharp
public sealed class GetWidgetByIdQueryHandler(AppDbContext db, ICacheService cache)
    : IRequestHandler<GetWidgetByIdQuery, RequestResponse<WidgetResponse>>
{
    public async Task<RequestResponse<WidgetResponse>> Handle(
        GetWidgetByIdQuery query, CancellationToken cancellationToken)
    {
        string cacheKey = $"widget:{query.WidgetId}";

        WidgetResponse? cached = await cache.GetAsync<WidgetResponse>(cacheKey, cancellationToken);
        if (cached is not null)
            return new RequestResponse<WidgetResponse> { ResponseCode = 200, ResponseMessage = ResponseMessages.Success, ResponseData = cached };

        WidgetResponse? widget = await db.Widgets
            .AsNoTracking()
            .Where(w => w.Id == query.WidgetId)
            .Select(w => new WidgetResponse(w.Id, w.Name, w.Description))
            .FirstOrDefaultAsync(cancellationToken);

        if (widget is null)
            return new RequestResponse<WidgetResponse> { ResponseCode = 404, ResponseMessage = ResponseMessages.Widget.NotFound };

        await cache.SetAsync(cacheKey, widget, TimeSpan.FromMinutes(5), cancellationToken);
        return new RequestResponse<WidgetResponse> { ResponseCode = 200, ResponseMessage = ResponseMessages.Success, ResponseData = widget };
    }
}
```

Remember to invalidate (`cache.RemoveAsync(cacheKey)`) in the corresponding
update/delete handlers. For anything beyond simple get/set/remove — sorted sets,
pub/sub, distributed locks, a SignalR backplane — inject `IConnectionMultiplexer`
directly in a feature-specific store (mirror `CommunityApi`'s
`ICommunityOnlineStore` pattern: one small interface per Redis-backed concern,
living in `Feature/<Name>/Infrastructure/Redis/`) rather than growing
`ICacheService` into a general-purpose Redis client.

The connection string lives in `appsettings.Development.json` →
`ConnectionStrings:Redis` (defaults to `localhost:6379,abortConnect=false`, matching
the `redis` service in `docker-compose.yml`).

## Using remote configuration (Labs247.Configuration)

`Configuration/DependencyInjection.cs` registers `Labs247.Configuration`'s typed
HTTP client via `AddLabs247Configuration(configuration.GetSection("ConfigurationClient"))`
— a client for reading/writing centralized settings from the 247bet Configuration
Service, for feature-flag/rules-style values you want to change without a
redeploy. Inject `IConfigurationClient` (`Labs247.Configuration.Client`) into a
handler:

```csharp
public sealed class GetModerationRulesQueryHandler(IConfigurationClient configurationClient)
    : IRequestHandler<GetModerationRulesQuery, RequestResponse<ModerationRulesDto>>
{
    public async Task<RequestResponse<ModerationRulesDto>> Handle(
        GetModerationRulesQuery query, CancellationToken cancellationToken)
    {
        ModerationRulesDto rules = await configurationClient.GetSettingAsync(
            "YourServiceName", "ModerationRules", DefaultRules, cancellationToken);
        // ...
    }
}
```

`GetSettingAsync<T>(app, key, defaultValue, cancellationToken)` always returns a
usable value — pass a sensible default and the client falls back to it if the
setting doesn't exist yet or the config service is unreachable, rather than
throwing. Writing a setting looks like:

```csharp
await configurationClient.SetSettingAsync(
    "YourServiceName", "ModerationRules", jsonValue, SettingValueType.Json,
    "Moderation keyword/auto-flag/escalation rules.", cancellationToken);
```

Use the first argument (`app`) consistently as your service's own name — it scopes
keys so multiple services can share the same Configuration Service without
key collisions. `ConfigurationClient:BaseUrl` in `appsettings.Development.json` is
empty by default (points nowhere); set it once you have a Configuration Service
endpoint to talk to, along with `HmacSecret`/`HmacClientId` for request signing.

## Using audit logging (Labs247.AuditLog)

`Entities/BaseEntity.cs` inherits `Labs247.AuditLog.Auditing.AuditLogBase`, and
`Configuration/DependencyInjection.cs` registers `AddAuditLogPublishing(configuration)`
plus an `AuditLogPublishInterceptor` on `AppDbContext`. As long as your entity
inherits `BaseEntity`, every `SaveChangesAsync` on it is captured and published
automatically — there's nothing to call manually in a handler. If a service needs
to change *where* audit events are published, that's configured wherever
`Labs247.AuditLog` reads its settings from (check that package's own README) — not
in this template.

## Logging (Serilog)

Structured JSON logging to console is configured in `Program.cs` (`Log.Logger`,
`UseSerilog`). `Middleware/RequestContextEnricher.cs` pushes `TraceId`, `SpanId`,
`RequestPath`, `ClientIp`, etc. into every log line's context for the duration of a
request — inject `ILogger<T>` as normal in a handler and those fields show up
automatically; you don't need to add them yourself:

```csharp
public sealed class CreateWidgetCommandHandler(AppDbContext db, ILogger<CreateWidgetCommandHandler> logger)
    : IRequestHandler<CreateWidgetCommand, RequestResponse<WidgetResponse>>
{
    public async Task<RequestResponse<WidgetResponse>> Handle(CreateWidgetCommand command, CancellationToken cancellationToken)
    {
        logger.LogInformation("Creating widget {WidgetName}", command.Name);
        // ...
    }
}
```

## API versioning & Swagger

`[ApiVersion("1.0")]` on `BaseController` and the `api/v{version:apiVersion}/[controller]`
route template on each controller (see `ExampleController`) are the whole
versioning contract — bump/add a version by adding a second `[ApiVersion("2.0")]`
controller or action. `Configuration/ConfigureSwaggerOptions.cs` auto-generates one
Swagger document per discovered version, so Swagger UI (`/swagger`) shows a version
dropdown without further wiring. Use `[SwaggerOperation(Summary = ..., Description = ...)]`
and `[ProducesResponseType<T>(StatusCode)]` on every action, matching
`ExampleController` — that's what populates request/response schemas and examples
in the generated docs.

## Health checks & metrics

`/health` (`AddHealthChecks()` / `MapHealthChecks`) and `/metrics`
(OpenTelemetry Prometheus exporter) are wired in `Program.cs` with no extra setup
needed. Add specific dependency checks (DB, Redis, downstream HTTP clients) with
`builder.Services.AddHealthChecks().AddNpgSql(...)` / `.AddRedis(...)` etc. if a
service needs deeper liveness/readiness signals than "the process is up."

## Adding infrastructure a specific service needs

`Configuration/DependencyInjection.cs` has a comment block pointing at
`CommunityApi`'s `DependencyInjection.cs` for the wiring pattern of anything this
template deliberately leaves out: Kafka producers/consumers, Temporal workflows,
MongoDB document stores, SignalR + Redis backplane, and the `Labs247.Notifications`
client. Redis and `Labs247.Configuration` are already wired (see
[Using Redis](#using-redis-icacheservice) and
[Using remote configuration](#using-remote-configuration-labs247configuration)
above) — these are additional integrations on top of what's already here. Copy the
relevant block only when a service actually needs it — don't carry integrations a
service doesn't use.

## Conventions worth keeping

- IDs are typed short strings (`ShortGuid.NewId(EntityPrefixes.X)`), not raw GUIDs —
  they're greppable in logs and self-describe their entity type.
- Every handler returns `RequestResponse<T>` with an explicit `ResponseCode`; the
  controller just does `StatusCode(result.ResponseCode, result)`.
- Query handlers project straight to the response DTO in the LINQ `Select` and use
  `AsNoTracking()` — never load and manually map after the fact.
- Command validators are optional per-command, not global — add one only when a
  command has rules beyond what EF Core's column constraints already enforce.
- Always `.DumpLocation()` when throwing a `ServiceException` — see
  [Using the error library](#using-the-error-library-labs247errors).
