using Microsoft.AspNetCore.Identity;

namespace TaskApi.Business.Helpers;

/// <summary>Turns framework Identity errors into clear Azerbaijani messages.</summary>
public static class IdentityErrorLocalizer
{
    public static string Localize(IdentityError error) => error.Code switch
    {
        "PasswordRequiresUpper" => "Parolda ən azı bir böyük hərf olmalıdır (A–Z).",
        "PasswordRequiresLower" => "Parolda ən azı bir kiçik hərf olmalıdır (a–z).",
        "PasswordRequiresDigit" => "Parolda ən azı bir rəqəm olmalıdır (0–9).",
        "PasswordRequiresNonAlphanumeric" => "Parolda ən azı bir xüsusi simvol olmalıdır (məsələn, ! və ya #).",
        "PasswordTooShort" => "Parol çox qısadır. Daha uzun parol daxil edin.",
        "PasswordMismatch" => "Cari parol düzgün deyil.",
        "DuplicateUserName" => "Bu login artıq istifadə olunur.",
        "DuplicateEmail" => "Bu e-poçt ünvanı artıq istifadə olunur.",
        "InvalidUserName" => "Login formatı düzgün deyil.",
        "InvalidEmail" => "E-poçt ünvanı düzgün deyil.",
        "UserAlreadyHasPassword" => "İstifadəçinin artıq parolu var.",
        "InvalidToken" => "Təsdiq kodu etibarsızdır və ya vaxtı bitib.",
        _ => "Məlumat qəbul edilmədi. Daxil etdiyiniz məlumatları yoxlayın."
    };
}
