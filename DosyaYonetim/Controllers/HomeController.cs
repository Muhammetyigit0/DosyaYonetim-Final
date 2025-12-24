using AspNetCoreHero.ToastNotification.Abstractions;
using DosyaYonetim.Models;
using DosyaYonetim.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.FileProviders;
using System.Diagnostics;

namespace DosyaYonetim.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;
        private readonly INotyfService _notyf;
        private readonly IFileProvider _fileProvider;
        private readonly IWebHostEnvironment _env;

        public HomeController(
            ILogger<HomeController> logger,
            UserManager<AppUser> userManager,
            SignInManager<AppUser> signInManager,
            INotyfService notyf,
            IFileProvider fileProvider,
            IWebHostEnvironment env)
        {
            _logger = logger;
            _userManager = userManager;
            _signInManager = signInManager;
            _notyf = notyf;
            _fileProvider = fileProvider;
            _env = env;
        }

        public IActionResult Index()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
    {
        // 2. Kullanıcının rolüne göre yönlendirme yap
        if (User.IsInRole("Admin"))
        {
            return RedirectToAction("Index", "Admin");
        }
        
        // Admin değilse Member paneline yönlendir
        return RedirectToAction("Index", "Member");
    }
            return View();
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            // Identity'nin kendi giriş mekanizması (şifre kontrolü ve cookie oluşturma içinde yapılır)
            var result = await _signInManager.PasswordSignInAsync(model.UserName, model.Password, model.KeepMe, lockoutOnFailure: true);

            if (result.Succeeded)
            {
                var user = await _userManager.FindByNameAsync(model.UserName);
                var roles = await _userManager.GetRolesAsync(user);

                if (roles.Contains("Admin"))
                {
                    return RedirectToAction("Index", "Admin");
                }

                return RedirectToAction("Index", "Member");
            }

            if (result.IsLockedOut)
            {
                _notyf.Error("Çok fazla hatalı deneme. Hesabınız geçici olarak kilitlendi.");
            }
            else
            {
                _notyf.Error("Kullanıcı Adı veya Parola Geçersiz!");
            }

            return View(model);
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            // Kullanıcı adı veya Email kontrolü Identity tarafından otomatik yapılır ama manuel de yapabiliriz
            var existingUser = await _userManager.FindByNameAsync(model.UserName);
            if (existingUser != null)
            {
                _notyf.Error("Girilen Kullanıcı Adı Kayıtlı!");
                return View(model);
            }

            string photoUrl = "no-img.png";
            if (model.PhotoFile != null)
            {
                photoUrl = await SaveUserPhoto(model.PhotoFile);
            }

            var user = new AppUser
            {
                UserName = model.UserName,
                Email = model.Email,
                ProfilePictureUrl = photoUrl,
                Created = DateTime.Now,
                IsActive = true
            };

            // Kullanıcıyı oluştur (Şifre Identity tarafından hash'lenir)
            var result = await _userManager.CreateAsync(user, model.Password);

            if (result.Succeeded)
            {
                // Varsayılan rolü ata
                await _userManager.AddToRoleAsync(user, "User");

                _notyf.Success("Kayıt tamamlandı, giriş yapabilirsiniz!");
                return RedirectToAction("Login");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            return View(model);
        }

        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login");
        }

        public IActionResult AccessDenied()
        {
            return View();
        }

        // --- YARDIMCI METOTLAR ---

        private async Task<string> SaveUserPhoto(IFormFile photoFile)
        {
            var userPhotosPath = Path.Combine(_env.WebRootPath, "userPhotos");
            if (!Directory.Exists(userPhotosPath)) Directory.CreateDirectory(userPhotosPath);

            var filename = Guid.NewGuid().ToString() + Path.GetExtension(photoFile.FileName);
            var photoPath = Path.Combine(userPhotosPath, filename);

            using var stream = new FileStream(photoPath, FileMode.Create);
            await photoFile.CopyToAsync(stream);

            return filename;
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}