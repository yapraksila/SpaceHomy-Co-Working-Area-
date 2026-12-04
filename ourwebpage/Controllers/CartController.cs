using System;
using System.Linq;
using System.Data;
using System.Data.Entity;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using ourwebpage.Models;
using ourwebpage.Services;

namespace ourwebpage.Controllers
{
    [Authorize]
    public class CartController : Controller
    {
        private readonly IAvailabilityService availabilityService =
            new AvailabilityService();

        // Show cart items
        public ActionResult Index()
        {
            using (var db = new ApplicationDbContext())
            {
                db.Configuration.LazyLoadingEnabled = false;
                db.Configuration.ProxyCreationEnabled = false;

                string userId = User.Identity.GetUserId();

                var user = db.Users.FirstOrDefault(u => u.Id == userId);

                if (user == null)
                {
                    return HttpNotFound();
                }

                var role = db.Roles.FirstOrDefault(r => r.Email == user.Email);

                if (role == null)
                {
                    return HttpNotFound();
                }

                var items = db.CartItems
                       .Include(c => c.Facility)
                       .Where(c => c.Cart.RoleId == role.RoleId)
                       .ToList();

                foreach (var item in items)
                {
                    item.CartItemAmenities = db.CartItemAmenities
                        .Include(a => a.Amenity)
                        .Where(a => a.CartItemId == item.CartItemId)
                        .ToList();

                }
                return View(items);
            }
        }

        // Remove item from cart
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Remove(int id)
        {
            using (var db = new ApplicationDbContext())
            {
                string userId = User.Identity.GetUserId();

                var user = db.Users.FirstOrDefault(u => u.Id == userId);

                if (user == null)
                {
                    return HttpNotFound();
                }

                var role = db.Roles.FirstOrDefault(r => r.Email == user.Email);

                if (role == null)
                {
                    return HttpNotFound();
                }

                var item = db.CartItems.FirstOrDefault(c =>
                    c.CartItemId == id &&
                    c.Cart.RoleId == role.RoleId);

                if (item == null)
                {
                    return HttpNotFound();
                }

                var amenities = db.CartItemAmenities
                    .Where(a => a.CartItemId == id)
                    .ToList();

                db.CartItemAmenities.RemoveRange(amenities);
                db.CartItems.Remove(item);

                db.SaveChanges();

                return RedirectToAction("Index");
            }
        }

        // Add reservation to cart
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Add(int facilityId, DateTime bookingDay,
            TimeSpan startTime, TimeSpan endTime, int[] amenityIds)
        {
            if (!ModelState.IsValid)
            {
                return Json(new
                {
                    success = false,
                    message = "Invalid reservation information."
                });
            }

            using (var db = new ApplicationDbContext())
            {
                // Find current user
                string userId = User.Identity.GetUserId();

                var user = db.Users.FirstOrDefault(u => u.Id == userId);

                if (user == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "User not found."
                    });
                }

                var role = db.Roles.FirstOrDefault(
                    r => r.Email == user.Email);

                if (role == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "User role not found."
                    });
                }

                using (var transaction = db.Database.BeginTransaction(
                    IsolationLevel.Serializable))
                {
                    try
                    {
                        // Find facility
                        var facility = db.Facilities
                            .Include(f => f.Amenities)
                            .FirstOrDefault(f => f.FacilityId == facilityId);

                        if (facility == null ||
                            !string.Equals(facility.Status, "Available",
                                StringComparison.OrdinalIgnoreCase))
                        {
                            return Json(new
                            {
                                success = false,
                                message = "Room is not available."
                            });
                        }

                        // Check availability
                        if (!availabilityService.IsAvailable(
                            facilityId, bookingDay, startTime, endTime))
                        {
                            return Json(new
                            {
                                success = false,
                                message = "Selected time is not available."
                            });
                        }

                        DateTime day = bookingDay.Date;

                        // Check booking conflict
                        bool bookingExists = db.Bookings.Any(b =>
                            b.FacilityId == facilityId &&
                            DbFunctions.TruncateTime(b.BookingDay) == day &&
                            b.Status != "Cancelled" &&
                            startTime < b.EndTime &&
                            endTime > b.StartTime);

                        // Check cart conflict
                        bool cartExists = db.CartItems.Any(c =>
                            c.FacilityId == facilityId &&
                            DbFunctions.TruncateTime(c.BookingDate) == day &&
                            startTime < c.EndTime &&
                            endTime > c.StartTime);

                        if (bookingExists || cartExists)
                        {
                            return Json(new
                            {
                                success = false,
                                message = "Selected time is already reserved."
                            });
                        }

                        // Get selected amenities
                        var selectedIds = (amenityIds ?? new int[0])
                            .Distinct()
                            .ToList();

                        var selectedAmenities = facility.Amenities
                            .Where(a => selectedIds.Contains(a.AmenityId))
                            .ToList();

                        if (selectedAmenities.Count != selectedIds.Count)
                        {
                            return Json(new
                            {
                                success = false,
                                message = "Invalid amenity selection."
                            });
                        }

                        // Find or create cart
                        var cart = db.Carts.FirstOrDefault(
                            c => c.RoleId == role.RoleId);

                        if (cart == null)
                        {
                            cart = new Cart
                            {
                                RoleId = role.RoleId
                            };

                            db.Carts.Add(cart);
                            db.SaveChanges();
                        }

                        // Create cart item
                        var cartItem = new CartItem
                        {
                            CartId = cart.CartId,
                            FacilityId = facilityId,
                            BookingDate = day,
                            StartTime = startTime,
                            EndTime = endTime
                        };

                        db.CartItems.Add(cartItem);
                        db.SaveChanges();

                        // Save amenities
                        foreach (var amenity in selectedAmenities)
                        {
                            db.CartItemAmenities.Add(new CartItemAmenity
                            {
                                CartItemId = cartItem.CartItemId,
                                AmenityId = amenity.AmenityId
                            });
                        }

                        // Calculate total price
                        decimal hours =
                            (decimal)(endTime - startTime).TotalHours;

                        decimal roomPrice = hours * facility.Price;

                        decimal amenitiesPrice = selectedAmenities
                            .Sum(a => a.ExtraPrice);

                        decimal totalPrice = roomPrice + amenitiesPrice;

                        db.SaveChanges();
                        transaction.Commit();

                        return Json(new
                        {
                            success = true,
                            message = "Reservation added to cart.",
                            totalPrice = totalPrice,
                            currency = facility.Currency
                        });
                    }
                    catch (Exception)
                    {
                        transaction.Rollback();

                        return Json(new
                        {
                            success = false,
                            message = "An error occurred while adding to cart."
                        });
                    }
                }
            }
        }
        // Update reservation time
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateTime(int id, TimeSpan startTime, TimeSpan endTime)
        {
            using (var db = new ApplicationDbContext())
            {
                string userId = User.Identity.GetUserId();

                var user = db.Users.FirstOrDefault(u => u.Id == userId);

                if (user == null)
                {
                    return HttpNotFound();
                }

                var role = db.Roles.FirstOrDefault(r => r.Email == user.Email);

                if (role == null)
                {
                    return HttpNotFound();
                }

                using (var transaction = db.Database.BeginTransaction(
                    IsolationLevel.Serializable))
                {
                    var item = db.CartItems.FirstOrDefault(c =>
                        c.CartItemId == id &&
                        c.Cart.RoleId == role.RoleId);

                    if (item == null)
                    {
                        return HttpNotFound();
                    }

                    DateTime day = item.BookingDate.Date;

                    if (!ModelState.IsValid ||
                        day < DateTime.Today ||
                        startTime < TimeSpan.Zero ||
                        endTime >= TimeSpan.FromDays(1) ||
                        endTime <= startTime ||
                        (day == DateTime.Today &&
                        startTime < DateTime.Now.TimeOfDay))
                    {
                        TempData["Error"] = "Invalid reservation time.";
                        return RedirectToAction("Index");
                    }

                    var facility = db.Facilities.Find(item.FacilityId);

                    if (facility == null ||
                        !string.Equals(facility.Status, "Available",
                            StringComparison.OrdinalIgnoreCase))
                    {
                        TempData["Error"] = "Room is not available.";
                        return RedirectToAction("Index");
                    }

                    string dayName = day.DayOfWeek.ToString();

                    var operatingHours = db.OperatingHours.FirstOrDefault(o =>
                        o.FacilityId == item.FacilityId &&
                        o.DayOfWeek == dayName);

                    if (operatingHours == null ||
                        operatingHours.IsClosed ||
                        !operatingHours.OpenTime.HasValue ||
                        !operatingHours.CloseTime.HasValue ||
                        startTime < operatingHours.OpenTime.Value ||
                        endTime > operatingHours.CloseTime.Value)
                    {
                        TempData["Error"] = "Outside operating hours.";
                        return RedirectToAction("Index");
                    }

                    bool bookingExists = db.Bookings.Any(b =>
                        b.FacilityId == item.FacilityId &&
                        DbFunctions.TruncateTime(b.BookingDay) == day &&
                        b.Status != "Cancelled" &&
                        startTime < b.EndTime &&
                        endTime > b.StartTime);

                    bool cartExists = db.CartItems.Any(c =>
                        c.CartItemId != id &&
                        c.FacilityId == item.FacilityId &&
                        DbFunctions.TruncateTime(c.BookingDate) == day &&
                        startTime < c.EndTime &&
                        endTime > c.StartTime);

                    bool blocked = db.RoomBlocks.Any(x =>
                        x.FacilityId == item.FacilityId &&
                        DbFunctions.TruncateTime(x.BlockDate) == day &&
                        startTime < x.EndTime &&
                        endTime > x.StartTime);

                    if (bookingExists || cartExists || blocked)
                    {
                        TempData["Error"] = "Selected time is not available.";
                        return RedirectToAction("Index");
                    }

                    item.StartTime = startTime;
                    item.EndTime = endTime;

                    db.SaveChanges();
                    transaction.Commit();

                    TempData["Success"] = "Reservation time updated.";
                }
            }

            return RedirectToAction("Index");
        }

        // Clear shopping cart
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Clear()
        {
            using (var db = new ApplicationDbContext())
            {
                string userId = User.Identity.GetUserId();

                var user = db.Users.FirstOrDefault(u => u.Id == userId);

                if (user == null)
                {
                    return HttpNotFound();
                }

                var role = db.Roles.FirstOrDefault(r => r.Email == user.Email);

                if (role == null)
                {
                    return HttpNotFound();
                }

                using (var transaction = db.Database.BeginTransaction(
                    IsolationLevel.Serializable))
                {
                    var items = db.CartItems
                        .Where(c => c.Cart.RoleId == role.RoleId)
                        .ToList();

                    foreach (var item in items)
                    {
                        var amenities = db.CartItemAmenities
                            .Where(a => a.CartItemId == item.CartItemId)
                            .ToList();

                        db.CartItemAmenities.RemoveRange(amenities);
                    }

                    db.SaveChanges();

                    db.CartItems.RemoveRange(items);

                    db.SaveChanges();
                    transaction.Commit();
                }

                TempData["Success"] = "Your cart has been cleared.";
            }

            return RedirectToAction("Index");
        }
    }
}