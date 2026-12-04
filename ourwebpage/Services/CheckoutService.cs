using System;
using System.Linq;
using System.Data;
using System.Data.Entity;
using System.Collections.Generic;
using ourwebpage.Models;

namespace ourwebpage.Services
{
    public class CheckoutService : ICheckoutService
    {
        // Calculate cart total
        public decimal CalculateCartTotal(int roleId,
            IEnumerable<int> selectedAmenityIds = null)
        {
            using (var db = new ApplicationDbContext())
            {
                var items = db.CartItems
                    .Include(c => c.Facility)
                    .Where(c => c.Cart.RoleId == roleId)
                    .ToList();

                decimal total = 0;

                foreach (var item in items)
                {
                    decimal hours = (decimal)
                        (item.EndTime - item.StartTime).TotalHours;

                    decimal roomPrice = hours * item.Facility.Price;

                    var amenities = db.CartItemAmenities
                        .Include(a => a.Amenity)
                        .Where(a => a.CartItemId == item.CartItemId)
                        .ToList();

                    decimal amenitiesPrice = amenities
                        .Sum(a => a.Amenity.ExtraPrice);

                    total += roomPrice + amenitiesPrice;
                }

                return total;
            }
        }

        // Complete checkout
        // The payment is created by PaymentController before this is called.
        // Here only the reservations are created and linked to that payment.
        public Booking ProcessCheckout(int roleId, int paymentId)
        {
            using (var db = new ApplicationDbContext())
            {
                using (var transaction = db.Database.BeginTransaction(
                    IsolationLevel.Serializable))
                {
                    try
                    {
                        // Only a paid payment of this user can create bookings
                        bool paymentOk = db.Payments.Any(p =>
                            p.PaymentId == paymentId &&
                            p.RoleId == roleId &&
                            p.Status == "Paid");

                        if (!paymentOk)
                        {
                            throw new Exception("Invalid payment.");
                        }

                        var items = db.CartItems
                            .Include(c => c.Facility)
                            .Where(c => c.Cart.RoleId == roleId)
                            .ToList();

                        if (!items.Any())
                        {
                            throw new Exception("Your cart is empty.");
                        }

                        // Check reservations
                        foreach (var item in items)
                        {
                            DateTime day = item.BookingDate.Date;

                            if (day.Add(item.StartTime) <= DateTime.Now ||
                                item.EndTime <= item.StartTime ||
                                item.StartTime < TimeSpan.Zero ||
                                item.EndTime >= TimeSpan.FromDays(1))
                            {
                                throw new Exception("Invalid reservation time.");
                            }

                            if (!string.Equals(item.Facility.Status,
                                "Available",
                                StringComparison.OrdinalIgnoreCase))
                            {
                                throw new Exception("Room is not available.");
                            }

                            string dayName = day.DayOfWeek.ToString();

                            var hours = db.OperatingHours.FirstOrDefault(o =>
                                o.FacilityId == item.FacilityId &&
                                o.DayOfWeek == dayName);

                            if (hours == null || hours.IsClosed ||
                                !hours.OpenTime.HasValue ||
                                !hours.CloseTime.HasValue ||
                                item.StartTime < hours.OpenTime.Value ||
                                item.EndTime > hours.CloseTime.Value)
                            {
                                throw new Exception("Outside operating hours.");
                            }

                            bool bookingExists = db.Bookings.Any(b =>
                                b.FacilityId == item.FacilityId &&
                                DbFunctions.TruncateTime(b.BookingDay) == day &&
                                b.Status != "Cancelled" &&
                                item.StartTime < b.EndTime &&
                                item.EndTime > b.StartTime);

                            bool cartExists = db.CartItems.Any(c =>
                                c.CartItemId != item.CartItemId &&
                                c.FacilityId == item.FacilityId &&
                                DbFunctions.TruncateTime(c.BookingDate) == day &&
                                item.StartTime < c.EndTime &&
                                item.EndTime > c.StartTime);

                            bool blocked = db.RoomBlocks.Any(x =>
                                x.FacilityId == item.FacilityId &&
                                DbFunctions.TruncateTime(x.BlockDate) == day &&
                                item.StartTime < x.EndTime &&
                                item.EndTime > x.StartTime);

                            if (bookingExists || cartExists || blocked)
                            {
                                throw new Exception(
                                    "Selected time is not available.");
                            }

                        }

                        Booking firstBooking = null;

                        // Create bookings
                        foreach (var item in items)
                        {
                            var booking = new Booking
                            {
                                RoleId = roleId,
                                FacilityId = item.FacilityId,
                                PaymentId = paymentId,
                                BookingDay = item.BookingDate,
                                StartTime = item.StartTime,
                                EndTime = item.EndTime,
                                Status = "Confirmed"
                            };

                            db.Bookings.Add(booking);
                            db.SaveChanges();

                            if (firstBooking == null)
                            {
                                firstBooking = booking;
                            }

                            // Save booking amenities
                            var amenities = db.CartItemAmenities
                                .Where(a => a.CartItemId == item.CartItemId)
                                .ToList();

                            foreach (var amenity in amenities)
                            {
                                db.BookingAmenities.Add(new BookingAmenity
                                {
                                    BookingId = booking.BookingId,
                                    AmenityId = amenity.AmenityId
                                });
                            }

                            // Create reservation notification
                            var notification = new Notification
                            {
                                RoleId = roleId,
                                Title = "Reservation Confirmed",

                                Message = "Your reservation for " +
                                    item.Facility.Name +
                                    " on " +
                                    item.BookingDate.ToString("dd.MM.yyyy") +
                                    " between " +
                                    item.StartTime.ToString(@"hh\:mm") +
                                    " and " +
                                    item.EndTime.ToString(@"hh\:mm") +
                                    " has been successfully confirmed.",

                                Date = DateTime.Today,
                                Time = DateTime.Now.TimeOfDay,
                                Status = "Unread"
                            };

                            db.Notifications.Add(notification);

                            // Remove cart items
                            db.CartItemAmenities.RemoveRange(amenities);
                            db.CartItems.Remove(item);

                            db.SaveChanges();
                        }

                        transaction.Commit();

                        return firstBooking;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }
    }
}