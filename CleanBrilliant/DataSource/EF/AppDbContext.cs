using CleanBrilliant.Domain.Entity;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.EntityFrameworkCore;

using CleanBrilliant.Domain.Entity;

namespace CleanBrilliantProject.Data.Ef
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<PerformanceRecord> PerformanceRecords { get; set; }
        public DbSet<Supplier> Suppliers { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasPostgresEnum<CleanBrilliant.Domain.Entity.RiskLevel>();
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
            modelBuilder.Entity<PerformanceRecord>(entity =>
            {
                entity.ToTable("supplier_scoring");
                entity.HasKey(e => e.PerformanceRecordId);
                entity.Property(e => e.PerformanceRecordId).HasColumnName("performancerecord_id");
                entity.Property(e => e.SupplierId).HasColumnName("supplier_id");
                entity.Property(e => e.TransactionDate).HasColumnName("txn_datetime");
                entity.Property(e => e.OnTimeScore).HasColumnName("on_time_score");
                entity.Property(e => e.AccuracyScore).HasColumnName("accuracy_score");
                entity.Property(e => e.FinalScore).HasColumnName("final_score");
                entity.Property(e => e.RiskLevel).HasColumnName("risk_level");
            });

            // Map Supplier entity to 'supplier' table (singular, lowercase, as in PostgreSQL)
            var supplierCategoryConverter = new ValueConverter<SupplierCategory, string>(
                v => v.ToPostgresString(),
                v => SupplierCategoryExtensions.ParseSupplierCategory(v)
            );
            modelBuilder.Entity<Supplier>(entity =>
            {
                entity.ToTable("supplier");
                entity.HasKey(e => e.SupplierID);
                entity.Property(e => e.SupplierID).HasColumnName("supplier_id");
                entity.Property(e => e.Name).HasColumnName("name");
                entity.Property(e => e.ContactInfo).HasColumnName("contact_info");
                entity.Property(e => e.CountryCode).HasColumnName("country_code");
                entity.Property(e => e.PostalCode).HasColumnName("postal_code");
                entity.Property(e => e.Category)
                      .HasColumnName("category")
                      .HasConversion(supplierCategoryConverter);
            });
        }
    }
}