using MinibusTaxiSystem.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;

namespace MinibusTaxiSystem.Controllers
{
    public class TripRequestsController : Controller
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        private void PopulateAvailableTaxis(object selectedTaxi = null)
        {
            ViewBag.TaxiId = new SelectList(db.Taxis.Where(t => t.IsAvailable), "TaxiId", "RegistrationNumber", selectedTaxi);
        }

        private void PopulateAssignmentLists()
        {
            ViewBag.DriverId = new SelectList(db.Drivers.Where(d => d.IsActive), "DriverId", "FullName");
            PopulateAvailableTaxis();
        }

        private void AssignTaxiAndDriver(TripRequest tripRequest, int driverId, int taxiId, string status)
        {
            tripRequest.DriverId = driverId;
            tripRequest.TaxiId = taxiId;
            tripRequest.Status = status;
            tripRequest.AssignedDate = DateTime.Now;

            var taxi = db.Taxis.Find(taxiId);
            if (taxi != null)
            {
                taxi.IsAvailable = false;
            }
        }

        // GET: TripRequests (Admin View)
        [Authorize(Roles = "Admin")]
        public ActionResult Index(string status = "")
        {
            IQueryable<TripRequest> tripRequests = db.TripRequests
                .Include(t => t.Taxi)
                .Include(t => t.Driver);

            if (!string.IsNullOrEmpty(status))
            {
                tripRequests = tripRequests.Where(t => t.Status == status);
            }

            return View(tripRequests.OrderByDescending(t => t.CreatedDate).ToList());
        }

        // GET: TripRequests/Create
        public ActionResult Create()
        {
            var user = db.Users.FirstOrDefault(u => u.UserName == User.Identity.Name);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var model = new TripRequest
            {
                CustomerName = $"{user.FirstName} {user.LastName}",
                CustomerEmail = user.Email,
                CustomerPhone = user.Phone
            };

            PopulateAvailableTaxis();
            return View(model);
        }

        // POST: TripRequests/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(TripRequest tripRequest)
        {
            if (ModelState.IsValid)
            {
                var user = db.Users.FirstOrDefault(u => u.UserName == User.Identity.Name);
                if (user == null)
                {
                    return RedirectToAction("Login", "Account");
                }

                if (tripRequest.CustomerEmail != user.Email)
                {
                    ModelState.AddModelError("", "You can only book trips with your registered email.");
                    PopulateAvailableTaxis(tripRequest.TaxiId);
                    return View(tripRequest);
                }

                tripRequest.Status = "Pending";
                tripRequest.CreatedDate = DateTime.Now;

                db.TripRequests.Add(tripRequest);
                db.SaveChanges();
                return RedirectToAction("Confirmation", new { id = tripRequest.TripRequestId });
            }

            PopulateAvailableTaxis(tripRequest.TaxiId);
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

            PopulateAssignmentLists();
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
                AssignTaxiAndDriver(tripRequest, driverId, taxiId, "Assigned");
                db.SaveChanges();
            }
            return RedirectToAction("Index");
        }

        // Driver actions
        [Authorize(Roles = "Driver")]
        public ActionResult DriverRequests()
        {
            var user = db.Users.FirstOrDefault(u => u.UserName == User.Identity.Name);
            var driver = user == null ? null : db.Drivers.FirstOrDefault(d => d.UserId == user.Id);

            if (driver != null)
            {
                var requests = db.TripRequests.Where(r => r.DriverId == driver.DriverId).ToList();
                return View(requests);
            }

            return View(new List<TripRequest>());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Driver")]
        public ActionResult AcceptRequest(int id)
        {
            var user = db.Users.FirstOrDefault(u => u.UserName == User.Identity.Name);
            var driver = user == null ? null : db.Drivers.FirstOrDefault(d => d.UserId == user.Id);
            var request = driver == null
                ? null
                : db.TripRequests.FirstOrDefault(r => r.TripRequestId == id && r.DriverId == driver.DriverId);

            if (request != null)
            {
                request.Status = "Accepted";
                request.ResponseDate = DateTime.Now;
                db.SaveChanges();
            }
            return RedirectToAction("DriverRequests");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Driver")]
        public ActionResult RejectRequest(int id, string rejectionReason)
        {
            var user = db.Users.FirstOrDefault(u => u.UserName == User.Identity.Name);
            var driver = user == null ? null : db.Drivers.FirstOrDefault(d => d.UserId == user.Id);
            var request = driver == null
                ? null
                : db.TripRequests.FirstOrDefault(r => r.TripRequestId == id && r.DriverId == driver.DriverId);

            if (request != null)
            {
                request.Status = "Rejected";
                request.RejectionReason = rejectionReason;
                request.ResponseDate = DateTime.Now;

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
                .Take(10)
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

            var acceptedCharge = tripRequest.TripCharges.FirstOrDefault(tc => tc.Status == "Accepted");
            if (acceptedCharge == null)
            {
                TempData["ErrorMessage"] = "No accepted charge found for this trip.";
                return RedirectToAction("Index", "Admin");
            }

            PopulateAssignmentLists();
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
                AssignTaxiAndDriver(tripRequest, driverId, taxiId, "AssignedToDriver");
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