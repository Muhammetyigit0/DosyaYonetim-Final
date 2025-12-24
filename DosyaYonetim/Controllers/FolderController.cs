using AspNetCoreHero.ToastNotification.Abstractions;
using AutoMapper;
using DosyaYonetim.Models;
using DosyaYonetim.Repositories;
using DosyaYonetim.ViewModels;
using DosyaYonetim.Hubs;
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
    public class FolderController : Controller
    {
        private readonly FolderRepository _folderRepository;
        private readonly FileRepository _fileRepository;
        private readonly IMapper _mapper;
        private readonly INotyfService _notyf;
        private readonly IHubContext<GeneralHub> _hubContext;

        public FolderController(
            FolderRepository folderRepository,
            IMapper mapper,
            INotyfService notyf,
            FileRepository fileRepository,
            IHubContext<GeneralHub> hubContext)
        {
            _folderRepository = folderRepository;
            _mapper = mapper;
            _notyf = notyf;
            _fileRepository = fileRepository;
            _hubContext = hubContext;
        }

        private string GetCurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier);

        // 1. LİSTELEME (Admin her şeyi, User sadece kendininkini görür)
        public async Task<IActionResult> Index()
        {
            var userId = GetCurrentUserId();
            List<UFolder> folders;

            if (User.IsInRole("Admin"))
            {
                // Admin tüm klasörleri görür
                folders = await _folderRepository.GetAllAsync();
            }
            else
            {
                // User sadece kendi klasörlerini görür
                folders = await _folderRepository.Where(f => f.UserId == userId).ToListAsync();
            }

            var folderViewModels = _mapper.Map<List<FolderViewModel>>(folders);
            return View(folderViewModels);
        }

        // 2. EKLEME (GET)
        [HttpGet]
        public async Task<IActionResult> Add()
        {
            var userId = GetCurrentUserId();
            List<UFolder> folders;

            if (User.IsInRole("Admin"))
                folders = await _folderRepository.Where(x => x.IsActive).ToListAsync();
            else
                folders = await _folderRepository.Where(x => x.UserId == userId && x.IsActive).ToListAsync();

            ViewBag.Folders = folders.Select(x => new SelectListItem { Text = x.Name, Value = x.Id.ToString() }).ToList();
            return View();
        }

        // 3. EKLEME (POST)
        [HttpPost]
        public async Task<IActionResult> Add(FolderViewModel model)
        {
            if (!ModelState.IsValid)
            {
                var userId = GetCurrentUserId();
                var folders = User.IsInRole("Admin")
                    ? await _folderRepository.Where(x => x.IsActive).ToListAsync()
                    : await _folderRepository.Where(x => x.UserId == userId && x.IsActive).ToListAsync();

                ViewBag.Folders = folders.Select(x => new SelectListItem { Text = x.Name, Value = x.Id.ToString() }).ToList();
                return View(model);
            }

            var folder = _mapper.Map<UFolder>(model);
            folder.ParentFolderId = model.ParentFolderId == 0 ? null : model.ParentFolderId;
            folder.UserId = GetCurrentUserId();
            folder.Created = DateTime.Now;

            await _folderRepository.AddAsync(folder);

            await _hubContext.Clients.All.SendAsync("ReceiveMessage", $"Yeni klasör oluşturuldu: {folder.Name}");
            _notyf.Success("Klasör başarıyla eklendi.");
            return RedirectToAction("Index");
        }

        // 4. GÜNCELLEME (GET)
        [HttpGet]
        public async Task<IActionResult> Update(int id)
        {
            var userId = GetCurrentUserId();
            UFolder folder;

            if (User.IsInRole("Admin"))
                folder = await _folderRepository.GetByIdAsync(id);
            else
                folder = await _folderRepository.Where(f => f.Id == id && f.UserId == userId).FirstOrDefaultAsync();

            if (folder == null) return NotFound();

            var model = _mapper.Map<FolderViewModel>(folder);

            // Üst klasör seçimi için liste (Kendisi hariç)
            var allFolders = User.IsInRole("Admin")
                ? await _folderRepository.Where(f => f.Id != id && f.IsActive).ToListAsync()
                : await _folderRepository.Where(f => f.UserId == userId && f.Id != id && f.IsActive).ToListAsync();

            ViewBag.Folders = allFolders.Select(f => new SelectListItem { Text = f.Name, Value = f.Id.ToString() }).ToList();
            return View(model);
        }

        // 5. GÜNCELLEME (POST)
        [HttpPost]
        public async Task<IActionResult> Update(FolderViewModel model)
        {
            if (model.ParentFolderId == 0) model.ParentFolderId = null;
            var userId = GetCurrentUserId();

            var existingFolder = User.IsInRole("Admin")
                ? await _folderRepository.GetByIdAsync(model.Id)
                : await _folderRepository.Where(f => f.Id == model.Id && f.UserId == userId).FirstOrDefaultAsync();

            if (existingFolder == null) return NotFound();

            if (!ModelState.IsValid)
            {
                var allFolders = User.IsInRole("Admin")
                    ? await _folderRepository.Where(f => f.Id != model.Id && f.IsActive).ToListAsync()
                    : await _folderRepository.Where(f => f.UserId == userId && f.Id != model.Id && f.IsActive).ToListAsync();

                ViewBag.Folders = allFolders.Select(f => new SelectListItem { Text = f.Name, Value = f.Id.ToString() }).ToList();
                return View(model);
            }

            _mapper.Map(model, existingFolder);
            existingFolder.Updated = DateTime.Now;

            await _folderRepository.UpdateAsync(existingFolder);
            await _hubContext.Clients.All.SendAsync("ReceiveMessage", $"Klasör güncellendi: {existingFolder.Name}");
            _notyf.Success("Klasör güncellendi.");
            return RedirectToAction("Index");
        }

        // 6. SİLME (GET)
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = GetCurrentUserId();
            var folder = User.IsInRole("Admin")
                ? await _folderRepository.GetByIdAsync(id)
                : await _folderRepository.Where(f => f.Id == id && f.UserId == userId).FirstOrDefaultAsync();

            if (folder == null) return NotFound();

            return View(_mapper.Map<FolderViewModel>(folder));
        }

        // 7. SİLME (POST)
        [HttpPost]
        public async Task<IActionResult> Delete(FolderViewModel model)
        {
            var userId = GetCurrentUserId();
            var folder = User.IsInRole("Admin")
                ? await _folderRepository.GetByIdAsync(model.Id)
                : await _folderRepository.Where(f => f.Id == model.Id && f.UserId == userId).FirstOrDefaultAsync();

            if (folder == null) return NotFound();

            // Doluluk kontrolleri
            var hasSubFolder = await _folderRepository.Where(x => x.ParentFolderId == model.Id).AnyAsync();
            var hasFiles = await _fileRepository.Where(x => x.FolderId == model.Id).AnyAsync();

            if (hasSubFolder || hasFiles)
            {
                _notyf.Error("Klasör dolu olduğu için silinemez.");
                return RedirectToAction("Index");
            }

            var folderName = folder.Name;
            await _folderRepository.DeleteAsync(model.Id);
            await _hubContext.Clients.All.SendAsync("ReceiveMessage", $"Klasör silindi: {folderName}");
            _notyf.Success("Klasör silindi.");
            return RedirectToAction("Index");
        }
    }
}