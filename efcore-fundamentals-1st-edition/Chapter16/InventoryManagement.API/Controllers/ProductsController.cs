using Ardalis.Specification.EntityFrameworkCore;
using InventoryManagement.Domain.Specifications;
using InventoryManagement.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InventoryManagement.Data;
using InventoryManagement.Domain.Entities;

namespace InventoryManagement.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductsController : ControllerBase
    {
        private readonly InventoryDbContext _context;

        public ProductsController(InventoryDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<PaginatedList<ProductListDto>>> GetProducts(
            int pageNumber = 1,
            int pageSize = 10)
        {
            pageNumber = Math.Clamp(pageNumber, 1, 1_000_000);
            pageSize = Math.Clamp(pageSize, 1, 50); // Prevent excessive page sizes

            var query = _context.Products
                .AsNoTracking()
                .OrderBy(p => p.Name)
                .ThenBy(p => p.Id);

            var count = await query.CountAsync();
            var items = await query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new ProductListDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Sku = p.Sku,
                    Price = p.Price,
                    StockQuantity = p.StockQuantity,
                    CategoryName = p.Category.Name,
                    RowVersion = p.RowVersion
                })
                .ToListAsync();

            return new PaginatedList<ProductListDto>(items, count, pageNumber, pageSize);
        }

        [HttpGet("filter")]
        public async Task<ActionResult<PaginatedList<ProductListDto>>> GetFilteredProducts(
            [FromQuery] ProductFilterRequest request)
        {
            var spec = new ProductFilterSpecification(
                request.CategoryId,
                request.MinPrice,
                request.MaxPrice,
                request.SearchTerm);

            request.PageNumber = Math.Clamp(request.PageNumber, 1, 1_000_000);
            request.PageSize = Math.Clamp(request.PageSize, 1, 50);

            var query = _context.Products.WithSpecification(spec);
            var count = await query.CountAsync();

            var items = await query
                .Skip((request.PageNumber - 1) * request.PageSize)
                .Take(request.PageSize)
                .Select(p => new ProductListDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Sku = p.Sku,
                    Price = p.Price,
                    StockQuantity = p.StockQuantity,
                    CategoryName = p.Category.Name,
                    RowVersion = p.RowVersion
                })
                .ToListAsync();

            return new PaginatedList<ProductListDto>(
                items, count, request.PageNumber, request.PageSize);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateProduct(
            int id,
            UpdateProductRequest request)
        {
            if (id != request.Id)
            {
                return BadRequest(new { error = "ID mismatch" });
            }

            var product = await _context.Products.FindAsync(id);

            if (product == null)
            {
                return NotFound();
            }

            product.Name = request.Name;
            product.Description = request.Description;
            product.Price = request.Price;

            // Compare against the version the client last read
            _context.Entry(product).Property(p => p.RowVersion).OriginalValue = request.RowVersion;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(new
                {
                    error = "The product was modified by another user. Please refresh and try again."
                });
            }

            return NoContent();
        }

        // Async endpoints will be implemented here
    }
}
