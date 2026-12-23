namespace WebApp.Models;

public record Order(int Id, string Customer, decimal Total);

public record CustomerDto(int Id, string Name);
