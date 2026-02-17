using CleanBrilliant.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CleanBrilliant.Data.Ef.Configurations
{
    public class CategoryConfiguration : IEntityTypeConfiguration<Category>
    {
        public void Configure(EntityTypeBuilder<Category> entity)
        {
            entity.ToTable("category");
            entity.HasKey(c => c.CategoryId);

            entity.Property(c => c.CategoryId).HasColumnName("category_id").ValueGeneratedOnAdd();
            entity.Property(c => c.Name).HasColumnName("name").IsRequired();
            entity.Property(c => c.Description).HasColumnName("description").IsRequired();
            entity.Property(c => c.ActivityStatus).HasColumnName("activity_status").IsRequired();
        }
    }
}
