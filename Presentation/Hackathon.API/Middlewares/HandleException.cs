using Hackathon.Application.Exceptions;
using Microsoft.IdentityModel.Tokens;
using System.Net;
using System.Text.Json;

namespace Hackathon.API.Middlewares
{
    public class GlobalHandleException
    {
        private readonly RequestDelegate _next;

        public GlobalHandleException(RequestDelegate next)
        {
            _next = next;
        }

        public async Task Invoke(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                //logging
                await HandleExceptionAsync(context, ex);
            }
        }

        private void LogException(HttpContext context, Exception ex)
        {
            string? user = context.User.Identity?.Name ?? "Anonymous";
            string? ip = context.Connection.RemoteIpAddress?.ToString();
            string? method = context.Request.Method;
            PathString path = context.Request.Path;
            string? traceId = context.TraceIdentifier;

            //logging
        }

        private async Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            var response = context.Response;
            response.ContentType = "application/problem+json";

            var statusCode = exception switch
            {
                ArgumentException => (int)HttpStatusCode.BadRequest,
                KeyNotFoundException => (int)HttpStatusCode.NotFound,
                FileNotFoundException => (int)HttpStatusCode.NotFound,
                UnauthorizedAccessException => (int)HttpStatusCode.Unauthorized,
                InvalidOperationException => (int)HttpStatusCode.Conflict,
                NotImplementedException => (int)HttpStatusCode.NotImplemented,
                TimeoutException => (int)HttpStatusCode.RequestTimeout,
                SecurityTokenExpiredException => (int)HttpStatusCode.Unauthorized,
                EntityExistException => (int)HttpStatusCode.Conflict,
                _ => (int)HttpStatusCode.InternalServerError
            };
            response.StatusCode = statusCode;

            var errorResponse = new
            {
                type = "https://httpstatuses.com/" + statusCode,
                title = "Xəta baş verdi",
                status = statusCode,
                detail = exception.Message,
                instance = context.TraceIdentifier,
                message = exception switch
                {
                    ArgumentException => "Etibarsız məlumatlar daxil edildi.",
                    KeyNotFoundException => "Tələb olunan resurs tapılmadı.",
                    FileNotFoundException => "Tələb olunan fayl tapılmadı.",
                    UnauthorizedAccessException => "İcazəsiz giriş cəhdi.",
                    InvalidOperationException => "Etibarsız əməliyyat yerinə yetirildi.",
                    NotImplementedException => "Bu xüsusiyyət hələ həyata keçirilməyib.",
                    TimeoutException => "Əməliyyat vaxtı bitdi.",
                    SecurityTokenExpiredException => "Refresh token müddəti bitmişdir.",
                    EntityExistException => "Bu adla bir model artıq mövcuddur.",
                    _ => "Gözlənilməz xəta baş verdi. Zəhmət olmasa sonra yenidən cəhd edin."
                },
                inner = exception.InnerException?.Message
            };

            try
            {
                var jsonResponse = JsonSerializer.Serialize(errorResponse, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    WriteIndented = true
                });
                await response.WriteAsync(jsonResponse);
            }
            catch (Exception _)
            {
                //logging
                response.StatusCode = (int)HttpStatusCode.InternalServerError;
                await response.WriteAsync("{\"status\":500,\"message\":\"Server error: Response creation failed.\"}");
            }
        }
    }

}
