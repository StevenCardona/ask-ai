using AskAI.Models.Users;

namespace AskAI.Application.Auth.UseCases.GetCurrentUser;

public sealed record GetCurrentUserOutput(Guid Id, string FullName, string Email, string PhoneNumber, UserRole Role);
