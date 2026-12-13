namespace TaskApi.Business.Dtos.Responses;

public class RegisterResponseDto
{
    public string Message { get; set; } = string.Empty;
}

public class LoginResponseDto
{
    public string Token { get; set; } = string.Empty;
    public UserDto User { get; set; } = new();
}

public class ChangeCredentialsResponseDto
{
    public string Message { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
}
