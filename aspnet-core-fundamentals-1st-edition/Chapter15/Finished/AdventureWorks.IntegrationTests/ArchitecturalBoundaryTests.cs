public class ArchitecturalBoundaryTests
{
    [Fact]
    public void DomainLayer_ShouldNotReferenceInfrastructure()
    {
        // Arrange
        var domainAssembly = typeof(Order).Assembly;
        var infrastructureAssembly = typeof(AdventureWorksDbContext).Assembly;

        // Act
        var result = Types.InAssembly(domainAssembly)
            .ShouldNot().HaveDependencyOn(infrastructureAssembly.GetName().Name)
            .GetResult();

        // Assert
        Assert.True(result.IsSuccessful,
            "Domain layer should not reference infrastructure concerns");
    }

    [Fact]
    public void WebLayer_ShouldNotReferenceDataAccessDirectly()
    {
        // Arrange
        var webAssembly = typeof(Program).Assembly;

        // Act
        var result = Types.InAssembly(webAssembly)
            .That().ResideInNamespace("AdventureWorks.Web.Controllers")
            .ShouldNot().HaveDependencyOnAny(
                typeof(OrderRepository).Namespace,
                typeof(AdventureWorksDbContext).FullName,
                typeof(IOrderRepository).FullName)
            .GetResult();

        // Assert
        Assert.True(result.IsSuccessful,
            "Controllers should depend on services, not repositories");
    }
}
