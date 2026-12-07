using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net.Mail;
using System.Web;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.Owin;
using ourwebpage.Models;
using ourwebpage.Services;
using static System.Data.Entity.Infrastructure.Design.Executor;
using static System.Net.Mime.MediaTypeNames;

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
            var now = DateTime.Now;
            var today = now.Date;
            var tomorrow = today.AddDays(1);
            var nowTime = now.TimeOfDay;

            // Week starts on Monday
            int diffToMonday = ((int)today.DayOfWeek + 6) % 7;
            var weekStart = today.AddDays(-diffToMonday);
            var monthStart = new DateTime(today.Year, today.Month, 1);
            var nextMonthStart = monthStart.AddMonths(1);

            var model = new AdminDashboardViewModel
            {
                TotalRevenue = db.Payments
                    .Where(p => p.Status == "Paid")
                    .Select(p => (decimal?)p.Amount)
                    .Sum() ?? 0m,

                DailyRevenue = SumPaid(today, tomorrow),
                WeeklyRevenue = SumPaid(weekStart, tomorrow),
                MonthlyRevenue = SumPaid(monthStart, nextMonthStart),
                CurrentMonthLabel = today.ToString("MMMM yyyy", new CultureInfo("en-US")),

                ActiveRoomsCount = db.Facilities
                    .Count(f => f.Status != null && (f.Status.ToLower() == "available" || f.Status.ToLower() == "active")),

                // Members = everyone in the Roles table who is not an admin
                MemberCount = db.Roles.Count(r => r.RoleName != MyConstants.RoleAdmin),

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
            model.TotalUsersCount = model.MemberCount;

            // ---- Contact page messages (full list lives on the Messages page) ----
            model.UnreadMessageCount = db.ContactMessages.Count(m => !m.IsRead);
            model.RecentMessages = db.ContactMessages
                .OrderByDescending(m => m.CreatedAt)
                .Take(5)
                .ToList();

            // ---- Today's reservations (full list lives on the Reservations page) ----
            var todays = LoadReservationItems(
                db.Bookings.Where(b => b.BookingDay >= today && b.BookingDay < tomorrow && b.Status != "Cancelled"),
                now);

            model.TodaysBookings = todays;
            model.TodaysBookingsCount = todays.Count;
            model.ActiveNowCount = todays.Count(t => t.IsActiveNow);

            // ---- Most popular room (all time, cancelled excluded) ----
            var topRoom = db.Bookings
                .Where(b => b.Status != "Cancelled")
                .GroupBy(b => b.Facility.Name)
                .Select(g => new { RoomName = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .FirstOrDefault();

            if (topRoom != null)
            {
                model.PopularRoomName = topRoom.RoomName;
                model.PopularRoomBookings = topRoom.Count;
            }

            // ---- Today's overall occupancy (details live on the Statistics page) ----
            double overallOccupancy;
            BuildRoomOccupancies(today, out overallOccupancy);
            model.OverallOccupancyPercent = overallOccupancy;

            return View(model);
        }

        // GET: Admin/Messages
        public ActionResult Messages()
        {
            var messages = db.ContactMessages
                .OrderByDescending(m => m.CreatedAt)
                .ToList();

            return View(messages);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult MarkMessageRead(int id)
        {
            var message = db.ContactMessages.Find(id);
            if (message == null)
            {
                return HttpNotFound();
            }

            message.IsRead = true;
            db.SaveChanges();

            return RedirectToAction("Messages");
        }

        // ValidateInput(false): a "<" in the reply must not crash the request.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ValidateInput(false)]
        public ActionResult ReplyMessage(int id, string reply)
        {
            var message = db.ContactMessages.Find(id);
            if (message == null)
            {
                return HttpNotFound();
            }

            reply = (reply ?? "").Trim();
            if (reply.Length == 0 || reply.Length > 4000)
            {
                TempData["ReplyError"] = "The reply must be between 1 and 4000 characters.";
                return RedirectToAction("Messages");
            }

            var body = "Hello " + message.Name + ",\r\n\r\n"
                + reply + "\r\n\r\n"
                + "SpaceHomy\r\n\r\n"
                + "----- Your message -----\r\n"
                + message.Message;

            try
            {
                new EmailService().Send(message.Email, "Re: " + message.Subject, body);
            }
            catch (Exception ex) when (ex is SmtpException || ex is FormatException || ex is InvalidOperationException)
            {
                Trace.TraceError(ex.ToString());
                var reason = ex.InnerException != null ? ex.Message + " " + ex.InnerException.Message : ex.Message;
                TempData["ReplyError"] = "The e-mail could not be sent: " + reason;
                TempData["ReplyDraftId"] = id;
                TempData["ReplyDraft"] = reply;
                return RedirectToAction("Messages");
            }

            message.ReplyMessage = reply;
            message.RepliedAt = DateTime.Now;
            message.IsRead = true;
            db.SaveChanges();

            TempData["ReplySuccess"] = "Reply sent to " + message.Email + ".";
            return RedirectToAction("Messages");
        }

        private decimal SumPaid(DateTime fromInclusive, DateTime toExclusive)
        {
            return db.Payments
                .Where(p => p.Status == "Paid" && p.CreatedAt >= fromInclusive && p.CreatedAt < toExclusive)
                .Select(p => (decimal?)p.Amount)
                .Sum() ?? 0m;
        }

        // Per-room occupancy for today: booked hours / operating hours.
        private List<RoomOccupancyItem> BuildRoomOccupancies(DateTime today, out double overallPercent)
        {
            var tomorrow = today.AddDays(1);
            var result = new List<RoomOccupancyItem>();

            string todayName = today.DayOfWeek.ToString(); // "Monday", ...
            var hours = db.OperatingHours
                .Where(o => o.DayOfWeek == todayName)
                .ToList()
                .GroupBy(o => o.FacilityId)
                .ToDictionary(g => g.Key, g => g.First());

            var activeRooms = db.Facilities
                .Where(f => f.Status != null && (f.Status.ToLower() == "available" || f.Status.ToLower() == "active"))
                .OrderBy(f => f.Name)
                .Select(f => new { f.FacilityId, f.Name, f.Type })
                .ToList();

            var bookedToday = db.Bookings
                .Where(b => b.BookingDay >= today && b.BookingDay < tomorrow && b.Status != "Cancelled")
                .Select(b => new { b.FacilityId, b.StartTime, b.EndTime })
                .ToList();

            double totalBooked = 0, totalOpen = 0;

            foreach (var room in activeRooms)
            {
                TimeSpan open = new TimeSpan(8, 0, 0);
                TimeSpan close = new TimeSpan(20, 0, 0);
                bool closed = false;

                OperatingHour oh;
                if (hours.TryGetValue(room.FacilityId, out oh))
                {
                    closed = oh.IsClosed || !oh.OpenTime.HasValue || !oh.CloseTime.HasValue;
                    if (!closed)
                    {
                        open = oh.OpenTime.Value;
                        close = oh.CloseTime.Value;
                    }
                }

                double openHours = closed ? 0 : Math.Max(0, (close - open).TotalHours);
                double bookedHours = 0;

                if (!closed && openHours > 0)
                {
                    foreach (var bk in bookedToday.Where(x => x.FacilityId == room.FacilityId))
                    {
                        var start = bk.StartTime < open ? open : bk.StartTime;
                        var end = bk.EndTime > close ? close : bk.EndTime;
                        if (end > start) bookedHours += (end - start).TotalHours;
                    }
                    bookedHours = Math.Min(bookedHours, openHours);
                }

                result.Add(new RoomOccupancyItem
                {
                    FacilityId = room.FacilityId,
                    RoomName = room.Name,
                    RoomType = room.Type,
                    BookedHours = Math.Round(bookedHours, 1),
                    OpenHours = Math.Round(openHours, 1),
                    Percent = openHours > 0 ? Math.Round(bookedHours / openHours * 100, 1) : 0,
                    ClosedToday = closed
                });

                totalBooked += bookedHours;
                totalOpen += openHours;
            }

            overallPercent = totalOpen > 0 ? Math.Round(totalBooked / totalOpen * 100, 1) : 0;
            return result;
        }

        // Unique members and bookings per day for the last N days (today included).
        private List<DailyVisitorItem> BuildDailyVisitors(DateTime today, int days)
        {
            var tomorrow = today.AddDays(1);
            var rangeStart = today.AddDays(-(days - 1));

            var visitRows = db.Bookings
                .Where(b => b.BookingDay >= rangeStart && b.BookingDay < tomorrow
                            && (b.Status == "Confirmed" || b.Status == "CheckedIn" || b.Status == "Completed"))
                .Select(b => new { b.BookingDay, b.RoleId })
                .ToList();

            var result = new List<DailyVisitorItem>();

            for (int i = days - 1; i >= 0; i--)
            {
                var day = today.AddDays(-i);
                var rows = visitRows.Where(r => r.BookingDay.Date == day).ToList();
                result.Add(new DailyVisitorItem
                {
                    Day = day,
                    Visitors = rows.Select(r => r.RoleId).Distinct().Count(),
                    Bookings = rows.Count
                });
            }

            return result;
        }

        // GET: Admin/Members
        public ActionResult Members(string q)
        {
            var query = db.Roles.Where(r => r.RoleName != MyConstants.RoleAdmin);

            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim();
                query = query.Where(r => r.Name.Contains(term) || r.Email.Contains(term));
            }

            var members = query
                .Select(r => new MemberListItem
                {
                    RoleId = r.RoleId,
                    Name = r.Name,
                    Email = r.Email,
                    TotalBookings = db.Bookings.Count(b => b.RoleId == r.RoleId),
                    ConfirmedBookings = db.Bookings.Count(b => b.RoleId == r.RoleId && (b.Status == "Confirmed" || b.Status == "CheckedIn")),
                    CompletedBookings = db.Bookings.Count(b => b.RoleId == r.RoleId && b.Status == "Completed"),
                    CancelledBookings = db.Bookings.Count(b => b.RoleId == r.RoleId && b.Status == "Cancelled"),
                    TotalSpent = db.Payments
                        .Where(p => p.RoleId == r.RoleId && p.Status == "Paid")
                        .Select(p => (decimal?)p.Amount)
                        .Sum() ?? 0m,
                    LastBookingDay = db.Bookings
                        .Where(b => b.RoleId == r.RoleId)
                        .Select(b => (DateTime?)b.BookingDay)
                        .Max()
                })
                .OrderByDescending(m => m.TotalBookings)
                .ThenBy(m => m.Name)
                .ToList();

            var model = new AdminMembersViewModel
            {
                Query = q,
                TotalMembers = members.Count,
                TotalBookings = members.Sum(m => m.TotalBookings),
                Members = members
            };

            return View(model);
        }

        // GET: Admin/MemberDetails/5
        public ActionResult MemberDetails(int id)
        {
            var member = db.Roles.FirstOrDefault(r => r.RoleId == id && r.RoleName != MyConstants.RoleAdmin);
            if (member == null)
                return HttpNotFound();

            var bookings = db.Bookings
                .Where(b => b.RoleId == id)
                .OrderByDescending(b => b.BookingDay)
                .ThenByDescending(b => b.BookingId)
                .Select(b => new MemberBookingItem
                {
                    BookingId = b.BookingId,
                    FacilityName = b.Facility.Name,
                    BookingDay = b.BookingDay,
                    StartTime = b.StartTime,
                    EndTime = b.EndTime,
                    Status = b.Status,
                    PaymentAmount = b.Payment.Amount,
                    PaymentStatus = b.Payment.Status
                })
                .ToList();

            var model = new AdminMemberDetailsViewModel
            {
                RoleId = member.RoleId,
                Name = member.Name,
                Email = member.Email,
                Bookings = bookings,
                TotalBookings = bookings.Count,
                PendingBookings = bookings.Count(b => b.Status == "Pending"),
                ConfirmedBookings = bookings.Count(b => b.Status == "Confirmed" || b.Status == "CheckedIn"),
                CompletedBookings = bookings.Count(b => b.Status == "Completed"),
                CancelledBookings = bookings.Count(b => b.Status == "Cancelled"),
                TotalSpent = db.Payments
                    .Where(p => p.RoleId == id && p.Status == "Paid")
                    .Select(p => (decimal?)p.Amount)
                    .Sum() ?? 0m,
                UnreadNotifications = db.Notifications.Count(n => n.RoleId == id && n.Status == "Unread")
            };

            return View(model);
        }

        // GET: Admin/CreateMember
        public ActionResult CreateMember()
        {
            return View(new AdminMemberCreateViewModel());
        }

        // POST: Admin/CreateMember
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateMember(AdminMemberCreateViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var email = model.Email.Trim();

            if (db.Roles.Any(r => r.Email == email))
            {
                ModelState.AddModelError("Email", "This email address is already in use.");
                return View(model);
            }

            var userManager = HttpContext.GetOwinContext().GetUserManager<ApplicationUserManager>();
            var user = new ApplicationUser
            {
                UserName = model.UserName.Trim(),
                Email = email,
                FullName = model.Name.Trim()
            };

            var result = userManager.Create(user, model.Password);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError("", error);
                return View(model);
            }

            userManager.AddToRole(user.Id, MyConstants.RoleUser);

            db.Roles.Add(new Role
            {
                Name = user.FullName,
                Email = email,
                Password = "IdentityManagedUser",
                RoleName = MyConstants.RoleUser
            });
            db.SaveChanges();

            TempData["SuccessMessage"] = "Member created.";
            return RedirectToAction("Members");
        }

        // GET: Admin/RoomBlocks
        public ActionResult RoomBlocks()
        {
            return View(FillRoomBlocks(new AdminRoomBlocksViewModel
            {
                BlockDate = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            }));
        }

        // POST: Admin/RoomBlocks
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RoomBlocks(AdminRoomBlocksViewModel model)
        {
            DateTime date;
            TimeSpan start, end;
            var reasons = new[] { "Cleaning", "Repair", "Maintenance", "Other" };

            if (!DateTime.TryParseExact(model.BlockDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date) ||
                !TimeSpan.TryParse(model.StartTime, CultureInfo.InvariantCulture, out start) ||
                !TimeSpan.TryParse(model.EndTime, CultureInfo.InvariantCulture, out end) ||
                start < TimeSpan.Zero || end >= TimeSpan.FromDays(1) || end <= start)
            {
                ModelState.AddModelError("", "Enter a valid date and time range (end after start).");
            }
            else if (date < DateTime.Today)
            {
                ModelState.AddModelError("", "The date cannot be in the past.");
            }
            else if (!db.Facilities.Any(f => f.FacilityId == model.FacilityId))
            {
                ModelState.AddModelError("", "Room problem. Received id: " + model.FacilityId
                    + " | form value: " + Request.Form["FacilityId"]);
            }
            else if (!reasons.Contains(model.Reason))
            {
                ModelState.AddModelError("", "Reason problem. Received: [" + model.Reason
                    + "] | form value: [" + Request.Form["Reason"] + "]");
            }
            else if (model.Note != null && model.Note.Length > 250)
                    {
                        ModelState.AddModelError("", "The note can be at most 250 characters.");
                    }
                    else
                    {
                        var next = date.AddDays(1);

                        // Existing reservations are never overridden silently
                var conflicts = db.Bookings
                    .Where(b => b.FacilityId == model.FacilityId &&
                        b.BookingDay >= date && b.BookingDay < next &&
                        b.Status != "Cancelled" && b.Status != "Completed" &&
                        start < b.EndTime && end > b.StartTime)
                    .Select(b => b.BookingId)
                    .ToList();

                if (conflicts.Any())
                {
                    ModelState.AddModelError("", "This range has reservations (#" + string.Join(", #", conflicts) + "). Cancel them first so that the members are notified.");
                }
                else
                {
                    db.RoomBlocks.Add(new RoomBlock
                    {
                        FacilityId = model.FacilityId,
                        BlockDate = date,
                        StartTime = start,
                        EndTime = end,
                        Reason = model.Reason,
                        Note = model.Note
                    });
                    db.SaveChanges();

                    TempData["SuccessMessage"] = "Time range blocked.";
                    return RedirectToAction("RoomBlocks");
                }
            }

            return View(FillRoomBlocks(model));
        }

        // POST: Admin/DeleteRoomBlock
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteRoomBlock(int id)
        {
            var block = db.RoomBlocks.Find(id);
            if (block == null)
                return HttpNotFound();

            db.RoomBlocks.Remove(block);
            db.SaveChanges();

            TempData["SuccessMessage"] = "Block removed.";
            return RedirectToAction("RoomBlocks");
        }

        private AdminRoomBlocksViewModel FillRoomBlocks(AdminRoomBlocksViewModel model)
        {
            var today = DateTime.Today;

            model.Facilities = db.Facilities
                .OrderBy(f => f.Name)
                .ToList()
                .Select(f => new SelectListItem { Value = f.FacilityId.ToString(), Text = f.Name })
                .ToList();

            model.Blocks = db.RoomBlocks
                .Where(x => x.BlockDate >= today)
                .OrderBy(x => x.BlockDate)
                .ThenBy(x => x.StartTime)
                .Select(x => new RoomBlockItem
                {
                    RoomBlockId = x.RoomBlockId,
                    RoomName = x.Facility.Name,
                    BlockDate = x.BlockDate,
                    StartTime = x.StartTime,
                    EndTime = x.EndTime,
                    Reason = x.Reason,
                    Note = x.Note
                })
                .ToList();

            return model;
        }

        // GET: Admin/EditMember/5
        public ActionResult EditMember(int id)
        {
            var member = db.Roles.FirstOrDefault(r => r.RoleId == id && r.RoleName != MyConstants.RoleAdmin);
            if (member == null)
                return HttpNotFound();

            return View(new AdminMemberEditViewModel
            {
                RoleId = member.RoleId,
                Name = member.Name,
                Email = member.Email
            });
        }

        // POST: Admin/EditMember
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditMember(AdminMemberEditViewModel model)
        {
            var member = db.Roles.FirstOrDefault(r => r.RoleId == model.RoleId && r.RoleName != MyConstants.RoleAdmin);
            if (member == null)
                return HttpNotFound();

            if (!ModelState.IsValid)
                return View(model);

            var oldEmail = member.Email;
            var newEmail = model.Email.Trim();
            var accounts = db.Users.Where(u => u.Email == oldEmail).ToList();
            var accountIds = accounts.Select(u => u.Id).ToList();

            bool emailTaken =
                db.Roles.Any(r => r.Email == newEmail && r.RoleId != member.RoleId) ||
                db.Users.Any(u => u.Email == newEmail && !accountIds.Contains(u.Id));

            if (emailTaken)
            {
                ModelState.AddModelError("Email", "This email address is already in use.");
                return View(model);
            }

            member.Name = model.Name.Trim();
            member.Email = newEmail;

            foreach (var account in accounts)
            {
                account.FullName = member.Name;
                account.Email = newEmail;
            }

            db.SaveChanges();

            TempData["SuccessMessage"] = "Member updated.";
            return RedirectToAction("MemberDetails", new { id = member.RoleId });
        }

        // POST: Admin/DeleteMember
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteMember(int id)
        {
            var member = db.Roles.FirstOrDefault(r => r.RoleId == id && r.RoleName != MyConstants.RoleAdmin);
            if (member == null)
                return HttpNotFound();

            // Members with history are kept so that reservations and revenue stay correct
            if (db.Bookings.Any(b => b.RoleId == id) || db.Payments.Any(p => p.RoleId == id))
            {
                TempData["ErrorMessage"] = "This member has reservation or payment history and cannot be deleted.";
                return RedirectToAction("MemberDetails", new { id });
            }

            var cartItems = db.CartItems.Where(c => c.Cart.RoleId == id).ToList();
            var cartItemIds = cartItems.Select(c => c.CartItemId).ToList();

            db.CartItemAmenities.RemoveRange(
                db.CartItemAmenities.Where(a => cartItemIds.Contains(a.CartItemId)).ToList());
            db.CartItems.RemoveRange(cartItems);
            db.Carts.RemoveRange(db.Carts.Where(c => c.RoleId == id).ToList());
            db.Notifications.RemoveRange(db.Notifications.Where(n => n.RoleId == id).ToList());

            var email = member.Email;
            foreach (var account in db.Users.Where(u => u.Email == email).ToList())
            {
                db.Users.Remove(account);
            }

            db.Roles.Remove(member);
            db.SaveChanges();

            TempData["SuccessMessage"] = "Member deleted.";
            return RedirectToAction("Members");
        }

        // GET: Admin/Statistics
        public ActionResult Statistics()
        {
            var today = DateTime.Today;

            int totalRooms = db.Facilities.Count();
            int availableRooms = db.Facilities.Count(f => f.Status != null && (f.Status.ToLower() == "available" || f.Status.ToLower() == "active"));
            int unavailableRooms = totalRooms - availableRooms;

            double occupancyRate;
            var roomOccupancies = BuildRoomOccupancies(today, out occupancyRate);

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
                RoomOccupancies = roomOccupancies,
                DailyVisitors = BuildDailyVisitors(today, 14),
                AvailableRoomsCount = availableRooms,
                UnavailableRoomsCount = unavailableRooms,
                PopularRoomNames = popularRooms.Select(x => x.RoomName ?? "Unknown Room").ToList(),
                PopularRoomCounts = popularRooms.Select(x => x.Count).ToList()
            };

            var tomorrow = today.AddDays(1);
            model.CheckInsToday = db.Bookings.Count(b => b.CheckInAt >= today && b.CheckInAt < tomorrow);
            model.CheckOutsToday = db.Bookings.Count(b => b.CheckOutAt >= today && b.CheckOutAt < tomorrow);
            model.CurrentlyCheckedIn = db.Bookings.Count(b => b.CheckInAt != null && b.CheckOutAt == null && b.Status == "CheckedIn");
            model.Attendance = db.Bookings
                .Where(b => b.CheckInAt != null)
                .OrderByDescending(b => b.CheckInAt)
                .Take(50)
                .Select(b => new AttendanceItem
                {
                    BookingId = b.BookingId,
                    MemberName = b.RoleUser.Name,
                    RoomName = b.Facility.Name,
                    BookingDay = b.BookingDay,
                    StartTime = b.StartTime,
                    EndTime = b.EndTime,
                    CheckInAt = b.CheckInAt,
                    CheckOutAt = b.CheckOutAt
                })
                .ToList();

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
        // With no query string the page shows TODAY's reservations; any filter (even "all dates") overrides that.
        public ActionResult Reservations(DateTime? bookingDate, int? facilityId, string status)
        {
            var now = DateTime.Now;
            var today = now.Date;

            if (Request.QueryString.Count == 0)
            {
                bookingDate = today;
            }

            var query = db.Bookings.AsQueryable();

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

            var reservations = LoadReservationItems(query, now);

            var model = new AdminReservationFilterViewModel
            {
                BookingDate = bookingDate,
                FacilityId = facilityId,
                Status = status ?? "All",
                IsToday = bookingDate.HasValue && bookingDate.Value.Date == today,
                ActiveNowCount = reservations.Count(r => r.IsActiveNow),
                Facilities = db.Facilities
                    .OrderBy(f => f.Name)
                    .Select(f => new SelectListItem
                    {
                        Value = f.FacilityId.ToString(),
                        Text = f.Name
                    })
                    .ToList(),
                Statuses = new[] { "All", "Pending", "Confirmed", "CheckedIn", "Completed", "Cancelled" }
                    .Select(st => new SelectListItem
                    {
                        Value = st,
                        Text = st
                    })
                    .ToList(),
                Reservations = reservations
            };

            return View(model);
        }

        // Loads reservation rows with member/payment info, equipment and a time-based state.
        private List<TodayBookingItem> LoadReservationItems(IQueryable<Booking> source, DateTime now)
        {
            var today = now.Date;
            var nowTime = now.TimeOfDay;

            var items = source
                .OrderByDescending(b => b.BookingDay)
                .ThenBy(b => b.StartTime)
                .Select(b => new TodayBookingItem
                {
                    BookingId = b.BookingId,
                    FacilityId = b.FacilityId,
                    BookingDay = b.BookingDay,
                    FacilityName = b.Facility.Name,
                    FacilityType = b.Facility.Type,
                    MemberName = b.RoleUser.Name,
                    MemberEmail = b.RoleUser.Email,
                    StartTime = b.StartTime,
                    EndTime = b.EndTime,
                    Status = b.Status,
                    PaymentAmount = b.Payment.Amount,
                    PaymentStatus = b.Payment.Status,
                    CheckInAt = b.CheckInAt,
                    CheckOutAt = b.CheckOutAt
                })
                .ToList();

            if (items.Count == 0)
                return items;

            var ids = items.Select(t => t.BookingId).ToList();
            var amenityRows = db.BookingAmenities
                .Where(ba => ids.Contains(ba.BookingId))
                .Select(ba => new { ba.BookingId, ba.Amenity.AmenityName })
                .ToList();

            foreach (var t in items)
            {
                t.Amenities = amenityRows
                    .Where(r => r.BookingId == t.BookingId)
                    .Select(r => r.AmenityName)
                    .ToList();

                var day = t.BookingDay.Date;

                if (t.Status == "Cancelled")
                {
                    t.TimeState = "Cancelled";
                    t.IsActiveNow = false;
                    continue;
                }

                bool finished = t.Status == "Completed" || t.CheckOutAt.HasValue
                    || day < today || (day == today && t.EndTime <= nowTime);
                bool started = day < today || (day == today && t.StartTime <= nowTime);

                t.TimeState = finished ? "Finished" : (started ? "In progress" : "Upcoming");
                t.IsActiveNow = !finished && started && day == today;
            }

            return items;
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
                Amenities = db.BookingAmenities
                    .Where(ba => ba.BookingId == id)
                    .Select(ba => ba.Amenity.AmenityName)
                    .ToList()
            };

            return View(model);
        }

        // POST: Admin/ChangeReservationStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ChangeReservationStatus(int bookingId, string newStatus)
        {
            var allowedStatuses = new[] { "Pending", "Confirmed", "CheckedIn", "Completed", "Cancelled" };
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