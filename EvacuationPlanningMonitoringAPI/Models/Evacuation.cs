namespace EvacuationPlanningMonitoringAPI.Models
{
    public class Evacuation
    {
        public string ZoneId { get; set; } = string.Empty;
        public string VehicleId { get; set; } = string.Empty;
        public DateTime ETA { get; set; }
        public int NumberOfPeople { get; set; }
    }
}