using Microsoft.AspNetCore.Identity;


namespace DosyaYonetim.Models
{
    public class AppUser : IdentityUser
    {
        public bool IsActive { get; set; } = true;
        public DateTime Created { get; set; } = DateTime.Now;
        public DateTime Updated { get; set; }

        public string? ProfilePictureUrl { get; set; }

        public ICollection<UFolder>? Folders { get; set; }
        public ICollection<UFile>? Files { get; set; }
    }
}
