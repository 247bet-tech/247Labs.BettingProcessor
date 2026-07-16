using Asp.Versioning;
using ServiceTemplate.Configuration;
using ServiceTemplate.Database;
using ServiceTemplate.Middleware;
using Labs247.Errors.Extensions;
using ServiceTemplate.Pipelines;
using FluentValidation;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Serilog;
using Serilog.Formatting.Compact;
using Swashbuckle.AspNetCore.Filters;
using Swashbuckle.AspNetCore.SwaggerGen;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((ctx, services, config) => config
        .ReadFrom.Configuration(ctx.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .Enrich.WithMachineName()
        .Enrich.WithThreadId()
        .WriteTo.Console(new CompactJsonFormatter()));

    bool isTest = builder.Environment.IsEnvironment("Test");

    builder.Services.AddRouting(options => options.LowercaseUrls = true);

    builder.Services.AddControllers()
        .AddLabs247Errors()
        .AddJsonOptions(opts =>
        {
            opts.JsonSerializerOptions.NumberHandling =
                System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString;
            opts.JsonSerializerOptions.Converters.Add(
                new System.Text.Json.Serialization.JsonStringEnumConverter());
        })
        .ConfigureApiBehaviorOptions(opts =>
        {
            opts.InvalidModelStateResponseFactory = ctx =>
            {
                ValidationProblemDetails problem = new(ctx.ModelState)
                {
                    Status = StatusCodes.Status422UnprocessableEntity,
                    Title = "Validation Failed",
                };
                return new UnprocessableEntityObjectResult(problem);
            };
        });

    builder.Services.AddHttpContextAccessor();
    builder.Services.AddCustomCors(builder.Configuration);
    builder.Services.AddHealthChecks();

    builder.Services.AddValidatorsFromAssemblyContaining<Program>();

    builder.Services.AddMediatR(cfg =>
    {
        cfg.RegisterServicesFromAssemblyContaining<Program>();
        cfg.AddOpenBehavior(typeof(ValidationPipelineBehaviour<,>));
    });

    builder.Services.AddApiVersioning(options =>
    {
        options.DefaultApiVersion = new ApiVersion(1, 0);
        options.AssumeDefaultVersionWhenUnspecified = true;
        options.ReportApiVersions = true;
    })
    .AddApiExplorer(options =>
    {
        options.GroupNameFormat = "'v'VVV";
        options.SubstituteApiVersionInUrl = true;
    });

    builder.Services.AddOpenTelemetry()
        .WithMetrics(metrics => metrics
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddRuntimeInstrumentation()
            .AddPrometheusExporter())
        .WithTracing(tracing => tracing
            .AddAspNetCoreInstrumentation(opts => opts.Filter = ctx =>
                !ctx.Request.Path.StartsWithSegments("/metrics")
                && !ctx.Request.Path.StartsWithSegments("/health"))
            .AddHttpClientInstrumentation()
            .AddOtlpExporter());

    builder.Services.AddInfrastructure(builder.Configuration, isTest);

    builder.Services.AddTransient<IConfigureOptions<SwaggerGenOptions>, ConfigureSwaggerOptions>();
    builder.Services.AddSwaggerGen(options =>
    {
        options.EnableAnnotations();
        options.ExampleFilters();
        options.IncludeXmlComments(
            Path.Combine(AppContext.BaseDirectory, "ServiceTemplate.xml"),
            includeControllerXmlComments: true);
    });

    builder.Services.AddSwaggerExamplesFromAssemblyOf<Program>();

    WebApplication app = builder.Build();

    app.UseMiddleware<RequestContextEnricher>();

    app.UseSerilogRequestLogging(opts =>
    {
        opts.GetLevel = (ctx, _, _) =>
            ctx.Request.Path.StartsWithSegments("/health") ||
            ctx.Request.Path.StartsWithSegments("/metrics")
                ? Serilog.Events.LogEventLevel.Verbose
                : Serilog.Events.LogEventLevel.Information;

        opts.EnrichDiagnosticContext = (diag, ctx) =>
        {
            diag.Set("RequestHost", ctx.Request.Host.Value);
            diag.Set("RequestScheme", ctx.Request.Scheme);
            diag.Set("QueryString", ctx.Request.QueryString.Value);
        };
    });

    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        foreach (Asp.Versioning.ApiExplorer.ApiVersionDescription description in app.DescribeApiVersions())
        {
            options.SwaggerEndpoint(
                $"/swagger/{description.GroupName}/swagger.json",
                $"Service Template API {description.GroupName.ToUpperInvariant()}");
        }
        options.RoutePrefix = "swagger";
    });

    ForwardedHeadersOptions forwardedOptions = new()
    {
        ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
    };
    forwardedOptions.KnownIPNetworks.Clear();
    forwardedOptions.KnownProxies.Clear();
    app.UseForwardedHeaders(forwardedOptions);
    if (!app.Environment.IsDevelopment())
        app.UseHttpsRedirection();
    app.UseStaticFiles();
    app.UseCors(CorsServiceSetup.PolicyName);
    app.MapControllers();
    app.MapHealthChecks("/health");
    app.UseOpenTelemetryPrometheusScrapingEndpoint();

    if (!isTest)
    {
        using IServiceScope scope = app.Services.CreateScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.Migrate();
    }

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
