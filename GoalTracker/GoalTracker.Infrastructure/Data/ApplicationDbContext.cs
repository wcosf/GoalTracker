using Microsoft.EntityFrameworkCore;
using GoalTracker.Core.Entities;

namespace GoalTracker.Infrastructure.Data;

public class ApplicationDbContext : DbContext
{

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Goal> Goals { get; set; }
    public DbSet<TaskItem> Tasks { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Goal>(entity =>
        {
            entity.HasKey(g => g.Id);

            entity.Property(g => g.Title)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(g => g.Description)
                .HasMaxLength(1000);

            entity.Property(g => g.Status)
                .IsRequired()
                .HasConversion<string>();

            entity.Property(g => g.Progress)
                .HasPrecision(5, 2);

            entity.Property(g => g.Deadline)
                .IsRequired();

            entity.Property(g => g.CreatedAt)
                .IsRequired();

            entity.HasMany(g => g.Tasks)
                .WithOne(t => t.LinkedGoal)
                .HasForeignKey(t => t.LinkedGoalId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.ToTable("Goals");
        });


        modelBuilder.Entity<TaskItem>(entity =>
        {
            entity.HasKey(t => t.Id);

            entity.Property(t => t.Title)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(t => t.Description)
                .HasMaxLength(1000);

            entity.Property(t => t.Status)
                .IsRequired()
                .HasConversion<string>();

            entity.Property(t => t.Deadline)
                .IsRequired();

            entity.Property(t => t.CreatedAt)
                .IsRequired();

            entity.Property(t => t.LinkedGoalId)
                .IsRequired(false);

            entity.HasOne(t => t.LinkedGoal)
                .WithMany(g => g.Tasks)
                .HasForeignKey(t => t.LinkedGoalId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }


}

