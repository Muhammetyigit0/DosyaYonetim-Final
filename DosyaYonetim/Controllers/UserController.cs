using AspNetCoreHero.ToastNotification.Abstractions;
using AutoMapper;
using DosyaYonetim.Models;
using DosyaYonetim.ViewModels;
using DosyaYonetim.Hubs; // Hub namespace'i
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.SignalR; // SignalR kütüphanesi
using Microsoft.EntityFrameworkCore;

namespace DosyaYonetim.Controllers
{
    [Authorize(Roles = "Admin")]
    public class UserController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly RoleManager<AppRole> _roleManager;
        private readonly IMapper _mapper;
        private readonly INotyfService _notyf;
        private readonly IWebHostEnvironment _hostEnvironment;
        private readonly IHubContext<GeneralHub> _hubContext; // SignalR Hub Context alanı

        public UserController(
            UserManager<AppUser> userManager,
            RoleManager<AppRole> roleManager,
            IMapper mapper,
            INotyfService notyf,
            IWebHostEnvironment hostEnvironment,
            IHubContext<GeneralHub> hubContext) // Hub Context enjekte edildi
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _mapper = mapper;
            _notyf = notyf;
            _hostEnvironment = hostEnvironment;
            _hubContext = hubContext;
        }

        // 1. LİSTELEME
        public async Task<IActionResult> Index()
        {
            var users = await _userManager.Users.ToListAsync();
            var userViewModels = _mapper.Map<List<UserViewModel>>(users);

            foreach (var item in userViewModels)
            {
                var user = users.First(u => u.Id == item.Id);
                var roles = await _userManager.GetRolesAsync(user);
                item.Role = string.Join(", ", roles);
            }

            return View(userViewModels);
        }

        // 2. ROL ATAMA
        [HttpGet]
        public async Task<IActionResult> RoleAssign(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            var userRoles = await _userManager.GetRolesAsync(user);
            var allRoles = await _roleManager.Roles.ToListAsync();

            var roleViewModelList = new List<UserRoleViewModel>();

            foreach (var role in allRoles)
            {
                roleViewModelList.Add(new UserRoleViewModel
                {
                    UserId = user.Id,
                    RoleId = role.Id,
                    RoleName = role.Name,
                    IsInRole = userRoles.Contains(role.Name)
                });
            }

            ViewBag.UserName = user.UserName;
            return View(roleViewModelList);
        }

        [HttpPost]
        public async Task<IActionResult> RoleAssign(List<UserRoleViewModel> modelList, string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            foreach (var item in modelList)
            {
                if (item.IsInRole)
                    await _userManager.AddToRoleAsync(user, item.RoleName);
                else
                    await _userManager.RemoveFromRoleAsync(user, item.RoleName);
            }

            // SIGNALR BİLDİRİMİ: Rol güncelleme bilgisi gönderiliyor
            await _hubContext.Clients.All.SendAsync("ReceiveMessage", $"{user.UserName} isimli kullanıcının rolleri güncellendi.");

            _notyf.Success("Roller başarıyla güncellendi.");
            return RedirectToAction("Index");
        }

        // 3. EKLEME (POST)
        [HttpGet]
        public IActionResult Add()
        {
            ViewBag.Roles = new List<SelectListItem>
            {
                new SelectListItem { Text = "Kullanıcı", Value = "User" },
                new SelectListItem { Text = "Yönetici (Admin)", Value = "Admin" }
            };

            return View();
        }
        [HttpPost]
        public async Task<IActionResult> Add(UserViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Roles = await GetRolesSelectList();
                return View(model);
            }

            var user = new AppUser { UserName = model.UserName, Email = model.Email, IsActive = model.IsActive, Created = DateTime.Now };

            if (model.ProfileImage != null)
                user.ProfilePictureUrl = await SaveProfileImage(model.ProfileImage);

            var result = await _userManager.CreateAsync(user, model.Password);

            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(user, model.Role);

                // SIGNALR BİLDİRİMİ: Yeni kullanıcı bildirimi
                await _hubContext.Clients.All.SendAsync("ReceiveMessage", $"Sisteme yeni bir kullanıcı eklendi: {user.UserName}");

                _notyf.Success("Kullanıcı oluşturuldu.");
                return RedirectToAction("Index");
            }

            foreach (var error in result.Errors) ModelState.AddModelError("", error.Description);
            ViewBag.Roles = await GetRolesSelectList();
            return View(model);
        }

        // 4. GÜNCELLEME (POST)
        public async Task<IActionResult> Update(string id) // Identity'de ID string'dir
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            var model = _mapper.Map<UserViewModel>(user);

            // Mevcut rolünü View'a taşımak için
            var roles = await _userManager.GetRolesAsync(user);
            model.Role = roles.FirstOrDefault();

            ViewBag.Roles = await GetRolesSelectList();
            return View(model);
        }
        [HttpPost]
        public async Task<IActionResult> Update(UserViewModel model)
        {
            if (string.IsNullOrEmpty(model.Password)) ModelState.Remove("Password");
            ModelState.Remove("ProfileImage");

            if (!ModelState.IsValid)
            {
                ViewBag.Roles = await GetRolesSelectList();
                return View(model);
            }

            var user = await _userManager.FindByIdAsync(model.Id);
            if (user == null) return NotFound();

            user.UserName = model.UserName;
            user.Email = model.Email;
            user.IsActive = model.IsActive;
            user.Updated = DateTime.Now;

            if (model.ProfileImage != null)
                user.ProfilePictureUrl = await SaveProfileImage(model.ProfileImage);

            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                var currentRoles = await _userManager.GetRolesAsync(user);
                await _userManager.RemoveFromRolesAsync(user, currentRoles);
                await _userManager.AddToRoleAsync(user, model.Role);

                if (!string.IsNullOrEmpty(model.Password))
                {
                    await _userManager.RemovePasswordAsync(user);
                    await _userManager.AddPasswordAsync(user, model.Password);
                }

                // SIGNALR BİLDİRİMİ: Kullanıcı güncelleme bildirimi
                await _hubContext.Clients.All.SendAsync("ReceiveMessage", $"Kullanıcı bilgileri güncellendi: {user.UserName}");

                _notyf.Success("Güncellendi.");
                return RedirectToAction("Index");
            }

            ViewBag.Roles = await GetRolesSelectList();
            return View(model);
        }

        // 5. SİLME (POST)
        [HttpGet]
        public async Task<IActionResult> Delete(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            var model = _mapper.Map<UserViewModel>(user);
            return View(model);
        }
        [HttpPost]
        public async Task<IActionResult> Delete(UserViewModel model)
        {
            var user = await _userManager.FindByIdAsync(model.Id);
            if (user == null) return NotFound();

            var userName = user.UserName; // Bildirim için ismi değişkene alıyoruz

            if (!string.IsNullOrEmpty(user.ProfilePictureUrl))
                DeleteOldImage(user.ProfilePictureUrl);

            var result = await _userManager.DeleteAsync(user);

            if (result.Succeeded)
            {
                // SIGNALR BİLDİRİMİ: Kullanıcı silme bildirimi
                await _hubContext.Clients.All.SendAsync("ReceiveMessage", $"Bir kullanıcı sistemden silindi: {userName}");

                _notyf.Success("Silindi.");
            }

            return RedirectToAction("Index");
        }

        // --- YARDIMCI METOTLAR ---
        private async Task<List<SelectListItem>> GetRolesSelectList()
        {
            return await _roleManager.Roles
                .Select(r => new SelectListItem { Text = r.Name, Value = r.Name })
                .ToListAsync();
        }

        private async Task<string> SaveProfileImage(IFormFile image)
        {
            string uploadsFolder = Path.Combine(_hostEnvironment.WebRootPath, "uploads", "profiles");
            if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);
            string uniqueFileName = Guid.NewGuid().ToString() + "_" + image.FileName;
            string filePath = Path.Combine(uploadsFolder, uniqueFileName);
            using (var fileStream = new FileStream(filePath, FileMode.Create)) { await image.CopyToAsync(fileStream); }
            return "/uploads/profiles/" + uniqueFileName;
        }

        private void DeleteOldImage(string relativePath)
        {
            string fullPath = Path.Combine(_hostEnvironment.WebRootPath, relativePath.TrimStart('/'));
            if (System.IO.File.Exists(fullPath)) System.IO.File.Delete(fullPath);
        }
    }
}