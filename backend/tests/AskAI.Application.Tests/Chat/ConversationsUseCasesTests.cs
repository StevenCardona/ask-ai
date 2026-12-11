using AskAI.Application.Chat.UseCases.DeleteAllConversations;
using AskAI.Application.Chat.UseCases.DeleteConversation;
using AskAI.Application.Chat.UseCases.GetConversationMessages;
using AskAI.Application.Chat.UseCases.GetConversations;
using AskAI.Application.Chat.UseCases.UpdateConversation;
using AskAI.Application.Shared.Models;
using AskAI.Application.Tests.Shared;
using AskAI.Database;
using AskAI.Models.Chat;
using AskAI.Models.Users;

namespace AskAI.Application.Tests.Chat;

/// <summary>History rules, above all: a user can never see or change another user's chats.</summary>
public sealed class ConversationsUseCasesTests : IDisposable
{
    private readonly AppDbContext _dbContext = TestDb.Create();
    private readonly Guid _userId;
    private readonly Guid _otherUserId;

    public ConversationsUseCasesTests()
    {
        _userId = _dbContext.AddUser(UserRole.User, "ana@test.dev").Id;
        _otherUserId = _dbContext.AddUser(UserRole.User, "otro@test.dev").Id;
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task GetConversations_lists_only_the_callers_chats_most_recent_first_and_filters_by_tag()
    {
        AddConversation(_userId, "Vacaciones", ["rrhh", "vacaciones"], minutesAgo: 10);
        AddConversation(_userId, "Horario", ["rrhh"], minutesAgo: 1);
        AddConversation(_otherUserId, "Chat de otro", ["rrhh"], minutesAgo: 0);
        var getConversationsUseCase = new GetConversationsUseCase(_dbContext);

        var allResult = await getConversationsUseCase.ExecuteAsync(_userId, tag: null, CancellationToken.None);
        var taggedResult = await getConversationsUseCase.ExecuteAsync(_userId, tag: "VACACIONES", CancellationToken.None);

        Assert.Equal(["Horario", "Vacaciones"], allResult.Value.Select(conversation => conversation.Title));
        Assert.Equal(["Vacaciones"], taggedResult.Value.Select(conversation => conversation.Title));
    }

    [Fact]
    public async Task Another_users_conversation_is_not_found_on_every_operation()
    {
        var foreignConversation = AddConversation(_otherUserId, "Chat de otro", [], minutesAgo: 0, withMessages: true);

        var messagesResult = await new GetConversationMessagesUseCase(_dbContext).ExecuteAsync(_userId, foreignConversation.Id, CancellationToken.None);
        var updateResult = await new UpdateConversationUseCase(_dbContext).ExecuteAsync(
            _userId, foreignConversation.Id, new UpdateConversationInput("Robado", ["x"]), CancellationToken.None);
        var deleteResult = await new DeleteConversationUseCase(_dbContext).ExecuteAsync(_userId, foreignConversation.Id, CancellationToken.None);

        Assert.Equal(ErrorType.NotFound, messagesResult.Error!.Type);
        Assert.Equal(ErrorType.NotFound, updateResult.Error!.Type);
        Assert.Equal(ErrorType.NotFound, deleteResult.Error!.Type);
        Assert.Equal("Chat de otro", _dbContext.Conversations.Single().Title);
        Assert.Equal(2, _dbContext.Messages.Count());
    }

    [Fact]
    public async Task GetConversationMessages_returns_each_question_before_its_answer()
    {
        var conversation = AddConversation(_userId, "Vacaciones", [], minutesAgo: 0, withMessages: true);

        var messagesResult = await new GetConversationMessagesUseCase(_dbContext).ExecuteAsync(_userId, conversation.Id, CancellationToken.None);

        Assert.Equal([MessageRole.User, MessageRole.Assistant], messagesResult.Value.Select(message => message.Role));
    }

    [Fact]
    public async Task UpdateConversation_renames_and_cleans_tags_and_rejects_invalid_tags()
    {
        var conversation = AddConversation(_userId, "Vacaciones", [], minutesAgo: 0);
        var updateConversationUseCase = new UpdateConversationUseCase(_dbContext);

        var updateResult = await updateConversationUseCase.ExecuteAsync(
            _userId, conversation.Id, new UpdateConversationInput(" Mis vacaciones ", [" rrhh ", "RRHH", "", "vacaciones"]), CancellationToken.None);
        var tooManyTagsResult = await updateConversationUseCase.ExecuteAsync(
            _userId, conversation.Id, new UpdateConversationInput("Mis vacaciones", Enumerable.Range(1, 11).Select(number => $"tag{number}").ToList()), CancellationToken.None);
        var emptyTitleResult = await updateConversationUseCase.ExecuteAsync(
            _userId, conversation.Id, new UpdateConversationInput("  ", []), CancellationToken.None);

        Assert.True(updateResult.IsSuccess);
        Assert.Equal("Mis vacaciones", conversation.Title);
        Assert.Equal(["rrhh", "vacaciones"], conversation.Tags);
        Assert.Equal("conversation.invalid_tags", tooManyTagsResult.Error!.Code);
        Assert.Equal("conversation.invalid_title", emptyTitleResult.Error!.Code);
    }

    [Fact]
    public async Task DeleteConversation_removes_the_chat_and_its_messages()
    {
        var conversation = AddConversation(_userId, "Vacaciones", [], minutesAgo: 0, withMessages: true);

        var deleteResult = await new DeleteConversationUseCase(_dbContext).ExecuteAsync(_userId, conversation.Id, CancellationToken.None);

        Assert.True(deleteResult.IsSuccess);
        Assert.Empty(_dbContext.Conversations);
        Assert.Empty(_dbContext.Messages);
    }

    [Fact]
    public async Task DeleteAllConversations_removes_only_the_callers_chats()
    {
        AddConversation(_userId, "Vacaciones", [], minutesAgo: 0, withMessages: true);
        AddConversation(_userId, "Horario", [], minutesAgo: 0, withMessages: true);
        var foreignConversation = AddConversation(_otherUserId, "Chat de otro", [], minutesAgo: 0, withMessages: true);

        var deleteResult = await new DeleteAllConversationsUseCase(_dbContext).ExecuteAsync(_userId, CancellationToken.None);

        Assert.True(deleteResult.IsSuccess);
        Assert.Equal(foreignConversation.Id, _dbContext.Conversations.Single().Id);
        Assert.All(_dbContext.Messages, message =>
        {
            Assert.Equal(foreignConversation.Id, message.ConversationId);
        });
    }

    private Conversation AddConversation(Guid userId, string title, List<string> tags, int minutesAgo, bool withMessages = false)
    {
        var conversation = new Conversation
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = title,
            Tags = tags,
            UpdatedAt = DateTime.UtcNow.AddMinutes(-minutesAgo)
        };
        _dbContext.Conversations.Add(conversation);

        if (withMessages)
        {
            // Inserted answer first on purpose: reading order must come from the timestamps, not from insertion or role names.
            var questionTime = DateTime.UtcNow;
            _dbContext.Messages.Add(new Message { Id = Guid.NewGuid(), ConversationId = conversation.Id, Role = MessageRole.Assistant, Content = "Respuesta", CreatedAt = questionTime.AddTicks(10) });
            _dbContext.Messages.Add(new Message { Id = Guid.NewGuid(), ConversationId = conversation.Id, Role = MessageRole.User, Content = "Pregunta", CreatedAt = questionTime });
        }

        _dbContext.SaveChanges();
        return conversation;
    }
}
