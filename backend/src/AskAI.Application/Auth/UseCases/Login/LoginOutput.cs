using AskAI.Models.Users;

namespace AskAI.Application.Auth.UseCases.Login;

public sealed record LoginOutput(Guid Id, string FullName, string Email, UserRole Role);
