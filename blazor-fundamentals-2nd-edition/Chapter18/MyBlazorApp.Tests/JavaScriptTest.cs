using BlazorDemo.Components;
using Bunit;
using Xunit;

public sealed class JavaScriptTest
{
    [Fact]
    public void Component_Calls_Alert()
    {
        using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;

        var call = ctx.JSInterop.SetupVoid("alert", "Hello from Blazor!");

        var cut = ctx.Render<AlertButton>(); // renders a button that calls alert
        cut.Find("button").Click();

        call.VerifyInvoke("alert");
    }

    [Fact]
    public void ClientStats_Shows_Info_From_Module()
    {
        using var ctx = new BunitContext();
        var module = ctx.JSInterop.SetupModule("./js/clientInfo.js");
        module.Setup<string>("getClientInfo").SetResult("UA: test");

        var cut = ctx.Render<ClientStats>();
        cut.Find("button").Click();

        cut.Find("pre").MarkupMatches("<pre>UA: test</pre>");
    }
}
