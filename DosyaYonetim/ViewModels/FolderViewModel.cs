using System.ComponentModel.DataAnnotations;

namespace DosyaYonetim.ViewModels
{
    public class FolderViewModel : BaseViewModel
    {
        [Display(Name = "Klasör Adı")]
        [Required(ErrorMessage = "Klasör adı zorunludur.")]
        public string Name { get; set; }

        [Display(Name = "Açıklama")]
        public string? Description { get; set; }

        // --- İlişki Alanları ---

        [Display(Name = "Üst Klasör")]
        public int? ParentFolderId { get; set; } // Root (ana) klasör olabilir, o yüzden nullable (int?)
    }
}
