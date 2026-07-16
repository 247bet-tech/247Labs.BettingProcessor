using Asp.Versioning.ApiExplorer;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace ServiceTemplate.Configuration;

/// <summary>
/// Registers one Swagger document per discovered API version so that
/// Swagger UI shows a dropdown when new versions are introduced.
/// </summary>
public sealed class ConfigureSwaggerOptions(IApiVersionDescriptionProvider provider)
    : IConfigureOptions<SwaggerGenOptions>
{
    public void Configure(SwaggerGenOptions options)
    {
        foreach (ApiVersionDescription description in provider.ApiVersionDescriptions)
        {
            options.SwaggerDoc(description.GroupName, new OpenApiInfo
            {
                Title = "Service Template API",
                Version = description.ApiVersion.ToString(),
                Description = description.IsDeprecated
                    ? "REST API — **this version is deprecated**."
                    : "REST API — part of the 247Labs backend service mesh.",
                Contact = new OpenApiContact
                {
                    Name = "247Labs Engineering",
                },
            });
        }
    }
}
