using Core.Models;
using Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController(AppDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<List<Product>> GetAll() => await context.Products.ToListAsync();

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Product>> Get(int id)
    {
        var product = await context.Products.FindAsync(id);
        return product is null ? NotFound() : product;
    }
}
