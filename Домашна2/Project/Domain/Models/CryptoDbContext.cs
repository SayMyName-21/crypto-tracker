using Microsoft.EntityFrameworkCore;

namespace main.Project.Domain.Models
{
    public class CryptoDbContext : DbContext
    {
        public CryptoDbContext(DbContextOptions<CryptoDbContext> options) : base(options)
        {
        }

        // Optional: you can leave DbSets empty for now
        // public DbSet<Cryptocurrency> Cryptocurrencies { get; set; }
        // public DbSet<CryptocurrencyPrice> CryptocurrencyPrices { get; set; }
    }
}