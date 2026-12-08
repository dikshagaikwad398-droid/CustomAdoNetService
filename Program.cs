using CustomAdoNetService.Middleware;
using CustomAdoNetService.Repositories;
using CustomAdoNetService.Services;

var builder = WebApplication.CreateBuilder(args);

// Add Framework Services
builder.Services.AddControllers();
builder.Services.AddMemoryCache();

// Register Custom Application Services
builder.Services.AddSingleton<ICacheService, MemoryCacheService>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();

var app = builder.Build();

// Global Error Handling
app.UseMiddleware<GlobalExceptionMiddleware>();

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
