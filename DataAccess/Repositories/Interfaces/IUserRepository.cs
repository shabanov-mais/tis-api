namespace TaskApi.DataAccess.Repositories.Interfaces;

public interface IUserRepository
{
    Task<AppUser?> GetByIdAsync(Guid id);
    Task<List<AppUser>> GetAllAsync(Guid? institutionId = null, Guid? departmentId = null);
    Task<Dictionary<Guid, AppUser>> GetByIdsAsync(IEnumerable<Guid> ids);
    Task<List<Guid>> GetIdsByDepartmentAsync(Guid departmentId);
    Task<List<Guid>> GetIdsByInstitutionAsync(Guid? institutionId);
    Task<List<string>> GetLoginsByInstitutionAsync(Guid? institutionId);
    Task<List<string>> GetLoginsByDepartmentAsync(Guid? departmentId);
    Task<List<string>> FilterLoginsByInstitutionAsync(Guid? institutionId, IEnumerable<string> logins);
    Task<List<Guid>> GetIdsByLoginsAsync(IEnumerable<string> logins);
}
