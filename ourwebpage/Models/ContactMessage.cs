using System;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace ourwebpage.Models
{
    // A message sent from the public Contact page
    public class ContactMessage
    {
        [Key]
        public int ContactMessageId { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; }

        [Required]
        [MaxLength(150)]
        public string Email { get; set; }

        [Required]
        [MaxLength(50)]
        public string Subject { get; set; }

        [Required]
        [MaxLength(2000)]
        public string Message { get; set; }

        [Required]
        public DateTime CreatedAt { get; set; }

        public bool IsRead { get; set; }

        // The admin's answer (empty until a reply e-mail has been sent)
        [MaxLength(4000)]
        public string ReplyMessage { get; set; }

        public DateTime? RepliedAt { get; set; }
    }

    // [AllowHtml]: a "<" in the text must not crash the request.
    // Razor encodes the values when it shows them.
    public class ContactFormViewModel
    {
        [AllowHtml]
        [Required(ErrorMessage = "Please enter your name.")]
        [StringLength(100)]
        public string Name { get; set; }

        [AllowHtml]
        [Required(ErrorMessage = "Please enter your email address.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        [StringLength(150)]
        public string Email { get; set; }

        [Required(ErrorMessage = "Please choose a subject.")]
        [StringLength(50)]
        public string Subject { get; set; }

        [AllowHtml]
        [Required(ErrorMessage = "Please write your message.")]
        [StringLength(2000, ErrorMessage = "The message can be at most 2000 characters.")]
        public string Message { get; set; }
    }
}
