using System.Net.Mail;
using AskAI.Application.Shared.Models;

namespace AskAI.Application.Shared.Helpers;

/// <summary>Normalization and validation of user fields, shared by login, create and update.</summary>
public static class UserFields
{
    public const int MinPasswordLength = 8;

    public static string NormalizeEmail(string email)
    {
        return email.Trim().ToLowerInvariant();
    }

    /// <summary>Returns a validation error, or null when every field is valid. A null password means "not changing it".</summary>
    public static Error? Validate(string fullName, string email, string phoneNumber, string? password)
    {
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Length > 150)
        {
            return Error.Validation("user.invalid_name", "El nombre es obligatorio y debe tener máximo 150 caracteres.");
        }

        if (email.Length > 256 || !MailAddress.TryCreate(email, out _))
        {
            return Error.Validation("user.invalid_email", "El correo no es válido.");
        }

        if (string.IsNullOrWhiteSpace(phoneNumber) || phoneNumber.Length > 30)
        {
            return Error.Validation("user.invalid_phone", "El teléfono es obligatorio y debe tener máximo 30 caracteres.");
        }

        if (password is not null && password.Length < MinPasswordLength)
        {
            return Error.Validation("user.invalid_password", $"La contraseña debe tener al menos {MinPasswordLength} caracteres.");
        }

        return null;
    }
}
