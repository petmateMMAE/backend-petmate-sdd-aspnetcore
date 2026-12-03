using PetMate.Application.Authentication;
using PetMate.Application.Security;
using PetMate.TestDoubles;

namespace PetMate.UnitTests.Authentication;

/// <summary>pm-178: verificación de correo con código de 6 dígitos de un solo uso, vigencia y límites por usuario.</summary>
public sealed class EmailVerificationTests
{
    private sealed class Rig
    {
        public Rig()
        {
            Stack = new AuthTestHarness();
            Codes = new InMemoryPasswordResetRepository();
            Email = new FakeEmailSender();
            Resend = new ResendVerificationHandler(Stack.Users, Codes, Email, Stack.Throttle, Stack.Clock);
            Verify = new VerifyEmailHandler(Codes, Stack.Throttle, Stack.Clock);
        }

        public AuthTestHarness Stack { get; }

        public InMemoryPasswordResetRepository Codes { get; }

        public FakeEmailSender Email { get; }

        public ResendVerificationHandler Resend { get; }

        public VerifyEmailHandler Verify { get; }

        public async Task<Guid> Register()
        {
            var result = await Stack.Register.Handle(new RegisterCommand("ana@example.com", "contrasena-vieja-123", "Ana"), default);
            return result.Value!.UserId;
        }
    }

    [Fact]
    public async Task The_emailed_code_verifies_once_and_only_its_hash_is_stored()
    {
        var rig = new Rig();
        var userId = await rig.Register();
        await rig.Resend.Handle(new ResendVerificationCommand(userId), default);
        var sent = Assert.Single(rig.Email.VerificationSent);

        Assert.Equal(6, sent.Code.Length);
        Assert.DoesNotContain(sent.Code, rig.Codes.StoredHashOf(userId), StringComparison.Ordinal);
        Assert.True((await rig.Verify.Handle(new VerifyEmailCommand(userId, sent.Code), default)).IsSuccess);
        Assert.False((await rig.Verify.Handle(new VerifyEmailCommand(userId, sent.Code), default)).IsSuccess);
    }

    [Fact]
    public async Task A_wrong_code_fails_and_a_new_code_invalidates_the_previous_one()
    {
        var rig = new Rig();
        var userId = await rig.Register();
        await rig.Resend.Handle(new ResendVerificationCommand(userId), default);
        var first = rig.Email.VerificationSent[0].Code;
        await rig.Resend.Handle(new ResendVerificationCommand(userId), default);
        var second = rig.Email.VerificationSent[1].Code;

        var wrong = await rig.Verify.Handle(new VerifyEmailCommand(userId, first == "000000" ? "000001" : "000000"), default);
        Assert.Equal(AuthError.InvalidResetToken, wrong.Error);
        if (first != second)
        {
            Assert.False((await rig.Verify.Handle(new VerifyEmailCommand(userId, first), default)).IsSuccess);
        }

        Assert.True((await rig.Verify.Handle(new VerifyEmailCommand(userId, second), default)).IsSuccess);
    }

    [Fact]
    public async Task An_expired_code_fails_and_another_users_code_does_not_work()
    {
        var rig = new Rig();
        var userId = await rig.Register();
        await rig.Resend.Handle(new ResendVerificationCommand(userId), default);
        var code = rig.Email.VerificationSent[0].Code;

        Assert.False((await rig.Verify.Handle(new VerifyEmailCommand(Guid.NewGuid(), code), default)).IsSuccess);
        rig.Stack.Clock.Advance(TimeSpan.FromHours(2));
        Assert.False((await rig.Verify.Handle(new VerifyEmailCommand(userId, code), default)).IsSuccess);
    }

    [Fact]
    public async Task Verification_attempts_and_resends_are_limited_per_user()
    {
        var rig = new Rig();
        var userId = await rig.Register();
        for (var i = 0; i < 3; i++)
        {
            Assert.True((await rig.Resend.Handle(new ResendVerificationCommand(userId), default)).IsSuccess);
        }

        Assert.Equal(AuthError.TooManyRequests, (await rig.Resend.Handle(new ResendVerificationCommand(userId), default)).Error);
        for (var i = 0; i < 5; i++)
        {
            await rig.Verify.Handle(new VerifyEmailCommand(userId, "000000"), default);
        }

        Assert.Equal(AuthError.TooManyRequests, (await rig.Verify.Handle(new VerifyEmailCommand(userId, "000000"), default)).Error);
    }

    [Theory]
    [InlineData("")]
    [InlineData("12345")]
    [InlineData("12345a")]
    public async Task A_malformed_code_is_rejected_by_the_validator(string code)
    {
        var failures = await new VerifyEmailCommandValidator().Validate(new VerifyEmailCommand(Guid.NewGuid(), code), default);

        Assert.Single(failures);
    }
}
