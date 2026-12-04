using System;
using System.Collections.Generic;
using System.Linq;
using System.Data.Entity;
using ourwebpage.Models;

namespace ourwebpage.Services
{
    public class AvailabilityService : IAvailabilityService
    {
        public bool IsAvailable(int facilityId, DateTime bookingDay,
            TimeSpan startTime, TimeSpan endTime)
        {
            // Check date and time
            if (bookingDay.Date < DateTime.Today ||
                endTime <= startTime ||
                startTime < TimeSpan.Zero ||
                endTime >= TimeSpan.FromDays(1))
            {
                return false;
            }

            if (bookingDay.Date == DateTime.Today &&
                startTime < DateTime.Now.TimeOfDay)
            {
                return false;
            }

            using (var db = new ApplicationDbContext())
            {
                DateTime day = bookingDay.Date;
                string dayName = bookingDay.DayOfWeek.ToString();

                // Check operating hours
                var operatingHour = db.OperatingHours
                    .FirstOrDefault(o =>
                        o.FacilityId == facilityId &&
                        o.DayOfWeek == dayName);

                if (operatingHour == null ||
                    operatingHour.IsClosed ||
                    !operatingHour.OpenTime.HasValue ||
                    !operatingHour.CloseTime.HasValue)
                {
                    return false;
                }

                if (startTime < operatingHour.OpenTime.Value ||
                    endTime > operatingHour.CloseTime.Value)
                {
                    return false;
                }

                // Check existing bookings
                bool bookingExists = db.Bookings.Any(b =>
                    b.FacilityId == facilityId &&
                    DbFunctions.TruncateTime(b.BookingDay) == day &&
                    b.Status != "Cancelled" &&
                    startTime < b.EndTime &&
                    endTime > b.StartTime);

                // Check cart items
                bool cartExists = db.CartItems.Any(c =>
                    c.FacilityId == facilityId &&
                    DbFunctions.TruncateTime(c.BookingDate) == day &&
                    startTime < c.EndTime &&
                    endTime > c.StartTime);

                // Check admin blocks
                bool blocked = db.RoomBlocks.Any(x =>
                    x.FacilityId == facilityId &&
                    DbFunctions.TruncateTime(x.BlockDate) == day &&
                    startTime < x.EndTime &&
                    endTime > x.StartTime);

                return !bookingExists && !cartExists && !blocked;
            }
        }

        public IEnumerable<TimeSpan> GetBookedStartTimes(
            int facilityId, DateTime bookingDay)
        {
            using (var db = new ApplicationDbContext())
            {
                DateTime day = bookingDay.Date;

                // Get booking times
                var bookingTimes = db.Bookings
                    .Where(b => b.FacilityId == facilityId &&
                        DbFunctions.TruncateTime(b.BookingDay) == day &&
                        b.Status != "Cancelled")
                    .Select(b => b.StartTime)
                    .ToList();

                // Get cart times
                var cartTimes = db.CartItems
                    .Where(c => c.FacilityId == facilityId &&
                        DbFunctions.TruncateTime(c.BookingDate) == day)
                    .Select(c => c.StartTime)
                    .ToList();

                return bookingTimes.Union(cartTimes)
                    .OrderBy(t => t)
                    .ToList();
            }
        }

        public IEnumerable<string> GetBookedTimeRanges(
            int facilityId, DateTime bookingDay)
        {
            using (var db = new ApplicationDbContext())
            {
                DateTime day = bookingDay.Date;

                List<string> bookedTimes = new List<string>();

                // Get bookings
                var bookings = db.Bookings
                    .Where(b => b.FacilityId == facilityId &&
                        DbFunctions.TruncateTime(b.BookingDay) == day &&
                        b.Status != "Cancelled")
                    .ToList();

                foreach (var booking in bookings)
                {
                    bookedTimes.Add(
                        booking.StartTime.ToString(@"hh\:mm") +
                        "-" +
                        booking.EndTime.ToString(@"hh\:mm"));
                }

                // Get cart items
                var cartItems = db.CartItems
                    .Where(c => c.FacilityId == facilityId &&
                        DbFunctions.TruncateTime(c.BookingDate) == day)
                    .ToList();

                foreach (var item in cartItems)
                {
                    bookedTimes.Add(
                        item.StartTime.ToString(@"hh\:mm") +
                        "-" +
                        item.EndTime.ToString(@"hh\:mm"));
                }

                return bookedTimes.Distinct()
                    .OrderBy(t => t)
                    .ToList();
            }
        }
    }
}