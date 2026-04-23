using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace SimpleExceptions
{
    public class HttpException : Exception
    {
        public int Code { get; }

        public HttpException(int code, string message) : base(message)
        {
            Code = code;
        }
    }

    public static class HttpError
    {
        public static void NotFound(string message = "Not Found") => throw new HttpException(404, message);
        public static void BadRequest(string message = "Bad Request") => throw new HttpException(400, message);
        public static void Conflict(string message = "Conflict") => throw new HttpException(409, message);
        public static void Unauthorized(string message = "Unauthorized") => throw new HttpException(401, message);
        public static void Forbidden(string message = "Forbidden") => throw new HttpException(403, message);
        public static void InternalError(string message = "InternalError") => throw new HttpException(500, message);
    }

    public class ExceptionMapperMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionMapperMiddleware> _logger;

        public ExceptionMapperMiddleware(RequestDelegate next, ILogger<ExceptionMapperMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (HttpException ex)
            {
                //
                context.Response.StatusCode = ex.Code;
                context.Response.ContentType = "application/json";
                
                var response = new
                {
                    error = ex.Message,  
                    code = ex.Code,
                    type = "http://httpstatuses.com/" + ex.Code  
                };
                
                var json = JsonSerializer.Serialize(response);
                await context.Response.WriteAsync(json);  
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception: {Message}", ex.Message);
                context.Response.StatusCode = 500;
                context.Response.ContentType = "application/json"; 
                
                var response = new
                {
                    error = "internal server error",  
                    code = 500, 
                    requestId = context.TraceIdentifier
                };
                
                var json = JsonSerializer.Serialize(response);
                await context.Response.WriteAsync(json);
            }
        }
    }

    public static class ExceptionMapperExtensions
    {
        public static IApplicationBuilder UseSimpleExceptionMapper(this IApplicationBuilder app)
        {
            return app.UseMiddleware<ExceptionMapperMiddleware>();  
        }
    }
}
