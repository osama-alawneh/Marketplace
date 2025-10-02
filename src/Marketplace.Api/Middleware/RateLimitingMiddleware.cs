using System.Collections.Concurrent;
using System.Net;

namespace Marketplace.Api.Middleware;

public class RateLimitingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RateLimitingMiddleware> _logger;
    private static readonly ConcurrentDictionary<string, ClientRequestInfo> _clients = new();
    
    // Rate limiting configuration
    private const int MaxRequests = 5; // Max requests per window
    private const int WindowMinutes = 15; // Time window in minutes
    
    public RateLimitingMiddleware(RequestDelegate next, ILogger<RateLimitingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Only apply rate limiting to authentication endpoints
        if (!IsAuthEndpoint(context.Request.Path))
        {
            await _next(context);
            return;
        }

        var clientId = GetClientIdentifier(context);
        var now = DateTime.UtcNow;
        
        // Clean up old entries periodically
        CleanupOldEntries(now);
        
        var clientInfo = _clients.AddOrUpdate(clientId, 
            new ClientRequestInfo { RequestCount = 1, WindowStart = now },
            (key, existing) => UpdateClientInfo(existing, now));

        if (clientInfo.RequestCount > MaxRequests)
        {
            _logger.LogWarning("Rate limit exceeded for client {ClientId}. Requests: {RequestCount}", 
                clientId, clientInfo.RequestCount);
            
            context.Response.StatusCode = (int)HttpStatusCode.TooManyRequests;
            context.Response.Headers["Retry-After"] = (WindowMinutes * 60).ToString();
            
            await context.Response.WriteAsync("Rate limit exceeded. Please try again later.");
            return;
        }

        await _next(context);
    }

    private static bool IsAuthEndpoint(PathString path)
    {
        return path.StartsWithSegments("/api/v1/auth");
    }

    private static string GetClientIdentifier(HttpContext context)
    {
        // Use IP address as client identifier
        // In production, you might want to use a combination of IP + User-Agent
        // or implement more sophisticated client identification
        var forwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        var clientIp = forwardedFor ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        
        return clientIp;
    }

    private static ClientRequestInfo UpdateClientInfo(ClientRequestInfo existing, DateTime now)
    {
        // If the window has expired, reset the counter
        if (now - existing.WindowStart > TimeSpan.FromMinutes(WindowMinutes))
        {
            return new ClientRequestInfo { RequestCount = 1, WindowStart = now };
        }
        
        // Increment the counter within the same window
        return new ClientRequestInfo 
        { 
            RequestCount = existing.RequestCount + 1, 
            WindowStart = existing.WindowStart 
        };
    }

    private static void CleanupOldEntries(DateTime now)
    {
        // Remove entries older than the window to prevent memory leaks
        var cutoff = now.AddMinutes(-WindowMinutes * 2);
        var keysToRemove = _clients
            .Where(kvp => kvp.Value.WindowStart < cutoff)
            .Select(kvp => kvp.Key)
            .ToList();

        foreach (var key in keysToRemove)
        {
            _clients.TryRemove(key, out _);
        }
    }

    private class ClientRequestInfo
    {
        public int RequestCount { get; set; }
        public DateTime WindowStart { get; set; }
    }
}