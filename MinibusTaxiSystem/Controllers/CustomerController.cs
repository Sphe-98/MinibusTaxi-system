using MinibusTaxiSystem.Models;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;

namespace MinibusTaxiSystem.Controllers
{
    [Authorize(Roles = "Customer")]
    public class CustomerController : Controller
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // GET: Customer
        public ActionResult Index()
        {
            var userEmail = User.Identity.Name;

            var recentTrip = db.TripRequests
                .Where(t => t.CustomerEmail == userEmail)
                .OrderByDescending(t => t.CreatedDate)
                .FirstOrDefault();

            var customerName = recentTrip?.CustomerName ?? "Customer";

            var customerDashboard = new CustomerDashboardViewModel
            {
                CustomerEmail = userEmail,
                CustomerName = customerName,
                RecentTrips = db.TripRequests
                    .Where(t => t.CustomerEmail == userEmail)
                    .OrderByDescending(t => t.CreatedDate)
                    .Take(5)
                    .Include(t => t.TripCharges)
                    .Include(t => t.Taxi)
                    .Include(t => t.Driver)
                    .ToList(),
                UpcomingTrips = db.TripRequests
                    .Where(t => t.CustomerEmail == userEmail &&
                               (t.Status == "Pending" || t.Status == "Assigned" || t.Status == "Accepted" || t.Status == "CustomerPending"))
                    .OrderBy(t => t.RequestedDate)
                    .Take(5)
                    .Include(t => t.Taxi)
                    .Include(t => t.Driver)
                    .ToList(),
                PendingCharges = db.TripCharges
                    .Where(tc => tc.TripRequest.CustomerEmail == userEmail &&
                                tc.Status == "CustomerPending")
                    .Include(tc => tc.TripRequest)
                    .ToList(),
                TotalTrips = db.TripRequests.Count(t => t.CustomerEmail == userEmail),
                CompletedTrips = db.TripRequests.Count(t => t.CustomerEmail == userEmail && t.Status == "Completed"),
                PendingTrips = db.TripRequests.Count(t => t.CustomerEmail == userEmail &&
                                                         (t.Status == "Pending" || t.Status == "Assigned" || t.Status == "Accepted" || t.Status == "CustomerPending")),
                TotalSpent = db.TripCharges
                    .Where(tc => tc.TripRequest.CustomerEmail == userEmail &&
                                tc.Status == "Accepted")
                    .Sum(tc => (decimal?)tc.Amount) ?? 0
            };

            return View(customerDashboard);
        }

        // Customer can view their trip history
        public ActionResult TripHistory()
        {
            var userEmail = User.Identity.Name;
            var trips = db.TripRequests
                .Where(t => t.CustomerEmail == userEmail)
                .OrderByDescending(t => t.CreatedDate)
                .Include(t => t.TripCharges)
                .Include(t => t.Taxi)
                .Include(t => t.Driver)
                .ToList();

            return View(trips);
        }

        // View trip details
        public ActionResult TripDetails(int id)
        {
            var userEmail = User.Identity.Name;
            var trip = db.TripRequests
                .Where(t => t.TripRequestId == id && t.CustomerEmail == userEmail)
                .Include(t => t.TripCharges)
                .Include(t => t.Taxi)
                .Include(t => t.Driver)
                .FirstOrDefault();

            if (trip == null)
            {
                return HttpNotFound();
            }

            return View(trip);
        }

        // View and manage pending charges awaiting customer approval
        public ActionResult PendingCharges()
        {
            var userEmail = User.Identity.Name;
            var pendingCharges = db.TripCharges
                .Where(tc => tc.TripRequest.CustomerEmail == userEmail &&
                            tc.Status == "CustomerPending")
                .Include(tc => tc.TripRequest)
                .Include(tc => tc.TripRequest.Taxi)
                .Include(tc => tc.TripRequest.Driver)
                .OrderByDescending(tc => tc.ChargedDate)
                .ToList();

            return View(pendingCharges);
        }

        // Book a new trip
        public ActionResult BookTrip()
        {
            return RedirectToAction("Create", "TripRequests");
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
