using System.Text;
using FastFoodApi.Services;
using Microsoft.Extensions.DependencyInjection;

namespace FastFoodApi.Middleware
{
    public class InputSanitizationMiddleware
    {
        private readonly RequestDelegate _next;

        public InputSanitizationMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Resolve scoped service from request scope
            var validationService = context.RequestServices.GetRequiredService<IInputValidationService>();
            
            // Enable buffering to allow reading body multiple times
            // But don't modify the stream - let ASP.NET Core handle it
            if (context.Request.Method == "POST" || context.Request.Method == "PUT" || context.Request.Method == "PATCH")
            {
                context.Request.EnableBuffering();
            }

            // Note: Input sanitization is handled at the service/validator level
            // This middleware just enables buffering for future enhancements
            // Modifying the stream here causes issues with JSON deserialization

            await _next(context);
        }
    }
}
