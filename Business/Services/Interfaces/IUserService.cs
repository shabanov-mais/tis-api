namespace TaskApi.Business.Services.Interfaces;

public interface IUserService
{
    Task<List<UserDto>> GetAllAsync(
        Guid callerId,
        Guid? institutionId,
        Guid? departmentId);
    Task<UserDto> GetByIdAsync(Guid id);
    Task<UserDto> UpdateAsync(Guid id, UpdateUserDto dto, Guid callerId);
    Task DeleteAsync(Guid id, Guid callerId);
}
