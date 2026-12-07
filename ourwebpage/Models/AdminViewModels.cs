using System;
using System.Collections.Generic;
using System.Web.Mvc;

namespace ourwebpage.Models
{
    public class AdminReservationDetailsViewModel
    {
        public int BookingId { get; set; }
        public int FacilityId { get; set; }
        public string FacilityName { get; set; }
        public string FacilityType { get; set; }
        public string UserId { get; set; }
        public string UserName { get; set; }
        public string UserEmail { get; set; }
        public DateTime BookingDay { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string Status { get; set; }
        public int? PaymentId { get; set; }
        public decimal? PaymentAmount { get; set; }
        public string PaymentStatus { get; set; }
        public DateTime? PaymentCreatedAt { get; set; }
        public List<string> Amenities { get; set; } = new List<string>();
    }

    public class AdminDashboardViewModel
    {
        public int TodaysBookingsCount { get; set; }
        public decimal TotalRevenue { get; set; }
        public int ActiveRoomsCount { get; set; }
        public int TotalUsersCount { get; set; }

        // Summary cards
        public int MemberCount { get; set; }
        public int ActiveNowCount { get; set; }
        public decimal DailyRevenue { get; set; }
        public decimal WeeklyRevenue { get; set; }
        public decimal MonthlyRevenue { get; set; }
        public string CurrentMonthLabel { get; set; }
        public string PopularRoomName { get; set; }
        public int PopularRoomBookings { get; set; }
        public double OverallOccupancyPercent { get; set; }

        // Contact page messages
        public int UnreadMessageCount { get; set; }
        public List<ContactMessage> RecentMessages { get; set; } = new List<ContactMessage>();

        // Lists
        public List<TodayBookingItem> TodaysBookings { get; set; } = new List<TodayBookingItem>();
        public List<RecentBookingItem> RecentBookings { get; set; } = new List<RecentBookingItem>();
    }

    public class PopularRoomItem
    {
        public string RoomName { get; set; }
        public int BookingCount { get; set; }
    }

    public class RoomOccupancyItem
    {
        public int FacilityId { get; set; }
        public string RoomName { get; set; }
        public string RoomType { get; set; }
        public double BookedHours { get; set; }
        public double OpenHours { get; set; }
        public double Percent { get; set; }
        public bool ClosedToday { get; set; }
    }

    public class DailyVisitorItem
    {
        public DateTime Day { get; set; }
        public int Visitors { get; set; }
        public int Bookings { get; set; }
    }

    public class TodayBookingItem
    {
        public int BookingId { get; set; }
        public int FacilityId { get; set; }
        public DateTime BookingDay { get; set; }
        public string FacilityName { get; set; }
        public string FacilityType { get; set; }
        public string MemberName { get; set; }
        public string MemberEmail { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string Status { get; set; }
        public decimal PaymentAmount { get; set; }
        public string PaymentStatus { get; set; }
        public DateTime? CheckInAt { get; set; }
        public DateTime? CheckOutAt { get; set; }
        public List<string> Amenities { get; set; } = new List<string>();

        // "In progress" | "Upcoming" | "Finished" | "Cancelled"
        public string TimeState { get; set; }
        public bool IsActiveNow { get; set; }
    }

    public class RecentBookingItem
    {
        public int BookingId { get; set; }
        public string FacilityName { get; set; }
        public DateTime BookingDay { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string Status { get; set; }
    }

    public class AttendanceItem
    {
        public int BookingId { get; set; }
        public string MemberName { get; set; }
        public string RoomName { get; set; }
        public DateTime BookingDay { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public DateTime? CheckInAt { get; set; }
        public DateTime? CheckOutAt { get; set; }
    }

    public class AdminStatisticsViewModel
    {
        public int CheckInsToday { get; set; }
        public int CheckOutsToday { get; set; }
        public int CurrentlyCheckedIn { get; set; }
        public List<AttendanceItem> Attendance { get; set; } = new List<AttendanceItem>();

        public double OccupancyRate { get; set; }
        public int AvailableRoomsCount { get; set; }
        public int UnavailableRoomsCount { get; set; }

        public List<string> PopularRoomNames { get; set; } = new List<string>();
        public List<int> PopularRoomCounts { get; set; } = new List<int>();

        public List<string> MonthLabels { get; set; } = new List<string>();
        public List<decimal> MonthlyRevenues { get; set; } = new List<decimal>();

        public List<RoomOccupancyItem> RoomOccupancies { get; set; } = new List<RoomOccupancyItem>();
        public List<DailyVisitorItem> DailyVisitors { get; set; } = new List<DailyVisitorItem>();
    }

    public class AdminReservationFilterViewModel
    {
        public DateTime? BookingDate { get; set; }
        public int? FacilityId { get; set; }
        public string Status { get; set; }

        public List<SelectListItem> Facilities { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> Statuses { get; set; } = new List<SelectListItem>();
        public List<TodayBookingItem> Reservations { get; set; } = new List<TodayBookingItem>();

        public bool IsToday { get; set; }
        public int ActiveNowCount { get; set; }
    }

    public class AdminReservationItem
    {
        public int BookingId { get; set; }
        public int FacilityId { get; set; }
        public string FacilityName { get; set; }
        public string UserName { get; set; }
        public DateTime BookingDay { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string Status { get; set; }
        public decimal? PaymentAmount { get; set; }
        public string PaymentStatus { get; set; }
    }

    public class MemberListItem
    {
        public int RoleId { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public int TotalBookings { get; set; }
        public int ConfirmedBookings { get; set; }
        public int CompletedBookings { get; set; }
        public int CancelledBookings { get; set; }
        public decimal TotalSpent { get; set; }
        public DateTime? LastBookingDay { get; set; }
    }

    public class AdminMemberEditViewModel
    {
        public int RoleId { get; set; }

        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Full name is required.")]
        [System.ComponentModel.DataAnnotations.StringLength(100)]
        [System.ComponentModel.DataAnnotations.Display(Name = "Full Name")]
        public string Name { get; set; }

        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Email is required.")]
        [System.ComponentModel.DataAnnotations.EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        [System.ComponentModel.DataAnnotations.StringLength(150)]
        public string Email { get; set; }
    }

    public class AdminMemberCreateViewModel
    {
        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Full name is required.")]
        [System.ComponentModel.DataAnnotations.StringLength(100)]
        [System.ComponentModel.DataAnnotations.Display(Name = "Full Name")]
        public string Name { get; set; }

        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Username is required.")]
        [System.ComponentModel.DataAnnotations.StringLength(100)]
        [System.ComponentModel.DataAnnotations.Display(Name = "Username")]
        public string UserName { get; set; }

        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Email is required.")]
        [System.ComponentModel.DataAnnotations.EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        [System.ComponentModel.DataAnnotations.StringLength(150)]
        public string Email { get; set; }

        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Password is required.")]
        [System.ComponentModel.DataAnnotations.StringLength(100, MinimumLength = 4, ErrorMessage = "The password must be at least 4 characters long.")]
        [System.ComponentModel.DataAnnotations.DataType(System.ComponentModel.DataAnnotations.DataType.Password)]
        public string Password { get; set; }
    }

    public class RoomBlockItem
    {
        public int RoomBlockId { get; set; }
        public string RoomName { get; set; }
        public DateTime BlockDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string Reason { get; set; }
        public string Note { get; set; }
    }

    public class AdminRoomBlocksViewModel
    {
        public int FacilityId { get; set; }
        public string BlockDate { get; set; }
        public string StartTime { get; set; }
        public string EndTime { get; set; }
        public string Reason { get; set; }
        public string Note { get; set; }

        public List<SelectListItem> Facilities { get; set; } = new List<SelectListItem>();
        public List<RoomBlockItem> Blocks { get; set; } = new List<RoomBlockItem>();
    }

    public class OperatingHourRow
    {
        public string Day { get; set; }
        public bool IsClosed { get; set; }
        public string OpenTime { get; set; }
        public string CloseTime { get; set; }
    }

    public class RoomHoursViewModel
    {
        public int FacilityId { get; set; }
        public string RoomName { get; set; }
        public List<OperatingHourRow> Days { get; set; } = new List<OperatingHourRow>();
    }

    public class AdminMembersViewModel
    {
        public string Query { get; set; }
        public int TotalMembers { get; set; }
        public int TotalBookings { get; set; }
        public List<MemberListItem> Members { get; set; } = new List<MemberListItem>();
    }

    public class MemberBookingItem
    {
        public int BookingId { get; set; }
        public string FacilityName { get; set; }
        public DateTime BookingDay { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string Status { get; set; }
        public decimal PaymentAmount { get; set; }
        public string PaymentStatus { get; set; }
    }

    public class AdminMemberDetailsViewModel
    {
        public int RoleId { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public int TotalBookings { get; set; }
        public int PendingBookings { get; set; }
        public int ConfirmedBookings { get; set; }
        public int CompletedBookings { get; set; }
        public int CancelledBookings { get; set; }
        public decimal TotalSpent { get; set; }
        public int UnreadNotifications { get; set; }
        public List<MemberBookingItem> Bookings { get; set; } = new List<MemberBookingItem>();
    }
}