using MinibusTaxiSystem.Models;
using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;

namespace MinibusTaxiSystem.Controllers
{
    public class TripChargesController : Controller
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        private Owner GetCurrentOwner()
        {
            var user = db.Users.FirstOrDefault(u => u.UserName == User.Identity.Name);
            return user == null ? null : db.Owners.FirstOrDefault(o => o.UserId == user.Id);
        }

        // Owner creates charges for their taxis
        [Authorize(Roles = "Owner")]
        public ActionResult CreateCharge(int tripRequestId)
        {
            var owner = GetCurrentOwner();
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
                var owner = GetCurrentOwner();
                if (owner == null)
                {
                    return HttpNotFound();
                }

                var tripRequest = db.TripRequests
                    .Include(t => t.Taxi)
                    .FirstOrDefault(t => t.TripRequestId == tripCharge.TripRequestId && t.Taxi.OwnerId == owner.OwnerId);

                if (tripRequest == null)
                {
                    ModelState.AddModelError("", "You can only create charges for your own taxis.");
                    ViewBag.TripRequest = null;
                    return View(tripCharge);
                }

                tripCharge.Status = "AdminPending";
                tripCharge.CreatedBy = "Owner";
                tripCharge.CreatedById = owner.OwnerId;
                tripCharge.ChargedDate = DateTime.Now;

                db.TripCharges.Add(tripCharge);
                tripRequest.Status = "ChargedByOwner";
                db.SaveChanges();

                TempData["SuccessMessage"] = "Charge submitted successfully! Waiting for admin approval.";
                return RedirectToAction("Index", "Owner");
            }

            ViewBag.TripRequest = db.TripRequests.Find(tripCharge.TripRequestId);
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

                var tripRequest = db.TripRequests.Find(charge.TripRequestId);
                if (tripRequest != null)
                {
                    tripRequest.Status = "CustomerPending";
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
        [ValidateAntiForgeryToken]
        [AllowAnonymous]
        public ActionResult AcceptCharge(int id)
        {
            var charge = db.TripCharges.Find(id);
            if (charge != null && charge.Status == "CustomerPending")
            {
                charge.Status = "Accepted";
                charge.ResponseDate = DateTime.Now;

                var tripRequest = db.TripRequests.Find(charge.TripRequestId);
                if (tripRequest != null)
                {
                    tripRequest.Status = "ReadyForDriver";
                }

                db.SaveChanges();

                TempData["SuccessMessage"] = "Charge accepted! Your trip will be assigned to a driver soon.";
            }
            return RedirectToAction("ChargeAccepted");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AllowAnonymous]
        public ActionResult RejectCharge(int id, string rejectionReason)
        {
            var charge = db.TripCharges.Find(id);
            if (charge != null && charge.Status == "CustomerPending")
            {
                charge.Status = "Rejected";
                charge.RejectionReason = rejectionReason;
                charge.ResponseDate = DateTime.Now;

                var tripRequest = db.TripRequests.Find(charge.TripRequestId);
                if (tripRequest != null)
                {
                    tripRequest.Status = "Pending";
                }

                db.SaveChanges();
            }

            return RedirectToAction("ChargeRejected");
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
            var owner = GetCurrentOwner();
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