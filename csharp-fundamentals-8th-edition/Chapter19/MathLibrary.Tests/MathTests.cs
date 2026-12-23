public class MathTests
{
    [Theory]
    [InlineData(2, 3, 5)]
    [InlineData(0, 0, 0)]
    [InlineData(-1, 1, 0)]
    public void Add_WorksWithVariousInputs(int a, int b, int expected)
    {
        int result = a + b;
        Assert.Equal(expected, result);
    }
}
