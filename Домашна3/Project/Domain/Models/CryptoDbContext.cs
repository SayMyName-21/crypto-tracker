using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace Domain.Models;

public partial class CryptoDbContext : DbContext
{
    public CryptoDbContext()
    {
    }

    public CryptoDbContext(DbContextOptions<CryptoDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Cryptocurrency> Cryptocurrencies { get; set; }

    public virtual DbSet<Cryptocurrencyprice> Cryptocurrencyprices { get; set; }

//     protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
// #warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
//         => optionsBuilder.UseNpgsql("Host=localhost;Port=5432;Database=crypto_data;Username=user64;Password=crypto_pass");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Cryptocurrency>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("cryptocurrencies_pkey");

            entity.ToTable("cryptocurrencies");

            entity.HasIndex(e => e.Symbol, "unique_symbol").IsUnique();

            entity.Property(e => e.Id)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Symbol)
                .HasMaxLength(20)
                .HasColumnName("symbol");
        });

        modelBuilder.Entity<Cryptocurrencyprice>(entity =>
        {
            entity.HasKey(e => new { e.Cryptocurrencyid, e.Timestamp }).HasName("pk_prices");

            entity.ToTable("cryptocurrencyprices");

            entity.Property(e => e.Cryptocurrencyid).HasColumnName("cryptocurrencyid");
            entity.Property(e => e.Timestamp).HasColumnName("timestamp");
            entity.Property(e => e.Change)
                .HasPrecision(20, 8)
                .HasColumnName("change");
            entity.Property(e => e.Close)
                .HasPrecision(20, 8)
                .HasColumnName("close");
            entity.Property(e => e.High)
                .HasPrecision(20, 8)
                .HasColumnName("high");
            entity.Property(e => e.Low)
                .HasPrecision(20, 8)
                .HasColumnName("low");
            entity.Property(e => e.Numbertrades).HasColumnName("numbertrades");
            entity.Property(e => e.Open)
                .HasPrecision(20, 8)
                .HasColumnName("open");
            entity.Property(e => e.Quotevolume)
                .HasPrecision(40, 8)
                .HasColumnName("quotevolume");
            entity.Property(e => e.Range)
                .HasPrecision(20, 8)
                .HasColumnName("range");
            entity.Property(e => e.Volume)
                .HasPrecision(40, 8)
                .HasColumnName("volume");

            entity.HasOne(d => d.Cryptocurrency).WithMany(p => p.Cryptocurrencyprices)
                .HasForeignKey(d => d.Cryptocurrencyid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_prices_cryptocurrencies");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
