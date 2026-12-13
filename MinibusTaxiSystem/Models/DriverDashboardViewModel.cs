using System.Collections.Generic;

namespace MinibusTaxiSystem.Models
{
    public class DriverDashboardViewModel
    {
        public Driver Driver { get; set; }
        public List<TripRequest> AssignedTrips { get; set; }
        public int CompletedTrips { get; set; }
        public int PendingRequests { get; set; }
        public int TotalEarnings { get; set; }
        public decimal CurrentBalance { get; set; }
    }
}