using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyWebApp.Models;

public class OrdersController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<User> _userManager;

    // UserManager'ı constructor ile enjekte et
    public OrdersController(ApplicationDbContext context, UserManager<User> userManager)
    {
        _context = context;
        _userManager = userManager;
    }
    private string GetCartKey()
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        string? cartKey = Request.Cookies["CartKey"];

        if (string.IsNullOrEmpty(cartKey))
        {
            var rng = new Random();
            cartKey = new string(Enumerable.Repeat(chars, 10)
                .Select(s => s[rng.Next(s.Length)]).ToArray());

            Response.Cookies.Append("CartKey", cartKey, new CookieOptions
            {
                Expires = DateTimeOffset.Now.AddDays(30),
                IsEssential = true
            });
        }

        return cartKey;
    }
    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        string? sessionId = GetCartKey();

        var ordersQuery = _context.Orders
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
            .AsQueryable();

        if (user != null)
        {
            ordersQuery = ordersQuery.Where(o => o.UserId == user.Id);
        }
        else if (!string.IsNullOrEmpty(sessionId))
        {
            ordersQuery = ordersQuery.Where(o => o.SessionId == sessionId);
        }
        else
        {
            return RedirectToAction("Index", "Home"); // oturum yoksa anasayfaya gönder
        }

        var orders = await ordersQuery.OrderByDescending(o => o.OrderDate).ToListAsync();

        return View(orders);
    }

    /*************  ✨ Windsurf Command ⭐  *************/
    /// <summary>
    /// Sipariş oluşturma sürecini başarıyla tamamladıktan sonra yönlendirilen action.
    /// </summary>
    /// <returns>View result</returns>
    /*******  44ee201c-6641-4923-b95f-6c7e1a731088  *******/
    public IActionResult Success()
    {
        HttpContext.Session.SetString("PaymentStarted", "0");
        HttpContext.Session.Remove("PaymentStartedAt");
        HttpContext.Session.Remove("MerchantOid");


        return View();
    }
    public IActionResult Fail()
    {
        return View();
    }

    public async Task<IActionResult> Detail(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        string? sessionId = GetCartKey();

        var order = await _context.Orders
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
            .Include(o => o.DeliveryAddress)
            .FirstOrDefaultAsync(o =>
                o.Id == id &&
                (o.UserId == (user != null ? user.Id : null) || o.SessionId == sessionId)
            );

        if (order == null)
            return NotFound();

        return View(order);
    }
}