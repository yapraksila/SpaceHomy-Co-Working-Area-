using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using System.Web.Mvc;
using ourwebpage.Models;

namespace ourwebpage.Controllers
{
    [Authorize(Roles = MyConstants.RoleAdmin)]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        public ActionResult Index()
        {
            return RedirectToAction("Dashboard");
        }

        // GET: Admin/Dashboard
        public ActionResult Dashboard()
        {
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

            var model = new AdminDashboardViewModel
            {
                TodaysBookingsCount = db.Bookings
                    .Count(b => b.BookingDay >= today && b.BookingDay < tomorrow && b.Status != "Cancelled"),

                TotalRevenue = db.Payments
                    .Where(p => p.Status == "Paid")
                    .Select(p => (decimal?)p.Amount)
                    .Sum() ?? 0m,

                ActiveRoomsCount = db.Facilities
                    .Count(f => f.Status != null && (f.Status.ToLower() == "available" || f.Status.ToLower() == "active")),

                TotalUsersCount = db.Users.Count(),

                RecentBookings = db.Bookings
                    .Include(b => b.Facility)
                    .OrderByDescending(b => b.BookingDay)
                    .ThenByDescending(b => b.BookingId)
                    .Take(5)
                    .Select(b => new RecentBookingItem
                    {
                        BookingId = b.BookingId,
                        FacilityName = b.Facility != null ? b.Facility.Name : "Room #" + b.FacilityId,
                        BookingDay = b.BookingDay,
                        StartTime = b.StartTime,
                        EndTime = b.EndTime,
                        Status = b.Status
                    })
                    .ToList()
            };

            return View(model);
        }

        // GET: Admin/Statistics
        public ActionResult Statistics()
        {
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

            int totalRooms = db.Facilities.Count();
            int availableRooms = db.Facilities.Count(f => f.Status != null && (f.Status.ToLower() == "available" || f.Status.ToLower() == "active"));
            int unavailableRooms = totalRooms - availableRooms;

            int bookedRoomsToday = db.Bookings
                .Where(b => b.BookingDay >= today && b.BookingDay < tomorrow && b.Status != "Cancelled")
                .Select(b => b.FacilityId)
                .Distinct()
                .Count();

            double occupancyRate = totalRooms > 0
                ? Math.Round((double)bookedRoomsToday / totalRooms * 100, 1)
                : 0.0;

            var popularRooms = db.Bookings
                .Where(b => b.Status != "Cancelled")
                .GroupBy(b => b.Facility.Name)
                .Select(g => new { RoomName = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .Take(5)
                .ToList();

            var sixMonthsAgo = new DateTime(today.Year, today.Month, 1).AddMonths(-5);
            var paidPayments = db.Payments
                .Where(p => p.Status == "Paid" && p.CreatedAt >= sixMonthsAgo)
                .ToList();

            var model = new AdminStatisticsViewModel
            {
                OccupancyRate = occupancyRate,
                AvailableRoomsCount = availableRooms,
                UnavailableRoomsCount = unavailableRooms,
                PopularRoomNames = popularRooms.Select(x => x.RoomName ?? "Unknown Room").ToList(),
                PopularRoomCounts = popularRooms.Select(x => x.Count).ToList()
            };

            for (int i = 5; i >= 0; i--)
            {
                var targetMonth = today.AddMonths(-i);
                model.MonthLabels.Add(targetMonth.ToString("MMM yyyy", new CultureInfo("en-US")));
                decimal sum = paidPayments
                    .Where(p => p.CreatedAt.Year == targetMonth.Year && p.CreatedAt.Month == targetMonth.Month)
                    .Sum(p => p.Amount);
                model.MonthlyRevenues.Add(sum);
            }

            return View(model);
        }

        // GET: Admin/Reservations
        public ActionResult Reservations(DateTime? bookingDate, int? facilityId, string status)
        {
            var query = db.Bookings
                .Include(b => b.Facility)
                .Include(b => b.Payment)
                .Include(b => b.RoleUser)
                .AsQueryable();

            if (bookingDate.HasValue)
            {
                var dayStart = bookingDate.Value.Date;
                var dayEnd = dayStart.AddDays(1);
                query = query.Where(b => b.BookingDay >= dayStart && b.BookingDay < dayEnd);
            }

            if (facilityId.HasValue && facilityId.Value > 0)
            {
                query = query.Where(b => b.FacilityId == facilityId.Value);
            }

            if (!string.IsNullOrWhiteSpace(status) && status != "All")
            {
                query = query.Where(b => b.Status == status);
            }

            var reservations = query
                .OrderByDescending(b => b.BookingDay)
                .ThenByDescending(b => b.BookingId)
                .Select(b => new AdminReservationItem
                {
                    BookingId = b.BookingId,
                    FacilityId = b.FacilityId,
                    FacilityName = b.Facility != null ? b.Facility.Name : "Room #" + b.FacilityId,
                    UserName = b.RoleUser != null && !string.IsNullOrEmpty(b.RoleUser.Name) ? b.RoleUser.Name : "Role #" + b.RoleId,
                    BookingDay = b.BookingDay,
                    StartTime = b.StartTime,
                    EndTime = b.EndTime,
                    Status = b.Status,
                    PaymentAmount = b.Payment != null ? (decimal?)b.Payment.Amount : null,
                    PaymentStatus = b.Payment != null ? b.Payment.Status : "Unpaid"
                })
                .ToList();

            var model = new AdminReservationFilterViewModel
            {
                BookingDate = bookingDate,
                FacilityId = facilityId,
                Status = status ?? "All",
                Facilities = db.Facilities
                    .OrderBy(f => f.Name)
                    .Select(f => new SelectListItem
                    {
                        Value = f.FacilityId.ToString(),
                        Text = f.Name
                    })
                    .ToList(),
                Statuses = new[] { "All", "Pending", "Confirmed", "Completed", "Cancelled" }
                    .Select(s => new SelectListItem
                    {
                        Value = s,
                        Text = s
                    })
                    .ToList(),
                Reservations = reservations
            };

            return View(model);
        }

        // GET: Admin/ReservationDetails/5
        public ActionResult ReservationDetails(int id)
        {
            var booking = db.Bookings
                .Include(b => b.Facility)
                .Include(b => b.Payment)
                .Include(b => b.RoleUser)
                .FirstOrDefault(b => b.BookingId == id);

            if (booking == null)
                return HttpNotFound();

            var model = new AdminReservationDetailsViewModel
            {
                BookingId = booking.BookingId,
                FacilityId = booking.FacilityId,
                FacilityName = booking.Facility != null ? booking.Facility.Name : "Room #" + booking.FacilityId,
                FacilityType = booking.Facility != null ? booking.Facility.Type : "-",
                UserId = booking.RoleId.ToString(),
                UserName = booking.RoleUser != null && !string.IsNullOrEmpty(booking.RoleUser.Name) ? booking.RoleUser.Name : "Role #" + booking.RoleId,
                UserEmail = booking.RoleUser != null && !string.IsNullOrEmpty(booking.RoleUser.Email) ? booking.RoleUser.Email : "-",
                BookingDay = booking.BookingDay,
                StartTime = booking.StartTime,
                EndTime = booking.EndTime,
                Status = booking.Status,
                PaymentId = booking.PaymentId,
                PaymentAmount = booking.Payment != null ? (decimal?)booking.Payment.Amount : null,
                PaymentStatus = booking.Payment != null ? booking.Payment.Status : "Unpaid",
                PaymentCreatedAt = booking.Payment != null ? (DateTime?)booking.Payment.CreatedAt : null,
                Amenities = new List<string>()
            };

            return View(model);
        }

        // POST: Admin/ChangeReservationStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ChangeReservationStatus(int bookingId, string newStatus)
        {
            var allowedStatuses = new[] { "Pending", "Confirmed", "Completed", "Cancelled" };
            if (!allowedStatuses.Contains(newStatus))
            {
                TempData["ErrorMessage"] = "Invalid reservation status.";
                return RedirectToAction("ReservationDetails", new { id = bookingId });
            }

            var booking = db.Bookings.Find(bookingId);
            if (booking == null)
                return HttpNotFound();

            booking.Status = newStatus;
            db.SaveChanges();

            TempData["SuccessMessage"] = $"Reservation #{bookingId} status has been updated to '{newStatus}'.";
            return RedirectToAction("ReservationDetails", new { id = bookingId });
        }

        // POST: Admin/CancelReservation
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CancelReservation(int bookingId, string reason = null)
        {
            var booking = db.Bookings
                .Include(b => b.Facility)
                .FirstOrDefault(b => b.BookingId == bookingId);

            if (booking == null)
                return HttpNotFound();

            booking.Status = "Cancelled";

            string facilityName = booking.Facility != null ? booking.Facility.Name : $"Room #{booking.FacilityId}";
            string cancelMessage = $"Your reservation #{booking.BookingId} for {facilityName} on {booking.BookingDay:dd.MM.yyyy} ({booking.StartTime:hh\\:mm} - {booking.EndTime:hh\\:mm}) has been cancelled by the administrator.";
            if (!string.IsNullOrWhiteSpace(reason))
            {
                cancelMessage += $" Reason: {reason}";
            }

            var now = DateTime.Now;
            db.Notifications.Add(new Notification
            {
                RoleId = booking.RoleId,
                Title = "Reservation Cancelled",
                Message = cancelMessage,
                Date = now.Date,
                Time = now.TimeOfDay,
                Status = "Unread"
            });

            db.SaveChanges();

            TempData["SuccessMessage"] = $"Reservation #{bookingId} has been cancelled and the user has been notified.";
            return RedirectToAction("Reservations");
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