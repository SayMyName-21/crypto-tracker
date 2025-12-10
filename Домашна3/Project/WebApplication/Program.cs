using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Repository.Implementations;
using Repository.Interfaces;
using Service;

var builder = Microsoft.AspNetCore.Builder.WebApplication.CreateBuilder(args);
const string myCorsPolicy = "AngularCorsPolicy";

builder.Services.AddControllers();

// Get connection string (use the hardcoded one if no config)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") 
                       ?? "Host=localhost;Port=5432;Database=crypto_data;Username=user64;Password=crypto_pass";

// Register ONLY the pooled factory
builder.Services.AddPooledDbContextFactory<CryptoDbContext>(options =>
    options.UseNpgsql(connectionString));

// For services that still need regular DbContext (like your repositories), add this:
builder.Services.AddScoped<CryptoDbContext>(provider => 
    provider.GetRequiredService<IDbContextFactory<CryptoDbContext>>().CreateDbContext());

builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<DataFillerService>();
builder.Services.AddScoped<Service.TaService>();
builder.Services.AddTransient<CryptoCurrenciesService>();
builder.Services.AddTransient<CryptoCurrenciesPricesService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy(name: myCorsPolicy,
        policy =>
        {
            policy.WithOrigins("http://localhost:4200")
                .AllowAnyHeader()
                .AllowAnyMethod();
        });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    // app.MapOpenApi();
}

app.UseCors(myCorsPolicy);
app.UseHttpsRedirection();
app.UseAuthorization();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapControllers();
app.MapFallbackToFile("index.html");

app.Run();