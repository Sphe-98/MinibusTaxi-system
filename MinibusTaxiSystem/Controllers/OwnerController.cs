using MinibusTaxiSystem.Models;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;

namespace MinibusTaxiSystem.Controllers
{
    [Authorize(Roles = "Owner")]
    public class OwnerController : Controller
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        private Owner GetCurrentOwner()
        {
            var user = db.Users.FirstOrDefault(u => u.UserName == User.Identity.Name);
            return user == null ? null : db.Owners.FirstOrDefault(o => o.UserId == user.Id);
        }

        // GET: Owner
        public ActionResult Index()
        {
            var owner = GetCurrentOwner();
            if (owner == null)
            {
                return View("Error");
            }

            var ownedTaxis = db.Taxis
                .Where(t => t.OwnerId == owner.OwnerId)
                .Include(t => t.Driver)
                .ToList();

            var taxiIds = ownedTaxis.Select(t => t.TaxiId).ToList();
            var recentTrips = db.TripRequests
                .Where(t => t.TaxiId.HasValue && taxiIds.Contains(t.TaxiId.Value))
                .Include(t => t.TripCharges)
                .OrderByDescending(t => t.CreatedDate)
                .Take(5)
                .ToList();

            foreach (var trip in recentTrips)
            {
                trip.TripCharges = trip.TripCharges ?? new List<TripCharge>();
            }

            var allTripIdsForOwner = db.TripRequests
                .Where(t => t.TaxiId.HasValue && taxiIds.Contains(t.TaxiId.Value))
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
                TotalTrips = allTripIdsForOwner.Count,
                CompletedTrips = db.TripRequests.Count(t => t.TaxiId.HasValue && taxiIds.Contains(t.TaxiId.Value) && t.Status == "Completed"),
                RecentTrips = recentTrips,
                AssignedDrivers = db.Drivers
                    .Where(d => d.Taxis.Any(t => t.OwnerId == owner.OwnerId))
                    .Distinct()
                    .ToList()
            };

            ViewBag.PendingTripRequests = db.TripRequests
                .Count(t => t.Taxi.OwnerId == owner.OwnerId && t.Status == "Pending");

            ViewBag.ChargesUnderReview = db.TripCharges
                .Count(tc => tc.CreatedById == owner.OwnerId && tc.CreatedBy == "Owner" &&
                            (tc.Status == "AdminPending" || tc.Status == "CustomerPending"));

            return View(dashboard);
        }

        public ActionResult TripRequests()
        {
            var owner = GetCurrentOwner();
            if (owner == null)
            {
                return View("Error");
            }

            var tripRequests = db.TripRequests
                .Include(t => t.Taxi)
                .Include(t => t.TripCharges)
                .Where(t => t.Taxi.OwnerId == owner.OwnerId)
                .OrderByDescending(t => t.CreatedDate)
                .ToList();

            foreach (var trip in tripRequests)
            {
                trip.TripCharges = trip.TripCharges ?? new List<TripCharge>();
            }

            return View(tripRequests);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}