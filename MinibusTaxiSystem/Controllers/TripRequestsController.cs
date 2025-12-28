using MinibusTaxiSystem.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using System.Data.Entity;

namespace MinibusTaxiSystem.Controllers
{
   
    public class TripRequestsController : Controller
    {
        private ApplicationDbContext db = new ApplicationDbContext();

        // GET: TripRequests/Create
        [Authorize(Roles = "Admin")]
        public ActionResult Index(string status = "")
        {
            IQueryable<TripRequest> tripRequests = db.TripRequests
                .Include(t => t.Taxi)
                .Include(t => t.Driver);

            // Filter by status if provided
            if (!string.IsNullOrEmpty(status))
            {
                tripRequests = tripRequests.Where(t => t.Status == status);
            }

            return View(tripRequests.ToList());
        }
        public ActionResult Create()
        {
            // Get current logged-in customer
            var user = db.Users.FirstOrDefault(u => u.UserName == User.Identity.Name);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            // Auto-fill the model with customer data
            var model = new TripRequest
            {
                CustomerName = $"{user.FirstName} {user.LastName}",
                CustomerEmail = user.Email,
                CustomerPhone = user.Phone
            };

            ViewBag.TaxiId = new SelectList(db.Taxis.Where(t => t.IsAvailable), "TaxiId", "RegistrationNumber");
            return View(model);
        }

        // POST: TripRequests/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(TripRequest tripRequest)
        {
            if (ModelState.IsValid)
            {
                // Ensure the booking is from the logged-in customer
                var user = db.Users.FirstOrDefault(u => u.UserName == User.Identity.Name);
                if (user == null)
                {
                    return RedirectToAction("Login", "Account");
                }

                // Verify customer details match logged-in user
                if (tripRequest.CustomerEmail != user.Email)
                {
                    ModelState.AddModelError("", "You can only book trips with your registered email.");
                    ViewBag.TaxiId = new SelectList(db.Taxis.Where(t => t.IsAvailable), "TaxiId", "RegistrationNumber");
                    return View(tripRequest);
                }

                tripRequest.Status = "Pending";
                tripRequest.CreatedDate = DateTime.Now;

                db.TripRequests.Add(tripRequest);
                db.SaveChanges();
                return RedirectToAction("Confirmation", new { id = tripRequest.TripRequestId });
            }

            ViewBag.TaxiId = new SelectList(db.Taxis.Where(t => t.IsAvailable), "TaxiId", "RegistrationNumber");
            return View(tripRequest);
        }

        // GET: TripRequests/Confirmation/5
        [AllowAnonymous]
        public ActionResult Confirmation(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            TripRequest tripRequest = db.TripRequests.Find(id);
            if (tripRequest == null)
            {
                return HttpNotFound();
            }
            return View(tripRequest);
        }

        // GET: TripRequests (Admin View)
        [Authorize(Roles = "Admin")]
        public ActionResult Index()
        {
            var tripRequests = db.TripRequests.Include(t => t.Taxi).Include(t => t.Driver);
            return View(tripRequests.ToList());
        }

        // GET: TripRequests/Assign/5
        [Authorize(Roles = "Admin")]
        public ActionResult Assign(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            TripRequest tripRequest = db.TripRequests.Find(id);
            if (tripRequest == null)
            {
                return HttpNotFound();
            }

            ViewBag.DriverId = new SelectList(db.Drivers.Where(d => d.IsActive), "DriverId", "FullName");
            ViewBag.TaxiId = new SelectList(db.Taxis.Where(t => t.IsAvailable), "TaxiId", "RegistrationNumber");
            return View(tripRequest);
        }

        // POST: TripRequests/Assign/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public ActionResult Assign(int id, int driverId, int taxiId)
        {
            TripRequest tripRequest = db.TripRequests.Find(id);
            if (tripRequest != null)
            {
                tripRequest.DriverId = driverId;
                tripRequest.TaxiId = taxiId;
                tripRequest.Status = "Assigned";
                tripRequest.AssignedDate = System.DateTime.Now;

                // Mark taxi as unavailable
                var taxi = db.Taxis.Find(taxiId);
                if (taxi != null)
                {
                    taxi.IsAvailable = false;
                }

                db.SaveChanges();
            }
            return RedirectToAction("Index");
        }

        // Driver actions
        [Authorize(Roles = "Driver")]
        public ActionResult DriverRequests()
        {
            var user = db.Users.FirstOrDefault(u => u.UserName == User.Identity.Name);
            var driver = db.Drivers.FirstOrDefault(d => d.UserId == user.Id);

            if (driver != null)
            {
                var requests = db.TripRequests.Where(r => r.DriverId == driver.DriverId);
                return View(requests.ToList());
            }

            return View();
        }

        [HttpPost]
        [Authorize(Roles = "Driver")]
        public ActionResult AcceptRequest(int id)
        {
            var request = db.TripRequests.Find(id);
            if (request != null)
            {
                request.Status = "Accepted";
                request.ResponseDate = System.DateTime.Now;
                db.SaveChanges();
            }
            return RedirectToAction("DriverRequests");
        }

        [HttpPost]
        [Authorize(Roles = "Driver")]
        public ActionResult RejectRequest(int id, string rejectionReason)
        {
            var request = db.TripRequests.Find(id);
            if (request != null)
            {
                request.Status = "Rejected";
                request.RejectionReason = rejectionReason;
                request.ResponseDate = System.DateTime.Now;

                // Mark taxi as available again
                if (request.TaxiId.HasValue)
                {
                    var taxi = db.Taxis.Find(request.TaxiId.Value);
                    if (taxi != null)
                    {
                        taxi.IsAvailable = true;
                    }
                }

                db.SaveChanges();
            }
            return RedirectToAction("DriverRequests");
        }
        // Add these methods to TripRequestsController.cs
        [HttpGet]
        [AllowAnonymous]
        public JsonResult GetTaxiDetails(int id)
        {
            var taxi = db.Taxis
                .Include(t => t.Driver)
                .Where(t => t.TaxiId == id && t.IsAvailable)
                .Select(t => new
                {
                    t.TaxiId,
                    t.RegistrationNumber,
                    t.Make,
                    t.Model,
                    t.Year,
                    t.Capacity,
                    t.Color,
                    t.TaxiPicture,
                    DriverName = t.Driver != null ? t.Driver.FullName : "Not assigned"
                })
                .FirstOrDefault();

            if (taxi == null)
            {
                return Json(null, JsonRequestBehavior.AllowGet);
            }

            return Json(taxi, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        [AllowAnonymous]
        public JsonResult GetAvailableTaxis()
        {
            var taxis = db.Taxis
                .Where(t => t.IsAvailable)
                .Select(t => new
                {
                    t.TaxiId,
                    t.RegistrationNumber,
                    t.Make,
                    t.Model,
                    t.Year,
                    t.Capacity,
                    t.Color,
                    t.TaxiPicture
                })
                .Take(10) // Limit to 10 taxis for performance
                .ToList();

            return Json(taxis, JsonRequestBehavior.AllowGet);
        }
        [Authorize(Roles = "Admin")]
        public ActionResult AssignDriver(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            TripRequest tripRequest = db.TripRequests
                .Include(t => t.TripCharges)
                .FirstOrDefault(t => t.TripRequestId == id);

            if (tripRequest == null || tripRequest.Status != "ReadyForDriver")
            {
                TempData["ErrorMessage"] = "Trip not ready for driver assignment or not found.";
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
        public ActionResult AssignDriver(int id, int driverId, int taxiId)
        {
            var tripRequest = db.TripRequests.Find(id);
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

                TempData["SuccessMessage"] = "Trip assigned to driver successfully! The driver can now accept or reject the trip.";
            }
            else
            {
                TempData["ErrorMessage"] = "Unable to assign driver. Trip may not be ready for assignment.";
            }

            return RedirectToAction("Index", "Admin");
        }
        [Authorize(Roles = "Admin")]
        public ActionResult ReadyForDriver()
        {
            var readyTrips = db.TripRequests
                .Where(t => t.Status == "ReadyForDriver")
                .Include(t => t.Taxi)
                .Include(t => t.TripCharges)
                .Include(t => t.Driver)
                .OrderBy(t => t.RequestedDate)
                .ToList();

            return View(readyTrips);
        }
    }
}