namespace TaskApi.Business.Services.Interfaces;

public interface IInstitutionService
{
    Task<List<object>> GetAllAsync(Guid callerId);
    Task<InstitutionDto> GetByIdAsync(Guid id, Guid callerId);
    Task<InstitutionDto> CreateAsync(CreateInstitutionDto dto, Guid callerId);
    Task<InstitutionDto> UpdateAsync(Guid id, UpdateInstitutionDto dto, Guid callerId);
    Task DeleteAsync(Guid id, Guid callerId);
}
