using MediatR;
using StackExchange.Redis;
using System.Text.Json;
using EvacuationPlanningMonitoringAPI.Models;

namespace EvacuationPlanningMonitoringAPI.Features.Queries
{
    public record GetEvacuationStatusQuery : IRequest<List<EvacuationStatus>>;

    public class EvacuationQueryHandler : IRequestHandler<GetEvacuationStatusQuery, List<EvacuationStatus>>
    {
        private readonly IConnectionMultiplexer _redis;

        public EvacuationQueryHandler(IConnectionMultiplexer redis)
        {
            _redis = redis;
        }

        public async Task<List<EvacuationStatus>> Handle(GetEvacuationStatusQuery request, CancellationToken cancellationToken)
        {
            var db = _redis.GetDatabase();
            var server = _redis.GetServer(_redis.GetEndPoints().First());
            var keys = server.Keys(pattern: "status:*");

            var result = new List<EvacuationStatus>();

            foreach (var key in keys)
            {
                var val = await db.StringGetAsync(key);
                if (!val.IsNullOrEmpty)
                {
                    result.Add(JsonSerializer.Deserialize<EvacuationStatus>(val!)!);
                }
            }
            return result;
        }
    }
}