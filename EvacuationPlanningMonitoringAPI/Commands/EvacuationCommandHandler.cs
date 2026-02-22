using EvacuationPlanningMonitoringAPI.Models;
using MediatR;
using StackExchange.Redis;
using System.Device.Location;
using System.Text.Json;
using static EvacuationPlanningMonitoringAPI.Exceptions.Exceptions;

namespace EvacuationPlanningMonitoringAPI.Commands
{

    public class EvacuationCommandHandler :
        IRequestHandler<AddZoneCommand, string>,
        IRequestHandler<AddVehicleCommand, string>,
        IRequestHandler<GeneratePlanCommand, List<Evacuation>>,
        IRequestHandler<UpdateEvacuationCommand, bool>,
        IRequestHandler<ClearEvacuationsCommand, bool>,
        IRequestHandler<GetEvacuationStatusQuery, List<EvacuationStatus>>
    {
        private readonly IConnectionMultiplexer _redis;
        private readonly ILogger<EvacuationCommandHandler> _logger;

        public EvacuationCommandHandler(IConnectionMultiplexer redis, ILogger<EvacuationCommandHandler> logger)
        {
            _redis = redis;
            _logger = logger;
        }

        public async Task<string> Handle(AddZoneCommand request, CancellationToken cancellationToken)
        {
            var db = _redis.GetDatabase();
            if (await db.KeyExistsAsync($"zone:{request.Zone.ZoneId}"))
                throw new BadRequestException($"ZoneId: {request.Zone.ZoneId} already exist");

            await db.StringSetAsync($"zone:{request.Zone.ZoneId}", JsonSerializer.Serialize(request.Zone));

            var status = new EvacuationStatus
            {
                ZoneId = request.Zone.ZoneId,
                TotalEvacuated = 0,
                RemainingPeople = request.Zone.NumberOfPeople
            };
            await db.StringSetAsync($"status:{request.Zone.ZoneId}", JsonSerializer.Serialize(status));

            _logger.LogInformation($"Zone {request.Zone.ZoneId} added.");
            return request.Zone.ZoneId;
        }

        public async Task<string> Handle(AddVehicleCommand request, CancellationToken cancellationToken)
        {
            var db = _redis.GetDatabase();
            if (await db.KeyExistsAsync($"vehicle:{request.Vehicle.VehicleId}"))
                throw new BadRequestException($"VehicleId: {request.Vehicle.VehicleId} already exist");

            await db.StringSetAsync($"vehicle:{request.Vehicle.VehicleId}", JsonSerializer.Serialize(request.Vehicle));

            _logger.LogInformation($"Vehicle {request.Vehicle.VehicleId} added.");
            return request.Vehicle.VehicleId;
        }

        public async Task<List<Evacuation>> Handle(GeneratePlanCommand request, CancellationToken cancellationToken)
        {
            try
            {
                var db = _redis.GetDatabase();

                _logger.LogInformation("Generating evacuation plan...");
                var assignments = new List<Evacuation>();

                var server = _redis.GetServer(_redis.GetEndPoints().First());
                var zones = await GetListFromRedis<EvacuationZone>(db, server, "zone:*");
                var vehicles = await GetListFromRedis<Vehicle>(db, server, "vehicle:*");

                _logger.LogInformation($"Fetched {zones.Count} zones and {vehicles.Count} vehicles from Redis.");

                foreach (var v in vehicles)
                {
                    _logger.LogInformation($"Vehicle Check - ID: {v.VehicleId}, Available: {v.IsAvailable}, Speed: {v.Speed}");
                }

                var sortedZones = zones.OrderByDescending(z => z.UrgencyLevel).ToList();
                var availableVehicles = vehicles.Where(v => v.IsAvailable && v.Speed > 0).ToList();

                _logger.LogInformation($"Processing {sortedZones.Count} zones with {availableVehicles.Count} available vehicles (Speed > 0).");

                foreach (var zone in sortedZones)
                {
                    _logger.LogInformation($"Processing Zone: {zone.ZoneId}, People: {zone.NumberOfPeople}, Urgency: {zone.UrgencyLevel}");

                    if (!availableVehicles.Any())
                    {
                        _logger.LogWarning("No more available vehicles to assign.");
                        break;
                    }

                    GeoCoordinate zoneCoordinate = new GeoCoordinate(zone.LocationCoordinates.Latitude, zone.LocationCoordinates.Longitude);

                    var bestVehicleData = availableVehicles
                        .Select(i => new
                        {
                            Vehicle = i,
                            Distance = zoneCoordinate.GetDistanceTo(new GeoCoordinate(i.LocationCoordinates.Latitude, i.LocationCoordinates.Longitude)),
                            FitsCapacity = i.Capacity >= zone.NumberOfPeople
                        })
                        .OrderByDescending(x => x.FitsCapacity)
                        .ThenBy(x => x.Distance)
                        .FirstOrDefault();

                    if (bestVehicleData != null)
                    {
                        var vehicle = bestVehicleData.Vehicle;

                        _logger.LogInformation($"Selected Vehicle: {vehicle.VehicleId} for Zone: {zone.ZoneId}. Distance: {bestVehicleData.Distance:F2}m, Capacity: {vehicle.Capacity}");

                        vehicle.IsAvailable = false;
                        await db.StringSetAsync($"vehicle:{vehicle.VehicleId}", JsonSerializer.Serialize(vehicle));

                        double travelTimeHours = bestVehicleData.Distance / vehicle.Speed;

                        var assignment = new Evacuation
                        {
                            ZoneId = zone.ZoneId,
                            VehicleId = vehicle.VehicleId,
                            ETA = DateTime.UtcNow.AddHours(travelTimeHours),
                            NumberOfPeople = Math.Min(vehicle.Capacity, zone.NumberOfPeople)
                        };

                        assignments.Add(assignment);
                        availableVehicles.Remove(vehicle);
                    }
                    else
                    {
                        _logger.LogWarning($"No suitable vehicle found for Zone: {zone.ZoneId} among {availableVehicles.Count} available vehicles.");
                    }
                }
                return assignments;
            }
            catch (Exception ex)
            {
                throw new InternalServerError(ex.Message);
            }


        }

        private async Task<List<T>> GetListFromRedis<T>(IDatabase db, IServer server, string pattern)
        {
            var keys = server.Keys(pattern: pattern).ToArray();
            var list = new List<T>();
            if (keys.Length > 0)
            {
                var values = await db.StringGetAsync(keys);
                foreach (var val in values)
                {
                    if (val.HasValue) list.Add(JsonSerializer.Deserialize<T>(val!)!);
                }
            }
            return list;
        }

        public async Task<bool> Handle(UpdateEvacuationCommand request, CancellationToken cancellationToken)
        {
            var db = _redis.GetDatabase();

            var vehicleLockKey = $"lock:vehicle:{request.VehicleId}";
            var zoneLockKey = $"lock:zone:{request.ZoneId}";
            var token = Guid.NewGuid().ToString();

            if (!await db.LockTakeAsync(vehicleLockKey, token, TimeSpan.FromSeconds(5)))
                throw new InvalidOperationException($"Vehicle {request.VehicleId} is currently busy. Please try again.");

            try
            {
                if (!await db.LockTakeAsync(zoneLockKey, token, TimeSpan.FromSeconds(5)))
                    throw new InvalidOperationException($"Zone {request.ZoneId} is currently being updated. Please try again.");

                try
                {
                    var vehicleKey = $"vehicle:{request.VehicleId}";
                    var vehicleData = await db.StringGetAsync(vehicleKey);
                    if (vehicleData.IsNullOrEmpty) throw new BadRequestException($"VehicleId: {request.VehicleId} not found");

                    var vehicle = JsonSerializer.Deserialize<Vehicle>(vehicleData!)!;

                    if (vehicle.IsAvailable)
                        throw new BadRequestException($"Vehicle {request.VehicleId} is not currently on a mission.");

                    if (request.EvacuatedCount > vehicle.Capacity)
                        throw new BadRequestException($"Evacuated count ({request.EvacuatedCount}) exceeds vehicle capacity ({vehicle.Capacity})");

                    var statusKey = $"status:{request.ZoneId}";
                    var statusData = await db.StringGetAsync(statusKey);
                    if (statusData.IsNullOrEmpty) throw new BadRequestException($"ZoneId: {request.ZoneId} not found");

                    var status = JsonSerializer.Deserialize<EvacuationStatus>(statusData!)!;
                    status.TotalEvacuated += request.EvacuatedCount;
                    status.RemainingPeople = Math.Max(0, status.RemainingPeople - request.EvacuatedCount);
                    status.LastVehicleUsed = request.VehicleId;

                    if (status.RemainingPeople == 0)
                    {
                        vehicle.IsAvailable = true;
                        await db.StringSetAsync(vehicleKey, JsonSerializer.Serialize(vehicle));
                    }

                    await db.StringSetAsync(statusKey, JsonSerializer.Serialize(status));
                    return true;
                }
                finally
                {
                    await db.LockReleaseAsync(zoneLockKey, token);
                }
            }
            finally
            {
                await db.LockReleaseAsync(vehicleLockKey, token);
            }
        }

        public async Task<bool> Handle(ClearEvacuationsCommand request, CancellationToken cancellationToken)
        {
            var server = _redis.GetServer(_redis.GetEndPoints().First());
            await server.FlushDatabaseAsync();

            return true;
        }

        public async Task<List<EvacuationStatus>> Handle(GetEvacuationStatusQuery request, CancellationToken cancellationToken)
        {
            var db = _redis.GetDatabase();
            var server = _redis.GetServer(_redis.GetEndPoints().First());
            var statuses = await GetListFromRedis<EvacuationStatus>(db, server, "status:*");
            return statuses;
        }
    }
}
