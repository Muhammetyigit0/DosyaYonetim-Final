namespace DosyaYonetim.Models
{
    public class UFolder : BaseEntity
    {
        public string? Name { get; set; }
        public string? Description { get; set; }

        public int? ParentFolderId { get; set; }
        public UFolder? ParentFolder { get; set; }
        public ICollection<UFolder>? SubFolders { get; set; }
        public string? UserId { get; set; }
        public AppUser? User { get; set; }
        public ICollection<UFile>? Files { get; set; }

    }
}
