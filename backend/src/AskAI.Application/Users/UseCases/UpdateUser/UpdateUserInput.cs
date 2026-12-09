namespace AskAI.Application.Users.UseCases.UpdateUser;

/// <param name="Password">New password, or null to keep the current one.</param>
public sealed record UpdateUserInput(string FullName, string Email, string PhoneNumber, string? Password);
