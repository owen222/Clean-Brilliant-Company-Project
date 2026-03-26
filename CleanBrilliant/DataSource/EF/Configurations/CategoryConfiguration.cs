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
            entity.HasKey("_categoryID");

            entity.Property<int>("_categoryID").HasColumnName("category_id").ValueGeneratedOnAdd();
            entity.Property<string>("_name").HasColumnName("name").IsRequired();
            entity.Property<string>("_description").HasColumnName("description").IsRequired();
        }
    }
}
