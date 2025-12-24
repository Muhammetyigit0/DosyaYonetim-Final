using AspNetCoreHero.ToastNotification;
using DosyaYonetim.Hubs;
using DosyaYonetim.Mapping;
using DosyaYonetim.Models;
using DosyaYonetim.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

// 1. Dosya Sistemi Ayarları
builder.Services.AddSingleton<IFileProvider>(
    new PhysicalFileProvider(Path.Combine(builder.Environment.ContentRootPath, "wwwroot"))
);

// 2. Veritabanı Bağlantısı
builder.Services.AddDbContext<AppDbContext>(opt =>
{
    opt.UseSqlServer(builder.Configuration.GetConnectionString("sqlCon"));
});

// 3. Identity Kaydı (IdentityUser ve IdentityRole yerine kendi sınıfların: AppUser, AppRole)
builder.Services.AddIdentity<AppUser, AppRole>(options =>
{
    // Kullanıcı ve Şifre Kuralları (Hocanın Ayarları)
    options.User.RequireUniqueEmail = true;
    options.Password.RequireUppercase = true;
    options.Password.RequiredLength = 6;

    // Hesap Kilitleme Ayarları
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(3);
    options.Lockout.MaxFailedAccessAttempts = 3;
})
.AddDefaultTokenProviders()
.AddEntityFrameworkStores<AppDbContext>();

// 4. Identity'nin Çerez (Cookie) Ayarları (Eski AddAuthentication yerine gelen kısım)
builder.Services.ConfigureApplicationCookie(opt =>
{
    opt.Cookie.Name = "DosyaYonetimIdentityCookie";
    opt.LoginPath = new PathString("/Home/Login");
    opt.LogoutPath = new PathString("/Home/Logout");
    opt.AccessDeniedPath = new PathString("/Home/AccessDenied");
    opt.ExpireTimeSpan = TimeSpan.FromDays(15); // 15 gün kalsın
    opt.SlidingExpiration = true; // Kullanıcı siteyi kullandıkça süre uzasın
});

// 5. Diğer Servisler (Repository, Mapper, Notification)
builder.Services.AddControllersWithViews();
// builder.Services.AddScoped<UserRepository>(); // Identity ile artık UserManager kullanacağız ama lazım olursa açabilirsin
builder.Services.AddScoped<FileRepository>();
builder.Services.AddScoped<FolderRepository>();

// AutoMapper
builder.Services.AddAutoMapper(cfg => { }, typeof(MapProfile));

builder.Services.AddNotyf(config =>
{
    config.DurationInSeconds = 10;
    config.IsDismissable = true;
    config.Position = NotyfPosition.BottomRight;
});

builder.Services.AddSignalR();

var app = builder.Build();

// 6. Pipeline (Middleware) Akışı
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// ÖNEMLİ: Kimlik doğrulama (Authentication) her zaman Yetkilendirmeden (Authorization) önce gelir!
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");


app.MapHub<GeneralHub>("/general-hub");

app.Run();