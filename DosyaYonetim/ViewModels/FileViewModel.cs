using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace DosyaYonetim.ViewModels
{
    public class FileViewModel : BaseViewModel
    {
        [Display(Name = "Dosya Adı")]
        [Required(ErrorMessage = "Lütfen dosyanın görünür adını girin.")]
        public string DisplayName { get; set; }

        public string ? FileName { get; set; } // Sistem tarafından atanan dosya adı, kullanıcı tarafından girilmez.

        public long ? FileSize { get; set; } // Bayt cinsinden dosya boyutu

        // --- Dosya Yükleme Alanları ---

        [Display(Name = "Yüklenecek Dosya")]
        // Güncelleme ekranında dosya seçmek zorunlu olmayabilir, o yüzden Required kontrolünü Controller'da yapabiliriz veya Create/Edit için ayrı VM kullanabiliriz. 
        // Şimdilik aynen bırakıyorum:
        public IFormFile? DownloadFile { get; set; }

        [Display(Name = "Dosya İçeriği Kategorisi")]
        [Required(ErrorMessage = "Lütfen dosya içeriği kategorisini seçin.")]
        public string? ContentCategory { get; set; }


        // --- İlişki Alanları ---

        [Display(Name = "Klasör")]
        [Required(ErrorMessage = "Dosyanın yükleneceği klasörü belirtin.")]
        public int? FolderId { get; set; }

        // *** YENİ EKLENEN KISIM ***
        [Display(Name = "Klasör Adı")]
        public string? FolderName { get; set; } // Sadece okumak/göstermek için


        // --- Select Listeleri ---
        public IEnumerable<SelectListItem>? FolderList { get; set; }
        public IEnumerable<SelectListItem>? ContentCategoryList { get; set; }
    }
}