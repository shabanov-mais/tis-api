namespace TaskApi.DataAccess.Repositories.Interfaces;

public interface IDepartmentRepository
{
    Task<List<Department>> GetAllWithDetailsAsync(Guid? institutionId = null);
    Task<List<Department>> GetByInstitutionIdWithDetailsAsync(Guid? institutionId);
    Task<List<Department>> GetByDepartmentIdWithDetailsAsync(Guid? departmentId);
    Task<Department?> GetByIdAsync(Guid id);
    Task<Department?> GetByIdWithUsersAsync(Guid id);
    Task AddAsync(Department department);
    Task DeleteAsync(Department department);
    Task SaveChangesAsync();
}
