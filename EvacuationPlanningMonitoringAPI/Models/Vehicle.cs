namespace EvacuationPlanningMonitoringAPI.Models
{
    public class Vehicle
    {
        public string VehicleId { get; set; } = string.Empty;
        public int Capacity { get; set; }
        public string Type { get; set; } = string.Empty;
        public Location LocationCoordinates { get; set; } = new Location();
        public double Speed { get; set; }
        public bool IsAvailable { get; set; } = true;
    }
}