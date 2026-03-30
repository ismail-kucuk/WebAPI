using Microsoft.AspNetCore.Mvc;
using MyWebApp.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using MyWebApp.Services;
using Microsoft.AspNetCore.Identity;
using MyWebApp.ViewModels;
using System.Text.Json;
using System.Globalization;

public class CartController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<User> _userManager;
    private readonly IEmailSender _emailSender;

    public CartController(ApplicationDbContext context, UserManager<User> userManager, IEmailSender emailSender)
    {
        _context = context;
        _userManager = userManager;
        _emailSender = emailSender;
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
        string? userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        int? userId = null;
        if (int.TryParse(userIdStr, out var parsed))
            userId = parsed;

        string sessionId = GetCartKey(); // 🔥 Doğru yerden alıyoruz artık

        var cartItems = await _context.CartItems
            .Include(c => c.Product)
            .Where(c =>
                (userId.HasValue && c.UserId == userId) ||
                (!userId.HasValue && c.SessionId == sessionId))
            .ToListAsync();

        return View(cartItems);
    }

    [HttpPost]
    public IActionResult AddToCart(int productId)
    {
        string? userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        int? userId = null;
        if (int.TryParse(userIdStr, out var parsed))
            userId = parsed;

        string cartKey = GetCartKey();

        var existingItem = _context.CartItems.FirstOrDefault(ci =>
            (userId.HasValue && ci.UserId == userId && ci.ProductId == productId) ||
            (!userId.HasValue && ci.SessionId == cartKey && ci.ProductId == productId)
        );

        if (existingItem != null)
        {
            existingItem.Quantity++;
        }
        else
        {
            var cartItem = new CartItem
            {
                ProductId = productId,
                Quantity = 1,
                CreatedAt = DateTime.Now,
                UserId = userId,
                SessionId = !userId.HasValue ? cartKey : null
            };

            _context.CartItems.Add(cartItem);
        }

        _context.SaveChanges();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult Checkout()
    {
        string? userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        int? userId = null;
        if (int.TryParse(userIdStr, out var parsed))
            userId = parsed;

        string cartKey = GetCartKey();

        var cartItems = _context.CartItems
            .Include(ci => ci.Product)
            .Where(ci =>
                (userId.HasValue && ci.UserId == userId) ||
                (!userId.HasValue && ci.SessionId == cartKey))
            .ToList();

        var addresses = _context.DeliveryAddresses
           .Where(a =>
               (userId.HasValue && a.UserId == userId) ||
               (!userId.HasValue && a.SessionId == cartKey))
           .ToList();

        var model = new CheckoutViewModel
        {
            CartItems = cartItems,
            Addresses = addresses
        };

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> RedirectToPayment(int SelectedAddressId)
    {
        string? userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        int? userId = null;
        if (int.TryParse(userIdStr, out var parsed))
            userId = parsed;

        string cartKey = GetCartKey();
        HttpContext.Session.SetInt32("SelectedAddressId", SelectedAddressId);

        var cartItems = await _context.CartItems
            .Include(ci => ci.Product)
            .Where(ci =>
                (userId.HasValue && ci.UserId == userId) ||
                (!userId.HasValue && ci.SessionId == cartKey))
            .ToListAsync();

        if (!cartItems.Any())
        {
            TempData["Error"] = "Sepetiniz boş.";
            return RedirectToAction("Index", "Cart");
        }

        decimal toplamTutar = cartItems.Sum(ci => ci.Product.Price * ci.Quantity);
        int paymentAmountKurush = (int)(toplamTutar * 100);
        TempData["PaymentAmount"] = paymentAmountKurush;

        return RedirectToAction("PaytrCheckout", "Payment");
    }

    [HttpPost]
    public IActionResult RemoveFromCart(int productId)
    {
        string? userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        int? userId = null;
        if (int.TryParse(userIdStr, out var parsed))
            userId = parsed;

        string cartKey = GetCartKey();

        var cartItem = _context.CartItems
            .FirstOrDefault(ci =>
                (userId.HasValue && ci.UserId == userId && ci.ProductId == productId) ||
                (!userId.HasValue && ci.SessionId == cartKey && ci.ProductId == productId));

        if (cartItem == null)
        {
            TempData["Error"] = "Ürün sepette bulunamadı.";
            return RedirectToAction("Index");
        }

        _context.CartItems.Remove(cartItem);
        _context.SaveChanges();

        TempData["Success"] = "Ürün sepetten silindi.";
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult UpdateCartItemQuantity(int productId, int quantity)
    {
        string? userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        int? userId = null;
        if (int.TryParse(userIdStr, out var parsed))
            userId = parsed;

        string cartKey = GetCartKey();

        var cartItem = _context.CartItems
            .Include(ci => ci.Product)
            .FirstOrDefault(ci =>
                (userId.HasValue && ci.UserId == userId && ci.ProductId == productId) ||
                (!userId.HasValue && ci.SessionId == cartKey && ci.ProductId == productId));

        if (cartItem == null)
            return Json(new { success = false, message = "Sepet öğesi bulunamadı." });

        if (quantity < 1)
            return Json(new { success = false, message = "Miktar en az 1 olmalı." });

        if (cartItem.Product.Stock < quantity)
            return Json(new { success = false, message = "Yeterli stok yok." });

        cartItem.Quantity = quantity;
        _context.SaveChanges();

        return Json(new { success = true });
    }
}