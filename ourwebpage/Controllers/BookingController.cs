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

        // Day-by-day availability of one month for the calendar
        [HttpGet]
        public JsonResult GetMonthAvailability(int facilityId, int year, int month)
        {
            if (year < 2000 || year > 2100 || month < 1 || month > 12)
            {
                return Json(new object[0], JsonRequestBehavior.AllowGet);
            }

            var first = new DateTime(year, month, 1);
            var next = first.AddMonths(1);
            var now = DateTime.Now;

            using (var db = new ApplicationDbContext())
            {
                var hours = db.OperatingHours
                    .Where(o => o.FacilityId == facilityId)
                    .ToList();

                // Same sources as AvailabilityService: bookings and cart items
                var taken = db.Bookings
                    .Where(b => b.FacilityId == facilityId &&
                        b.Status != "Cancelled" &&
                        b.BookingDay >= first && b.BookingDay < next)
                    .Select(b => new { Day = b.BookingDay, b.StartTime, b.EndTime })
                    .ToList();

                taken.AddRange(db.CartItems
                    .Where(c => c.FacilityId == facilityId &&
                        c.BookingDate >= first && c.BookingDate < next)
                    .Select(c => new { Day = c.BookingDate, c.StartTime, c.EndTime })
                    .ToList());

                taken.AddRange(db.RoomBlocks
                    .Where(x => x.FacilityId == facilityId &&
                        x.BlockDate >= first && x.BlockDate < next)
                    .Select(x => new { Day = x.BlockDate, x.StartTime, x.EndTime })
                    .ToList());

                var days = new System.Collections.Generic.List<object>();

                for (var day = first; day < next; day = day.AddDays(1))
                {
                    string dayName = day.DayOfWeek.ToString();
                    var open = hours.FirstOrDefault(o => o.DayOfWeek == dayName);
                    string status;

                    if (day < now.Date)
                    {
                        status = "past";
                    }
                    else if (open == null || open.IsClosed ||
                        !open.OpenTime.HasValue || !open.CloseTime.HasValue)
                    {
                        status = "closed";
                    }
                    else
                    {
                        var from = open.OpenTime.Value;
                        var to = open.CloseTime.Value;

                        if (day == now.Date && now.TimeOfDay > from)
                        {
                            from = now.TimeOfDay;
                        }

                        var cursor = from;
                        var free = TimeSpan.Zero;
                        bool anyTaken = false;

                        foreach (var t in taken
                            .Where(x => x.Day.Date == day && x.EndTime > from && x.StartTime < to)
                            .OrderBy(x => x.StartTime))
                        {
                            anyTaken = true;

                            if (t.StartTime > cursor)
                            {
                                free += t.StartTime - cursor;
                            }

                            if (t.EndTime > cursor)
                            {
                                cursor = t.EndTime;
                            }
                        }

                        if (to > cursor)
                        {
                            free += to - cursor;
                        }

                        status = free <= TimeSpan.Zero ? "full"
                            : anyTaken ? "partial" : "free";
                    }

                    days.Add(new { day = day.Day, status });
                }

                return Json(days, JsonRequestBehavior.AllowGet);
            }
        }

        // Time ranges closed by the admin (the admin's note is not exposed)
        [HttpGet]
        public JsonResult GetBlockedTimes(int facilityId, DateTime bookingDay)
        {
            using (var db = new ApplicationDbContext())
            {
                var day = bookingDay.Date;
                var next = day.AddDays(1);

                var blocks = db.RoomBlocks
                    .Where(x => x.FacilityId == facilityId &&
                        x.BlockDate >= day && x.BlockDate < next)
                    .ToList()
                    .Select(x => new
                    {
                        start = x.StartTime.ToString(@"hh\:mm"),
                        end = x.EndTime.ToString(@"hh\:mm"),
                        reason = x.Reason
                    });

                return Json(blocks, JsonRequestBehavior.AllowGet);
            }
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
    }
}