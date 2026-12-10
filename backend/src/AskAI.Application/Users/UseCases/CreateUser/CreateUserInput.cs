namespace AskAI.Application.Users.UseCases.CreateUser;

public sealed record CreateUserInput(string FullName, string Email, string Password, string PhoneNumber);
