using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MyWebApp;
using MyWebApp.Controllers;
using MyWebApp.Models;
using MyWebApp.Services; // EmailSender servisi için

var builder = WebApplication.CreateBuilder(args);

// 🔹 Servis kayıtları
builder.Services.AddControllersWithViews();
builder.Services.AddSession();

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
builder.Services.Configure<PaytrSettings>(builder.Configuration.GetSection("PayTR"));
builder.Services.AddScoped<OrderService>();
builder.Services.AddHttpClient();
// Identity şifre politikası burada ayarlanıyor

builder.Services.AddIdentity<User, IdentityRole<int>>(options =>
{
    options.Password.RequireDigit = false;              // En az 1 rakam zorunlu
    options.Password.RequireLowercase = false;          // En az 1 küçük harf zorunlu
    options.Password.RequireUppercase = false;          // En az 1 büyük harf zorunlu
    options.Password.RequireNonAlphanumeric = false;   // Özel karakter zorunlu değil
    options.Password.RequiredLength = 6;                // Minimum uzunluk 6 karakter
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/LoginRegister"; // Giriş sayfası yolu
    options.AccessDeniedPath = "/Account/AccessDenied";
});
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/LoginRegister";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
    });
// Email gönderme servisini ekle
builder.Services.AddScoped<IEmailSender, EmailSender>();

var app = builder.Build();

// 🔹 HTTP pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();             // Session önce
app.UseAuthentication();      // Authentication sonra
app.UseAuthorization();       // Son olarak Authorization

// 🔹 Areas (örneğin: Admin alanı varsa)
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

// 🔹 Default route
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();