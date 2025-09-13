using Microsoft.EntityFrameworkCore;
using RentCar.Web.Domain;

namespace RentCar.Web.Data
{
    // Bu context'i sadece migration üretmek için kullanacağız.
    public class SchemaDbContext : DbContext
    {
        public SchemaDbContext(DbContextOptions<SchemaDbContext> options) : base(options) { }

        public DbSet<Branch> Branches => Set<Branch>();
        public DbSet<Vehicle> Vehicles => Set<Vehicle>();
        public DbSet<VehicleImage> VehicleImages => Set<VehicleImage>();
        public DbSet<DamageType> DamageTypes => Set<DamageType>();
        public DbSet<VehicleDamage> VehicleDamages => Set<VehicleDamage>();
        public DbSet<VehicleDamageImage> VehicleDamageImages => Set<VehicleDamageImage>();
        public DbSet<MaintenanceRecord> MaintenanceRecords => Set<MaintenanceRecord>();
        public DbSet<Reservation> Reservations => Set<Reservation>();
        public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();

        // >>> Yeni tablo
        public DbSet<AppUser> AppUsers => Set<AppUser>();

        protected override void OnModelCreating(ModelBuilder b)
        {
            base.OnModelCreating(b);

            // Branch
            b.Entity<Branch>(e =>
            {
                e.Property(x => x.City).HasMaxLength(64).IsRequired();
                e.Property(x => x.Name).HasMaxLength(128).IsRequired();
                e.Property(x => x.Address).HasMaxLength(256);
                e.HasIndex(x => new { x.City, x.Name }).IsUnique();
            });

            // Vehicle
            b.Entity<Vehicle>(e =>
            {
                e.Property(x => x.Plate).HasMaxLength(16).IsRequired();
                e.HasIndex(x => x.Plate).IsUnique();
                e.Property(x => x.Brand).HasMaxLength(64).IsRequired();
                e.Property(x => x.Model).HasMaxLength(64).IsRequired();
                e.Property(x => x.GearType).HasMaxLength(16);
                e.Property(x => x.FuelType).HasMaxLength(16);
                e.Property(x => x.BodyType).HasMaxLength(24);
                e.Property(x => x.Status).HasMaxLength(16).HasDefaultValue("Active");
                e.HasOne(x => x.CurrentBranch).WithMany().HasForeignKey(x => x.CurrentBranchId);
                e.HasIndex(x => new { x.CurrentBranchId, x.Status });
            });

            // VehicleImage
            b.Entity<VehicleImage>(e =>
            {
                e.Property(x => x.PathOrUrl).HasMaxLength(256).IsRequired();
                e.HasOne(x => x.Vehicle).WithMany(x => x.Images).HasForeignKey(x => x.VehicleId);
            });

            // DamageType
            b.Entity<DamageType>(e =>
            {
                e.Property(x => x.Code).HasMaxLength(64).IsRequired();
                e.Property(x => x.Name).HasMaxLength(128).IsRequired();
                e.Property(x => x.Category).HasMaxLength(32).IsRequired();
                e.HasIndex(x => x.Code).IsUnique();
            });

            // VehicleDamage
            b.Entity<VehicleDamage>(e =>
            {
                e.Property(x => x.Severity).HasMaxLength(16).IsRequired();
                e.Property(x => x.Status).HasMaxLength(16).IsRequired();
                e.Property(x => x.Part).HasMaxLength(64);
                e.Property(x => x.Note).HasMaxLength(256);
                e.HasOne(x => x.Vehicle).WithMany(x => x.Damages).HasForeignKey(x => x.VehicleId);
                e.HasOne(x => x.DamageType).WithMany().HasForeignKey(x => x.DamageTypeId);
                e.HasIndex(x => new { x.VehicleId, x.Status });
            });

            b.Entity<VehicleDamageImage>(e =>
            {
                e.Property(x => x.PathOrUrl).HasMaxLength(256).IsRequired();
                e.HasOne(x => x.VehicleDamage).WithMany(x => x.Images).HasForeignKey(x => x.VehicleDamageId);
            });

            // Maintenance
            b.Entity<MaintenanceRecord>(e =>
            {
                e.Property(x => x.Type).HasMaxLength(32);
                e.Property(x => x.Note).HasMaxLength(256);
                e.HasOne(x => x.Vehicle).WithMany().HasForeignKey(x => x.VehicleId);
                e.HasIndex(x => new { x.VehicleId, x.FromDate, x.ToDate });
            });

            // Reservation
            b.Entity<Reservation>(e =>
            {
                e.HasIndex(x => x.UserId);
                e.Property(x => x.Status).HasMaxLength(16).IsRequired();
                e.Property(x => x.PriceDailySnapshot).HasPrecision(18, 2);
                e.Property(x => x.PriceTotal).HasPrecision(18, 2);

                e.HasOne(x => x.Vehicle).WithMany().HasForeignKey(x => x.VehicleId);
                e.HasOne(x => x.PickupBranch).WithMany().HasForeignKey(x => x.PickupBranchId)
                    .OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.DropoffBranch).WithMany().HasForeignKey(x => x.DropoffBranchId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasIndex(x => new { x.VehicleId, x.StartAt, x.EndAt });
                e.HasIndex(x => new { x.Status, x.StartAt });
            });

            b.Entity<PaymentTransaction>(e =>
            {
                e.Property(x => x.Provider).HasMaxLength(32).IsRequired();
                e.Property(x => x.ConversationId).HasMaxLength(64).IsRequired();
                e.Property(x => x.Status).HasMaxLength(16).IsRequired();
                e.HasIndex(x => x.ReservationId);
            });

            // === AppUser (Yeni)
            b.Entity<AppUser>(e =>
            {
                e.ToTable("AppUsers");
                e.Property(x => x.Username).HasMaxLength(50).IsRequired();
                e.HasIndex(x => x.Username).IsUnique();   // benzersiz kullanıcı adı
                e.Property(x => x.PasswordHash).HasMaxLength(255).IsRequired();
            });

            // Not: MySQL'de "sadece 1 admin" için filtered unique index güvenilir değil.
            // Bunu uygulama seviyesinde (Register + Seeder) garanti edeceğiz.
        }
    }
}
