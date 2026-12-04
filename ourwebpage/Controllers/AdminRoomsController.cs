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

        private static readonly string[] WeekDays =
        {
            "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"
        };

        public ActionResult Hours(int id)
        {
            var facility = _context.Facilities.Find(id);

            if (facility == null)
            {
                return HttpNotFound();
            }

            var saved = _context.OperatingHours
                .Where(o => o.FacilityId == id)
                .ToList();

            var model = new RoomHoursViewModel
            {
                FacilityId = id,
                RoomName = facility.Name
            };

            foreach (var day in WeekDays)
            {
                var hour = saved.FirstOrDefault(o => o.DayOfWeek == day);

                model.Days.Add(new OperatingHourRow
                {
                    Day = day,
                    IsClosed = hour == null || hour.IsClosed,
                    OpenTime = (hour?.OpenTime ?? new TimeSpan(8, 0, 0)).ToString(@"hh\:mm"),
                    CloseTime = (hour?.CloseTime ?? new TimeSpan(20, 0, 0)).ToString(@"hh\:mm")
                });
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Hours(RoomHoursViewModel model)
        {
            var facility = _context.Facilities.Find(model.FacilityId);

            if (facility == null)
            {
                return HttpNotFound();
            }

            model.RoomName = facility.Name;

            var saved = _context.OperatingHours
                .Where(o => o.FacilityId == model.FacilityId)
                .ToList();

            if (model.Days == null || model.Days.Count != WeekDays.Length ||
                !WeekDays.All(d => model.Days.Any(r => r.Day == d)))
            {
                return RedirectToAction("Hours", new { id = model.FacilityId });
            }

            foreach (var row in model.Days)
            {
                TimeSpan open = TimeSpan.Zero, close = TimeSpan.Zero;

                if (!row.IsClosed &&
                    (!TimeSpan.TryParse(row.OpenTime, out open) ||
                     !TimeSpan.TryParse(row.CloseTime, out close) ||
                     open < TimeSpan.Zero || close >= TimeSpan.FromDays(1) ||
                     close <= open))
                {
                    ModelState.AddModelError("", row.Day + ": closing time must be after opening time.");
                    continue;
                }

                var hour = saved.FirstOrDefault(o => o.DayOfWeek == row.Day);

                if (hour == null)
                {
                    hour = new OperatingHour
                    {
                        FacilityId = model.FacilityId,
                        DayOfWeek = row.Day
                    };
                    _context.OperatingHours.Add(hour);
                }

                hour.IsClosed = row.IsClosed;

                if (!row.IsClosed)
                {
                    hour.OpenTime = open;
                    hour.CloseTime = close;
                }
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            _context.SaveChanges();

            TempData["SuccessMessage"] =
                "Operating hours updated. Existing reservations were not changed.";

            return RedirectToAction("Index");
        }

        public ActionResult Create()
        {
            ViewBag.AllAmenities = _context.FacilityAmenities
                .OrderBy(a => a.AmenityName)
                .ToList();

            var model = new Facility
            {
                Currency = "TRY",
                Status = "available"
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(
            Facility facility,
            int[] selectedAmenities,
            IEnumerable<HttpPostedFileBase> uploadedImages)
        {
            ValidateFacility(facility);
            ValidateUploadedImages(uploadedImages);

            if (ModelState.IsValid)
            {
                facility.Currency =
                    string.IsNullOrWhiteSpace(facility.Currency)
                    ? "TRY" : facility.Currency.Trim();

                facility.Status =
                    string.IsNullOrWhiteSpace(facility.Status)
                    ? "available" : facility.Status.Trim();

                if (selectedAmenities != null &&
                    selectedAmenities.Length > 0)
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

                string[] days = new[]
                {
                    "Monday",
                    "Tuesday",
                    "Wednesday",
                    "Thursday",
                    "Friday",
                    "Saturday",
                    "Sunday"
                };

                foreach (string day in days)
                {
                    _context.Set<OperatingHour>().Add(new OperatingHour
                    {
                        FacilityId = facility.FacilityId,
                        DayOfWeek = day,
                        OpenTime = new TimeSpan(8, 0, 0),
                        CloseTime = new TimeSpan(20, 0, 0),
                        IsClosed = false
                    });
                }

                SaveUploadedImages(
                    facility.FacilityId, uploadedImages);

                _context.SaveChanges();

                NotifyMembersAboutNewRoom(facility);

                TempData["SuccessMessage"] =
                    "Room created successfully.";

                return RedirectToAction("Index");
            }

            ViewBag.AllAmenities = _context.FacilityAmenities
                .OrderBy(a => a.AmenityName)
                .ToList();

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

            ViewBag.AllAmenities = _context.FacilityAmenities
                .OrderBy(a => a.AmenityName)
                .ToList();

            ViewBag.SelectedAmenityIds = facility.Amenities
                .Select(a => a.AmenityId)
                .ToList();

            return View(facility);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(
            int FacilityId,
            Facility updatedFacility,
            int[] selectedAmenities,
            int[] deleteImageIds,
            IEnumerable<HttpPostedFileBase> uploadedImages)
        {
            var facility = _context.Facilities
                .Include(f => f.FacilityImages)
                .Include(f => f.Amenities)
                .FirstOrDefault(f => f.FacilityId == FacilityId);

            if (facility == null)
            {
                return HttpNotFound();
            }

            ValidateFacility(updatedFacility);
            ValidateUploadedImages(uploadedImages);

            if (ModelState.IsValid)
            {
                facility.Name = updatedFacility.Name;
                facility.Type = updatedFacility.Type;
                facility.Capacity = updatedFacility.Capacity;
                facility.Price = updatedFacility.Price;

                facility.Currency =
                    string.IsNullOrWhiteSpace(updatedFacility.Currency)
                    ? "TRY" : updatedFacility.Currency.Trim();

                facility.Status =
                    string.IsNullOrWhiteSpace(updatedFacility.Status)
                    ? "available" : updatedFacility.Status.Trim();

                facility.Amenities.Clear();

                if (selectedAmenities != null &&
                    selectedAmenities.Length > 0)
                {
                    var amenities = _context.FacilityAmenities
                        .Where(a => selectedAmenities.Contains(a.AmenityId))
                        .ToList();

                    foreach (var amenity in amenities)
                    {
                        facility.Amenities.Add(amenity);
                    }
                }

                var deletedImageUrls = new List<string>();

                if (deleteImageIds != null &&
                    deleteImageIds.Length > 0)
                {
                    var imagesToDelete = facility.FacilityImages
                        .Where(img => deleteImageIds.Contains(img.ImageId))
                        .ToList();

                    foreach (var img in imagesToDelete)
                    {
                        deletedImageUrls.Add(img.ImageUrl);
                        _context.FacilityImages.Remove(img);
                    }
                }

                SaveUploadedImages(
                    facility.FacilityId, uploadedImages);

                _context.SaveChanges();

                foreach (var imageUrl in deletedImageUrls)
                {
                    DeletePhysicalImage(imageUrl);
                }

                TempData["SuccessMessage"] =
                    "Room updated successfully.";

                return RedirectToAction("Index");
            }

            ViewBag.AllAmenities = _context.FacilityAmenities
                .OrderBy(a => a.AmenityName)
                .ToList();

            ViewBag.SelectedAmenityIds =
                selectedAmenities ?? new int[0];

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

            bool hasActiveBooking = facility.Bookings != null &&
                facility.Bookings.Any(b =>
                    b.Status != null &&
                    (b.Status.Equals("Pending",
                        StringComparison.OrdinalIgnoreCase) ||
                     b.Status.Equals("Confirmed",
                        StringComparison.OrdinalIgnoreCase)));

            if (hasActiveBooking)
            {
                facility.Status = "inactive";

                _context.SaveChanges();

                TempData["WarningMessage"] =
                    "Room has active bookings, so its status was set to inactive instead of deleting.";

                return RedirectToAction("Index");
            }

            if (facility.Bookings != null &&
                facility.Bookings.Any())
            {
                facility.Status = "inactive";

                _context.SaveChanges();

                TempData["WarningMessage"] =
                    "Room has booking history and was set to inactive.";

                return RedirectToAction("Index");
            }

            var operatingHours = _context.Set<OperatingHour>()
                .Where(o => o.FacilityId == id)
                .ToList();

            _context.Set<OperatingHour>()
                .RemoveRange(operatingHours);

            var images = facility.FacilityImages.ToList();

            foreach (var img in images)
            {
                _context.FacilityImages.Remove(img);
            }

            facility.Amenities.Clear();

            _context.Facilities.Remove(facility);

            _context.SaveChanges();

            foreach (var img in images)
            {
                DeletePhysicalImage(img.ImageUrl);
            }

            TempData["SuccessMessage"] =
                "Room deleted successfully.";

            return RedirectToAction("Index");
        }

        // Sends an in-app notification to every member when a new room goes live.
        private void NotifyMembersAboutNewRoom(Facility facility)
        {
            try
            {
                if (!string.Equals(facility.Status, "available", StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                var memberIds = _context.Roles
                    .Where(r => r.RoleName != MyConstants.RoleAdmin)
                    .Select(r => r.RoleId)
                    .ToList();

                if (memberIds.Count == 0)
                {
                    return;
                }

                var now = DateTime.Now;
                string message = string.Format(
                    "A new room has just been added: {0} ({1}, capacity {2}, {3:N2} {4}). Book it now!",
                    facility.Name, facility.Type, facility.Capacity, facility.Price, facility.Currency);

                _context.Notifications.AddRange(memberIds.Select(id => new Notification
                {
                    RoleId = id,
                    Title = "New Room Available",
                    Message = message,
                    Date = now.Date,
                    Time = now.TimeOfDay,
                    Status = "Unread"
                }));

                _context.SaveChanges();
            }
            catch (Exception)
            {
                // The room itself is already saved; a notification failure must not break room creation.
            }
        }

        private void ValidateFacility(Facility facility)
        {
            if (string.IsNullOrWhiteSpace(facility.Name))
            {
                ModelState.AddModelError(
                    "Name", "Room name is required.");
            }

            var allowedTypes = new[]
            {
                "Meeting Room",
                "Single Desk",
                "Event Hall"
            };

            if (!allowedTypes.Contains(facility.Type))
            {
                ModelState.AddModelError(
                    "Type", "Please select a valid room type.");
            }

            if (facility.Capacity < 1)
            {
                ModelState.AddModelError(
                    "Capacity", "Capacity must be at least 1.");
            }

            if (facility.Price < 0)
            {
                ModelState.AddModelError(
                    "Price", "Price cannot be negative.");
            }

            if (!string.IsNullOrWhiteSpace(facility.Status) &&
                facility.Status != "available" &&
                facility.Status != "inactive")
            {
                ModelState.AddModelError(
                    "", "Invalid room status.");
            }
        }

        private void ValidateUploadedImages(
            IEnumerable<HttpPostedFileBase> uploadedImages)
        {
            if (uploadedImages == null)
            {
                return;
            }

            var allowedExtensions = new[]
            {
                ".jpg",
                ".jpeg",
                ".png",
                ".webp"
            };

            const int maxBytes = 5 * 1024 * 1024;

            foreach (var file in uploadedImages)
            {
                if (file == null || file.ContentLength <= 0)
                {
                    continue;
                }

                if (file.ContentLength > maxBytes)
                {
                    ModelState.AddModelError(
                        "", "Each image must be 5 MB or smaller.");

                    continue;
                }

                string ext = Path.GetExtension(file.FileName)
                    ?.ToLowerInvariant();

                if (string.IsNullOrEmpty(ext) ||
                    !allowedExtensions.Contains(ext))
                {
                    ModelState.AddModelError(
                        "", "Only .jpg, .jpeg, .png, and .webp files are allowed.");

                    continue;
                }

                if (!HasValidImageSignature(file, ext))
                {
                    ModelState.AddModelError(
                        "", "The uploaded file is not a valid image.");
                }
            }
        }

        private bool HasValidImageSignature(
            HttpPostedFileBase file, string extension)
        {
            var stream = file.InputStream;

            if (stream == null || !stream.CanSeek)
            {
                return false;
            }

            long originalPosition = stream.Position;

            try
            {
                stream.Position = 0;

                byte[] header = new byte[12];
                int count = 0;

                while (count < header.Length)
                {
                    int read = stream.Read(
                        header, count, header.Length - count);

                    if (read == 0)
                    {
                        break;
                    }

                    count += read;
                }

                if (extension == ".jpg" ||
                    extension == ".jpeg")
                {
                    return count >= 3 &&
                        header[0] == 0xFF &&
                        header[1] == 0xD8 &&
                        header[2] == 0xFF;
                }

                if (extension == ".png")
                {
                    return count >= 8 &&
                        header[0] == 0x89 &&
                        header[1] == 0x50 &&
                        header[2] == 0x4E &&
                        header[3] == 0x47 &&
                        header[4] == 0x0D &&
                        header[5] == 0x0A &&
                        header[6] == 0x1A &&
                        header[7] == 0x0A;
                }

                if (extension == ".webp")
                {
                    return count >= 12 &&
                        header[0] == 0x52 &&
                        header[1] == 0x49 &&
                        header[2] == 0x46 &&
                        header[3] == 0x46 &&
                        header[8] == 0x57 &&
                        header[9] == 0x45 &&
                        header[10] == 0x42 &&
                        header[11] == 0x50;
                }

                return false;
            }
            finally
            {
                stream.Position = originalPosition;
            }
        }

        private void SaveUploadedImages(
            int facilityId,
            IEnumerable<HttpPostedFileBase> uploadedImages)
        {
            if (uploadedImages == null)
            {
                return;
            }

            string folderPath =
                Server.MapPath("~/Content/images/rooms");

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

                string ext = Path.GetExtension(file.FileName)
                    .ToLowerInvariant();

                string uniqueName =
                    Guid.NewGuid().ToString("N") + ext;

                string fullPath =
                    Path.Combine(folderPath, uniqueName);

                file.SaveAs(fullPath);

                _context.FacilityImages.Add(new FacilityImage
                {
                    FacilityId = facilityId,
                    ImageUrl =
                        "/Content/images/rooms/" + uniqueName
                });
            }
        }

        private void DeletePhysicalImage(string imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl) ||
                !imageUrl.StartsWith("/Content/images/rooms/"))
            {
                return;
            }

            string fileName = Path.GetFileName(imageUrl);

            string physicalPath = Path.Combine(
                Server.MapPath("~/Content/images/rooms"),
                fileName);

            if (System.IO.File.Exists(physicalPath))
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