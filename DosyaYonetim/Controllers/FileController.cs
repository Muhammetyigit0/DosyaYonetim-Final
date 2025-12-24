using AspNetCoreHero.ToastNotification.Abstractions;
using AutoMapper;
using DosyaYonetim.Hubs;
using DosyaYonetim.Models;
using DosyaYonetim.Repositories;
using DosyaYonetim.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace DosyaYonetim.Controllers
{
    [Authorize(Roles = "Admin, User")]
    public class FileController : Controller
    {
        private readonly FileRepository _fileRepository;
        private readonly FolderRepository _folderRepository;
        private readonly IWebHostEnvironment _env;
        private readonly IMapper _mapper;
        private readonly INotyfService _notyf;
        private readonly IHubContext<GeneralHub> _hubContext;

        public FileController(FileRepository fileRepository, FolderRepository folderRepository, IWebHostEnvironment env, IMapper mapper, INotyfService notyf, IHubContext<GeneralHub> hubContext)
        {
            _fileRepository = fileRepository;
            _folderRepository = folderRepository;
            _env = env;
            _mapper = mapper;
            _notyf = notyf;
            _hubContext = hubContext;
        }

        private string GetCurrentUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier);
        }

        // 1. LİSTELEME
        public async Task<IActionResult> Index()
        {
            var userId = GetCurrentUserId();
            List<UFile> files;
            List<UFolder> folders;

            if (User.IsInRole("Admin"))
            {
                // Admin her şeyi görür
                files = await _fileRepository.GetAllAsync();
                folders = await _folderRepository.GetAllAsync();
            }
            else
            {
                // User sadece kendininkini görür
                files = await _fileRepository.Where(f => f.UserId == userId).ToListAsync();
                folders = await _folderRepository.Where(f => f.UserId == userId).ToListAsync();
            }

            var model = files.Select(f => new FileViewModel
            {
                Id = f.Id,
                DisplayName = f.DisplayName,
                FileName = f.FileName,
                ContentCategory = f.ContentCategory,
                FileSize = f.Size,
                FolderId = f.FolderId,
                FolderName = folders.FirstOrDefault(x => x.Id == f.FolderId)?.Name, // Modelinizdeki isimlendirmeye göre (FolderName veya Name)
                IsActive = f.IsActive,
            }).ToList();

            return View(model);
        }

        // 2. EKLEME (GET)
        [HttpGet]
        public async Task<IActionResult> Add()
        {
            var userId = GetCurrentUserId();
            List<UFolder> folders;

            if (User.IsInRole("Admin"))
                folders = await _folderRepository.Where(f => f.IsActive).ToListAsync();
            else
                folders = await _folderRepository.Where(f => f.UserId == userId && f.IsActive).ToListAsync();

            var model = new FileViewModel
            {
                FolderList = folders.Select(f => new SelectListItem { Text = f.Name, Value = f.Id.ToString() }),
                ContentCategoryList = GetCategoryList()
            };

            return View(model);
        }

        // 3. EKLEME (POST)
        [HttpPost]
        public async Task<IActionResult> Add(FileViewModel model)
        {
            var userId = GetCurrentUserId();

            if (!ModelState.IsValid)
            {
                model.ContentCategoryList = GetCategoryList();
                var folders = User.IsInRole("Admin")
                    ? await _folderRepository.Where(f => f.IsActive).ToListAsync()
                    : await _folderRepository.Where(f => f.UserId == userId && f.IsActive).ToListAsync();

                model.FolderList = folders.Select(f => new SelectListItem { Text = f.Name, Value = f.Id.ToString() });
                return View(model);
            }

            if (model.DownloadFile == null || model.DownloadFile.Length == 0)
            {
                ModelState.AddModelError("DownloadFile", "Lütfen bir dosya seçin.");
                return View(model);
            }

            var uploadsPath = Path.Combine(_env.WebRootPath, "uploads");
            if (!Directory.Exists(uploadsPath)) Directory.CreateDirectory(uploadsPath);

            var fileName = Guid.NewGuid() + Path.GetExtension(model.DownloadFile.FileName);
            var filePath = Path.Combine(uploadsPath, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await model.DownloadFile.CopyToAsync(stream);
            }

            var ufile = new UFile
            {
                DisplayName = model.DisplayName,
                FileName = fileName,
                ContentType = model.DownloadFile.ContentType,
                Size = model.DownloadFile.Length,
                UserId = userId,
                FolderId = model.FolderId,
                ContentCategory = model.ContentCategory,
                Created = DateTime.Now,
                Updated = DateTime.Now,
                IsActive = true
            };

            await _fileRepository.AddAsync(ufile);
            await _hubContext.Clients.All.SendAsync("ReceiveMessage", $"Yeni dosya yüklendi: {ufile.DisplayName}");
            _notyf.Success("Dosya başarıyla yüklendi.");
            return RedirectToAction("Index");
        }

        // 4. GÜNCELLEME (GET)
        [HttpGet]
        public async Task<IActionResult> Update(int id)
        {
            var userId = GetCurrentUserId();
            UFile file;

            if (User.IsInRole("Admin"))
                file = await _fileRepository.GetByIdAsync(id);
            else
                file = await _fileRepository.Where(f => f.Id == id && f.UserId == userId).FirstOrDefaultAsync();

            if (file == null) return NotFound();

            var folders = User.IsInRole("Admin")
                ? await _folderRepository.Where(f => f.IsActive).ToListAsync()
                : await _folderRepository.Where(f => f.UserId == userId && f.IsActive).ToListAsync();

            var model = new FileViewModel
            {
                Id = file.Id,
                DisplayName = file.DisplayName,
                ContentCategory = file.ContentCategory,
                FileName = file.FileName,
                FileSize = file.Size,
                FolderId = file.FolderId,
                IsActive = file.IsActive,
                FolderList = folders.Select(f => new SelectListItem { Text = f.Name, Value = f.Id.ToString() }),
                ContentCategoryList = GetCategoryList()
            };

            return View(model);
        }

        // 5. GÜNCELLEME (POST)
        [HttpPost]
        public async Task<IActionResult> Update(FileViewModel model)
        {
            var userId = GetCurrentUserId();

            if (!ModelState.IsValid)
            {
                model.ContentCategoryList = GetCategoryList();
                var folders = User.IsInRole("Admin")
                    ? await _folderRepository.Where(f => f.IsActive).ToListAsync()
                    : await _folderRepository.Where(f => f.UserId == userId && f.IsActive).ToListAsync();

                model.FolderList = folders.Select(f => new SelectListItem { Text = f.Name, Value = f.Id.ToString() });
                return View(model);
            }

            var file = User.IsInRole("Admin")
                ? await _fileRepository.GetByIdAsync(model.Id)
                : await _fileRepository.Where(f => f.Id == model.Id && f.UserId == userId).FirstOrDefaultAsync();

            if (file == null) return NotFound();

            file.DisplayName = model.DisplayName;
            file.ContentCategory = model.ContentCategory;
            file.FolderId = model.FolderId;
            file.Updated = DateTime.Now;

            await _fileRepository.UpdateAsync(file);
            await _hubContext.Clients.All.SendAsync("ReceiveMessage", $"Dosya güncellendi: {file.DisplayName}");
            _notyf.Success("Dosya başarıyla güncellendi.");
            return RedirectToAction("Index");
        }

        // 6. SİLME (AJAX)
        [HttpPost]
        public async Task<IActionResult> DeleteAJAX(int id)
        {
            var userId = GetCurrentUserId();
            var file = User.IsInRole("Admin")
                ? await _fileRepository.GetByIdAsync(id)
                : await _fileRepository.Where(f => f.Id == id && f.UserId == userId).FirstOrDefaultAsync();

            if (file == null)
                return Json(new { success = false, message = "Dosya bulunamadı veya erişim yetkiniz yok." });

            try
            {
                var fileName = file.DisplayName;
                var filePath = Path.Combine(_env.WebRootPath, "uploads", file.FileName);
                if (System.IO.File.Exists(filePath))
                    System.IO.File.Delete(filePath);

                await _fileRepository.DeleteAsync(id);
                await _hubContext.Clients.All.SendAsync("ReceiveMessage", $"Dosya silindi: {fileName}");
                return Json(new { success = true, message = "Dosya başarıyla silindi." });
            }
            catch
            {
                return Json(new { success = false, message = "Silme işlemi sırasında hata oluştu." });
            }
        }

        // 7. İNDİRME
        [HttpGet]
        public async Task<IActionResult> Download(int id)
        {
            var userId = GetCurrentUserId();
            var file = User.IsInRole("Admin")
                ? await _fileRepository.GetByIdAsync(id)
                : await _fileRepository.Where(f => f.Id == id && f.UserId == userId).FirstOrDefaultAsync();

            if (file == null) return NotFound();

            var filePath = Path.Combine(_env.WebRootPath, "uploads", file.FileName);
            if (!System.IO.File.Exists(filePath)) return NotFound();

            var extension = Path.GetExtension(file.FileName);
            var downloadName = file.DisplayName + extension;

            return PhysicalFile(filePath, file.ContentType ?? "application/octet-stream", downloadName);
        }

        private List<SelectListItem> GetCategoryList()
        {
            return new List<SelectListItem>
            {
                new("Resim","Resim"), new("Video","Video"), new("Müzik","Müzik"),
                new("Office","Office"), new("Adobe","Adobe"), new("Diğer","Diğer")
            };
        }
    }
}