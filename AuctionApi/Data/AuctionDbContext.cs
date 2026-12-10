using AuctionApi.Models;
using Microsoft.EntityFrameworkCore;

namespace AuctionApi.Data;

/// <summary>
/// Sujungia Models su duomenu baze.
/// </summary>
public class AuctionDbContext(DbContextOptions<AuctionDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Auction> Auctions => Set<Auction>();
    public DbSet<Bid> Bids => Set<Bid>();
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>(entity =>
        {
            entity.Property(c => c.Name).HasMaxLength(100);
            entity.Property(c => c.Description).HasMaxLength(1000);
            entity.HasIndex(c => c.Name).IsUnique();

            // Kategorija → Aukcionai (1 → N).
            // Restrict: kategorijos, kurioje yra aukcionų, ištrinti negalima –
            // API tokiu atveju grąžins 409 Conflict, kad netyčia neprarastume aukcionų su statymais.
            entity.HasMany(c => c.Auctions)
                  .WithOne(a => a.Category)
                  .HasForeignKey(a => a.CategoryId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Auction>(entity =>
        {
            entity.Property(a => a.Title).HasMaxLength(200);
            entity.Property(a => a.Description).HasMaxLength(2000);

            entity.Property(a => a.Make).HasMaxLength(50);
            entity.Property(a => a.Model).HasMaxLength(100);
            entity.Property(a => a.Color).HasMaxLength(50);
            entity.Property(a => a.City).HasMaxLength(100);
            entity.Property(a => a.EngineCapacity).HasPrecision(3, 1);

            // Enum reikšmės DB saugomos tekstu ("Diesel"), o ne skaičiumi (1) – lengviau skaityti
            entity.Property(a => a.FuelType).HasConversion<string>().HasMaxLength(20);
            entity.Property(a => a.Transmission).HasConversion<string>().HasMaxLength(20);

            // VIN visada 17 simbolių ir negali kartotis – tas pats automobilis neparduodamas dviejuose aukcionuose
            entity.Property(a => a.Vin).HasMaxLength(17).IsFixedLength();
            entity.HasIndex(a => a.Vin).IsUnique();

            entity.Property(a => a.StartingPrice).HasPrecision(12, 2);
            entity.Property(a => a.MinIncrement).HasPrecision(12, 2);

            // Aukcionas → Statymai (1 → N).
            // Cascade: ištrynus aukcioną, jo statymai be jo neturi prasmės – ištrinami kartu.
            entity.HasMany(a => a.Bids)
                  .WithOne(b => b.Auction)
                  .HasForeignKey(b => b.AuctionId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Bid>(entity =>
        {
            entity.Property(b => b.Amount).HasPrecision(12, 2);
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(u => u.UserName).HasMaxLength(50);
            entity.Property(u => u.Email).HasMaxLength(254);
            entity.Property(u => u.PasswordHash).HasMaxLength(200);
            entity.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);

            entity.HasIndex(u => u.UserName).IsUnique();
            entity.HasIndex(u => u.Email).IsUnique();

            // Naudotojas → jo aukcionai (1 → N).
            // Restrict: naudotojo, kuris parduoda automobilius, ištrinti negalima.
            entity.HasMany(u => u.Auctions)
                  .WithOne(a => a.Seller)
                  .HasForeignKey(a => a.SellerId)
                  .OnDelete(DeleteBehavior.Restrict);

            // Naudotojas → jo statymai (1 → N).
            entity.HasMany(u => u.Bids)
                  .WithOne(b => b.User)
                  .HasForeignKey(b => b.UserId)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
