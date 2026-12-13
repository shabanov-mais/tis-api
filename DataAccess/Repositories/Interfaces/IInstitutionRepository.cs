namespace TaskApi.DataAccess.Repositories.Interfaces;

public interface IInstitutionRepository
{
    Task<List<Institution>> GetAllWithDetailsAsync();
    Task<Institution?> GetByIdAsync(Guid id);
    Task<Institution?> GetByIdWithDetailsAsync(Guid id);
    Task AddAsync(Institution institution);
    Task DeleteAsync(Institution institution);
    Task SaveChangesAsync();
}
