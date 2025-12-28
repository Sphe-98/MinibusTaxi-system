using MinibusTaxiSystem.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Data.Entity;

namespace MinibusTaxiSystem.Controllers
{
    [Authorize(Roles = "Owner")]
    public class OwnerController : Controller
    {
        private ApplicationDbContext db = new ApplicationDbContext();

        // GET: Owner
        public ActionResult Index()
        {
            var user = db.Users.FirstOrDefault(u => u.UserName == User.Identity.Name);
            var owner = db.Owners.FirstOrDefault(o => o.UserId == user.Id);

            if (owner != null)
            {
                // Get basic taxi information
                var ownedTaxis = db.Taxis
                    .Where(t => t.OwnerId == owner.OwnerId)
                    .Include(t => t.Driver)
                    .ToList();

                // Get trip requests for this owner's taxis WITH TripCharges included
                var taxiIds = ownedTaxis.Select(t => t.TaxiId).ToList();
                var recentTrips = db.TripRequests
                    .Where(t => taxiIds.Contains(t.TaxiId.Value))
                    .Include(t => t.TripCharges) // Eager load TripCharges
                    .OrderByDescending(t => t.CreatedDate)
                    .Take(5)
                    .ToList();

                // Ensure TripCharges is never null
                foreach (var trip in recentTrips)
                {
                    trip.TripCharges = trip.TripCharges ?? new List<TripCharge>();
                }

                // Calculate earnings
                var allTripIdsForOwner = db.TripRequests
                    .Where(t => taxiIds.Contains(t.TaxiId.Value))
                    .Select(t => t.TripRequestId)
                    .ToList();

                var totalEarnings = db.TripCharges
                    .Where(tc => allTripIdsForOwner.Contains(tc.TripRequestId) && tc.Status == "Accepted")
                    .Sum(tc => (decimal?)tc.Amount) ?? 0;

                var pendingEarnings = db.TripCharges
                    .Where(tc => allTripIdsForOwner.Contains(tc.TripRequestId) &&
                               (tc.Status == "Pending" || tc.Status == "AdminPending" || tc.Status == "CustomerPending"))
                    .Sum(tc => (decimal?)tc.Amount) ?? 0;

                var dashboard = new OwnerDashboardViewModel
                {
                    Owner = owner,
                    OwnedTaxis = ownedTaxis,
                    TotalTaxis = ownedTaxis.Count,
                    ActiveTaxis = ownedTaxis.Count(t => t.IsAvailable),
                    InactiveTaxis = ownedTaxis.Count(t => !t.IsAvailable),
                    TotalEarnings = totalEarnings,
                    PendingEarnings = pendingEarnings,
                    TotalTrips = db.TripRequests.Count(t => taxiIds.Contains(t.TaxiId.Value)),
                    CompletedTrips = db.TripRequests.Count(t => taxiIds.Contains(t.TaxiId.Value) && t.Status == "Completed"),
                    RecentTrips = recentTrips,
                    AssignedDrivers = db.Drivers
                        .Where(d => d.Taxis.Any(t => t.OwnerId == owner.OwnerId))
                        .Distinct()
                        .ToList()
                };

                // New statistics for charge management
                var pendingTripRequestsCount = db.TripRequests
                    .Count(t => t.Taxi.OwnerId == owner.OwnerId && t.Status == "Pending");

                var chargesUnderReviewCount = db.TripCharges
                    .Count(tc => tc.CreatedById == owner.OwnerId && tc.CreatedBy == "Owner" &&
                                (tc.Status == "AdminPending" || tc.Status == "CustomerPending"));

                ViewBag.PendingTripRequests = pendingTripRequestsCount;
                ViewBag.ChargesUnderReview = chargesUnderReviewCount;

                return View(dashboard);
            }

            return RedirectToAction("Error", "Home");
        }
        [Authorize(Roles = "Owner")]
        public ActionResult TripRequests()
        {
            var user = db.Users.FirstOrDefault(u => u.UserName == User.Identity.Name);
            var owner = db.Owners.FirstOrDefault(o => o.UserId == user.Id);

            if (owner != null)
            {
                var tripRequests = db.TripRequests
                    .Include(t => t.Taxi)
                    .Include(t => t.TripCharges)
                    .Where(t => t.Taxi.OwnerId == owner.OwnerId)
                    .OrderByDescending(t => t.CreatedDate)
                    .ToList();

                // Ensure TripCharges is never null
                foreach (var trip in tripRequests)
                {
                    trip.TripCharges = trip.TripCharges ?? new List<TripCharge>();
                }

                return View(tripRequests);
            }

            return RedirectToAction("Error", "Home");
        }
    }
}