using Microsoft.AspNet.Identity.EntityFramework;
using Microsoft.AspNet.Identity;
using MinibusTaxiSystem.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Data.Entity;

namespace MinibusTaxiSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class DriversController : Controller
    {
        private ApplicationDbContext db = new ApplicationDbContext();

        // GET: Drivers (Admin view - list all drivers)
        public ActionResult Index()
        {
            // Admin sees ALL drivers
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
                    string fileName = System.IO.Path.GetFileName(driverPicture.FileName);
                    string path = System.IO.Path.Combine(Server.MapPath("~/Content/DriverImages/"), fileName);
                    driverPicture.SaveAs(path);
                    driver.DriverPicture = fileName;
                }

                // Create user account for driver
                var userManager = new UserManager<ApplicationUser>(new UserStore<ApplicationUser>(db));
                var user = new ApplicationUser
                {
                    UserName = driver.Email,
                    Email = driver.Email,
                    FirstName = driver.FullName.Split(' ')[0],
                    LastName = driver.FullName.Split(' ').Length > 1 ? driver.FullName.Split(' ')[1] : "",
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

        // Other admin actions: Edit, Delete, Details, etc.
        public ActionResult Edit(int id)
        {
            var driver = db.Drivers.Find(id);
            if (driver == null)
            {
                return HttpNotFound();
            }
            return View(driver);
        }

        // ... other admin management methods
    }
}

    
