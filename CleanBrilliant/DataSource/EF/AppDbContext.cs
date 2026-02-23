using CleanBrilliant.Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace CleanBrilliantProject.Data.Ef
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        //Category
        public DbSet<Category> Categories => Set<Category>();

        // Restock
        public DbSet<RestockOrder> RestockOrders => Set<RestockOrder>();
        public DbSet<InboundStock> InboundStocks => Set<InboundStock>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasPostgresEnum<RestockOrderStatus>("restock_order_status");
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        }
    }
}