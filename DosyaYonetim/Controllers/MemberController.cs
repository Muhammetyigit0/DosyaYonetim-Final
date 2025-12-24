using DosyaYonetim.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace DosyaYonetim.Controllers
{
    [Authorize(Roles = "User")]
    public class MemberController : Controller
    {
        private readonly FileRepository _fileRepository;
        private readonly FolderRepository _folderRepository;

        public MemberController(FileRepository fileRepository, FolderRepository folderRepository)
        {
            _fileRepository = fileRepository;
            _folderRepository = folderRepository;
        }

        // Giriş yapan kullanıcının ID'sini string olarak alır
        private string GetCurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier);

        public async Task<IActionResult> Index()
        {
            var userId = GetCurrentUserId();

            // 1. Kullanıcının toplam dosya sayısını çek
            var userFiles = await _fileRepository.Where(f => f.UserId == userId).ToListAsync();
            ViewBag.TotalFiles = userFiles.Count;

            // 2. Kullanıcının toplam klasör sayısını çek
            var userFolders = await _folderRepository.Where(f => f.UserId == userId).ToListAsync();
            ViewBag.TotalFolders = userFolders.Count;

            // 3. Kullanıcının toplam disk kullanımını (KB cinsinden) hesapla
            // Veritabanındaki Size alanı byte cinsindeyse 1024'e bölüyoruz
            long totalByteSize = userFiles.Sum(f => f.Size);
            ViewBag.TotalKB = Math.Round((double)totalByteSize / 1024, 2);

            return View();
        }
    }
}