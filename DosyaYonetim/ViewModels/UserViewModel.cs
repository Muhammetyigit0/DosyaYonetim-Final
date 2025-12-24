using System.ComponentModel.DataAnnotations;

namespace DosyaYonetim.ViewModels
{
    public class UserViewModel
    {
        public string Id { get; set; }

        [Display(Name = "Aktiflik Durumu")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Kullanıcı Adı")]
        [Required(ErrorMessage = "Kullanıcı adı zorunludur.")]
        public string UserName { get; set; }

        [Display(Name = "E-Posta Adresi")]
        [Required(ErrorMessage = "E-posta adresi zorunludur.")]
        public string Email { get; set; }

        [Display(Name = "Şifre")]
        [Required(ErrorMessage = "Şifre zorunludur.")]
        public string Password { get; set; }

        [Display(Name = "Rol")]
        [Required(ErrorMessage = "Lütfen bir rol seçiniz.")]
        public string Role { get; set; }

        [Display(Name = "Profil Resmi")]
        public IFormFile? ProfileImage { get; set; }

        public string? ProfilePictureUrl { get; set; }
    }
}
