using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ourwebpage.Models
{
    // A time range in which the admin closes a room (cleaning, repair, ...)
    public class RoomBlock
    {
        [Key]
        public int RoomBlockId { get; set; }

        [Required]
        [ForeignKey("Facility")]
        public int FacilityId { get; set; }
        public virtual Facility Facility { get; set; }

        [Required]
        public DateTime BlockDate { get; set; }

        [Required]
        public TimeSpan StartTime { get; set; }

        [Required]
        public TimeSpan EndTime { get; set; }

        [Required]
        [MaxLength(50)]
        public string Reason { get; set; }

        [MaxLength(250)]
        public string Note { get; set; }
    }
}
