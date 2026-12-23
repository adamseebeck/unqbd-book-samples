using BlazorDemo.Components.Pages;
using Bunit;
using Xunit;

public sealed class CounterTest
{
    [Fact]
    public void Clicking_Button_Increments_Count()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<Counter>();

        cut.Find("button").Click();

        cut.Find("button").MarkupMatches("<button>1</button>");
    }
}
