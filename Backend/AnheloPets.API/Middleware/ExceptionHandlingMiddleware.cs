using System.Text.Json;
using AnheloPets.API.DTOs;
using AnheloPets.API.Exceptions;

namespace AnheloPets.API.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IWebHostEnvironment _environment;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger, IWebHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        ErrorResponseDto response;

        if (exception is ApiException apiException)
        {
            context.Response.StatusCode = apiException.StatusCode;
            response = new ErrorResponseDto
            {
                StatusCode = apiException.StatusCode,
                Message = apiException.Message,
                ErrorCode = apiException.ErrorCode,
                Errors = apiException.Errors
            };

            LogException(apiException.StatusCode, apiException.Message, apiException.ErrorCode);
        }
        else if (FindUniqueViolation(exception) is { } constraint)
        {
            // Registro duplicado (cédula, correo, usuario...): es un error del dato enviado,
            // no del servidor. Antes llegaba al usuario como un 500 genérico.
            context.Response.StatusCode = StatusCodes.Status409Conflict;
            response = new ErrorResponseDto
            {
                StatusCode = StatusCodes.Status409Conflict,
                Message = DuplicateMessage(constraint),
                ErrorCode = "DUPLICATE_VALUE"
            };

            LogException(StatusCodes.Status409Conflict, exception.Message, "DUPLICATE_VALUE");
        }
        else
        {
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            response = new ErrorResponseDto
            {
                StatusCode = StatusCodes.Status500InternalServerError,
                Message = "Ocurrió un error interno en el servidor",
                ErrorCode = "INTERNAL_SERVER_ERROR"
            };

            LogException(StatusCodes.Status500InternalServerError, exception.Message, "INTERNAL_SERVER_ERROR", exception);
        }

        if (_environment.IsDevelopment())
        {
            response.StackTrace = exception.StackTrace;
        }

        return context.Response.WriteAsJsonAsync(response);
    }

    private static string? FindUniqueViolation(Exception exception)
    {
        for (var e = exception; e != null; e = e.InnerException)
        {
            if (e is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation } pg)
                return pg.ConstraintName ?? string.Empty;
        }
        return null;
    }

    private static string DuplicateMessage(string constraint) => constraint switch
    {
        var c when c.Contains("national_id") => "Ya existe un registro con esta cédula.",
        var c when c.Contains("email") => "Ya existe un registro con este correo.",
        var c when c.Contains("username") => "Ese nombre de usuario ya está en uso.",
        _ => "Ya existe un registro con esos datos.",
    };

    private void LogException(int statusCode, string message, string? errorCode, Exception? exception = null)
    {
        string logMessage = $"[{statusCode}] {errorCode}: {message}";

        switch (statusCode)
        {
            case StatusCodes.Status400BadRequest:
                _logger.LogWarning(exception, logMessage);
                break;
            case StatusCodes.Status401Unauthorized:
                _logger.LogWarning(exception, logMessage);
                break;
            case StatusCodes.Status404NotFound:
                _logger.LogWarning(logMessage);
                break;
            default:
                _logger.LogError(exception, logMessage);
                break;
        }
    }
}
