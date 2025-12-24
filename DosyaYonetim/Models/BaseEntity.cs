namespace DosyaYonetim.Models
{
    public class BaseEntity
    {
        public int Id { get; set; }
        public bool IsActive { get; set; } = true;

        public DateTime Created { get; set; }
        public DateTime Updated { get; set; }
    }
}
