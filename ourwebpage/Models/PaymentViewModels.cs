using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ourwebpage.Models
{
    public class PaymentCheckoutViewModel
    {
        public int RoleId { get; set; }
        public string CustomerName { get; set; }
        public string CustomerEmail { get; set; }
        public decimal TotalAmount { get; set; }
        public string Currency { get; set; } = "TRY";

        public List<CartSummaryItemViewModel> CartItems { get; set; } = new List<CartSummaryItemViewModel>();
        public List<int> SelectedAmenityIds { get; set; } = new List<int>();

        [Required(ErrorMessage = "Cardholder name is required.")]
        [Display(Name = "Cardholder Name")]
        public string CardHolderName { get; set; }

        [Required(ErrorMessage = "Card number is required.")]
        [Display(Name = "Card Number")]
        public string CardNumber { get; set; }

        [Required(ErrorMessage = "Expiration month is required.")]
        [Range(1, 12, ErrorMessage = "Enter a valid month (1-12).")]
        [Display(Name = "Expiry Month")]
        public int ExpiryMonth { get; set; }

        [Required(ErrorMessage = "Expiration year is required.")]
        [Display(Name = "Expiry Year")]
        public int ExpiryYear { get; set; }

        [Required(ErrorMessage = "CVV is required.")]
        [Display(Name = "CVV")]
        public string Cvv { get; set; }
    }

    public class CartSummaryItemViewModel
    {
        public string FacilityName { get; set; }
        public string BookingDateText { get; set; }
        public string TimeSlotText { get; set; }
        public decimal Price { get; set; }
    }
}
