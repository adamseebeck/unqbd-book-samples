// File: Product.Part2.cs
public partial class Product
{
    public partial Product(string name, decimal price)
    {
        Name = name;
        Price = price;
        Console.WriteLine($"Product created: {Name} at {Price:C}");
    }
}
