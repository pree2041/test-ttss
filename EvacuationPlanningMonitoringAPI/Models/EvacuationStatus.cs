namespace EvacuationPlanningMonitoringAPI.Models
{
    public class EvacuationStatus
    {
        public string ZoneId { get; set; } = string.Empty;
        public int TotalEvacuated { get; set; }
        public int RemainingPeople { get; set; }
        public string? LastVehicleUsed { get; set; }
    }
}