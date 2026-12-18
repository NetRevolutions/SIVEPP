using FluentValidation;
using Jarasoft.Application.Common.Exceptions;
using Jarasoft.Application.Orders;
using Jarasoft.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Jarasoft.Api.Infrastructure;

/// <summary>
/// Manejo centralizado de errores: traduce cada tipo de excepción a una respuesta
/// ProblemDetails (RFC 7807) con el código HTTP coherente y un mensaje comprensible.
/// </summary>
public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var problem = exception switch
        {
            ValidationException ex => CreateValidationProblem(ex),
            OrderRejectedException ex => CreateOrderRejectedProblem(ex),
            DomainException ex => Create(StatusCodes.Status422UnprocessableEntity, "Regla de negocio incumplida", ex.Message),
            NotFoundException ex => Create(StatusCodes.Status404NotFound, "Recurso no encontrado", ex.Message),
            ConflictException ex => Create(StatusCodes.Status409Conflict, "Conflicto", ex.Message),
            AuthenticationFailedException ex => Create(StatusCodes.Status401Unauthorized, "Autenticación fallida", ex.Message),
            ExternalServiceUnavailableException ex => Create(StatusCodes.Status503ServiceUnavailable, "Servicio no disponible", ex.Message),
            _ => Create(StatusCodes.Status500InternalServerError, "Error interno",
                "Ocurrió un error inesperado. Si persiste, contacta al administrador indicando el traceId.")
        };

        if (problem.Status == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Error no controlado procesando {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            logger.LogInformation("Solicitud rechazada ({Status}): {Message}", problem.Status, exception.Message);
        }

        httpContext.Response.StatusCode = problem.Status!.Value;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception
        });
    }

    private static ProblemDetails Create(int status, string title, string detail)
        => new() { Status = status, Title = title, Detail = detail };

    private static ProblemDetails CreateOrderRejectedProblem(OrderRejectedException ex)
    {
        var problem = Create(StatusCodes.Status422UnprocessableEntity, "Orden rechazada",
            string.Join(" ", ex.Errors.Select(e => e.Message)));
        problem.Extensions["errors"] = ex.Errors;
        return problem;
    }

    private static ValidationProblemDetails CreateValidationProblem(ValidationException ex)
    {
        var errors = ex.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());

        return new ValidationProblemDetails(errors)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Datos de entrada inválidos",
            Detail = "Revisa los campos indicados."
        };
    }
}
