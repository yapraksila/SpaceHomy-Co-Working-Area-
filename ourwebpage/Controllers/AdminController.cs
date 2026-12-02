using System;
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
                    .Count(f => f.Status.ToLower() == "available" || f.Status.ToLower() == "active"),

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
            int availableRooms = db.Facilities.Count(f => f.Status.ToLower() == "available" || f.Status.ToLower() == "active");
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