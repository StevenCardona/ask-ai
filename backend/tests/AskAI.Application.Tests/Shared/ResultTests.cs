using AskAI.Application.Shared.Models;

namespace AskAI.Application.Tests.Shared;

public class ResultTests
{
    [Fact]
    public void Success_exposes_value()
    {
        Result<int> result = 42;

        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void Failure_exposes_error_and_hides_value()
    {
        Result<int> result = Error.NotFound("user.not_found", "No encontramos el usuario.");

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
        Assert.Throws<InvalidOperationException>(() => { _ = result.Value; });
    }

    [Fact]
    public void Non_generic_result_supports_success_and_failure()
    {
        Assert.True(Result.Success().IsSuccess);

        Result failure = Error.Conflict("document.duplicate", "Este documento ya existe.");
        Assert.Equal(ErrorType.Conflict, failure.Error!.Type);
    }
}
