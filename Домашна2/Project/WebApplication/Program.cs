using Microsoft.EntityFrameworkCore;
using Repository.Implementations;
using Repository.Interfaces;
using Service;

var builder = Microsoft.AspNetCore.Builder.WebApplication.CreateBuilder(args);
const string myCorsPolicy = "AngularCorsPolicy";

// Add services to the container.

builder.Services.AddDbContext<Domain.Models.CryptoDbContext>(options =>
{
    options.UseNpgsql("Host=localhost;Port=5432;Database=crypto_data;Username=user64;Password=crypto_pass");
    // options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
});
builder.Services.AddControllers();
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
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
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi

var app = builder.Build();

// Configure the HTTP request pipeline.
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