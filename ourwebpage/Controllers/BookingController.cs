using System;
using System.Linq;
using System.Web.Mvc;
using ourwebpage.Services;

namespace ourwebpage.Controllers
{
    public class BookingController : Controller
    {
        private readonly IAvailabilityService availabilityService =
            new AvailabilityService();

        private readonly IRoomService roomService =
            new RoomService();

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

        // Get booked times
        [HttpGet]
        public JsonResult GetBookedStartTimes(int facilityId,
            DateTime bookingDay)
        {
            var bookedTimes = availabilityService.GetBookedStartTimes(
                facilityId, bookingDay);

            return Json(bookedTimes, JsonRequestBehavior.AllowGet);
        }
    }
}