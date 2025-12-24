using AutoMapper;
using DosyaYonetim.ViewModels;
using DosyaYonetim.Models;

namespace DosyaYonetim.Mapping
{
    public class MapProfile : Profile
    {
        public MapProfile()
        {
            CreateMap<UFile, FileViewModel>().ReverseMap();
            CreateMap<UFolder, FolderViewModel>().ReverseMap();
            CreateMap<AppUser, UserViewModel>().ReverseMap();
            CreateMap<AppUser, RegisterViewModel>().ReverseMap();
        }
    }
}
