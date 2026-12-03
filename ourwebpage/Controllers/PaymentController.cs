using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.Owin;
using ourwebpage.Helpers;
using ourwebpage.Models;
using ourwebpage.Services;

namespace ourwebpage.Controllers
{
    [Authorize]
    public class PaymentController : Controller
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();
        private readonly ICheckoutService _checkoutService;
        private ApplicationUserManager _userManager;

        public PaymentController(ICheckoutService checkoutService)
        {
            _checkoutService = checkoutService;
        }

        public PaymentController()
        {
            _checkoutService = new CheckoutService();
        }

        public ApplicationUserManager UserManager
        {
            get => _userManager ?? HttpContext.GetOwinContext().GetUserManager<ApplicationUserManager>();
            private set => _userManager = value;
        }

        // GET: Payment/Index
        public ActionResult Index(List<int> selectedAmenityIds = null)
        {
            var roleUser = GetCurrentRoleUser();
            if (roleUser == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var model = BuildCheckoutViewModel(roleUser, selectedAmenityIds);
            return View(model);
        }

        // POST: Payment/Process
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Process(PaymentCheckoutViewModel model)
        {
            var roleUser = GetCurrentRoleUser();
            if (roleUser == null)
            {
                return RedirectToAction("Login", "Account");
            }

            // 1. Validate Card Details (Luhn, Expiry, CVV) - NEVER store card info in DB
            bool isCardValid = CardValidator.IsValidCardNumber(model.CardNumber);
            bool isExpiryValid = CardValidator.IsValidExpiry(model.ExpiryMonth, model.ExpiryYear);
            bool isCvvValid = CardValidator.IsValidCvv(model.Cvv);

            if (!isCardValid)
                ModelState.AddModelError("CardNumber", "Invalid card number (Luhn check failed).");

            if (!isExpiryValid)
                ModelState.AddModelError("ExpiryMonth", "Card expiration date is invalid or expired.");

            if (!isCvvValid)
                ModelState.AddModelError("Cvv", "Invalid CVV code.");

            decimal totalAmount = _checkoutService != null
                ? _checkoutService.CalculateCartTotal(roleUser.RoleId, model.SelectedAmenityIds)
                : model.TotalAmount;

            if (!ModelState.IsValid)
            {
                var failedPayment = new Payment
                {
                    RoleId = roleUser.RoleId,
                    Amount = totalAmount,
                    Currency = "TRY",
                    PaymentMethod = "CreditCard",
                    Status = "Failed",
                    CreatedAt = DateTime.Now
                };
                db.Payments.Add(failedPayment);
                db.SaveChanges();

                TempData["FailReason"] = "Card validation failed. Please check your card number, expiration date, or CVV.";
                return RedirectToAction("Fail");
            }

            try
            {
                // 2. Trigger Person 3's ICheckoutService (creates Payment, Booking, BookingAmenities, Notification and clears Cart)
                Booking createdBooking = _checkoutService.ProcessCheckout(
                    roleUser.RoleId,
                    "CreditCard",
                    model.SelectedAmenityIds
                );

                // 3. Payment notification (without card details)
                var now = DateTime.Now;
                string bookingInfo = createdBooking != null ? $" (Booking #{createdBooking.BookingId})" : "";
                db.Notifications.Add(new Notification
                {
                    RoleId = roleUser.RoleId,
                    Title = "Payment Successful",
                    Message = $"Your payment of {totalAmount:N2} TRY{bookingInfo} has been completed successfully.",
                    Date = now.Date,
                    Time = now.TimeOfDay,
                    Status = "Unread"
                });
                db.SaveChanges();

                TempData["PaymentId"] = createdBooking != null ? (int?)createdBooking.PaymentId : null;
                TempData["PaidAmount"] = totalAmount.ToString("N2");
                return RedirectToAction("Success");
            }
            catch (Exception ex)
            {
                TempData["FailReason"] = "An unexpected error occurred during checkout: " + ex.Message;
                return RedirectToAction("Fail");
            }
        }

        // GET: Payment/Success
        public ActionResult Success()
        {
            ViewBag.PaymentId = TempData["PaymentId"];
            ViewBag.PaidAmount = TempData["PaidAmount"];
            return View();
        }

        // GET: Payment/Fail
        public ActionResult Fail()
        {
            ViewBag.FailReason = TempData["FailReason"] ?? "Your payment could not be processed.";
            return View();
        }

        private PaymentCheckoutViewModel BuildCheckoutViewModel(Role roleUser, List<int> selectedAmenityIds)
        {
            var cart = db.Carts
                .Include(c => c.CartItems.Select(ci => ci.Facility))
                .FirstOrDefault(c => c.RoleId == roleUser.RoleId);

            var items = new List<CartSummaryItemViewModel>();
            if (cart != null && cart.CartItems != null)
            {
                foreach (var item in cart.CartItems)
                {
                    items.Add(new CartSummaryItemViewModel
                    {
                        FacilityName = item.Facility != null ? item.Facility.Name : $"Room #{item.FacilityId}",
                        BookingDateText = item.BookingDate.ToString("dd.MM.yyyy"),
                        TimeSlotText = $"{item.StartTime:hh\\:mm} - {item.EndTime:hh\\:mm}",
                        Price = 0m
                    });
                }
            }

            decimal total = _checkoutService != null
                ? _checkoutService.CalculateCartTotal(roleUser.RoleId, selectedAmenityIds)
                : 0m;

            return new PaymentCheckoutViewModel
            {
                RoleId = roleUser.RoleId,
                CustomerName = roleUser.Name,
                CustomerEmail = roleUser.Email,
                TotalAmount = total,
                Currency = "TRY",
                CartItems = items,
                SelectedAmenityIds = selectedAmenityIds ?? new List<int>()
            };
        }

        private Role GetCurrentRoleUser()
        {
            var userId = User.Identity.GetUserId();
            if (string.IsNullOrEmpty(userId))
                return null;

            var identityUser = UserManager.FindById(userId);
            if (identityUser == null || string.IsNullOrEmpty(identityUser.Email))
                return null;

            return db.Roles.FirstOrDefault(r => r.Email == identityUser.Email);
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