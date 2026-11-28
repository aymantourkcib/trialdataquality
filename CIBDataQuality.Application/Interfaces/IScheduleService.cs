using CIBDataQuality.Application.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Application.Interfaces
{
    public interface IScheduleService
    {
        Task<IReadOnlyList<ScheduleDto>> GetAllAsync(CancellationToken cancellationToken);

        Task<ScheduleDto> GetAsync(int id, CancellationToken cancellationToken);

        Task<ScheduleDto> CreateAsync(SaveScheduleRequest request, CancellationToken cancellationToken);

        Task<ScheduleDto> UpdateAsync(int id, SaveScheduleRequest request, CancellationToken cancellationToken);

        Task DeleteAsync(int id, CancellationToken cancellationToken);

        /// <summary>Queues runs for every active schedule whose next run time has passed.</summary>
        Task TriggerDueSchedulesAsync(CancellationToken cancellationToken);
    }
}
