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

    public class AdminStatisticsViewModel
    {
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