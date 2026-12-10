using AskAI.Database.Users;

namespace AskAI.Application.Tests.Users;

public class PasswordHasherTests
{
    [Fact]
    public void Verify_accepts_the_right_password_and_rejects_a_wrong_one()
    {
        var passwordHash = PasswordHasher.Hash("Correct#Password1");

        Assert.True(PasswordHasher.Verify("Correct#Password1", passwordHash));
        Assert.False(PasswordHasher.Verify("wrong-password", passwordHash));
    }

    [Fact]
    public void Hash_never_contains_the_password_and_uses_a_new_salt_each_time()
    {
        var firstHash = PasswordHasher.Hash("Correct#Password1");
        var secondHash = PasswordHasher.Hash("Correct#Password1");

        Assert.DoesNotContain("Correct#Password1", firstHash);
        Assert.NotEqual(firstHash, secondHash);
    }

    [Fact]
    public void Verify_rejects_a_malformed_hash()
    {
        Assert.False(PasswordHasher.Verify("anything", "not-a-valid-hash"));
    }
}
