using AdventureWorks.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace AdventureWorks.Infrastructure.Data;

public class AdventureWorksDbContext(DbContextOptions<AdventureWorksDbContext> options)
    : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
}
