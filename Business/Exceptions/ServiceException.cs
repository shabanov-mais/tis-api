namespace TaskApi.Business.Exceptions;

public enum ServiceErrorKind
{
    Unauthorized,
    Forbidden,
    NotFound,
    BadRequest,
    LockedOut
}

public sealed class ServiceException : Exception
{
    public ServiceErrorKind Kind { get; }
    public IReadOnlyList<string>? Errors { get; }

    public ServiceException(
        ServiceErrorKind kind,
        string? message = null,
        IReadOnlyList<string>? errors = null)
        : base(message ?? GetDefaultMessage(kind))
    {
        Kind = kind;
        Errors = errors;
    }

    private static string GetDefaultMessage(ServiceErrorKind kind) => kind switch
    {
        ServiceErrorKind.Unauthorized => "Sessiyaya daxil olun.",
        ServiceErrorKind.Forbidden => "Bu əməliyyat üçün icazəniz yoxdur.",
        ServiceErrorKind.NotFound => "Məlumat tapılmadı.",
        ServiceErrorKind.BadRequest => "Daxil edilən məlumatlar yanlışdır.",
        ServiceErrorKind.LockedOut => "Hesab müvəqqəti kilidlənib.",
        _ => "Sorğu icra olunmadı."
    };
}
