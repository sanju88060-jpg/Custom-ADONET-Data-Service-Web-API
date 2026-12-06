using CustomAdoNetDataService.Middleware;
using CustomAdoNetDataService.Models;
using CustomAdoNetDataService.Repositories;
using CustomAdoNetDataService.Services;

var builder = WebApplication.CreateBuilder(args);

// Bind strongly-typed cache settings from configuration
builder.Services.Configure<CacheSettings>(
    builder.Configuration.GetSection(CacheSettings.SectionName));

// Register in-memory cache for product list caching
builder.Services.AddMemoryCache();

// Register ADO.NET repositories and cached product service
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<ICachedProductService, CachedProductService>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Global exception handling middleware returning clean JSON errors
app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
