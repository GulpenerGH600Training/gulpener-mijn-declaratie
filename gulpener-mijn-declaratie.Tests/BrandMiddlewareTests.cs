using gulpener_mijn_declaratie.Services;
using Microsoft.AspNetCore.Http;

namespace gulpener_mijn_declaratie.Tests;

public sealed class BrandMiddlewareTests
{
    [Theory]
    [InlineData("/centraal-beheer/Account/Login", "Centraal Beheer", "/centraal-beheer", "/Account/Login")]
    [InlineData("/avero", "Avéro Achmea", "/avero", "")]
    [InlineData("/INTERPOLIS/Expenses", "Interpolis", "/INTERPOLIS", "/Expenses")]
    public async Task KnownBrandSetsContextAndPreservesExistingPathBase(
        string path, string name, string brandPath, string remaining)
    {
        var context = new DefaultHttpContext();
        context.Request.PathBase = "/portal";
        context.Request.Path = path;
        var called = false;
        var middleware = new BrandMiddleware(current =>
        {
            called = true;
            Assert.Equal(name, Brand.Current(current).Name);
            Assert.Equal("/portal" + brandPath, current.Request.PathBase.Value);
            Assert.Equal(remaining, current.Request.Path.Value);
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);

        Assert.True(called);
        Assert.Equal("/portal", context.Request.PathBase.Value);
        Assert.Equal(path, context.Request.Path.Value);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/Account/Login")]
    [InlineData("/unknown")]
    [InlineData("/averox")]
    public async Task UnknownOrMissingBrandReturnsNotFound(string path)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = path;
        var called = false;
        var middleware = new BrandMiddleware(_ =>
        {
            called = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);

        Assert.False(called);
        Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
    }
}
