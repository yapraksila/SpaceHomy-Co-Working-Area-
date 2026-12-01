using System;
using System.Web.Mvc;
using ourwebpage.Services;

namespace ourwebpage.Controllers
{
    public class BookingController : Controller
    {
        private readonly IAvailabilityService availabilityService =
            new AvailabilityService();

        [HttpGet]
        public JsonResult CheckAvailability(int facilityId,
            DateTime bookingDay, TimeSpan startTime, TimeSpan endTime)
        {
            // Check availability
            bool isAvailable = availabilityService.IsAvailable(
                facilityId, bookingDay, startTime, endTime);

            return Json(new
            {
                available = isAvailable
            }, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public JsonResult GetBookedStartTimes(int facilityId,
            DateTime bookingDay)
        {
            // Get booked times
            var bookedTimes = availabilityService.GetBookedStartTimes(
                facilityId, bookingDay);

            return Json(bookedTimes, JsonRequestBehavior.AllowGet);
        }
    }
}