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
        public List<RecentBookingItem> RecentBookings { get; set; } = new List<RecentBookingItem>();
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
    }

    public class AdminReservationFilterViewModel
    {
        public DateTime? BookingDate { get; set; }
        public int? FacilityId { get; set; }
        public string Status { get; set; }

        public List<SelectListItem> Facilities { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> Statuses { get; set; } = new List<SelectListItem>();
        public List<AdminReservationItem> Reservations { get; set; } = new List<AdminReservationItem>();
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
}