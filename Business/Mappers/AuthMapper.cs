namespace TaskApi.Business.Mappers;

public static class AuthMapper
{
    public static RegisterResponseDto ToRegisterResponse() => new()
    {
        Message = "Qeydiyyat uğurlu oldu."
    };

    public static LoginResponseDto ToLoginResponse(string token, UserDto user) => new()
    {
        Token = token,
        User = user
    };

    public static ChangeCredentialsResponseDto ToChangeCredentialsResponse(string token) => new()
    {
        Message = "Məlumatlar yeniləndi.",
        Token = token
    };
}
