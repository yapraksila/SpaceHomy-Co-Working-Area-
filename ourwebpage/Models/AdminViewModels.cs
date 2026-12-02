using System;
using System.Collections.Generic;

namespace ourwebpage.Models
{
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
}