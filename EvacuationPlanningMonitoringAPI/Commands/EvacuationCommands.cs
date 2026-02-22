using MediatR;
using StackExchange.Redis;
using System.Text.Json;
using EvacuationPlanningMonitoringAPI.Models;
using EvacuationPlanningMonitoringAPI.Infrastructure;

namespace EvacuationPlanningMonitoringAPI.Commands
{
    public record AddZoneCommand(EvacuationZone Zone) : IRequest<string>;
    public record AddVehicleCommand(Vehicle Vehicle) : IRequest<string>;
    public record GeneratePlanCommand : IRequest<List<Evacuation>>;
    public record UpdateEvacuationCommand(string ZoneId, string VehicleId, int EvacuatedCount) : IRequest<bool>;
    public record ClearEvacuationsCommand : IRequest<bool>;
    public record GetEvacuationStatusQuery : IRequest<List<EvacuationStatus>>;

}