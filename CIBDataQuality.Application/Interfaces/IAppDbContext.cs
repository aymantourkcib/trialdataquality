using CIBDataQuality.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Application.Interfaces
{
    public interface IAppDbContext
    {
        DbSet<ProfileRun> ProfileRuns { get; }
        DbSet<ProfileColumnResult> ProfileColumnResults { get; }
        DbSet<ProfileInferredType> ProfileInferredTypes { get; }
        DbSet<ProfileValueFrequency> ProfileValueFrequencies { get; }
        DbSet<Schedule> Schedules { get; }
        DbSet<ScheduleTarget> ScheduleTargets { get; }
        DbSet<AuditLog> AuditLogs { get; }

        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
