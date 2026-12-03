using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ourwebpage.Models
{
    // ----- Cart summary (read only, built by CheckoutService) -----

    public class CheckoutSummaryAmenity
    {
        public string Name { get; set; }
        public decimal Price { get; set; }
    }

    public class CheckoutSummaryItem
    {
        public int CartItemId { get; set; }
        public string FacilityName { get; set; }
        public string FacilityType { get; set; }
        public DateTime BookingDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public decimal Hours { get; set; }
        public decimal HourlyPrice { get; set; }
        public decimal RoomPrice { get; set; }
        public decimal ItemTotal { get; set; }
        public List<CheckoutSummaryAmenity> Amenities { get; set; }

        public CheckoutSummaryItem()
        {
            Amenities = new List<CheckoutSummaryAmenity>();
        }
    }

    public class CheckoutSummary
    {
        public List<CheckoutSummaryItem> Items { get; set; }
        public decimal Total { get; set; }

        public CheckoutSummary()
        {
            Items = new List<CheckoutSummaryItem>();
        }
    }

    // ----- Payment form -----
    // The card data only lives in memory for the request.
    // It is NEVER saved to the database.

    public class PaymentViewModel
    {
        [Required(ErrorMessage = "Please enter the name on the card.")]
        [StringLength(100, MinimumLength = 3,
            ErrorMessage = "Name must be between 3 and 100 characters.")]
        [Display(Name = "Cardholder name")]
        public string CardHolderName { get; set; }

        [Required(ErrorMessage = "Please enter the card number.")]
        [Display(Name = "Card number")]
        public string CardNumber { get; set; }

        [Required(ErrorMessage = "Please enter the expiry date.")]
        [Display(Name = "Expiry date (MM/YY)")]
        public string ExpiryDate { get; set; }

        [Required(ErrorMessage = "Please enter the CVV.")]
        [Display(Name = "CVV")]
        public string Cvv { get; set; }

        // Filled by the controller, not posted by the user
        public CheckoutSummary Summary { get; set; }
    }

    // ----- Result pages -----

    public class PaymentResultViewModel
    {
        public int PaymentId { get; set; }
        public decimal Amount { get; set; }
        public string Currency { get; set; }
        public string PaymentMethod { get; set; }
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<PaymentBookingItem> Bookings { get; set; }

        public PaymentResultViewModel()
        {
            Bookings = new List<PaymentBookingItem>();
        }
    }

    public class PaymentBookingItem
    {
        public int BookingId { get; set; }
        public string FacilityName { get; set; }
        public DateTime BookingDay { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
    }
}
