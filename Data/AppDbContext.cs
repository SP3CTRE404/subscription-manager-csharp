using Microsoft.EntityFrameworkCore;
using SubscriptionManager.Api.models;

namespace SubscriptionManager.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users { get; set; } = null!;
    public DbSet<Household> Households { get; set; } = null!;
    public DbSet<Subscription> Subscriptions { get; set; } = null!;
    public DbSet<SubscriptionHistory> SubscriptionHistories { get; set; } = null!;
    public DbSet<Notification> Notifications { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Addressing ennums
        modelBuilder.Entity<Subscription>()
            .Property(s => s.BillingCycle)
            .HasConversion<string>();

        modelBuilder.Entity<Subscription>()
            .Property(s => s.CustomIntervalUnit)
            .HasConversion<string>();

        modelBuilder.Entity<Subscription>()
            .Property(s => s.Status)
            .HasConversion<string>();

        modelBuilder.Entity<Household>()
            .HasOne(h => h.Admin)
            .WithMany()
            .HasForeignKey(h => h.AdminId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<User>()
            .HasOne(u => u.Household)
            .WithMany(h => h.Members)
            .HasForeignKey(u => u.HouseholdId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Subscription>()
            .HasOne(s => s.User)
            .WithMany()
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<SubscriptionHistory>()
            .HasOne(sh => sh.Subscription)
            .WithMany()
            .IsRequired()
            .HasForeignKey(sh => sh.SubscriptionId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Notification>()
            .HasOne(n => n.User)
            .WithMany()
            .HasForeignKey(n => n.UserId)
            .OnDelete(DeleteBehavior.Cascade);


        // Setting up sequences
        // User ID - Starts at 200000000
        modelBuilder.HasSequence<long>("users_id_seq")
            .StartsAt(200000000)
            .IncrementsBy(1);

        modelBuilder.Entity<User>()
            .Property(u => u.Id)
            .HasDefaultValueSql("nextval('users_id_seq')");


        // Household ID - Starts at 100000000
        modelBuilder.HasSequence<long>("households_id_seq")
            .StartsAt(100000000)
            .IncrementsBy(1);

        modelBuilder.Entity<Household>()
            .Property(h => h.Id)
            .HasDefaultValueSql("nextval('households_id_seq')");


        // Subscription ID - Starts at 300000000
        modelBuilder.HasSequence<long>("subscriptions_id_seq")
            .StartsAt(300000000)
            .IncrementsBy(1);

        modelBuilder.Entity<Subscription>()
            .Property(s => s.Id)
            .HasDefaultValueSql("nextval('subscriptions_id_seq')");


        // Subscription History ID - Starts at 500000000
        modelBuilder.HasSequence<long>("subscription_history_id_seq")
            .StartsAt(500000000)
            .IncrementsBy(1);

        modelBuilder.Entity<SubscriptionHistory>()
            .Property(sh => sh.Id)
            .HasDefaultValueSql("nextval('subscription_history_id_seq')");
    }

}