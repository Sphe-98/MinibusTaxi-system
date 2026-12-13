using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.EntityFramework;
using MinibusTaxiSystem.Models;
using System;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace MinibusTaxiSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class DriversController : Controller
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // GET: Drivers (Admin view - list all drivers)
        public ActionResult Index()
        {
            var drivers = db.Drivers.ToList();
            return View(drivers);
        }

        // GET: Drivers/Create (Admin creates new drivers)
        public ActionResult Create()
        {
            return View();
        }

        // POST: Drivers/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "DriverId,FullName,LicenseNumber,Phone,Email")] Driver driver, HttpPostedFileBase driverPicture)
        {
            if (ModelState.IsValid)
            {
                if (driverPicture != null && driverPicture.ContentLength > 0)
                {
                    string[] allowedExtensions = { ".jpg", ".jpeg", ".png", ".gif" };
                    string fileExtension = Path.GetExtension(driverPicture.FileName)?.ToLower();

                    if (!allowedExtensions.Contains(fileExtension))
                    {
                        ModelState.AddModelError("", "Only image files (JPG, JPEG, PNG, GIF) are allowed.");
                        return View(driver);
                    }

                    if (driverPicture.ContentLength > 5 * 1024 * 1024)
                    {
                        ModelState.AddModelError("", "Driver picture must be less than 5MB.");
                        return View(driver);
                    }

                    string folderPath = Server.MapPath("~/Content/DriverImages/");
                    Directory.CreateDirectory(folderPath);

                    string fileName = Guid.NewGuid() + fileExtension;
                    driverPicture.SaveAs(Path.Combine(folderPath, fileName));
                    driver.DriverPicture = fileName;
                }

                var nameParts = (driver.FullName ?? string.Empty).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                var userManager = new UserManager<ApplicationUser>(new UserStore<ApplicationUser>(db));
                var user = new ApplicationUser
                {
                    UserName = driver.Email,
                    Email = driver.Email,
                    FirstName = nameParts.Length > 0 ? nameParts[0] : "Driver",
                    LastName = nameParts.Length > 1 ? string.Join(" ", nameParts.Skip(1)) : "User",
                    Phone = driver.Phone
                };

                var result = userManager.Create(user, "Driver@123");
                if (result.Succeeded)
                {
                    userManager.AddToRole(user.Id, "Driver");
                    driver.UserId = user.Id;
                }

                db.Drivers.Add(driver);
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            return View(driver);
        }

        public ActionResult Edit(int id)
        {
            var driver = db.Drivers.Find(id);
            if (driver == null)
            {
                return HttpNotFound();
            }
            return View(driver);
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
