using AskAI.Database.Users;

namespace AskAI.Application.Tests.Users;

public class PasswordHasherTests
{
    [Fact]
    public void Verify_accepts_the_right_password_and_rejects_a_wrong_one()
    {
        var hash = PasswordHasher.Hash("Correct#Password1");

        Assert.True(PasswordHasher.Verify("Correct#Password1", hash));
        Assert.False(PasswordHasher.Verify("wrong-password", hash));
    }

    [Fact]
    public void Hash_never_contains_the_password_and_uses_a_new_salt_each_time()
    {
        var first = PasswordHasher.Hash("Correct#Password1");
        var second = PasswordHasher.Hash("Correct#Password1");

        Assert.DoesNotContain("Correct#Password1", first);
        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Verify_rejects_a_malformed_hash()
    {
        Assert.False(PasswordHasher.Verify("anything", "not-a-valid-hash"));
    }
}
