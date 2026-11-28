using CIBDataQuality.Application.DTOs;
using CIBDataQuality.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CIBDataQuality.Api.Controllers
{
    [ApiController]
    [Route("api/schedules")]
    public class SchedulesController(IScheduleService scheduleService) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<ScheduleDto>>> GetAll(CancellationToken cancellationToken) =>
            Ok(await scheduleService.GetAllAsync(cancellationToken));

        [HttpGet("{id:int}")]
        public async Task<ActionResult<ScheduleDto>> Get(int id, CancellationToken cancellationToken) =>
            Ok(await scheduleService.GetAsync(id, cancellationToken));

        [HttpPost]
        public async Task<ActionResult<ScheduleDto>> Create(SaveScheduleRequest request, CancellationToken cancellationToken)
        {
            var schedule = await scheduleService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(Get), new { id = schedule.Id }, schedule);
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<ScheduleDto>> Update(int id, SaveScheduleRequest request, CancellationToken cancellationToken) =>
            Ok(await scheduleService.UpdateAsync(id, request, cancellationToken));

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            await scheduleService.DeleteAsync(id, cancellationToken);
            return NoContent();
        }
    }
}
