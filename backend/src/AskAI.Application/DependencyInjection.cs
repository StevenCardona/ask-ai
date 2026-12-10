using AskAI.Application.Auth.UseCases.GetCurrentUser;
using AskAI.Application.Auth.UseCases.Login;
using AskAI.Application.Documents.UseCases.CleanUpIncompleteUploads;
using AskAI.Application.Documents.UseCases.DeleteDocument;
using AskAI.Application.Documents.UseCases.GetDocuments;
using AskAI.Application.Documents.UseCases.UploadDocuments;
using AskAI.Application.Users.UseCases.CreateUser;
using AskAI.Application.Users.UseCases.DeleteUser;
using AskAI.Application.Users.UseCases.GetUsers;
using AskAI.Application.Users.UseCases.UpdateUser;
using AskAI.Application.Users.UseCases.UpdateUserStatus;
using Microsoft.Extensions.DependencyInjection;

namespace AskAI.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Auth
        services.AddScoped<LoginUseCase>();
        services.AddScoped<GetCurrentUserUseCase>();

        // Users
        services.AddScoped<GetUsersUseCase>();
        services.AddScoped<CreateUserUseCase>();
        services.AddScoped<UpdateUserUseCase>();
        services.AddScoped<UpdateUserStatusUseCase>();
        services.AddScoped<DeleteUserUseCase>();

        // Documents
        services.AddScoped<UploadDocumentsUseCase>();
        services.AddScoped<CleanUpIncompleteUploadsUseCase>();
        services.AddScoped<GetDocumentsUseCase>();
        services.AddScoped<DeleteDocumentUseCase>();

        return services;
    }
}
