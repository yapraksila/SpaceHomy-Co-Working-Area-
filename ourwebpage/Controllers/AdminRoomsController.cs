using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using ourwebpage.Models;

namespace ourwebpage.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminRoomsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminRoomsController()
        {
            _context = new ApplicationDbContext();
        }

        public ActionResult Index()
        {
            var rooms = _context.Facilities
                .Include(f => f.FacilityImages)
                .Include(f => f.Amenities)
                .OrderBy(f => f.FacilityId)
                .ToList();

            return View(rooms);
        }

        public ActionResult Create()
        {
            ViewBag.AllAmenities = _context.FacilityAmenities.OrderBy(a => a.AmenityName).ToList();
            var model = new Facility
            {
                Currency = "TRY",
                Status = "available"
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Facility facility, int[] selectedAmenities, IEnumerable<HttpPostedFileBase> uploadedImages)
        {
            if (ModelState.IsValid)
            {
                facility.Currency = string.IsNullOrWhiteSpace(facility.Currency) ? "TRY" : facility.Currency.Trim();
                facility.Status = string.IsNullOrWhiteSpace(facility.Status) ? "available" : facility.Status.Trim();

                if (selectedAmenities != null && selectedAmenities.Length > 0)
                {
                    var amenities = _context.FacilityAmenities
                        .Where(a => selectedAmenities.Contains(a.AmenityId))
                        .ToList();

                    foreach (var amenity in amenities)
                    {
                        facility.Amenities.Add(amenity);
                    }
                }

                _context.Facilities.Add(facility);
                _context.SaveChanges();

                SaveUploadedImages(facility.FacilityId, uploadedImages);
                _context.SaveChanges();

                TempData["SuccessMessage"] = "Room created successfully.";
                return RedirectToAction("Index");
            }

            ViewBag.AllAmenities = _context.FacilityAmenities.OrderBy(a => a.AmenityName).ToList();
            return View(facility);
        }

        public ActionResult Edit(int? id)
        {
            if (!id.HasValue || id.Value <= 0)
            {
                return HttpNotFound();
            }

            var facility = _context.Facilities
                .Include(f => f.FacilityImages)
                .Include(f => f.Amenities)
                .FirstOrDefault(f => f.FacilityId == id.Value);

            if (facility == null)
            {
                return HttpNotFound();
            }

            ViewBag.AllAmenities = _context.FacilityAmenities.OrderBy(a => a.AmenityName).ToList();
            ViewBag.SelectedAmenityIds = facility.Amenities.Select(a => a.AmenityId).ToList();
            return View(facility);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(int FacilityId, Facility updatedFacility, int[] selectedAmenities, int[] deleteImageIds, IEnumerable<HttpPostedFileBase> uploadedImages)
        {
            var facility = _context.Facilities
                .Include(f => f.FacilityImages)
                .Include(f => f.Amenities)
                .FirstOrDefault(f => f.FacilityId == FacilityId);

            if (facility == null)
            {
                return HttpNotFound();
            }

            if (ModelState.IsValid)
            {
                facility.Name = updatedFacility.Name;
                facility.Type = updatedFacility.Type;
                facility.Capacity = updatedFacility.Capacity;
                facility.Price = updatedFacility.Price;
                facility.Currency = string.IsNullOrWhiteSpace(updatedFacility.Currency) ? "TRY" : updatedFacility.Currency.Trim();
                facility.Status = string.IsNullOrWhiteSpace(updatedFacility.Status) ? "available" : updatedFacility.Status.Trim();

                facility.Amenities.Clear();
                if (selectedAmenities != null && selectedAmenities.Length > 0)
                {
                    var amenities = _context.FacilityAmenities
                        .Where(a => selectedAmenities.Contains(a.AmenityId))
                        .ToList();

                    foreach (var amenity in amenities)
                    {
                        facility.Amenities.Add(amenity);
                    }
                }

                if (deleteImageIds != null && deleteImageIds.Length > 0)
                {
                    var imagesToDelete = facility.FacilityImages
                        .Where(img => deleteImageIds.Contains(img.ImageId))
                        .ToList();

                    foreach (var img in imagesToDelete)
                    {
                        DeletePhysicalImage(img.ImageUrl);
                        _context.FacilityImages.Remove(img);
                    }
                }

                SaveUploadedImages(facility.FacilityId, uploadedImages);

                _context.SaveChanges();
                TempData["SuccessMessage"] = "Room updated successfully.";
                return RedirectToAction("Index");
            }

            ViewBag.AllAmenities = _context.FacilityAmenities.OrderBy(a => a.AmenityName).ToList();
            ViewBag.SelectedAmenityIds = selectedAmenities ?? new int[0];
            return View(facility);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            var facility = _context.Facilities
                .Include(f => f.FacilityImages)
                .Include(f => f.Amenities)
                .Include(f => f.Bookings)
                .FirstOrDefault(f => f.FacilityId == id);

            if (facility == null)
            {
                return HttpNotFound();
            }

            bool hasActiveBooking = facility.Bookings != null && facility.Bookings.Any(b =>
                b.Status != null &&
                (b.Status.Equals("Pending", StringComparison.OrdinalIgnoreCase) ||
                 b.Status.Equals("Confirmed", StringComparison.OrdinalIgnoreCase)));

            if (hasActiveBooking)
            {
                facility.Status = "inactive";
                _context.SaveChanges();
                TempData["WarningMessage"] = "Room has active bookings, so its status was set to inactive instead of deleting.";
                return RedirectToAction("Index");
            }

            if (facility.FacilityImages != null && facility.FacilityImages.Any())
            {
                foreach (var img in facility.FacilityImages.ToList())
                {
                    DeletePhysicalImage(img.ImageUrl);
                    _context.FacilityImages.Remove(img);
                }
            }

            facility.Amenities.Clear();
            _context.Facilities.Remove(facility);
            _context.SaveChanges();

            TempData["SuccessMessage"] = "Room deleted successfully.";
            return RedirectToAction("Index");
        }

        private void SaveUploadedImages(int facilityId, IEnumerable<HttpPostedFileBase> uploadedImages)
        {
            if (uploadedImages == null)
            {
                return;
            }

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            const int maxBytes = 5 * 1024 * 1024; // 5 MB

            string folderPath = Server.MapPath("~/Content/images/rooms");
            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }

            foreach (var file in uploadedImages)
            {
                if (file == null || file.ContentLength <= 0)
                {
                    continue;
                }

                if (file.ContentLength > maxBytes)
                {
                    ModelState.AddModelError("", "Each image must be 5 MB or smaller.");
                    continue;
                }

                string ext = Path.GetExtension(file.FileName)?.ToLowerInvariant();
                if (string.IsNullOrEmpty(ext) || !allowedExtensions.Contains(ext))
                {
                    ModelState.AddModelError("", "Only .jpg, .jpeg, .png, and .webp files are allowed.");
                    continue;
                }

                string uniqueName = Guid.NewGuid().ToString("N") + ext;
                string fullPath = Path.Combine(folderPath, uniqueName);
                file.SaveAs(fullPath);

                _context.FacilityImages.Add(new FacilityImage
                {
                    FacilityId = facilityId,
                    ImageUrl = "/Content/images/rooms/" + uniqueName
                });
            }
        }

        private void DeletePhysicalImage(string imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl) || !imageUrl.StartsWith("/Content/images/rooms/"))
            {
                return;
            }

            string physicalPath = Server.MapPath("~" + imageUrl);
            if (!string.IsNullOrWhiteSpace(physicalPath) && System.IO.File.Exists(physicalPath))
            {
                System.IO.File.Delete(physicalPath);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _context.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}