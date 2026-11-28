using CIBDataQuality.Application.Interfaces;
using CIBDataQuality.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Infrastructure.Presistence
{
    public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext
    {
        public DbSet<ProfileRun> ProfileRuns => Set<ProfileRun>();
        public DbSet<ProfileColumnResult> ProfileColumnResults => Set<ProfileColumnResult>();
        public DbSet<ProfileInferredType> ProfileInferredTypes => Set<ProfileInferredType>();
        public DbSet<ProfileValueFrequency> ProfileValueFrequencies => Set<ProfileValueFrequency>();
        public DbSet<Schedule> Schedules => Set<Schedule>();
        public DbSet<ScheduleTarget> ScheduleTargets => Set<ScheduleTarget>();
        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("dq");

            modelBuilder.Entity<ProfileRun>(e =>
            {
                e.ToTable("ProfileRun");
                e.HasKey(x => x.Id);
                e.Property(x => x.ConnectionName).HasMaxLength(100).IsRequired();
                e.Property(x => x.DatabaseName).HasMaxLength(128).IsRequired();
                e.Property(x => x.TableName).HasMaxLength(128).IsRequired();
                e.Property(x => x.CdeId).HasMaxLength(50);
                e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
                e.Property(x => x.TriggerType).HasConversion<string>().HasMaxLength(20);
                e.Property(x => x.RequestedBy).HasMaxLength(256).IsRequired();
                e.Property(x => x.ErrorMessage).HasMaxLength(4000);

                e.HasIndex(x => new { x.Status, x.QueuedAt });
                e.HasIndex(x => new { x.DatabaseName, x.TableName });

                e.HasOne(x => x.Schedule)
                    .WithMany()
                    .HasForeignKey(x => x.ScheduleId)
                    .OnDelete(DeleteBehavior.SetNull);

                e.HasMany(x => x.Columns)
                    .WithOne(c => c.Run)
                    .HasForeignKey(c => c.ProfileRunId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ProfileColumnResult>(e =>
            {
                e.ToTable("ProfileColumnResult");
                e.HasKey(x => x.Id);
                e.Property(x => x.ColumnName).HasMaxLength(128).IsRequired();
                e.Property(x => x.DeclaredType).HasMaxLength(100);
                e.Property(x => x.CharacterSet).HasMaxLength(20);
                e.Property(x => x.NullPct).HasPrecision(9, 4);
                e.Property(x => x.UniquenessPct).HasPrecision(9, 4);
                e.Property(x => x.DominantValuePct).HasPrecision(9, 4);
                e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
                e.Property(x => x.ErrorMessage).HasMaxLength(4000);
                // MinValue, MaxValue, DominantValue, CaseOrSpaceVariants: nvarchar(max), values can be long Unicode text.

                e.HasIndex(x => new { x.ProfileRunId, x.ColumnName }).IsUnique();

                e.HasMany(x => x.InferredTypes)
                    .WithOne(t => t.ColumnResult)
                    .HasForeignKey(t => t.ProfileColumnResultId)
                    .OnDelete(DeleteBehavior.Cascade);

                e.HasMany(x => x.TopValues)
                    .WithOne(v => v.ColumnResult)
                    .HasForeignKey(v => v.ProfileColumnResultId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ProfileInferredType>(e =>
            {
                e.ToTable("ProfileInferredType");
                e.HasKey(x => x.Id);
                e.Property(x => x.InferredType).HasMaxLength(100).IsRequired();
                e.Property(x => x.Percentage).HasPrecision(9, 4);
            });

            modelBuilder.Entity<ProfileValueFrequency>(e =>
            {
                e.ToTable("ProfileValueFrequency");
                e.HasKey(x => x.Id);
                e.Property(x => x.PctOfTotal).HasPrecision(9, 4);
            });

            modelBuilder.Entity<Schedule>(e =>
            {
                e.ToTable("Schedule");
                e.HasKey(x => x.Id);
                e.Property(x => x.Name).HasMaxLength(200).IsRequired();
                e.Property(x => x.JobType).HasConversion<string>().HasMaxLength(20);
                e.Property(x => x.Frequency).HasConversion<string>().HasMaxLength(20);
                e.Property(x => x.DayOfWeek).HasConversion<string>().HasMaxLength(20);
                e.Property(x => x.CreatedBy).HasMaxLength(256).IsRequired();
                e.Property(x => x.ModifiedBy).HasMaxLength(256);

                e.HasIndex(x => new { x.IsActive, x.NextRunAt });

                e.HasMany(x => x.Targets)
                    .WithOne(t => t.Schedule)
                    .HasForeignKey(t => t.ScheduleId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ScheduleTarget>(e =>
            {
                e.ToTable("ScheduleTarget");
                e.HasKey(x => x.Id);
                e.Property(x => x.ConnectionName).HasMaxLength(100).IsRequired();
                e.Property(x => x.DatabaseName).HasMaxLength(128).IsRequired();
                e.Property(x => x.TableName).HasMaxLength(128).IsRequired();
                e.Property(x => x.CdeId).HasMaxLength(50);
            });

            modelBuilder.Entity<AuditLog>(e =>
            {
                e.ToTable("AuditLog");
                e.HasKey(x => x.Id);
                e.Property(x => x.UserName).HasMaxLength(256).IsRequired();
                e.Property(x => x.Action).HasMaxLength(100).IsRequired();
                e.Property(x => x.EntityType).HasMaxLength(100);
                e.Property(x => x.EntityId).HasMaxLength(100);

                e.HasIndex(x => x.TimestampUtc);
                e.HasIndex(x => new { x.EntityType, x.EntityId });
            });
        }
    }
}
