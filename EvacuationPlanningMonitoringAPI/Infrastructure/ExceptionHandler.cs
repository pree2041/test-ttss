using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using static EvacuationPlanningMonitoringAPI.Exceptions.Exceptions;

namespace EvacuationPlanningMonitoringAPI.Infrastructure
{
    public class ExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<ExceptionHandler> _logger;

        public ExceptionHandler(ILogger<ExceptionHandler> logger)
        {
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            _logger.LogError(exception, "An unhandled exception has occurred: {Message}", exception.Message);

            var detail = new ProblemDetails
            {
                Instance = httpContext.Request.Path
            };

            switch (exception)
            {
                case BadRequestException badRequestException:
                    detail.Title = "Bad Request";
                    detail.Status = (int)HttpStatusCode.BadRequest;
                    detail.Detail = badRequestException.Message;
                    break;
                case NotFoundException notFoundException:
                    detail.Title = "Not Found";
                    detail.Status = (int)HttpStatusCode.NotFound;
                    detail.Detail = notFoundException.Message;
                    break;
                default:
                    detail.Title = "Internal Server Error";
                    detail.Status = (int)HttpStatusCode.InternalServerError;
                    detail.Detail = "An internal server error has occurred while processing your request.";
                    break;
            }
            httpContext.Response.StatusCode = detail.Status.Value;
            await httpContext.Response.WriteAsJsonAsync(detail, cancellationToken);

            return true;
        }
    }
}
