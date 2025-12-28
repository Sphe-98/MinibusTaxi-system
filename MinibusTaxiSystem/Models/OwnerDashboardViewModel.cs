using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace MinibusTaxiSystem.Models
{
    public class OwnerDashboardViewModel
    {
            public Owner Owner { get; set; }
            public List<Taxi> OwnedTaxis { get; set; }
            public int TotalTaxis { get; set; }
            public int ActiveTaxis { get; set; }
            public int InactiveTaxis { get; set; }
            public decimal TotalEarnings { get; set; }
            public decimal PendingEarnings { get; set; }
            public int TotalTrips { get; set; }
            public int CompletedTrips { get; set; }
            public List<TripRequest> RecentTrips { get; set; }
            public List<Driver> AssignedDrivers { get; set; }
        
    }
}