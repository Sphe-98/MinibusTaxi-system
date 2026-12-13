using System.Collections.Generic;

namespace MinibusTaxiSystem.Models
{
    public class AdminDashboardViewModel
    {
        public int TotalTaxis { get; set; }
        public int TotalDrivers { get; set; }
        public int TotalOwners { get; set; }
        public int TotalCustomers { get; set; }
        public int TotalTripRequests { get; set; }
        public int PendingRequests { get; set; }
        public int ActiveTrips { get; set; }
        public int CompletedTrips { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal PendingRevenue { get; set; }
        public int PendingChargesCount { get; set; }
        public int ReadyForDriverTrips { get; set; }

        public List<TripRequest> RecentTripRequests { get; set; }
        public List<ApplicationUser> RecentRegistrations { get; set; }
        public List<Taxi> RecentlyAddedTaxis { get; set; }
    }
}
