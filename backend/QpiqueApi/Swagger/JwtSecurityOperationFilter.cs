using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace QpiqueApi.Swagger;

/// <summary>
/// Aplica el esquema Bearer solo a los endpoints protegidos. Los marcados con
/// [AllowAnonymous] quedan sin requisito de seguridad (no heredan uno global).
/// </summary>
public class JwtSecurityOperationFilter : IOperationFilter
{
    private static readonly OpenApiSecurityScheme BearerScheme = new()
    {
        Reference = new OpenApiReference
        {
            Type = ReferenceType.SecurityScheme,
            Id = "Bearer"
        }
    };

    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var esPublico = context.ApiDescription.ActionDescriptor.EndpointMetadata
            .OfType<IAllowAnonymous>()
            .Any()
            || context.MethodInfo.GetCustomAttributes(true)
                .OfType<AllowAnonymousAttribute>()
                .Any()
            || context.MethodInfo.DeclaringType?.GetCustomAttributes(true)
                .OfType<AllowAnonymousAttribute>()
                .Any() == true;

        operation.Security = esPublico
            ? null
            : new List<OpenApiSecurityRequirement>
            {
                new() { [BearerScheme] = Array.Empty<string>() }
            };
    }
}
