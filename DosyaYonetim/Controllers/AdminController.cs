using DosyaYonetim.Models;
using DosyaYonetim.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity; // Identity eklendi
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore; // CountAsync için eklendi
using System.IO;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly FileRepository _fileRepository;
    private readonly UserManager<AppUser> _userManager; // UserRepository yerine UserManager
    private readonly IWebHostEnvironment _env;

    public AdminController(FileRepository fileRepository, UserManager<AppUser> userManager, IWebHostEnvironment env)
    {
        _fileRepository = fileRepository;
        _userManager = userManager;
        _env = env;
    }

    public async Task<IActionResult> Index()
    {
        // 1. Toplam kullanıcı sayısı (Identity UserManager üzerinden)
        var totalUsers = await _userManager.Users.CountAsync();

        // 2. Toplam dosya sayısı
        var allFiles = await _fileRepository.GetAllAsync();
        var totalFiles = allFiles.Count;

        // 3. Disk kullanımı (wwwroot/uploads)
        var uploadsPath = Path.Combine(_env.WebRootPath, "uploads");
        long totalBytes = 0;

        if (Directory.Exists(uploadsPath))
        {
            // Dizindeki tüm dosyaların boyutunu hesapla
            var files = Directory.GetFiles(uploadsPath, "*.*", SearchOption.AllDirectories);
            foreach (var file in files)
            {
                totalBytes += new FileInfo(file).Length;
            }
        }

        // KB cinsinden hesapla ve yuvarla
        double totalKB = Math.Round(totalBytes / 1024.0, 2);

        // Verileri View'a gönder
        ViewBag.TotalUsers = totalUsers;
        ViewBag.TotalFiles = totalFiles;
        ViewBag.TotalKB = totalKB;

        return View();
    }
}