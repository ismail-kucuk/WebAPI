using MyWebApp.Models;
using Microsoft.EntityFrameworkCore;
using MyWebApp.Services;
using Microsoft.AspNetCore.Identity;

public class OrderService
{
  private readonly ApplicationDbContext _context;
  private readonly UserManager<User> _userManager;
  private readonly IEmailSender _emailSender;

  public OrderService(ApplicationDbContext context, UserManager<User> userManager, IEmailSender emailSender)
  {
    _context = context;
    _userManager = userManager;
    _emailSender = emailSender;
  }

  /*************  ✨ Windsurf Command ⭐  *************/
  /// <summary>
  /// Sipariş tamamlama işlemini gerçekleştirir.
  /// </summary>
  /// <param name="userId">Kullanıcı ID'si. Yoksa SessionId kullanılır.</param>
  /// <param name="selectedAddressId">Seçili adres ID'si</param>
  /// <param name="merchantOid">Ödeme bilgisi. Yoksa bu sipariş ödemesiz olarak kaydedilir.</param>
  /*******  1ad9bd95-cda9-4a74-893b-e580c69a1c02  *******/
  public async Task TamamlaSiparisAsync(int? userId, int selectedAddressId, string? merchantOid = null)
  {
    string? sessionId = null;

    if (!userId.HasValue)
    {
      var address = await _context.DeliveryAddresses.FirstOrDefaultAsync(a => a.Id == selectedAddressId);
      if (address == null)
        throw new Exception("Adres bulunamadı.");

      sessionId = address.SessionId;
    }

    var cartItems = await _context.CartItems
        .Include(ci => ci.Product)
        .Where(ci => userId.HasValue ? ci.UserId == userId : ci.SessionId == sessionId)
        .ToListAsync();

    if (!cartItems.Any())
      throw new Exception("Sepet boş.");
    // 🧠 Siparişten önce stokları düşür
    foreach (var item in cartItems)
    {
      var product = item.Product;

      if (product != null)
      {
        product.Stock -= item.Quantity;

        if (product.Stock < 0)
          product.Stock = 0;

        _context.Products.Update(product);
      }
    }
    var order = new Order
    {
      UserId = userId,
      SessionId = sessionId,
      DeliveryAddressId = selectedAddressId,
      MerchantOid = merchantOid,
      OrderDate = DateTime.Now,
      Status = "Hazırlanıyor",
      TotalAmount = cartItems.Sum(x => x.Product.Price * x.Quantity),
      OrderItems = cartItems.Select(ci => new OrderItem
      {
        ProductId = ci.ProductId,
        Quantity = ci.Quantity,
        UnitPrice = ci.Product.Price
      }).ToList()
    };

    _context.Orders.Add(order);
    _context.CartItems.RemoveRange(cartItems);
    await _context.SaveChangesAsync();
    // Order eklenip kaydedildikten sonra
    // Payment tablosundaki MerchantOid ile eşleşeni bul
    if (!string.IsNullOrEmpty(order.MerchantOid))
    {
      var payment = await _context.Payments.FirstOrDefaultAsync(p => p.MerchantOid == order.MerchantOid);
      if (payment != null)
      {
        payment.OrderId = order.Id;
        await _context.SaveChangesAsync();
      }
    }

    // 📧 Mail gönderimi
    string email = "";
    string userName = "Müşteri";

    if (userId.HasValue)
    {
      var user = await _userManager.FindByIdAsync(userId.ToString());
      if (user != null && !string.IsNullOrEmpty(user.Email))
      {
        email = user.Email;
        userName = user.UserName;
      }
    }
    else
    {
      var address = await _context.DeliveryAddresses.FirstOrDefaultAsync(a => a.Id == selectedAddressId);
      if (address != null && !string.IsNullOrEmpty(address.Email))
      {
        email = address.Email;
        userName = address.FullName ?? "Misafir Müşteri";
      }
    }

    if (!string.IsNullOrEmpty(email))
    {
      string subject = "Siparişiniz Alındı - Hazırlanıyor";

      string body = $@"
<html>
<body style='font-family:Segoe UI, Tahoma, Geneva, Verdana, sans-serif; background:#f8f9fa; margin:0; padding:20px;'>
  <div style='max-width:600px; margin:auto; background:#fff; border-radius:8px; box-shadow:0 0 10px rgba(0,0,0,0.1); padding:20px;'>

    <div style='text-align:center; margin-bottom:20px;'>
      <img src='cid:logoImage' alt='Logo' style='width:120px; height:auto;' />
    </div>

    <div style='font-size:16px; color:#333; line-height:1.5;'>
      <p>Merhaba <strong>{userName}</strong>,</p>
      <p>Siparişiniz başarıyla alındı ve hazırlanıyor.</p>
      <p><strong>Toplam Tutar:</strong> {order.TotalAmount.ToString("C2")}</p>
      <p>Teşekkür ederiz.</p>

      <p style='text-align:center; margin-top:30px;'>
        <a href='https://www.fersque.com/Orders' style='background:#007bff; color:#fff; padding:10px 20px; border-radius:5px; text-decoration:none; display:inline-block;'>Siparişimi Görüntüle</a>
      </p>
    </div>

    <div style='text-align:center; font-size:14px; color:#777; margin-top:40px;'>
      © 2025 MyWebApp. Tüm hakları saklıdır.
    </div>

  </div>
</body>
</html>
";
      await _emailSender.SendEmailAsync(email, subject, body);
    }

  }
}