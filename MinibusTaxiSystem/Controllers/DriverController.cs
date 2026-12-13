using MinibusTaxiSystem.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;

namespace MinibusTaxiSystem.Controllers
{
    [Authorize(Roles = "Driver")]
    public class DriverController : Controller
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        private Driver GetCurrentDriver()
        {
            var user = db.Users.FirstOrDefault(u => u.UserName == User.Identity.Name);
            return user == null ? null : db.Drivers.FirstOrDefault(d => d.UserId == user.Id);
        }

        private void MarkTaxiAvailable(int? taxiId)
        {
            if (!taxiId.HasValue)
            {
                return;
            }

            var taxi = db.Taxis.Find(taxiId.Value);
            if (taxi != null)
            {
                taxi.IsAvailable = true;
            }
        }

        // GET: Driver
        public ActionResult Index()
        {
            var driver = GetCurrentDriver();
            if (driver == null)
            {
                return View("Error");
            }

            var driverDashboard = new DriverDashboardViewModel
            {
                Driver = driver,
                AssignedTrips = db.TripRequests
                    .Where(t => t.DriverId == driver.DriverId &&
                               (t.Status == "Assigned" || t.Status == "Accepted" ||
                                t.Status == "AssignedToDriver" || t.Status == "AcceptedByDriver" ||
                                t.Status == "InProgress" || t.Status == "Completed"))
                    .Include(t => t.Taxi)
                    .Include(t => t.TripCharges)
                    .ToList(),
                CompletedTrips = db.TripRequests
                    .Count(t => t.DriverId == driver.DriverId && t.Status == "Completed"),
                PendingRequests = db.TripRequests
                    .Count(t => t.DriverId == driver.DriverId &&
                               (t.Status == "Assigned" || t.Status == "AssignedToDriver")),
                TotalEarnings = db.TripCharges
                    .Where(tc => tc.TripRequest.DriverId == driver.DriverId && tc.Status == "Accepted")
                    .Sum(tc => (int?)tc.Amount) ?? 0,
                CurrentBalance = db.TripCharges
                    .Where(tc => tc.TripRequest.DriverId == driver.DriverId && tc.Status == "Accepted")
                    .Sum(tc => (decimal?)tc.Amount) ?? 0
            };

            return View(driverDashboard);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AcceptTrip(int id)
        {
            var driver = GetCurrentDriver();
            var tripRequest = driver == null
                ? null
                : db.TripRequests.FirstOrDefault(t => t.TripRequestId == id && t.DriverId == driver.DriverId);

            if (tripRequest != null && tripRequest.Status == "AssignedToDriver")
            {
                tripRequest.Status = "AcceptedByDriver";
                tripRequest.ResponseDate = DateTime.Now;
                db.SaveChanges();

                TempData["SuccessMessage"] = "Trip accepted successfully!";
            }

            return RedirectToAction("DriverTrips");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RejectTrip(int id, string rejectionReason)
        {
            var driver = GetCurrentDriver();
            var tripRequest = driver == null
                ? null
                : db.TripRequests.FirstOrDefault(t => t.TripRequestId == id && t.DriverId == driver.DriverId);

            if (tripRequest != null && tripRequest.Status == "AssignedToDriver")
            {
                tripRequest.RejectionReason = rejectionReason;
                tripRequest.ResponseDate = DateTime.Now;

                MarkTaxiAvailable(tripRequest.TaxiId);

                // Reset trip status so admin can reassign to another driver
                tripRequest.Status = "ReadyForDriver";
                tripRequest.DriverId = null;

                db.SaveChanges();

                TempData["SuccessMessage"] = "Trip rejected. Admin will assign to another driver.";
            }

            return RedirectToAction("DriverTrips");
        }

        public ActionResult DriverTrips()
        {
            var driver = GetCurrentDriver();
            if (driver == null)
            {
                return View(new List<TripRequest>());
            }

            var assignedTrips = db.TripRequests
                .Where(t => t.DriverId == driver.DriverId &&
                           (t.Status == "AssignedToDriver" || t.Status == "AcceptedByDriver" ||
                            t.Status == "InProgress" || t.Status == "Completed"))
                .Include(t => t.Taxi)
                .Include(t => t.TripCharges)
                .OrderByDescending(t => t.AssignedDate)
                .ToList();

            return View(assignedTrips);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CompleteTrip(int id)
        {
            var driver = GetCurrentDriver();
            var tripRequest = driver == null
                ? null
                : db.TripRequests.FirstOrDefault(t => t.TripRequestId == id && t.DriverId == driver.DriverId);

            if (tripRequest != null && tripRequest.Status == "InProgress")
            {
                tripRequest.Status = "Completed";
                tripRequest.ResponseDate = DateTime.Now;

                MarkTaxiAvailable(tripRequest.TaxiId);
                driver.IsAvailable = true;

                db.SaveChanges();

                TempData["SuccessMessage"] = "Trip completed successfully! Taxi is now available for new bookings.";
            }

            return RedirectToAction("DriverTrips");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult StartTrip(int id)
        {
            var driver = GetCurrentDriver();
            var tripRequest = driver == null
                ? null
                : db.TripRequests.FirstOrDefault(t => t.TripRequestId == id && t.DriverId == driver.DriverId);

            if (tripRequest != null &&
                (tripRequest.Status == "AcceptedByDriver" || tripRequest.Status == "Accepted"))
            {
                tripRequest.Status = "InProgress";
                tripRequest.ResponseDate = DateTime.Now;
                db.SaveChanges();

                TempData["SuccessMessage"] = "Trip started! You can now complete it when you reach the destination.";
            }

            return RedirectToAction("DriverTrips");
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