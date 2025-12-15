using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Repository.Implementations;
using Repository.Interfaces;
using Service;
using Service.Interfaces;
using Service.ML;


var builder = Microsoft.AspNetCore.Builder.WebApplication.CreateBuilder(args);
const string myCorsPolicy = "AngularCorsPolicy";

builder.Services.AddControllers();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                       ?? "Host=localhost;Port=5432;Database=crypto_data;Username=user64;Password=crypto_pass";

builder.Services.AddPooledDbContextFactory<CryptoDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddScoped<CryptoDbContext>(provider =>
    provider.GetRequiredService<IDbContextFactory<CryptoDbContext>>().CreateDbContext());

builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddHttpClient<PythonAnalysisGateway>();
builder.Services.AddSingleton<ModelPathProvider>();
builder.Services.AddScoped<ILSTMPredictionService, LstmPredictionService>();
builder.Services.AddScoped<DataFillerService>();
builder.Services.AddScoped<TaService>();
builder.Services.AddScoped<SentimentService>();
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
// app.UseHttpsRedirection();
app.UseAuthorization();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapControllers();
app.MapFallbackToFile("index.html");

app.Run();