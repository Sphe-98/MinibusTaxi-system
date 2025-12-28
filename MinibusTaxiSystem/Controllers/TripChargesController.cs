using MinibusTaxiSystem.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Data.Entity;

namespace MinibusTaxiSystem.Controllers
{
    public class TripChargesController : Controller
    {
        private ApplicationDbContext db = new ApplicationDbContext();

        // Owner creates charges for their taxis
        [Authorize(Roles = "Owner")]
        public ActionResult CreateCharge(int tripRequestId)
        {
            var user = db.Users.FirstOrDefault(u => u.UserName == User.Identity.Name);
            var owner = db.Owners.FirstOrDefault(o => o.UserId == user.Id);

            if (owner == null)
            {
                return HttpNotFound();
            }

            var tripRequest = db.TripRequests
                .Include(t => t.Taxi)
                .FirstOrDefault(t => t.TripRequestId == tripRequestId && t.Taxi.OwnerId == owner.OwnerId);

            if (tripRequest == null || tripRequest.Status != "Pending")
            {
                return HttpNotFound();
            }

            var charge = new TripCharge
            {
                TripRequestId = tripRequestId,
                CreatedBy = "Owner",
                CreatedById = owner.OwnerId
            };

            ViewBag.TripRequest = tripRequest;
            return View(charge);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Owner")]
        public ActionResult CreateCharge(TripCharge tripCharge)
        {
            if (ModelState.IsValid)
            {
                var user = db.Users.FirstOrDefault(u => u.UserName == User.Identity.Name);
                var owner = db.Owners.FirstOrDefault(o => o.UserId == user.Id);

                if (owner == null)
                {
                    return HttpNotFound();
                }

                // Verify the trip request belongs to this owner
                var tripRequest = db.TripRequests
                    .Include(t => t.Taxi)
                    .FirstOrDefault(t => t.TripRequestId == tripCharge.TripRequestId && t.Taxi.OwnerId == owner.OwnerId);

                if (tripRequest == null)
                {
                    ModelState.AddModelError("", "You can only create charges for your own taxis.");
                    ViewBag.TripRequest = tripRequest;
                    return View(tripCharge);
                }

                tripCharge.Status = "AdminPending";
                tripCharge.CreatedBy = "Owner";
                tripCharge.CreatedById = owner.OwnerId;
                tripCharge.ChargedDate = DateTime.Now;

                db.TripCharges.Add(tripCharge);

                // Update trip request status
                tripRequest.Status = "ChargedByOwner";

                db.SaveChanges();

                TempData["SuccessMessage"] = "Charge submitted successfully! Waiting for admin approval.";
                return RedirectToAction("Index", "Owner");
            }

            var tripReq = db.TripRequests.Find(tripCharge.TripRequestId);
            ViewBag.TripRequest = tripReq;
            return View(tripCharge);
        }

        // Admin reviews owner-submitted charges
        [Authorize(Roles = "Admin")]
        public ActionResult ReviewCharges()
        {
            var pendingCharges = db.TripCharges
                .Include(tc => tc.TripRequest)
                .Include(tc => tc.TripRequest.Taxi)
                .Include(tc => tc.TripRequest.Taxi.Owner)
                .Where(tc => tc.Status == "AdminPending")
                .OrderBy(tc => tc.ChargedDate)
                .ToList();

            return View(pendingCharges);
        }

        [Authorize(Roles = "Admin")]
        public ActionResult AdminReviewCharge(int id)
        {
            var charge = db.TripCharges
                .Include(tc => tc.TripRequest)
                .Include(tc => tc.TripRequest.Taxi)
                .Include(tc => tc.TripRequest.Taxi.Owner)
                .FirstOrDefault(tc => tc.TripChargeId == id);

            if (charge == null)
            {
                return HttpNotFound();
            }

            return View(charge);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public ActionResult ApproveCharge(int id)
        {
            var charge = db.TripCharges.Find(id);
            if (charge != null)
            {
                charge.Status = "CustomerPending";
                charge.AdminReviewedDate = DateTime.Now;
                charge.SentToCustomerDate = DateTime.Now;

                // Also update trip request status
                var tripRequest = db.TripRequests.Find(charge.TripRequestId);
                if (tripRequest != null)
                {
                    tripRequest.Status = "CustomerPending"; // Customer needs to review
                }

                db.SaveChanges();

                TempData["SuccessMessage"] = "Charge approved and sent to customer for review.";
            }
            return RedirectToAction("ReviewCharges");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public ActionResult RejectChargeByAdmin(int id, string rejectionReason)
        {
            var charge = db.TripCharges.Find(id);
            if (charge != null)
            {
                charge.Status = "Rejected";
                charge.RejectionReason = rejectionReason;
                charge.AdminReviewedDate = DateTime.Now;
                charge.ResponseDate = DateTime.Now;

                // Reset trip request status
                var tripRequest = db.TripRequests.Find(charge.TripRequestId);
                if (tripRequest != null)
                {
                    tripRequest.Status = "Pending";
                }

                db.SaveChanges();

                TempData["SuccessMessage"] = "Charge rejected and sent back to owner.";
            }

            return RedirectToAction("ReviewCharges");
        }

        // Customer views and responds to charges
        [AllowAnonymous]
        public ActionResult ReviewCharge(int id)
        {
            var tripCharge = db.TripCharges
                .Include(tc => tc.TripRequest)
                .Include(tc => tc.TripRequest.Taxi)
                .FirstOrDefault(tc => tc.TripChargeId == id);

            if (tripCharge == null || tripCharge.Status != "CustomerPending")
            {
                return HttpNotFound();
            }

            return View(tripCharge);
        }

        [HttpPost]
        [AllowAnonymous]
        public ActionResult AcceptCharge(int id)
        {
            var charge = db.TripCharges.Find(id);
            if (charge != null && charge.Status == "CustomerPending")
            {
                charge.Status = "Accepted";
                charge.ResponseDate = DateTime.Now;

                // Update trip request status to ReadyForDriver
                var tripRequest = db.TripRequests.Find(charge.TripRequestId);
                if (tripRequest != null)
                {
                    tripRequest.Status = "ReadyForDriver"; // Now ready for admin to assign to driver
                }

                db.SaveChanges();

                TempData["SuccessMessage"] = "Charge accepted! Your trip will be assigned to a driver soon.";
            }
            return RedirectToAction("ChargeAccepted");
        }

        [HttpPost]
        [AllowAnonymous]
        public ActionResult RejectCharge(int id, string rejectionReason)
        {
            var charge = db.TripCharges.Find(id);
            if (charge != null && charge.Status == "CustomerPending")
            {
                charge.Status = "Rejected";
                charge.RejectionReason = rejectionReason;
                charge.ResponseDate = DateTime.Now;

                // Reset trip request status
                var tripRequest = db.TripRequests.Find(charge.TripRequestId);
                if (tripRequest != null)
                {
                    tripRequest.Status = "Pending";
                }

                db.SaveChanges();
            }

            return RedirectToAction("ChargeRejected");
        }

        // Admin assigns trip to driver after customer accepts charges
        [Authorize(Roles = "Admin")]
        public ActionResult AssignTripToDriver(int tripRequestId)
        {
            var tripRequest = db.TripRequests
                .Include(t => t.TripCharges)
                .FirstOrDefault(t => t.TripRequestId == tripRequestId);

            if (tripRequest == null || tripRequest.Status != "ReadyForDriver")
            {
                return HttpNotFound();
            }

            // Verify there's an accepted charge
            var acceptedCharge = tripRequest.TripCharges.FirstOrDefault(tc => tc.Status == "Accepted");
            if (acceptedCharge == null)
            {
                TempData["ErrorMessage"] = "No accepted charge found for this trip.";
                return RedirectToAction("Index", "Admin");
            }

            ViewBag.DriverId = new SelectList(db.Drivers.Where(d => d.IsActive), "DriverId", "FullName");
            ViewBag.TaxiId = new SelectList(db.Taxis.Where(t => t.IsAvailable), "TaxiId", "RegistrationNumber");

            return View(tripRequest);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public ActionResult AssignTripToDriver(int tripRequestId, int driverId, int taxiId)
        {
            var tripRequest = db.TripRequests.Find(tripRequestId);
            if (tripRequest != null && tripRequest.Status == "ReadyForDriver")
            {
                tripRequest.DriverId = driverId;
                tripRequest.TaxiId = taxiId;
                tripRequest.Status = "Assigned";
                tripRequest.AssignedDate = DateTime.Now;

                // Mark taxi as unavailable
                var taxi = db.Taxis.Find(taxiId);
                if (taxi != null)
                {
                    taxi.IsAvailable = false;
                }

                db.SaveChanges();

                TempData["SuccessMessage"] = "Trip assigned to driver successfully!";
            }

            return RedirectToAction("Index", "Admin");
        }

        [AllowAnonymous]
        public ActionResult ChargeAccepted()
        {
            return View();
        }

        [AllowAnonymous]
        public ActionResult ChargeRejected()
        {
            return View();
        }

        // Owner can view their charge history
        [Authorize(Roles = "Owner")]
        public ActionResult OwnerChargeHistory()
        {
            var user = db.Users.FirstOrDefault(u => u.UserName == User.Identity.Name);
            var owner = db.Owners.FirstOrDefault(o => o.UserId == user.Id);

            if (owner == null)
            {
                return HttpNotFound();
            }

            var charges = db.TripCharges
                .Include(tc => tc.TripRequest)
                .Include(tc => tc.TripRequest.Taxi)
                .Where(tc => tc.CreatedById == owner.OwnerId && tc.CreatedBy == "Owner")
                .OrderByDescending(tc => tc.ChargedDate)
                .ToList();

            return View(charges);
        }

        // Admin can view all charges
        [Authorize(Roles = "Admin")]
        public ActionResult AllCharges()
        {
            var charges = db.TripCharges
                .Include(tc => tc.TripRequest)
                .Include(tc => tc.TripRequest.Taxi)
                .Include(tc => tc.TripRequest.Taxi.Owner)
                .OrderByDescending(tc => tc.ChargedDate)
                .ToList();

            return View(charges);
        }
        [Authorize(Roles = "Admin")]
        public ActionResult AssignToDriver(int tripRequestId)
        {
            var tripRequest = db.TripRequests
                .Include(t => t.TripCharges)
                .Include(t => t.Taxi)
                .FirstOrDefault(t => t.TripRequestId == tripRequestId);

            if (tripRequest == null || tripRequest.Status != "ReadyForDriver")
            {
                TempData["ErrorMessage"] = "Trip not ready for driver assignment.";
                return RedirectToAction("Index", "Admin");
            }

            // Verify there's an accepted charge
            var acceptedCharge = tripRequest.TripCharges.FirstOrDefault(tc => tc.Status == "Accepted");
            if (acceptedCharge == null)
            {
                TempData["ErrorMessage"] = "No accepted charge found for this trip.";
                return RedirectToAction("Index", "Admin");
            }

            ViewBag.DriverId = new SelectList(db.Drivers.Where(d => d.IsActive), "DriverId", "FullName");
            ViewBag.TaxiId = new SelectList(db.Taxis.Where(t => t.IsAvailable), "TaxiId", "RegistrationNumber");

            return View(tripRequest);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public ActionResult AssignToDriver(int tripRequestId, int driverId, int taxiId)
        {
            var tripRequest = db.TripRequests.Find(tripRequestId);
            if (tripRequest != null && tripRequest.Status == "ReadyForDriver")
            {
                tripRequest.DriverId = driverId;
                tripRequest.TaxiId = taxiId;
                tripRequest.Status = "AssignedToDriver"; // New status for driver to accept/reject
                tripRequest.AssignedDate = DateTime.Now;

                // Mark taxi as unavailable
                var taxi = db.Taxis.Find(taxiId);
                if (taxi != null)
                {
                    taxi.IsAvailable = false;
                }

                db.SaveChanges();

                TempData["SuccessMessage"] = "Trip assigned to driver! Driver can now accept or reject the trip.";
            }

            return RedirectToAction("Index", "Admin");
        }
    }
}