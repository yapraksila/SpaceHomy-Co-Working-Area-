using System;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using ourwebpage.Models;
using ourwebpage.Services;

namespace ourwebpage.Controllers
{
    [Authorize]
    public class PaymentController : Controller
    {
        private const string PaymentMethodName = "Credit Card";

        private readonly ICheckoutService checkoutService = new CheckoutService();

        // GET: Payment/Index  (order summary + card form)
        [HttpGet]
        public ActionResult Index()
        {
            int roleId;
            if (!TryGetRoleId(out roleId))
            {
                return HttpNotFound();
            }

            var summary = BuildSummary(roleId);

            if (!summary.Items.Any())
            {
                TempData["Error"] = "Your cart is empty.";
                return RedirectToAction("Index", "Cart");
            }

            return View(new PaymentViewModel { Summary = summary });
        }

        // POST: Payment/Process
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Process(
            [Bind(Include = "CardHolderName,CardNumber,ExpiryDate,Cvv")]
            PaymentViewModel model)
        {
            int roleId;
            if (!TryGetRoleId(out roleId))
            {
                return HttpNotFound();
            }

            if (model == null)
            {
                return RedirectToAction("Index");
            }

            // ---- server side card validation ----
            string digits = new string(
                (model.CardNumber ?? "").Where(char.IsDigit).ToArray());

            if (!string.IsNullOrEmpty(model.CardHolderName) &&
                !Regex.IsMatch(model.CardHolderName.Trim(),
                    @"^[\p{L}][\p{L} .'\-]{2,99}$"))
            {
                ModelState.AddModelError("CardHolderName",
                    "Name can only contain letters and spaces.");
            }

            if (!string.IsNullOrEmpty(model.CardNumber) &&
                (digits.Length < 13 || digits.Length > 19 || !PassesLuhn(digits)))
            {
                ModelState.AddModelError("CardNumber",
                    "Please enter a valid card number.");
            }

            if (!string.IsNullOrEmpty(model.ExpiryDate) &&
                !IsExpiryValid(model.ExpiryDate))
            {
                ModelState.AddModelError("ExpiryDate",
                    "Expiry date is invalid or the card has expired.");
            }

            if (!string.IsNullOrEmpty(model.Cvv) &&
                !Regex.IsMatch(model.Cvv.Trim(), @"^\d{3,4}$"))
            {
                ModelState.AddModelError("Cvv", "CVV must be 3 or 4 digits.");
            }

            if (!ModelState.IsValid)
            {
                // Card number / CVV are never sent back to the browser:
                // the view renders those two inputs empty (plain <input>).
                model.CardNumber = null;
                model.Cvv = null;
                ModelState.AddModelError("",
                    "Please correct the highlighted fields.");

                model.Summary = BuildSummary(roleId);

                if (!model.Summary.Items.Any())
                {
                    TempData["Error"] = "Your cart is empty.";
                    return RedirectToAction("Index", "Cart");
                }

                return View("Index", model);
            }

            // ---- the amount is always calculated on the server ----
            var summary = BuildSummary(roleId);

            if (!summary.Items.Any())
            {
                TempData["Error"] = "Your cart is empty.";
                return RedirectToAction("Index", "Cart");
            }

            // ---- simulated payment gateway ----
            bool approved = SimulateGateway(digits);

            // Card data is not used after this point and is never saved
            model.CardNumber = null;
            model.Cvv = null;

            using (var db = new ApplicationDbContext())
            {
                var payment = new Payment
                {
                    RoleId = roleId,
                    Amount = summary.Total,
                    Currency = "TRY",
                    PaymentMethod = PaymentMethodName,
                    Status = approved ? "Paid" : "Failed",
                    CreatedAt = DateTime.Now
                };

                db.Payments.Add(payment);
                db.SaveChanges();

                if (!approved)
                {
                    TempData["FailReason"] =
                        "Your card was declined and you were not charged. " +
                        "Your cart has been kept, so you can try again.";

                    return RedirectToAction("Fail",
                        new { paymentId = payment.PaymentId });
                }

                try
                {
                    // Elif's part: creates the bookings and links them to
                    // this payment, empties the cart, sends notifications
                    checkoutService.ProcessCheckout(roleId, payment.PaymentId);

                    return RedirectToAction("Success",
                        new { paymentId = payment.PaymentId });
                }
                catch (Exception)
                {
                    // e.g. the slot was taken by someone else meanwhile.
                    // Nothing was booked (rolled back), so mark the payment failed.
                    payment.Status = "Failed";
                    db.SaveChanges();

                    TempData["FailReason"] =
                        "Your reservation could not be completed, the selected " +
                        "time may no longer be available. You were not charged. " +
                        "Please check your cart.";

                    return RedirectToAction("Fail",
                        new { paymentId = payment.PaymentId });
                }
            }
        }

        // GET: Payment/Success?paymentId=5
        [HttpGet]
        public ActionResult Success(int paymentId)
        {
            return ShowResult(paymentId, expectPaid: true);
        }

        // GET: Payment/Fail?paymentId=5
        [HttpGet]
        public ActionResult Fail(int paymentId)
        {
            ViewBag.Reason = TempData["FailReason"] as string;
            return ShowResult(paymentId, expectPaid: false);
        }

        // ---------- Helpers ----------

        private ActionResult ShowResult(int paymentId, bool expectPaid)
        {
            int roleId;
            if (!TryGetRoleId(out roleId))
            {
                return HttpNotFound();
            }

            using (var db = new ApplicationDbContext())
            {
                // The payment must belong to the logged in user
                var payment = db.Payments.FirstOrDefault(p =>
                    p.PaymentId == paymentId && p.RoleId == roleId);

                if (payment == null)
                {
                    return HttpNotFound();
                }

                bool isPaid = payment.Status == "Paid";

                if (isPaid != expectPaid)
                {
                    return RedirectToAction(isPaid ? "Success" : "Fail",
                        new { paymentId });
                }

                var vm = new PaymentResultViewModel
                {
                    PaymentId = payment.PaymentId,
                    Amount = payment.Amount,
                    Currency = payment.Currency,
                    PaymentMethod = payment.PaymentMethod,
                    Status = payment.Status,
                    CreatedAt = payment.CreatedAt
                };

                if (isPaid)
                {
                    vm.Bookings = db.Bookings
                        .Where(b => b.PaymentId == paymentId &&
                                    b.RoleId == roleId)
                        .OrderBy(b => b.BookingDay)
                        .ThenBy(b => b.StartTime)
                        .Select(b => new PaymentBookingItem
                        {
                            BookingId = b.BookingId,
                            FacilityName = b.Facility.Name,
                            BookingDay = b.BookingDay,
                            StartTime = b.StartTime,
                            EndTime = b.EndTime
                        })
                        .ToList();
                }

                return View(isPaid ? "Success" : "Fail", vm);
            }
        }

        // Cart lines for the summary; the total comes from Elif's
        // CalculateCartTotal so both pages show the same price.
        private CheckoutSummary BuildSummary(int roleId)
        {
            var summary = new CheckoutSummary();

            using (var db = new ApplicationDbContext())
            {
                var items = db.CartItems
                    .Include(c => c.Facility)
                    .Include(c => c.CartItemAmenities.Select(a => a.Amenity))
                    .Where(c => c.Cart.RoleId == roleId)
                    .OrderBy(c => c.BookingDate)
                    .ThenBy(c => c.StartTime)
                    .ToList();

                foreach (var item in items)
                {
                    decimal hours = (decimal)
                        (item.EndTime - item.StartTime).TotalHours;

                    var line = new CheckoutSummaryItem
                    {
                        CartItemId = item.CartItemId,
                        FacilityName = item.Facility.Name,
                        FacilityType = item.Facility.Type,
                        BookingDate = item.BookingDate.Date,
                        StartTime = item.StartTime,
                        EndTime = item.EndTime,
                        Hours = hours,
                        HourlyPrice = item.Facility.Price,
                        RoomPrice = hours * item.Facility.Price
                    };

                    foreach (var a in item.CartItemAmenities)
                    {
                        line.Amenities.Add(new CheckoutSummaryAmenity
                        {
                            Name = a.Amenity.AmenityName,
                            Price = a.Amenity.ExtraPrice
                        });
                    }

                    line.ItemTotal = line.RoomPrice +
                        line.Amenities.Sum(a => a.Price);

                    summary.Items.Add(line);
                }
            }

            summary.Total = checkoutService.CalculateCartTotal(roleId);

            return summary;
        }

        // Identity user -> Roles table row (linked by e-mail, same as Booking)
        private bool TryGetRoleId(out int roleId)
        {
            roleId = 0;

            using (var db = new ApplicationDbContext())
            {
                string userId = User.Identity.GetUserId();

                string email = db.Users
                    .Where(u => u.Id == userId)
                    .Select(u => u.Email)
                    .FirstOrDefault();

                if (email == null)
                {
                    return false;
                }

                var id = db.Roles
                    .Where(r => r.Email == email)
                    .Select(r => (int?)r.RoleId)
                    .FirstOrDefault();

                if (!id.HasValue)
                {
                    return false;
                }

                roleId = id.Value;
                return true;
            }
        }

        // Luhn checksum
        private static bool PassesLuhn(string digits)
        {
            int sum = 0;
            bool alternate = false;

            for (int i = digits.Length - 1; i >= 0; i--)
            {
                int n = digits[i] - '0';

                if (alternate)
                {
                    n *= 2;
                    if (n > 9) n -= 9;
                }

                sum += n;
                alternate = !alternate;
            }

            return sum % 10 == 0;
        }

        // MM/YY, valid until the last day of that month
        private static bool IsExpiryValid(string value)
        {
            var m = Regex.Match(value.Trim(),
                @"^(0[1-9]|1[0-2])\s*/\s*(\d{2})$");

            if (!m.Success)
            {
                return false;
            }

            int month = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            int year = 2000 + int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);

            var firstOfNextMonth = new DateTime(year, month, 1).AddMonths(1);

            return firstOfNextMonth > DateTime.Now &&
                   year <= DateTime.Now.Year + 20;
        }

        // Fake bank: card numbers ending in 0002 are declined (to test the
        // failed payment flow). Everything else is approved. No real money.
        private static bool SimulateGateway(string digits)
        {
            return !digits.EndsWith("0002");
        }
    }
}
