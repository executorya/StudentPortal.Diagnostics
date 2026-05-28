namespace StudentPortal.Diagnostics.Middleware;

public class TokenMiddleware
{
    private readonly RequestDelegate _next;
    private readonly string _pattern;

    public TokenMiddleware(RequestDelegate next, string pattern)
    {
        _next = next;
        _pattern = pattern;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var token = context.Request.Query["token"].ToString();

        if (!string.Equals(token, _pattern, StringComparison.Ordinal))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        await _next(context);
    }
}