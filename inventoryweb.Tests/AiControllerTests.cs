using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using inventoryweb.Controllers;

namespace inventoryweb.Tests;

public class AiControllerTests
{
    private static AiController CreateController(string? apiKey)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Server=localhost;Database=test;",
                ["AI_API_KEY"] = apiKey
            })
            .Build();

        var controller = new AiController(config);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };
        return controller;
    }

    private static ActionExecutingContext CreateExecutingContext(AiController controller, string? headerValue)
    {
        if (headerValue != null)
            controller.HttpContext.Request.Headers["X-API-Key"] = headerValue;

        return new ActionExecutingContext(
            new ActionContext(controller.HttpContext, new RouteData(), new ActionDescriptor()),
            new List<IFilterMetadata>(),
            new Dictionary<string, object?>(),
            controller);
    }

    [Fact]
    public void OnActionExecuting_NoApiKeyConfigured_Returns503()
    {
        var controller = CreateController(null);
        var context = CreateExecutingContext(controller, headerValue: null);

        controller.OnActionExecuting(context);

        var result = Assert.IsType<ObjectResult>(context.Result);
        Assert.Equal(503, result.StatusCode);
    }

    [Fact]
    public void OnActionExecuting_EmptyApiKeyConfigured_Returns503()
    {
        var controller = CreateController("");
        var context = CreateExecutingContext(controller, "some-key");

        controller.OnActionExecuting(context);

        var result = Assert.IsType<ObjectResult>(context.Result);
        Assert.Equal(503, result.StatusCode);
    }

    [Fact]
    public void OnActionExecuting_MissingHeader_Returns401()
    {
        var controller = CreateController("secret");
        var context = CreateExecutingContext(controller, headerValue: null);

        controller.OnActionExecuting(context);

        var result = Assert.IsType<UnauthorizedObjectResult>(context.Result);
        Assert.Equal(401, result.StatusCode);
    }

    [Theory]
    [InlineData("wrong")]
    [InlineData("sec")]
    [InlineData("secrets")]
    [InlineData("")]
    public void OnActionExecuting_WrongKey_Returns401(string providedKey)
    {
        var controller = CreateController("secret");
        var context = CreateExecutingContext(controller, providedKey);

        controller.OnActionExecuting(context);

        Assert.IsType<UnauthorizedObjectResult>(context.Result);
    }

    [Fact]
    public void OnActionExecuting_CorrectKey_ProceedsToAction()
    {
        var controller = CreateController("secret");
        var context = CreateExecutingContext(controller, "secret");

        controller.OnActionExecuting(context);

        Assert.Null(context.Result);
    }

    [Theory]
    [InlineData(null, 200)]
    [InlineData(-5, 200)]
    [InlineData(0, 200)]
    [InlineData(1, 1)]
    [InlineData(199, 199)]
    [InlineData(5000, 1000)]
    public void ClampLimit_AppliesFallbackAndCap(int? limit, int expected)
    {
        Assert.Equal(expected, AiController.ClampLimit(limit, 200));
    }

    [Theory]
    [InlineData("monitor", true)]
    [InlineData("hdmi_cable", true)]
    [InlineData("a1239_", true)]
    [InlineData("Monitor", false)]
    [InlineData("monitor-2", false)]
    [InlineData("mon itor", false)]
    [InlineData("", false)]
    [InlineData("mon;itor", false)]
    public void IsValidIdentifier_OnlyAllowsLowercaseAlnumUnderscore(string value, bool expected)
    {
        Assert.Equal(expected, AiController.IsValidIdentifier(value));
    }

    [Theory]
    [InlineData("monitor", "monitor")]
    [InlineData("mon`itor", "mon``itor")]
    [InlineData("`", "``")]
    public void EscapeIdentifier_DoublesBackticks(string value, string expected)
    {
        Assert.Equal(expected, AiController.EscapeIdentifier(value));
    }
}
