using MinibusTaxiSystem.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Data.Entity;
using System.Net;
using System.IO;

namespace MinibusTaxiSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class TaxisController : Controller
    {
        private ApplicationDbContext db = new ApplicationDbContext();

        // GET: Taxis
        public ActionResult Index()
        {
            var taxis = db.Taxis.Include(t => t.Driver).Include(t => t.Owner);
            return View(taxis.ToList());
        }
        // GET: Taxis/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Taxi taxi = db.Taxis.Find(id);
            if (taxi == null)
            {
                return HttpNotFound();
            }
            return View(taxi);
        }

        // GET: Taxis/Create
        public ActionResult Create()
        {
            ViewBag.DriverId = new SelectList(db.Drivers.Where(d => d.IsActive), "DriverId", "FullName");
            ViewBag.OwnerId = new SelectList(db.Owners, "OwnerId", "FullName");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "TaxiId,RegistrationNumber,Make,Model,Year,Capacity,Color,DriverId,OwnerId,IsAvailable")] Taxi taxi,
     HttpPostedFileBase taxiPicture, HttpPostedFileBase driverPicture)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    // Handle taxi picture upload
                    if (taxiPicture != null && taxiPicture.ContentLength > 0)
                    {
                        // Validate file type
                        string[] allowedExtensions = { ".jpg", ".jpeg", ".png", ".gif" };
                        string fileExtension = Path.GetExtension(taxiPicture.FileName).ToLower();

                        if (!allowedExtensions.Contains(fileExtension))
                        {
                            ModelState.AddModelError("", "Only image files (JPG, JPEG, PNG, GIF) are allowed.");
                            ViewBag.DriverId = new SelectList(db.Drivers.Where(d => d.IsActive), "DriverId", "FullName");
                            ViewBag.OwnerId = new SelectList(db.Owners, "OwnerId", "FullName");
                            return View(taxi);
                        }

                        // Validate file size (5MB max)
                        if (taxiPicture.ContentLength > 5 * 1024 * 1024)
                        {
                            ModelState.AddModelError("", "File size must be less than 5MB.");
                            ViewBag.DriverId = new SelectList(db.Drivers.Where(d => d.IsActive), "DriverId", "FullName");
                            ViewBag.OwnerId = new SelectList(db.Owners, "OwnerId", "FullName");
                            return View(taxi);
                        }

                        string taxiImagesPath = Server.MapPath("~/Content/TaxiImages/");

                        // Create directory if it doesn't exist
                        if (!Directory.Exists(taxiImagesPath))
                        {
                            Directory.CreateDirectory(taxiImagesPath);
                        }

                        // Generate unique filename to prevent overwrites
                        string fileName = Guid.NewGuid().ToString() + fileExtension;
                        string path = Path.Combine(taxiImagesPath, fileName);
                        taxiPicture.SaveAs(path);
                        taxi.TaxiPicture = fileName;
                    }

                    // Handle driver picture upload
                    if (driverPicture != null && driverPicture.ContentLength > 0)
                    {
                        string[] allowedExtensions = { ".jpg", ".jpeg", ".png", ".gif" };
                        string fileExtension = Path.GetExtension(driverPicture.FileName).ToLower();

                        if (!allowedExtensions.Contains(fileExtension))
                        {
                            ModelState.AddModelError("", "Only image files (JPG, JPEG, PNG, GIF) are allowed for driver pictures.");
                            ViewBag.DriverId = new SelectList(db.Drivers.Where(d => d.IsActive), "DriverId", "FullName");
                            ViewBag.OwnerId = new SelectList(db.Owners, "OwnerId", "FullName");
                            return View(taxi);
                        }

                        if (driverPicture.ContentLength > 5 * 1024 * 1024)
                        {
                            ModelState.AddModelError("", "Driver picture must be less than 5MB.");
                            ViewBag.DriverId = new SelectList(db.Drivers.Where(d => d.IsActive), "DriverId", "FullName");
                            ViewBag.OwnerId = new SelectList(db.Owners, "OwnerId", "FullName");
                            return View(taxi);
                        }

                        string driverImagesPath = Server.MapPath("~/Content/DriverImages/");

                        if (!Directory.Exists(driverImagesPath))
                        {
                            Directory.CreateDirectory(driverImagesPath);
                        }

                        var driver = db.Drivers.Find(taxi.DriverId);
                        if (driver != null)
                        {
                            string fileName = Guid.NewGuid().ToString() + fileExtension;
                            string path = Path.Combine(driverImagesPath, fileName);
                            driverPicture.SaveAs(path);
                            driver.DriverPicture = fileName;
                            db.Entry(driver).State = EntityState.Modified;
                        }
                    }

                    db.Taxis.Add(taxi);
                    db.SaveChanges();
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "An error occurred while saving the taxi. Please try again.");
                    // Log the exception
                    System.Diagnostics.Debug.WriteLine($"Error saving taxi: {ex.Message}");
                }
            }

            ViewBag.DriverId = new SelectList(db.Drivers.Where(d => d.IsActive), "DriverId", "FullName");
            ViewBag.OwnerId = new SelectList(db.Owners, "OwnerId", "FullName");
            return View(taxi);
        }
        // GET: Taxis/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Taxi taxi = db.Taxis.Find(id);
            if (taxi == null)
            {
                return HttpNotFound();
            }
            ViewBag.DriverId = new SelectList(db.Drivers, "DriverId", "FullName", taxi.DriverId);
            ViewBag.OwnerId = new SelectList(db.Owners, "OwnerId", "FullName", taxi.OwnerId);
            return View(taxi);
        }

        // POST: Taxis/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "TaxiId,RegistrationNumber,Make,Model,Year,Capacity,Color,DriverId,OwnerId,TaxiPicture")] Taxi taxi, HttpPostedFileBase taxiPicture)
        {
            if (ModelState.IsValid)
            {
                if (taxiPicture != null && taxiPicture.ContentLength > 0)
                {
                    string fileName = System.IO.Path.GetFileName(taxiPicture.FileName);
                    string path = System.IO.Path.Combine(Server.MapPath("~/Content/TaxiImages/"), fileName);
                    taxiPicture.SaveAs(path);
                    taxi.TaxiPicture = fileName;
                }

                db.Entry(taxi).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            ViewBag.DriverId = new SelectList(db.Drivers, "DriverId", "FullName", taxi.DriverId);
            ViewBag.OwnerId = new SelectList(db.Owners, "OwnerId", "FullName", taxi.OwnerId);
            return View(taxi);
        }

        // GET: Taxis/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Taxi taxi = db.Taxis.Find(id);
            if (taxi == null)
            {
                return HttpNotFound();
            }
            return View(taxi);
        }

        // POST: Taxis/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            Taxi taxi = db.Taxis.Find(id);
            db.Taxis.Remove(taxi);
            db.SaveChanges();
            return RedirectToAction("Index");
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
    
