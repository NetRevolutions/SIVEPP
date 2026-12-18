using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.OpenApi.Models;

namespace Jarasoft.Api.Infrastructure;

internal static class ApiServiceCollectionExtensions
{
    public const string FrontendCorsPolicy = "Frontend";
    public const string LoginRateLimitPolicy = "login";

    public static IServiceCollection AddApiPresentation(this IServiceCollection services, IConfiguration configuration)
    {
        // Enums como texto en JSON (p. ej. "Registered"): contratos legibles para el frontend.
        services.AddControllers()
            .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        services.AddProblemDetails(options =>
            options.CustomizeProblemDetails = ctx =>
                ctx.ProblemDetails.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier);
        services.AddExceptionHandler<GlobalExceptionHandler>();

        var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        services.AddCors(options => options.AddPolicy(FrontendCorsPolicy, policy =>
            policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()
                  .WithExposedHeaders(Jarasoft.Contracts.InternalApi.CorrelationIdHeader)));

        // Protección básica contra fuerza bruta en el login: 10 intentos por minuto por IP.
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(LoginRateLimitPolicy, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
        });

        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "SIVEPP - API principal",
                Version = "v1",
                Description = "Sistema de Ventas de Productos Peruanos: catálogo, productos y órdenes."
            });

            var bearer = new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Obtén el token en POST /api/auth/login y pégalo aquí (sin el prefijo 'Bearer').",
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            };
            options.AddSecurityDefinition("Bearer", bearer);
            options.AddSecurityRequirement(new OpenApiSecurityRequirement { [bearer] = [] });
        });

        services.AddHealthChecks();
        return services;
    }
}
