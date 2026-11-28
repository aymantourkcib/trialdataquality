using CIBDataQuality.Application.DTOs;
using CIBDataQuality.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Application.Interfaces
{
    public interface IProfileRunService
    {
        /// <summary>Queues a manual run for the current user.</summary>
        Task<ProfileRunDto> CreateAsync(CreateProfileRunRequest request, CancellationToken cancellationToken);

        /// <summary>Validates the request against DBC metadata, saves the run and puts it in the queue.</summary>
        Task<ProfileRunDto> QueueRunAsync(
            CreateProfileRunRequest request,
            TriggerType triggerType,
            int? scheduleId,
            string requestedBy,
            CancellationToken cancellationToken);

        Task<ProfileRunDto> GetAsync(long id, CancellationToken cancellationToken);

        Task<PagedResult<ProfileRunDto>> ListAsync(ProfileRunQuery query, CancellationToken cancellationToken);

        Task<ProfileRunDto> CancelAsync(long id, CancellationToken cancellationToken);

        Task<IReadOnlyList<ColumnSummaryDto>> GetColumnsAsync(long runId, CancellationToken cancellationToken);

        Task<ColumnDetailDto> GetColumnDetailAsync(long runId, string columnName, CancellationToken cancellationToken);

        Task<ExportFileDto> ExportAsync(long id, CancellationToken cancellationToken);

        /// <summary>
        /// Called at startup: runs left Running by a restart go back to Queued (finished columns are kept).
        /// Returns every Queued run id in queue order.
        /// </summary>
        Task<IReadOnlyList<long>> RequeueInterruptedRunsAsync(CancellationToken cancellationToken);
    }
}
