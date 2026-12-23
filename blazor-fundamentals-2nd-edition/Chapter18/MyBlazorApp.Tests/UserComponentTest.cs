using BlazorDemo.Components;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

public sealed class UserComponentTest
{
    [Fact]
    public void Renders_User_Name_From_Service()
    {
        using var ctx = new BunitContext();

        var mock = new Mock<IUserService>();
        mock.Setup(s => s.GetUserName()).Returns("Adam");
        ctx.Services.AddSingleton(mock.Object);

        var cut = ctx.Render<UserComponent>();

        cut.MarkupMatches("<p>Adam</p>");
    }
}
