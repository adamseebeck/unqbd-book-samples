using BlazorDemo.Components;
using Bunit;
using Xunit;

public sealed class GreetingTest
{
    [Fact]
    public void Greeting_Renders_Expected_Output()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Greeting>(ps => ps.Add(p => p.Name, "Adam"));

        cut.MarkupMatches("<h3>Hello, Adam!</h3>");
    }
}
