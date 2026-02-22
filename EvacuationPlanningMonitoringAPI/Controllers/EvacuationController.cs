using Microsoft.AspNetCore.Mvc;
using EvacuationPlanningMonitoringAPI.Models;
using EvacuationPlanningMonitoringAPI.Commands;
using MediatR;

namespace EvacuationPlanningMonitoringAPI.Controllers
{
    [ApiController]
    [Route("api/evacuations")]
    public class EvacuationController : ControllerBase
    {
        private readonly IMediator _mediator;

        public EvacuationController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpPost("/api/evacuation-zones")]
        public async Task<IActionResult> AddZone([FromBody] EvacuationZone zone)
        {
            var id = await _mediator.Send(new AddZoneCommand(zone));
            return Ok(new { ZoneId = id });
        }

        [HttpPost("/api/vehicles")]
        public async Task<IActionResult> AddVehicle([FromBody] Vehicle vehicle)
        {
            var id = await _mediator.Send(new AddVehicleCommand(vehicle));
            return Ok(new { VehicleId = id });
        }

        [HttpPost("plan")]
        public async Task<IActionResult> GeneratePlan()
        {
            var plan = await _mediator.Send(new GeneratePlanCommand());
            return Ok(plan);
        }

        [HttpGet("status")]
        public async Task<IActionResult> GetStatus()
        {
            var status = await _mediator.Send(new GetEvacuationStatusQuery());
            return Ok(status);
        }

        [HttpPut("update")]
        public async Task<IActionResult> UpdateStatus([FromBody] UpdateEvacuationCommand command)
        {
            await _mediator.Send(command);
            return Ok("Status updated.");
        }

        [HttpDelete("clear")]
        public async Task<IActionResult> ClearData()
        {
            await _mediator.Send(new ClearEvacuationsCommand());
            return Ok("System reset successfully.");
        }
    }
}