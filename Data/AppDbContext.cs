
using IoTTelemetryLab.Models;
using Microsoft.EntityFrameworkCore;

namespace IoTTelemetryLab.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Device> Devices => Set<Device>();

    public DbSet<TelemetryRecord> Records => Set<TelemetryRecord>();

    public DbSet<AppUser> Users => Set<AppUser>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Пристрої
        modelBuilder.Entity<Device>(entity =>
        {
            entity.HasKey(d => d.Id);

            entity.Property(d => d.Name)
                .IsRequired()
                .HasMaxLength(100);
        });

        // Показники телеметрії
        modelBuilder.Entity<TelemetryRecord>(entity =>
        {
            entity.HasKey(r => r.Id);

            entity.HasOne(r => r.Device)
                .WithMany(d => d.Records)
                .HasForeignKey(r => r.DeviceId);

            entity.Property(r => r.Circuit)
                .IsRequired()
                .HasMaxLength(20);
        });

        // Користувачі
        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.ToTable("Users");

            entity.HasKey(u => u.Id);

            entity.Property(u => u.UserName)
                .IsRequired()
                .HasMaxLength(50);

            entity.Property(u => u.PasswordHash)
                .IsRequired();

            entity.Property(u => u.Role)
                .IsRequired()
                .HasMaxLength(20);

            entity.Property(u => u.Scope)
                .IsRequired()
                .HasMaxLength(200);

            entity.HasIndex(u => u.UserName)
                .IsUnique();
        });
    }
}
