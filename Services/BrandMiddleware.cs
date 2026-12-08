namespace gulpener_mijn_declaratie.Services;

public sealed class BrandMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        foreach (var brand in Brand.All)
        {
            if (!context.Request.Path.StartsWithSegments($"/{brand.Slug}", out var matched, out var remaining))
            {
                continue;
            }

            var originalPathBase = context.Request.PathBase;
            var originalPath = context.Request.Path;
            context.Items[typeof(Brand)] = brand;
            context.Request.PathBase = originalPathBase.Add(matched);
            context.Request.Path = remaining;
            try
            {
                await next(context);
            }
            finally
            {
                context.Request.PathBase = originalPathBase;
                context.Request.Path = originalPath;
                context.Items.Remove(typeof(Brand));
            }
            return;
        }

        context.Response.StatusCode = StatusCodes.Status404NotFound;
    }
}
