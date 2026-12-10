namespace AskAI.Application.Users.UseCases.GetUsers;

public sealed record GetUsersOutput(
    Guid Id,
    string FullName,
    string Email,
    string PhoneNumber,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
