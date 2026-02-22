using MediatR;
using StackExchange.Redis;
using System.Text.Json;
using EvacuationPlanningMonitoringAPI.Models;

namespace EvacuationPlanningMonitoringAPI.Features.Queries
{
    public record GetEvacuationStatusQuery : IRequest<List<EvacuationStatus>>;

}