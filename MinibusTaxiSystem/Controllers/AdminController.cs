using MinibusTaxiSystem.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace MinibusTaxiSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private ApplicationDbContext db = new ApplicationDbContext();

        // GET: Admin
        public ActionResult Index()
        {
            // Get the Customer role ID first
            var customerRole = db.Roles.FirstOrDefault(r => r.Name == "Customer");
            var customerRoleId = customerRole?.Id;

            var dashboardStats = new AdminDashboardViewModel
            {
                // Basic counts
                TotalTaxis = db.Taxis.Count(),
                TotalDrivers = db.Drivers.Count(d => d.IsActive),
                TotalOwners = db.Owners.Count(),

                // Add these new counts

                PendingChargesCount = db.TripCharges.Count(tc => tc.Status == "AdminPending"),
                ReadyForDriverTrips = db.TripRequests.Count(r => r.Status == "ReadyForDriver"),

                // Customer count (users with Customer role) - FIXED
                TotalCustomers = customerRoleId != null ?
                    db.Users.Count(u => u.Roles.Any(r => r.RoleId == customerRoleId)) : 0,

                // Trip statistics
                TotalTripRequests = db.TripRequests.Count(),
                PendingRequests = db.TripRequests.Count(r => r.Status == "Pending"),
                ActiveTrips = db.TripRequests.Count(r => r.Status == "Assigned" || r.Status == "Accepted"),
                CompletedTrips = db.TripRequests.Count(r => r.Status == "Completed"),

                // Revenue calculations
                TotalRevenue = db.TripCharges
                    .Where(tc => tc.Status == "Accepted")
                    .Sum(tc => (decimal?)tc.Amount) ?? 0,
                PendingRevenue = db.TripCharges
                    .Where(tc => tc.Status == "Pending")
                    .Sum(tc => (decimal?)tc.Amount) ?? 0,

                // Recent data for dashboard
                RecentTripRequests = db.TripRequests
                    .OrderByDescending(t => t.CreatedDate)
                    .Take(5)
                    .Include(t => t.Taxi)
                    .Include(t => t.Driver)
                    .ToList(),

                RecentRegistrations = db.Users
                    .OrderByDescending(u => u.Id)
                    .Take(5)
                    .ToList(),

                RecentlyAddedTaxis = db.Taxis
                    .OrderByDescending(t => t.TaxiId)
                    .Take(5)
                    .Include(t => t.Driver)
                    .Include(t => t.Owner)
                    .ToList()
            };

            return View(dashboardStats);
        }
    }
}