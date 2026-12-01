using ITHelpDesk.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<TicketCategory> TicketCategories => Set<TicketCategory>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<TicketHistory> TicketHistories => Set<TicketHistory>();
    public DbSet<TicketResolution> TicketResolutions => Set<TicketResolution>();

    public IQueryable<Ticket> ActiveTickets => Tickets.Where(t => !t.IsDeleted);

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.HasIndex(u => u.DisplayNumber);
            entity.HasIndex(u => u.IsActive);
            entity.Property(u => u.FullName).HasMaxLength(120).IsRequired();
            entity.Property(u => u.Department).HasMaxLength(100).IsRequired();
        });

        builder.Entity<TicketCategory>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.HasIndex(c => c.Name).IsUnique();
            entity.Property(c => c.Name).HasMaxLength(100).IsRequired();
            entity.Property(c => c.Description).HasMaxLength(500);
        });

        builder.Entity<Ticket>(entity =>
        {
            entity.HasKey(t => t.Id);
            entity.HasIndex(t => t.Status);
            entity.HasIndex(t => t.Priority);
            entity.HasIndex(t => t.CategoryId);
            entity.HasIndex(t => t.CreatedById);
            entity.HasIndex(t => t.AssignedToId);
            entity.HasIndex(t => t.IsDeleted);
            entity.HasIndex(t => t.CreatedAt);

            entity.Property(t => t.Subject).HasMaxLength(200).IsRequired();
            entity.Property(t => t.Description).HasMaxLength(4000).IsRequired();

            entity.HasOne(t => t.Category)
                .WithMany(c => c.Tickets)
                .HasForeignKey(t => t.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.CreatedBy)
                .WithMany(u => u.CreatedTickets)
                .HasForeignKey(t => t.CreatedById)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.AssignedTo)
                .WithMany(u => u.AssignedTickets)
                .HasForeignKey(t => t.AssignedToId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<TicketHistory>(entity =>
        {
            entity.HasKey(h => h.Id);
            entity.HasIndex(h => h.TicketId);
            entity.HasIndex(h => h.CreatedAt);

            entity.Property(h => h.ActionType).HasMaxLength(100).IsRequired();
            entity.Property(h => h.PreviousValue).HasMaxLength(500);
            entity.Property(h => h.NewValue).HasMaxLength(500);
            entity.Property(h => h.Notes).HasMaxLength(2000);

            entity.HasOne(h => h.Ticket)
                .WithMany(t => t.History)
                .HasForeignKey(h => h.TicketId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(h => h.ChangedBy)
                .WithMany(u => u.HistoryEntries)
                .HasForeignKey(h => h.ChangedById)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<TicketResolution>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.HasIndex(r => r.TicketId);
            entity.HasIndex(r => r.ResolvedAt);

            entity.Property(r => r.ResolutionSummary).HasMaxLength(300).IsRequired();
            entity.Property(r => r.ResolutionNotes).HasMaxLength(4000).IsRequired();

            entity.HasOne(r => r.Ticket)
                .WithMany(t => t.Resolutions)
                .HasForeignKey(r => r.TicketId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(r => r.ResolvedBy)
                .WithMany(u => u.Resolutions)
                .HasForeignKey(r => r.ResolvedById)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}

