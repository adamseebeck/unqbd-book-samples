using BlazorDemo.Components.Pages;
using Bunit;
using Xunit;

public sealed class RegisterTest
{
    [Fact]
    public void Registration_Shows_Error_When_Name_Missing()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<Register>(); // your form component

        // Try submitting without filling the name field
        cut.Find("form").Submit();

        // Assert a validation message appeared
        Assert.Contains("Name is required", cut.Markup);
    }
}
