using CIBDataQuality.Application.DTOs;
using CIBDataQuality.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CIBDataQuality.Api.Controllers
{
    [ApiController]
    [Route("api/profile-runs")]
    public class ProfileRunsController(IProfileRunService profileRunService) : ControllerBase
    {
        /// <summary>Queues a profiling run. Columns empty = all columns except excluded ones; SampleRows empty = full table.</summary>
        [HttpPost]
        public async Task<ActionResult<ProfileRunDto>> Create(CreateProfileRunRequest request, CancellationToken cancellationToken)
        {
            var run = await profileRunService.CreateAsync(request, cancellationToken);
            return AcceptedAtAction(nameof(Get), new { id = run.Id }, run);
        }

        [HttpGet]
        public async Task<ActionResult<PagedResult<ProfileRunDto>>> List([FromQuery] ProfileRunQuery query, CancellationToken cancellationToken) =>
            Ok(await profileRunService.ListAsync(query, cancellationToken));

        /// <summary>Status, progress and queue position. Poll this while a run is Queued or Running.</summary>
        [HttpGet("{id:long}")]
        public async Task<ActionResult<ProfileRunDto>> Get(long id, CancellationToken cancellationToken) =>
            Ok(await profileRunService.GetAsync(id, cancellationToken));

        [HttpPost("{id:long}/cancel")]
        public async Task<ActionResult<ProfileRunDto>> Cancel(long id, CancellationToken cancellationToken) =>
            Ok(await profileRunService.CancelAsync(id, cancellationToken));

        [HttpGet("{id:long}/columns")]
        public async Task<ActionResult<IReadOnlyList<ColumnSummaryDto>>> GetColumns(long id, CancellationToken cancellationToken) =>
            Ok(await profileRunService.GetColumnsAsync(id, cancellationToken));

        /// <summary>One column with its inferred types and top 10 values.</summary>
        [HttpGet("{id:long}/columns/{columnName}")]
        public async Task<ActionResult<ColumnDetailDto>> GetColumn(long id, string columnName, CancellationToken cancellationToken) =>
            Ok(await profileRunService.GetColumnDetailAsync(id, columnName, cancellationToken));

        [HttpGet("{id:long}/export")]
        public async Task<IActionResult> Export(long id, CancellationToken cancellationToken)
        {
            var file = await profileRunService.ExportAsync(id, cancellationToken);
            return File(file.Content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", file.FileName);
        }
    }
}