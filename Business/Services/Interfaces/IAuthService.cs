namespace TaskApi.Business.Services.Interfaces;

public interface IAuthService
{
    Task<RegisterResponseDto> RegisterAsync(RegisterDto dto, Guid callerId);
    Task<LoginResponseDto> LoginAsync(LoginDto dto);
    Task<UserDto?> GetCurrentUserAsync(Guid userId);
    Task<ChangeCredentialsResponseDto> ChangeCredentialsAsync(
        ChangeCredentialsDto dto,
        Guid userId);
}
