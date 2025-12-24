using System.ComponentModel.DataAnnotations;

namespace DosyaYonetim.ViewModels
{
    public class BaseViewModel
    {
        public int Id { get; set; }
        [Display(Name = "Aktiflik Durumu")]
        public bool IsActive { get; set; } = true;
    }
}
