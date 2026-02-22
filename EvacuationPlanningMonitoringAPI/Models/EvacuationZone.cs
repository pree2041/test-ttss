namespace EvacuationPlanningMonitoringAPI.Models
{
    public class EvacuationZone
    {
        public string ZoneId { get; set; } = string.Empty;
        public Location LocationCoordinates { get; set; } = new Location();
        public int NumberOfPeople { get; set; }
        public int UrgencyLevel { get; set; } 
    }
   
}