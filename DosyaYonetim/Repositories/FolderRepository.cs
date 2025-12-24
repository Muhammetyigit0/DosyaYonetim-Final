using DosyaYonetim.Models;
using Microsoft.EntityFrameworkCore;

namespace DosyaYonetim.Repositories
{

    public class FolderRepository : GenericRepository<UFolder>
    {
        public FolderRepository(AppDbContext context) : base(context)
        {
        }
    }
}
