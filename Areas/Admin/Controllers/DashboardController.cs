using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyWebApp.Models;
using MyWebApp.ViewModels; // ViewModel'inin olduğu namespace
using System;
using System.Threading.Tasks;

namespace MyWebApp.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")] // Sadece Admin rolü olan kullanıcılar erişebilir
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string filter = "daily", DateTime? startDate = null, DateTime? endDate = null)
        {
            var today = DateTime.Today;
            var endOfToday = today.AddDays(1).AddTicks(-1);
            var firstDayOfMonth = new DateTime(today.Year, today.Month, 1);
            var firstDayOfYear = new DateTime(today.Year, 1, 1);
            var oneWeekAgo = today.AddDays(-6); // Bugün dahil 7 gün = 6 gün önce + bugün
            var ordersQuery = _context.Orders.AsQueryable();

            // Tarih filtresi
            switch (filter)
            {
                case "daily":
                    ordersQuery = ordersQuery.Where(o => o.OrderDate >= today && o.OrderDate <= endOfToday);
                    break;
                case "weekly":
                    ordersQuery = ordersQuery.Where(o => o.OrderDate >= oneWeekAgo && o.OrderDate <= endOfToday);
                    break;
                case "monthly":
                    ordersQuery = ordersQuery.Where(o => o.OrderDate >= firstDayOfMonth && o.OrderDate <= endOfToday);
                    break;
                case "yearly":
                    ordersQuery = ordersQuery.Where(o => o.OrderDate >= firstDayOfYear && o.OrderDate <= endOfToday);
                    break;
                case "range":
                    if (startDate.HasValue && endDate.HasValue)
                    {
                        var end = endDate.Value.Date.AddDays(1).AddTicks(-1); // dahil etmek için
                        ordersQuery = ordersQuery.Where(o => o.OrderDate >= startDate && o.OrderDate <= end);
                    }
                    break;
            }

            var model = new AdminDashboardViewModel
            {
                TotalProducts = await _context.Products.CountAsync(),
                DailyOrders = await _context.Orders.CountAsync(o => o.OrderDate.Date == today),
                TotalUsers = await _context.Users.CountAsync(),
                MonthlyRevenue = await _context.Orders
                    .Where(o => o.OrderDate >= firstDayOfMonth && o.OrderDate <= today)
                    .SumAsync(o => (decimal?)o.TotalAmount) ?? 0m,

                FilteredOrders = await ordersQuery.Include(o => o.User).Include(o => o.OrderItems).ToListAsync(),
                SelectedFilter = filter,
                StartDate = startDate,
                EndDate = endDate
            };

            return View(model);
        }
    }
}