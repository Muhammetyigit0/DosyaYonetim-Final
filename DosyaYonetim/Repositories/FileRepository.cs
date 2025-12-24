using DosyaYonetim.Models;
using Microsoft.EntityFrameworkCore;

namespace DosyaYonetim.Repositories
{
    public class FileRepository : GenericRepository<UFile>
    {
        public FileRepository(AppDbContext context) : base(context)
        {
        }
    }
}
