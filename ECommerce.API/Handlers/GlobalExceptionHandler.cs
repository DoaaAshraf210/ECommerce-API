using ECommerce.API.Extensions;
using ECommerce.Application.Common.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ECommerce.API.Extensions;
namespace ECommerce.API.Handlers
{
    public class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;

        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
            => _logger = logger;

        public async ValueTask<bool> TryHandleAsync(
         HttpContext http, Exception exception, CancellationToken ct)
        {
            if (exception is OperationCanceledException && http.RequestAborted.IsCancellationRequested)
            {
                http.Response.StatusCode = 499;
                return true;
            }

            int status;
            string message;
            Dictionary<string, string[]>? errors = null;

            switch (exception)
            {
                case FluentValidation.ValidationException validation:
                    status = StatusCodes.Status400BadRequest;
                    message = "Validation failed";
                    errors = ApiResponseWriter.BuildErrors(
                        validation.Errors.Select(e => (e.PropertyName, e.ErrorMessage)));
                    break;
                case NotFoundException: status = 404; message = exception.Message; break;
                case ConflictException: status = 409; message = exception.Message; break;
                case UnauthorizedException: status = 401; message = exception.Message; break;
                case ForbiddenException: status = 403; message = exception.Message; break;
                case BadRequestException: status = 400; message = exception.Message; break;
                case BadHttpRequestException bad:
                    status = bad.StatusCode; message = "Invalid request."; break;
                case EmailNotConfirmedException:
                    status = StatusCodes.Status403Forbidden;
                    message = exception.Message;
                    errors = new Dictionary<string, string[]> { ["code"] = new[] { "email_not_confirmed" } };
                    break;
                default:
                    status = 500;
                    message = "An unexpected error occurred.";
                    _logger.LogError(exception, "Unhandled exception. TraceId: {TraceId}", http.TraceIdentifier);
                    break;
            }

            await ApiResponseWriter.WriteAsync(http, status, message, errors, ct);
            return true;
        }


    }
}
