using GarageApp.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GarageApp.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Garage> Garages => Set<Garage>();
    public DbSet<GarageSlot> GarageSlots => Set<GarageSlot>();
    public DbSet<GarageCall> GarageCalls => Set<GarageCall>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<Review> Reviews => Set<Review>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // ---------- Users ----------
        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();
            e.HasIndex(u => u.Phone).IsUnique();
            e.Property(u => u.Role).HasConversion<string>();
        });

        // ---------- Garages ----------
        modelBuilder.Entity<Garage>(e =>
        {
            e.HasOne(g => g.Owner)
             .WithMany(u => u.Garages)
             .HasForeignKey(g => g.OwnerId)
             .OnDelete(DeleteBehavior.Restrict);

            e.Property(g => g.AverageRating).HasPrecision(3, 2);
        });

        // ---------- GarageSlots: exactly 4 per garage, SlotNumber 1-4, unique (GarageId, SlotNumber) ----------
        modelBuilder.Entity<GarageSlot>(e =>
        {
            // EF's default convention looks for "Id" or "GarageSlotId" - this entity's
            // key is named "SlotId", so it must be configured explicitly.
            e.HasKey(s => s.SlotId);

            e.HasOne(s => s.Garage)
             .WithMany(g => g.Slots)
             .HasForeignKey(s => s.GarageId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(s => new { s.GarageId, s.SlotNumber }).IsUnique();

            e.Property(s => s.Status).HasConversion<string>();

            // Postgres has no ROWVERSION type - use the built-in "xmin" system column as
            // the optimistic concurrency token instead. This is a shadow property (no
            // matching CLR property needed on GarageSlot) and gives the exact same
            // guarantee: EF throws DbUpdateConcurrencyException if two requests race to
            // update the same row, which is what BookingsController's retry loop relies on.
            e.UseXminAsConcurrencyToken();

            e.HasOne(s => s.CurrentBooking)
             .WithMany()
             .HasForeignKey(s => s.CurrentBookingId)
             .OnDelete(DeleteBehavior.SetNull);

            // Postgres uses double-quoted identifiers, not SQL Server's [brackets].
            e.ToTable(t => t.HasCheckConstraint("CK_GarageSlot_SlotNumber", "\"SlotNumber\" BETWEEN 1 AND 4"));
        });

        // ---------- GarageCalls ----------
        modelBuilder.Entity<GarageCall>(e =>
        {
            // Same as GarageSlot above - "CallId" doesn't match the "GarageCallId"/"Id"
            // convention, so the key must be configured explicitly.
            e.HasKey(c => c.CallId);

            e.HasOne(c => c.Customer).WithMany(u => u.Calls).HasForeignKey(c => c.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(c => c.Garage).WithMany(g => g.Calls).HasForeignKey(c => c.GarageId).OnDelete(DeleteBehavior.Restrict);
            e.Property(c => c.CallStatus).HasConversion<string>();
            e.HasIndex(c => new { c.CustomerId, c.GarageId, c.CallStatus });
        });

        // ---------- Bookings ----------
        modelBuilder.Entity<Booking>(e =>
        {
            e.HasIndex(b => b.BookingNumber).IsUnique();
            e.Property(b => b.Status).HasConversion<string>();

            e.HasOne(b => b.Customer).WithMany(u => u.Bookings).HasForeignKey(b => b.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(b => b.Garage).WithMany(g => g.Bookings).HasForeignKey(b => b.GarageId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(b => b.Slot).WithMany().HasForeignKey(b => b.SlotId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(b => b.Call).WithMany().HasForeignKey(b => b.CallId).OnDelete(DeleteBehavior.Restrict);

            // A customer cannot have two simultaneously-active bookings.
            // Enforced with a filtered unique index (active = anything before SERVICE_COMPLETED/CANCELLED).
            e.HasIndex(b => b.CustomerId)
             .HasFilter("\"Status\" IN ('BOOKED','ON_THE_WAY','ARRIVED','ENGAGED')")
             .IsUnique()
             .HasDatabaseName("UX_Booking_OneActivePerCustomer");

            // A slot cannot be attached to two simultaneously-active bookings.
            e.HasIndex(b => b.SlotId)
             .HasFilter("\"Status\" IN ('BOOKED','ON_THE_WAY','ARRIVED','ENGAGED')")
             .IsUnique()
             .HasDatabaseName("UX_Booking_OneActivePerSlot");
        });

        // ---------- Reviews ----------
        modelBuilder.Entity<Review>(e =>
        {
            e.HasOne(r => r.Customer).WithMany(u => u.Reviews).HasForeignKey(r => r.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Garage).WithMany(g => g.Reviews).HasForeignKey(r => r.GarageId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Booking).WithOne(b => b.Review).HasForeignKey<Review>(r => r.BookingId).OnDelete(DeleteBehavior.Restrict);

            // A booking can only be reviewed once.
            e.HasIndex(r => r.BookingId).IsUnique();

            e.ToTable(t => t.HasCheckConstraint("CK_Review_Rating", "\"Rating\" BETWEEN 1 AND 5"));
        });
    }
}
