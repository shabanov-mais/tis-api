namespace TaskApi.Business.Services.Interfaces;

public interface IDepartmentService
{
    Task<List<DepartmentDto>> GetAllAsync(Guid callerId, Guid? institutionId);
    Task<DepartmentDto> CreateAsync(CreateDepartmentDto dto, Guid callerId);
    Task<DepartmentDto> UpdateAsync(Guid id, UpdateDepartmentDto dto, Guid callerId);
    Task DeleteAsync(Guid id, Guid callerId);
}
