using MinibusTaxiSystem.Models;
using System;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;

namespace MinibusTaxiSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class TaxisController : Controller
    {
        private const int MaxImageBytes = 5 * 1024 * 1024;
        private static readonly string[] AllowedImageExtensions = { ".jpg", ".jpeg", ".png", ".gif" };
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        private void PopulateSelectLists(int? selectedDriverId = null, int? selectedOwnerId = null, bool activeDriversOnly = true)
        {
            var drivers = activeDriversOnly ? db.Drivers.Where(d => d.IsActive) : db.Drivers;
            ViewBag.DriverId = new SelectList(drivers, "DriverId", "FullName", selectedDriverId);
            ViewBag.OwnerId = new SelectList(db.Owners, "OwnerId", "FullName", selectedOwnerId);
        }

        private string SaveUploadedImage(HttpPostedFileBase file, string virtualFolder, string errorPrefix)
        {
            string fileExtension = Path.GetExtension(file.FileName)?.ToLower();
            if (!AllowedImageExtensions.Contains(fileExtension))
            {
                ModelState.AddModelError("", $"Only image files (JPG, JPEG, PNG, GIF) are allowed{(string.IsNullOrEmpty(errorPrefix) ? "" : " for " + errorPrefix)}.");
                return null;
            }

            if (file.ContentLength > MaxImageBytes)
            {
                ModelState.AddModelError("", $"{(string.IsNullOrEmpty(errorPrefix) ? "File size" : errorPrefix)} must be less than 5MB.");
                return null;
            }

            string folderPath = Server.MapPath(virtualFolder);
            Directory.CreateDirectory(folderPath);

            string fileName = Guid.NewGuid() + fileExtension;
            file.SaveAs(Path.Combine(folderPath, fileName));
            return fileName;
        }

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
            PopulateSelectLists();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(
            [Bind(Include = "TaxiId,RegistrationNumber,Make,Model,Year,Capacity,Color,DriverId,OwnerId,IsAvailable")] Taxi taxi,
            HttpPostedFileBase taxiPicture,
            HttpPostedFileBase driverPicture)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    if (taxiPicture != null && taxiPicture.ContentLength > 0)
                    {
                        var savedTaxiImage = SaveUploadedImage(taxiPicture, "~/Content/TaxiImages/", null);
                        if (savedTaxiImage == null)
                        {
                            PopulateSelectLists(taxi.DriverId, taxi.OwnerId);
                            return View(taxi);
                        }
                        taxi.TaxiPicture = savedTaxiImage;
                    }

                    if (driverPicture != null && driverPicture.ContentLength > 0)
                    {
                        var savedDriverImage = SaveUploadedImage(driverPicture, "~/Content/DriverImages/", "driver picture");
                        if (savedDriverImage == null)
                        {
                            PopulateSelectLists(taxi.DriverId, taxi.OwnerId);
                            return View(taxi);
                        }

                        var driver = db.Drivers.Find(taxi.DriverId);
                        if (driver != null)
                        {
                            driver.DriverPicture = savedDriverImage;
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
                    System.Diagnostics.Debug.WriteLine($"Error saving taxi: {ex.Message}");
                }
            }

            PopulateSelectLists(taxi.DriverId, taxi.OwnerId);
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
            PopulateSelectLists(taxi.DriverId, taxi.OwnerId, activeDriversOnly: false);
            return View(taxi);
        }

        // POST: Taxis/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(
            [Bind(Include = "TaxiId,RegistrationNumber,Make,Model,Year,Capacity,Color,DriverId,OwnerId,TaxiPicture,IsAvailable")] Taxi taxi,
            HttpPostedFileBase taxiPicture)
        {
            if (ModelState.IsValid)
            {
                if (taxiPicture != null && taxiPicture.ContentLength > 0)
                {
                    var savedImage = SaveUploadedImage(taxiPicture, "~/Content/TaxiImages/", null);
                    if (savedImage == null)
                    {
                        PopulateSelectLists(taxi.DriverId, taxi.OwnerId, activeDriversOnly: false);
                        return View(taxi);
                    }
                    taxi.TaxiPicture = savedImage;
                }

                db.Entry(taxi).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            PopulateSelectLists(taxi.DriverId, taxi.OwnerId, activeDriversOnly: false);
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
            if (taxi != null)
            {
                db.Taxis.Remove(taxi);
                db.SaveChanges();
            }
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
