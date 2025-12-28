using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace MinibusTaxiSystem.Models
{
    public class CustomerDashboardViewModel
    {
            public List<TripRequest> RecentTrips { get; set; }
            public List<TripRequest> UpcomingTrips { get; set; }
            public List<TripCharge> PendingCharges { get; set; }
            public int TotalTrips { get; set; }
            public int CompletedTrips { get; set; }
            public int PendingTrips { get; set; }
            public decimal TotalSpent { get; set; }
            public string CustomerEmail { get; set; }
            public string CustomerName { get; set; }
        
    }
}