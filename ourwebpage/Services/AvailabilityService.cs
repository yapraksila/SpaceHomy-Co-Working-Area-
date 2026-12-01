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

            using (var db = new ApplicationDbContext())
            {
                DateTime day = bookingDay.Date;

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

                return !bookingExists && !cartExists;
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
    }
}