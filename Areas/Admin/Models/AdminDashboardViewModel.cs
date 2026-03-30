using MyWebApp.Models;

namespace MyWebApp.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int TotalProducts { get; set; }
        public int DailyOrders { get; set; }
        public int TotalUsers { get; set; }
        public decimal MonthlyRevenue { get; set; }

        public List<Order> FilteredOrders { get; set; } // Sipariş listesi
        public string SelectedFilter { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }
}