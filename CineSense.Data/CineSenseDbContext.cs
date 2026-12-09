using CineSense.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace CineSense.Data;

public class CineSenseDbContext : DbContext
{
    public CineSenseDbContext(
        DbContextOptions<CineSenseDbContext> options)
        : base(options)
    {
    }

    // Kullanıcı ve yorum tabloları
    public DbSet<User> Users => Set<User>();
    public DbSet<Review> Reviews => Set<Review>();

    // Film, tür ve puan tabloları
    public DbSet<Movie> Movies => Set<Movie>();
    public DbSet<Genre> Genres => Set<Genre>();
    public DbSet<Rating> Ratings => Set<Rating>();
    public DbSet<ModelSurumu> ModelSurumleri => Set<ModelSurumu>();
    public DbSet<SistemLog> SistemLoglari => Set<SistemLog>();

    // Kişi 3 - Öneri ve izleme listesi tabloları
    public DbSet<Recommendation> Recommendations => Set<Recommendation>();
    public DbSet<WatchlistItem> WatchlistItems => Set<WatchlistItem>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Kullanıcı e-posta kontrolü
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        // Kullanıcı adı kontrolü
        modelBuilder.Entity<User>()
            .HasIndex(u => u.KullaniciAdi)
            .IsUnique();

        // Kullanıcı - Yorum ilişkisi
        modelBuilder.Entity<Review>()
            .HasOne(r => r.User)
            .WithMany(u => u.Yorumlar)
            .HasForeignKey(r => r.UserId);

        // Film - Tür ilişkisi
        modelBuilder.Entity<Movie>()
            .HasMany(m => m.Genres)
            .WithMany(g => g.Movies)
            .UsingEntity("MovieGenres");

        // Film - Puan ilişkisi
        modelBuilder.Entity<Rating>()
            .HasOne(r => r.Movie)
            .WithMany(m => m.Ratings)
            .HasForeignKey(r => r.MovieId);

        // Kullanıcı - Puan ilişkisi
        modelBuilder.Entity<Rating>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(r => r.UserId);

        // Aynı kullanıcı aynı filme bir kez puan verebilir
        modelBuilder.Entity<Rating>()
            .HasIndex(r => new { r.UserId, r.MovieId })
            .IsUnique();

        // Film - Yorum ilişkisi
        modelBuilder.Entity<Review>()
            .HasOne<Movie>()
            .WithMany()
            .HasForeignKey(r => r.MovieId);

        // Kişi 3 - Öneri tablosu ilişkileri
        modelBuilder.Entity<Recommendation>()
            .HasOne(r => r.Movie)
            .WithMany()
            .HasForeignKey(r => r.MovieId);

        modelBuilder.Entity<Recommendation>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(r => r.UserId);

        // Bir kullanıcıya aynı yapım bir kez önerilir
        modelBuilder.Entity<Recommendation>()
            .HasIndex(r => new { r.UserId, r.MovieId })
            .IsUnique();

        // Kişi 3 - İzleme listesi ilişkileri
        modelBuilder.Entity<WatchlistItem>()
            .HasOne(w => w.Movie)
            .WithMany()
            .HasForeignKey(w => w.MovieId);

        modelBuilder.Entity<WatchlistItem>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(w => w.UserId);

        // Aynı yapım listeye iki kez eklenemez
        modelBuilder.Entity<WatchlistItem>()
            .HasIndex(w => new { w.UserId, w.MovieId })
            .IsUnique();
    }
}