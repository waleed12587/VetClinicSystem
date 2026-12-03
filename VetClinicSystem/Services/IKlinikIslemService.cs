using VetClinicSystem.DTOs;

namespace VetClinicSystem.Services
{
    // MVC, REST API ve MCP sunucusunun ortak kullanacağı iş kuralları sözleşmesi
    public interface IKlinikIslemService
    {
        Task<List<VeterinerDto>> TumVeterinerleriGetirAsync();
        Task<List<UygunSaatDto>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih);
        Task<List<AsiTakvimiDto>> AsiTakvimiGetirAsync(string hayvanAdi, string kullaniciId, bool adminMi);
        Task<IslemSonucDto> RandevuOlusturAsync(RandevuOlusturDto dto, string kullaniciId, bool adminMi);
        Task<List<HizmetRaporDto>> HizmetCiroRaporuGetirAsync();
    }
}