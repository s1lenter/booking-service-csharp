using BookingService.Entities;
using Microsoft.EntityFrameworkCore;

namespace BookingService.Infrastructure.Data;

public class BookingDbContext : DbContext
{
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingStatusHistory> BookingStatusHistory => Set<BookingStatusHistory>();

    public BookingDbContext(DbContextOptions<BookingDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Booking>(entity =>
        {
            entity.ToTable("bookings");

            entity.HasKey(b => b.Id);

            entity.Property(b => b.Id)
                .HasColumnName("id")
                .UseIdentityByDefaultColumn();

            entity.Property(b => b.Status)
                .HasColumnName("status")
                .HasConversion<int>()
                .IsRequired();

            entity.Property(b => b.UserId)
                .HasColumnName("user_id")
                .IsRequired();

            entity.Property(b => b.ResourceId)
                .HasColumnName("resource_id")
                .IsRequired();

            entity.Property(b => b.BookedFrom)
                .HasColumnName("booked_from")
                .HasColumnType("date")
                .IsRequired();

            entity.Property(b => b.BookedTo)
                .HasColumnName("booked_to")
                .HasColumnType("date")
                .IsRequired();

            entity.Property(b => b.CreatedAt)
                .HasColumnName("created_at")
                .HasColumnType("timestamp with time zone")
                .IsRequired();

            entity.Property(b => b.CatalogRequestId)
                .HasColumnName("catalog_request_id")
                .HasColumnType("uuid");

            // TODO: Task 01 — убрать Ignore и настроить маппинг на колонку cancellation_requested_at
            entity.Property(b => b.CancellationRequestedAt)
                .HasColumnName("cancellation_requested_at")
                .HasColumnType("timestamp with time zone");

            // TODO: Task 03 — убрать Ignore и настроить маппинг на системную колонку xmin
            entity.Property(b => b.Version)
                .IsRowVersion();

            entity.HasIndex(b => b.Status)
                .HasDatabaseName("idx_bookings_status");

            entity.HasIndex(b => b.UserId)
                .HasDatabaseName("idx_bookings_user_id");

            entity.HasIndex(b => b.ResourceId)
                .HasDatabaseName("idx_bookings_resource_id");
            
            entity.HasIndex(x => x.Status)
                .HasDatabaseName("idx_bookings_cancellation_pending")
                .HasFilter("status = 4");
        });

        modelBuilder.Entity<BookingStatusHistory>(entity =>
        {
            entity.ToTable("booking_status_history");
            
            entity.HasKey(b => b.Id);
            
            entity.Property(b => b.Id)
                .HasColumnName("id")
                .UseIdentityByDefaultColumn();
            
            entity.Property(b => b.BookingId)
                .HasColumnName("booking_id")
                .IsRequired();

            entity.Property(b => b.StatusFrom)
                .HasColumnName("status_from")
                .IsRequired();
            
            entity.Property(b => b.StatusTo)
                .HasColumnName("status_to")
                .IsRequired();
            
            entity.Property(b => b.ChangedAt)
                .HasColumnName("changed_at")
                .IsRequired();
        });
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = new CancellationToken())
    {
        ChangeTracker.DetectChanges();

        var createdBookings = ChangeTracker
            .Entries<Booking>()
            .Where(entry => entry.State == EntityState.Added)
            .ToList();

        foreach (var entry in createdBookings)
        {
            var history = Entities.BookingStatusHistory.Create(
                0,
                BookingStatus.None,
                BookingStatus.AwaitConfirmation);

            history.Booking = entry.Entity;

            await BookingStatusHistory.AddAsync(history, cancellationToken);
        }
        
        var modifiedBookings = ChangeTracker
            .Entries<Booking>()
            .Where(entry => entry.State == EntityState.Modified && entry.Property(x => x.Status).IsModified)
            .ToList();

        foreach (var entry in modifiedBookings)
        {
            await BookingStatusHistory.AddAsync(
                Entities.BookingStatusHistory.Create(entry.Entity.Id, entry.Property(x => x.Status).OriginalValue, 
                    entry.Property(x => x.Status).CurrentValue), cancellationToken);
        }

        return await base.SaveChangesAsync(cancellationToken);
    }
}
