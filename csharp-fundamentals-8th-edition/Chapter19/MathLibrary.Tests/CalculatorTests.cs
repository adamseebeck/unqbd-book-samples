public class CalculatorTests
{
    [Fact]
    public void Add_ReturnsCorrectSum()
    {
        int result = Add(3, 4);
        Assert.Equal(7, result);
    }

    private int Add(int a, int b) => a + b;

    [Fact]
    public void Divide_ByZero_ThrowsException()
    {
        Assert.Throws<DivideByZeroException>(() => Divide(10, 0));
    }

    private int Divide(int a, int b) => a / b;

    [Fact]
    public async Task GetDataAsync_ReturnsExpectedValue()
    {
        int result = await GetDataAsync();
        Assert.Equal(42, result);
    }

    private async Task<int> GetDataAsync()
    {
        await Task.Delay(100);
        return 42;
    }
}
