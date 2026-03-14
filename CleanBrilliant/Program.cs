using CleanBrilliant.Data.Gateways;
using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.Control;
using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliantProject.Data.Ef;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
var cs = builder.Configuration.GetConnectionString("DefaultConnection")!;

var dsb = new NpgsqlDataSourceBuilder(cs);
dsb.MapEnum<RestockOrderStatus>("clean_brilliant_company.restock_order_status");
var dataSource = dsb.Build();


builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseNpgsql(dataSource)
);

//For Json display enums as their string version instead of int
builder.Services
    .AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters
            .Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
    });

builder.Services.AddScoped<CategoryManager>();
builder.Services.AddScoped<ProductManager>();
builder.Services.AddScoped<RestockManager>();
builder.Services.AddScoped<StockManager>();
builder.Services.AddScoped<SupplierManager>();

builder.Services.AddScoped<ICategoryGateway, CategoryGateway>();
builder.Services.AddScoped<IProductGateway, ProductGateway>();
builder.Services.AddScoped<IRestockGateway, RestockGateway>();
builder.Services.AddScoped<IStockMapper, StockMapper>();
builder.Services.AddScoped<ISupplierGateway, SupplierGateway>();
builder.Services.AddScoped<ISupplierQuery, SupplierManager>();
builder.Services.AddScoped<ISupplierProductGateway, SupplierProductGateway>();
builder.Services.AddScoped<ISupplierProductQuery, SupplierProductManager>();
builder.Services.AddScoped<SupplierProductManager>();

// Add services to the container.
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
