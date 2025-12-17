using System.Collections.Concurrent;
using System.Threading.RateLimiting;

namespace FastFoodApi.Middleware
{
    public class RateLimitingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ConcurrentDictionary<string, RateLimiter> _limiters = new();

        public RateLimitingMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var clientId = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

            var limiter = _limiters.GetOrAdd(clientId, _ => new TokenBucketRateLimiter(new TokenBucketRateLimiterOptions
            {
                TokenLimit = 100,
                ReplenishmentPeriod = TimeSpan.FromMinutes(1),
                TokensPerPeriod = 100,
                AutoReplenishment = true
            }));

            using var lease = await limiter.AcquireAsync(permitCount: 1);

            if (!lease.IsAcquired)
            {
                context.Response.StatusCode = 429; // Too Many Requests
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync("{\"message\":\"Rate limit exceeded. Please try again later.\"}");
                return;
            }

            await _next(context);
        }
    }
}
