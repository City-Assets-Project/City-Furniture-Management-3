using CityAssets.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace CityAssets.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<District> Districts => Set<District>();
    public DbSet<AssetType> AssetTypes => Set<AssetType>();
    public DbSet<TechnicianSpecialty> TechnicianSpecialties => Set<TechnicianSpecialty>();
    public DbSet<Asset> Assets => Set<Asset>();
    public DbSet<Inspection> Inspections => Set<Inspection>();
    public DbSet<WorkOrder> WorkOrders => Set<WorkOrder>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<CitizenReport> CitizenReports => Set<CitizenReport>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Loads every IEntityTypeConfiguration<T> class in Data/Configurations.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Brief section 4: store money as decimal(18,2).
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);

        // DateTime maps to PostgreSQL "timestamp with time zone". Npgsql refuses to save a
        // DateTime whose Kind is not Utc, so a non-UTC date can never reach the database.
    }
}
