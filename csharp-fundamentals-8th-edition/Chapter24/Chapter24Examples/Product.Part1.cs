// File: Product.Part1.cs
public partial class Product
{
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }

    public partial Product(string name, decimal price);
}
