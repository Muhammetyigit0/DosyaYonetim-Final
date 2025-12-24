namespace DosyaYonetim.Models
{
    public class UFile : BaseEntity
    {
        public string? FileName { get; set; }
        public string? DisplayName { get; set; }
        public string? ContentType { get; set; }
        public long Size { get; set; }
        public string? ContentCategory { get; set; }
        public int? FolderId { get; set; }
        public UFolder? Folder { get; set; }
        public string? UserId { get; set; }
        public AppUser? User { get; set; }
    }
}
