namespace AskAI.Application.Users.UseCases.CreateUser;

public sealed record CreateUserOutput(Guid Id, string FullName, string Email, string PhoneNumber, bool IsActive, DateTime CreatedAt);
