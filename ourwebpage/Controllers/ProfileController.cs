using System;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.Owin;
using ourwebpage.Models;

namespace ourwebpage.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private ApplicationDbContext db = new ApplicationDbContext();
        private ApplicationUserManager _userManager;

        public ApplicationUserManager UserManager
        {
            get => _userManager ?? HttpContext.GetOwinContext().GetUserManager<ApplicationUserManager>();
            private set => _userManager = value;
        }

        private async Task<ApplicationUser> GetCurrentIdentityUserAsync()
        {
            var userId = User.Identity.GetUserId();

            if (string.IsNullOrEmpty(userId))
            {
                return null;
            }

            return await UserManager.FindByIdAsync(userId);
        }

        private async Task<Role> GetCurrentRoleUserAsync(ApplicationUser identityUser)
        {
            if (identityUser == null || string.IsNullOrEmpty(identityUser.Email))
            {
                return null;
            }

            return await db.Roles.FirstOrDefaultAsync(r => r.Email == identityUser.Email);
        }

        private bool IsOwnBooking(Booking booking)
        {
            var identityUser = UserManager.FindById(User.Identity.GetUserId());

            if (identityUser == null || string.IsNullOrEmpty(identityUser.Email))
            {
                return false;
            }

            var email = identityUser.Email;

            return db.Roles.Any(r => r.RoleId == booking.RoleId && r.Email == email);
        }

        // GET: Profile/Index
        public async Task<ActionResult> Index()
        {
            var identityUser = await GetCurrentIdentityUserAsync();
            var roleUser = await GetCurrentRoleUserAsync(identityUser);

            if (roleUser == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var today = DateTime.Today;

            var userBookings = await db.Bookings
                .Include(b => b.Facility)
                .Where(b => b.RoleId == roleUser.RoleId)
                .OrderBy(b => b.BookingDay)
                .ThenBy(b => b.StartTime)
                .ToListAsync();

            // A checked-in reservation stays active until check-out, even after its day has passed
            var activeBookings = userBookings
                .Where(x => (x.Status == "CheckedIn" && !x.CheckOutAt.HasValue) ||
                    (x.BookingDay >= today &&
                    x.Status != "Cancelled" &&
                    x.Status != "Completed"))
                .ToList();

            var pastBookings = userBookings
                .Where(x => !activeBookings.Contains(x))
                .OrderByDescending(x => x.BookingDay)
                .ThenByDescending(x => x.StartTime)
                .ToList();

            var unreadCount = await db.Notifications
                .CountAsync(n => n.RoleId == roleUser.RoleId &&
                    n.Status == "Unread");

            var vm = new ProfileIndexViewModel
            {
                UserName = identityUser.UserName,
                UserProfile = roleUser,

                EditModel = new ProfileEditViewModel
                {
                    RoleId = roleUser.RoleId,
                    UserName = identityUser.UserName,
                    Name = roleUser.Name,
                    Email = roleUser.Email,
                    RoleName = roleUser.RoleName
                },

                ActiveBookings = activeBookings,
                PastBookings = pastBookings,
                UnreadNotificationCount = unreadCount
            };

            return View(vm);
        }

        // POST: Profile/CancelBooking
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> CancelBooking(int id)
        {
            var identityUser = await GetCurrentIdentityUserAsync();
            var roleUser = await GetCurrentRoleUserAsync(identityUser);

            if (roleUser == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var booking = await db.Bookings
                .Include(b => b.Facility)
                .FirstOrDefaultAsync(b => b.BookingId == id);

            if (booking == null)
            {
                return HttpNotFound();
            }

            if (booking.RoleId != roleUser.RoleId)
            {
                return new HttpUnauthorizedResult();
            }

            // Check reservation status
            if (booking.Status != "Confirmed" &&
                booking.Status != "Pending")
            {
                TempData["ErrorMessage"] =
                    "This reservation cannot be cancelled.";

                return RedirectToAction("Index");
            }

            // Check cancellation time
            DateTime bookingStart =
                booking.BookingDay.Date + booking.StartTime;

            if (bookingStart < DateTime.Now.AddHours(24))
            {
                TempData["ErrorMessage"] =
                    "Reservations must be cancelled at least 24 hours before the start time.";

                return RedirectToAction("Index");
            }

            // Cancel reservation
            booking.Status = "Cancelled";

            // Create cancellation notification
            var notification = new Notification
            {
                RoleId = roleUser.RoleId,
                Title = "Reservation Cancelled",

                Message = "Your reservation for " +
                    booking.Facility.Name + " on " +
                    booking.BookingDay.ToString("dd.MM.yyyy") +
                    " has been cancelled.",

                Date = DateTime.Today,
                Time = DateTime.Now.TimeOfDay,
                Status = "Unread"
            };

            db.Notifications.Add(notification);

            await db.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Reservation has been cancelled.";

            return RedirectToAction("Index");
        }

        // GET: Profile/Edit
        public async Task<ActionResult> Edit()
        {
            var identityUser = await GetCurrentIdentityUserAsync();
            var roleUser = await GetCurrentRoleUserAsync(identityUser);

            if (roleUser == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var model = new ProfileEditViewModel
            {
                RoleId = roleUser.RoleId,
                UserName = identityUser.UserName,
                Name = roleUser.Name,
                Email = roleUser.Email,
                RoleName = roleUser.RoleName
            };

            return View(model);
        }

        // POST: Profile/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Edit(ProfileEditViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = string.Join(" ", ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage));

                return RedirectToAction("Index");
            }

            var identityUser = await GetCurrentIdentityUserAsync();
            var roleUser = await GetCurrentRoleUserAsync(identityUser);

            if (roleUser == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var newEmail = model.Email.Trim();

            // The e-mail links the account to its reservations, so it must be unique
            bool emailTaken =
                await db.Users.AnyAsync(u => u.Email == newEmail && u.Id != identityUser.Id) ||
                await db.Roles.AnyAsync(r => r.Email == newEmail && r.RoleId != roleUser.RoleId);

            if (emailTaken)
            {
                TempData["ErrorMessage"] = "This email address is already in use.";
                return RedirectToAction("Index");
            }

            identityUser.FullName = model.Name;
            identityUser.Email = newEmail;

            var result = await UserManager.UpdateAsync(identityUser);

            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] = string.Join(" ", result.Errors);
                return RedirectToAction("Index");
            }

            roleUser.Name = model.Name;
            roleUser.Email = newEmail;

            await db.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Profile updated successfully.";

            return RedirectToAction("Index");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }

            base.Dispose(disposing);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CheckIn(int id)
        {
            var booking = db.Bookings.Find(id);

            if (booking == null)
            {
                return HttpNotFound();
            }

            if (!IsOwnBooking(booking))
            {
                return new HttpUnauthorizedResult();
            }

            if (booking.Status == "Cancelled" ||
                booking.Status == "Completed" ||
                booking.CheckInAt.HasValue)
            {
                TempData["ErrorMessage"] =
                    "This reservation cannot be checked in.";

                return RedirectToAction("Index");
            }

            DateTime scheduledStart =
                booking.BookingDay.Date + booking.StartTime;

            DateTime earliestCheckIn =
                scheduledStart.AddMinutes(-5);

            DateTime now = DateTime.Now;

            if (now < earliestCheckIn)
            {
                TempData["ErrorMessage"] =
                    $"Check-in opens at {earliestCheckIn:dd MMM yyyy HH:mm} (5 minutes before start time).";

                return RedirectToAction("Index");
            }

            if (now >= booking.BookingDay.Date + booking.EndTime)
            {
                TempData["ErrorMessage"] =
                    "Check-in is closed because this reservation has already ended.";

                return RedirectToAction("Index");
            }

            booking.CheckInAt = now;
            booking.Status = "CheckedIn";

            db.SaveChanges();

            TempData["SuccessMessage"] =
                "Check-in time recorded.";

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CheckOut(int id)
        {
            var booking = db.Bookings.Find(id);

            if (booking == null)
            {
                return HttpNotFound();
            }

            if (!IsOwnBooking(booking))
            {
                return new HttpUnauthorizedResult();
            }

            if (booking.Status == "Cancelled")
            {
                TempData["ErrorMessage"] =
                    "This reservation has been cancelled.";

                return RedirectToAction("Index");
            }

            if (!booking.CheckInAt.HasValue &&
                booking.Status != "CheckedIn")
            {
                TempData["ErrorMessage"] =
                    "You must check in before checking out.";

                return RedirectToAction("Index");
            }

            if (booking.CheckOutAt.HasValue ||
                booking.Status == "Completed")
            {
                TempData["ErrorMessage"] =
                    "Check-out has already been completed.";

                return RedirectToAction("Index");
            }

            booking.CheckOutAt = DateTime.Now;
            booking.Status = "Completed";

            db.SaveChanges();

            TempData["SuccessMessage"] =
                "Check-out time recorded.";

            return RedirectToAction("Index");
        }
    }
}