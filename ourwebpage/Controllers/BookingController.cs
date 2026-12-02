using System;
using System.Linq;
using System.Data.Entity;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using ourwebpage.Services;
using ourwebpage.Models;

namespace ourwebpage.Controllers
{
    public class BookingController : Controller
    {
        private readonly IAvailabilityService availabilityService =
            new AvailabilityService();

        private readonly IRoomService roomService =
            new RoomService();

        private readonly ICheckoutService checkoutService =
            new CheckoutService();

        // List all facilities
        [HttpGet]
        public ActionResult Rooms()
        {
            var facilities = roomService.GetAllFacilities();

            return View(facilities);
        }

        // Filter facilities
        [HttpGet]
        public ActionResult FilterRooms(string type,
            int? capacity, decimal? maxPrice)
        {
            var facilities = roomService.GetAllFacilities();

            if (!string.IsNullOrEmpty(type))
            {
                facilities = facilities.Where(f => f.Type == type);
            }

            if (capacity.HasValue)
            {
                facilities = facilities.Where(
                    f => f.Capacity >= capacity.Value);
            }

            if (maxPrice.HasValue)
            {
                facilities = facilities.Where(
                    f => f.Price <= maxPrice.Value);
            }

            return PartialView("_RoomList", facilities.ToList());
        }

        // Show facility details
        [HttpGet]
        public ActionResult Details(int id)
        {
            var facility = roomService.GetFacilityById(id);

            if (facility == null)
            {
                return HttpNotFound();
            }

            return View(facility);
        }

        // Check availability
        [HttpGet]
        public JsonResult CheckAvailability(int facilityId,
            DateTime bookingDay, TimeSpan startTime, TimeSpan endTime)
        {
            bool isAvailable = availabilityService.IsAvailable(
                facilityId, bookingDay, startTime, endTime);

            return Json(new
            {
                available = isAvailable
            }, JsonRequestBehavior.AllowGet);
        }

        // Get booked start times
        [HttpGet]
        public JsonResult GetBookedStartTimes(int facilityId,
            DateTime bookingDay)
        {
            var bookedTimes = availabilityService.GetBookedStartTimes(
                facilityId, bookingDay);

            return Json(bookedTimes, JsonRequestBehavior.AllowGet);
        }

        // Get booked time ranges
        [HttpGet]
        public JsonResult GetBookedTimeRanges(int facilityId,
            DateTime bookingDay)
        {
            var bookedTimes = availabilityService.GetBookedTimeRanges(
                facilityId, bookingDay);

            return Json(bookedTimes, JsonRequestBehavior.AllowGet);
        }

        // Get operating hours
        [HttpGet]
        public JsonResult GetOperatingHours(int facilityId,
            DateTime bookingDay)
        {
            using (var db = new ApplicationDbContext())
            {
                string dayName = bookingDay.DayOfWeek.ToString();

                var hours = db.OperatingHours.FirstOrDefault(o =>
                    o.FacilityId == facilityId &&
                    o.DayOfWeek == dayName);

                if (hours == null || hours.IsClosed ||
                    !hours.OpenTime.HasValue ||
                    !hours.CloseTime.HasValue)
                {
                    return Json(new
                    {
                        isClosed = true
                    }, JsonRequestBehavior.AllowGet);
                }

                return Json(new
                {
                    isClosed = false,
                    openTime = hours.OpenTime.Value.ToString(@"hh\:mm"),
                    closeTime = hours.CloseTime.Value.ToString(@"hh\:mm")
                }, JsonRequestBehavior.AllowGet);
            }
        }

        // Show reservation summary
        [Authorize]
        [HttpGet]
        public ActionResult Confirm()
        {
            using (var db = new ApplicationDbContext())
            {
                db.Configuration.LazyLoadingEnabled = false;
                db.Configuration.ProxyCreationEnabled = false;

                string userId = User.Identity.GetUserId();

                var user = db.Users.FirstOrDefault(
                    u => u.Id == userId);

                if (user == null)
                {
                    return HttpNotFound();
                }

                var role = db.Roles.FirstOrDefault(
                    r => r.Email == user.Email);

                if (role == null)
                {
                    return HttpNotFound();
                }

                var items = db.CartItems
                    .Include(c => c.Facility)
                    .Where(c => c.Cart.RoleId == role.RoleId)
                    .ToList();

                if (!items.Any())
                {
                    return RedirectToAction("Index", "Cart");
                }

                foreach (var item in items)
                {
                    item.CartItemAmenities = db.CartItemAmenities
                        .Include(a => a.Amenity)
                        .Where(a => a.CartItemId == item.CartItemId)
                        .ToList();
                }

                return View(items);
            }
        }

        // Complete simulated payment
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Checkout()
        {
            using (var db = new ApplicationDbContext())
            {
                string userId = User.Identity.GetUserId();

                var user = db.Users.FirstOrDefault(
                    u => u.Id == userId);

                if (user == null)
                {
                    return HttpNotFound();
                }

                var role = db.Roles.FirstOrDefault(
                    r => r.Email == user.Email);

                if (role == null)
                {
                    return HttpNotFound();
                }

                try
                {
                    checkoutService.ProcessCheckout(
                        role.RoleId, "Simulated Payment");

                    TempData["SuccessMessage"] =
                        "Your reservation has been confirmed.";

                    return RedirectToAction("Index", "Profile");
                }
                catch (Exception)
                {
                    TempData["ErrorMessage"] =
                        "Reservation could not be completed. Please check your cart.";

                    return RedirectToAction("Confirm");
                }
            }
        }
    }
}