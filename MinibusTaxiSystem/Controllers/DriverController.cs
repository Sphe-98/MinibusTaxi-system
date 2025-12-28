using MinibusTaxiSystem.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Data.Entity;

namespace MinibusTaxiSystem.Controllers
{
    [Authorize(Roles = "Driver")]
    public class DriverController : Controller
    {
        private ApplicationDbContext db = new ApplicationDbContext();

        // GET: Driver
        public ActionResult Index()
        {
            var user = db.Users.FirstOrDefault(u => u.UserName == User.Identity.Name);
            var driver = db.Drivers.FirstOrDefault(d => d.UserId == user.Id);

            if (driver != null)
            {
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
                        .Where(t => t.DriverId == driver.DriverId && t.Status == "Completed")
                        .Count(),
                    PendingRequests = db.TripRequests
                        .Where(t => t.DriverId == driver.DriverId &&
                                   (t.Status == "Assigned" || t.Status == "AssignedToDriver"))
                        .Count(),
                    TotalEarnings = db.TripCharges
                        .Where(tc => tc.TripRequest.DriverId == driver.DriverId && tc.Status == "Accepted")
                        .Sum(tc => (int?)tc.Amount) ?? 0,
                    CurrentBalance = db.TripCharges
                        .Where(tc => tc.TripRequest.DriverId == driver.DriverId && tc.Status == "Accepted")
                        .Sum(tc => (decimal?)tc.Amount) ?? 0
                };

                return View(driverDashboard);
            }

            return View("Error");
        }

        [HttpPost]
        [Authorize(Roles = "Driver")]
        public ActionResult AcceptTrip(int id)
        {
            var tripRequest = db.TripRequests.Find(id);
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
        [Authorize(Roles = "Driver")]
        public ActionResult RejectTrip(int id, string rejectionReason)
        {
            var tripRequest = db.TripRequests.Find(id);
            if (tripRequest != null && tripRequest.Status == "AssignedToDriver")
            {
                tripRequest.Status = "RejectedByDriver";
                tripRequest.RejectionReason = rejectionReason;
                tripRequest.ResponseDate = DateTime.Now;

                // Mark taxi as available again
                if (tripRequest.TaxiId.HasValue)
                {
                    var taxi = db.Taxis.Find(tripRequest.TaxiId.Value);
                    if (taxi != null)
                    {
                        taxi.IsAvailable = true;
                    }
                }

                // Reset trip status so admin can reassign
                tripRequest.Status = "ReadyForDriver";
                tripRequest.DriverId = null;

                db.SaveChanges();

                TempData["SuccessMessage"] = "Trip rejected. Admin will assign to another driver.";
            }

            return RedirectToAction("DriverTrips");
        }
        [Authorize(Roles = "Driver")]
        public ActionResult DriverTrips()
        {
            var user = db.Users.FirstOrDefault(u => u.UserName == User.Identity.Name);
            var driver = db.Drivers.FirstOrDefault(d => d.UserId == user.Id);

            if (driver != null)
            {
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

            return View(new List<TripRequest>());
        }
        [HttpPost]
        [Authorize(Roles = "Driver")]
        public ActionResult CompleteTrip(int id)
        {
            var tripRequest = db.TripRequests.Find(id);
            if (tripRequest != null && tripRequest.Status == "InProgress")
            {
                tripRequest.Status = "Completed";
                tripRequest.ResponseDate = DateTime.Now;

                // Mark taxi as available again
                if (tripRequest.TaxiId.HasValue)
                {
                    var taxi = db.Taxis.Find(tripRequest.TaxiId.Value);
                    if (taxi != null)
                    {
                        taxi.IsAvailable = true;
                    }
                }

                // Mark driver as available again
                var driver = db.Drivers.Find(tripRequest.DriverId);
                if (driver != null)
                {
                    driver.IsAvailable = true;
                }

                db.SaveChanges();

                TempData["SuccessMessage"] = "Trip completed successfully! Taxi is now available for new bookings.";
            }

            return RedirectToAction("DriverTrips");
        }
        [HttpPost]
        [Authorize(Roles = "Driver")]
        public ActionResult StartTrip(int id)
        {
            var tripRequest = db.TripRequests.Find(id);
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
    }
}