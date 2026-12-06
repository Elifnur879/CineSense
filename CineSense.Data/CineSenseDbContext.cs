using CineSense.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace CineSense.Data;

public class CineSenseDbContext : DbContext
{
    public CineSenseDbContext(DbContextOptions<CineSenseDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Review> Reviews => Set<Review>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
        modelBuilder.Entity<User>().HasIndex(u => u.KullaniciAdi).IsUnique();

        modelBuilder.Entity<Review>()
            .HasOne(r => r.User)
            .WithMany(u => u.Yorumlar)
            .HasForeignKey(r => r.UserId);
    }
}
