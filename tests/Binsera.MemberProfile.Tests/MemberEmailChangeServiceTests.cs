using Binsera.Application.Members.Services;
using Binsera.Core.Audit.Enums;
using Binsera.Core.Foundation.Models;
using Binsera.Core.Members.Domain.Raah;
using Binsera.Core.Members.Enums;
using Binsera.Core.Members.Models.Raah;

namespace Binsera.MemberProfileApi.Tests;

public class MemberEmailChangeServiceTests
{
    private sealed class Harness
    {
        public FakeUnitOfWork Uow { get; } = new();
        public FakeRepository<MemberEmailChange> Changes { get; }
        public FakeMemberIdentityService Identity { get; }
        public FakeEmailSender Sender { get; } = new();
        public FakeAuditService Audit { get; } = new();
        public MemberEmailChangeService Service { get; }

        public Harness()
        {
            Changes = Uow.Register(new FakeRepository<MemberEmailChange>());
            Identity = new FakeMemberIdentityService(new MemberIdentity
            {
                MemberId = 1,
                LoginId = "ashish",
                MemberNumber = "MBR-000001",
                FullName = "Ashish Kumar",
                Gender = "Male",
                Email = "old@mail.com",
                EmailVerified = true,
                MemberStatus = "Active",
                MemberSince = new DateTime(2026, 10, 1)
            });

            Service = new MemberEmailChangeService(Uow, Identity, Sender, new FakeAppConfigReader(), Audit);
        }

        public string LastToken() => Sender.VerifyUrl.Split("token=")[1];
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    public async Task Request_rejects_invalid_email(string email)
    {
        var h = new Harness();

        var result = await h.Service.RequestAsync(1, "ashish", new ChangeEmailRequest { NewEmail = email });

        Assert.False(result.Success);
        Assert.Equal("EMAIL_INVALID", result.ErrorCode);
    }

    [Fact]
    public async Task Request_rejects_the_current_email()
    {
        var h = new Harness();

        var result = await h.Service.RequestAsync(1, "ashish", new ChangeEmailRequest { NewEmail = "OLD@mail.com" });

        Assert.False(result.Success);
        Assert.Equal(409, result.StatusCode);
        Assert.Equal("EMAIL_UNCHANGED", result.ErrorCode);
    }

    [Fact]
    public async Task Request_rejects_an_email_owned_by_another_member()
    {
        var h = new Harness();
        h.Identity.EmailInUse = true;

        var result = await h.Service.RequestAsync(1, "ashish", new ChangeEmailRequest { NewEmail = "taken@mail.com" });

        Assert.False(result.Success);
        Assert.Equal(409, result.StatusCode);
        Assert.Equal("EMAIL_IN_USE", result.ErrorCode);
    }

    [Fact]
    public async Task Request_creates_a_pending_row_and_sends_the_link()
    {
        var h = new Harness();

        var result = await h.Service.RequestAsync(1, "ashish", new ChangeEmailRequest { NewEmail = "new@mail.com" });

        Assert.True(result.Success);
        Assert.Equal(202, result.StatusCode);
        Assert.Single(h.Changes.Items);
        Assert.Equal(EmailChangeStatus.Pending, h.Changes.Items[0].Status);
        Assert.Equal("new@mail.com", h.Sender.ToEmail);
        Assert.Contains("token=", h.Sender.VerifyUrl);
        Assert.Contains(AuditEventType.EmailChangeRequested, h.Audit.Events);
    }

    [Fact]
    public async Task Request_is_rate_limited_during_the_cooldown()
    {
        var h = new Harness();
        var previous = MemberEmailChange.Create(1, "prev@mail.com", "prev@mail.com", "hash", DateTime.UtcNow.AddHours(1));
        previous.CreatedDate = DateTime.Now;
        h.Changes.Items.Add(previous);

        var result = await h.Service.RequestAsync(1, "ashish", new ChangeEmailRequest { NewEmail = "new@mail.com" });

        Assert.False(result.Success);
        Assert.Equal(429, result.StatusCode);
        Assert.Equal("EMAIL_CHANGE_COOLDOWN", result.ErrorCode);
    }

    [Fact]
    public async Task Verify_rejects_an_unknown_token()
    {
        var h = new Harness();

        var result = await h.Service.VerifyAsync("does-not-exist");

        Assert.False(result.Success);
        Assert.Equal(400, result.StatusCode);
        Assert.Equal("EMAIL_TOKEN_INVALID", result.ErrorCode);
    }

    [Fact]
    public async Task Verify_switches_the_login_email_and_marks_the_request_verified()
    {
        var h = new Harness();
        var request = await h.Service.RequestAsync(1, "ashish", new ChangeEmailRequest { NewEmail = "new@mail.com" });
        Assert.True(request.Success);

        var result = await h.Service.VerifyAsync(h.LastToken());

        Assert.True(result.Success);
        Assert.Equal("new@mail.com", result.Data.Email);
        Assert.Equal("new@mail.com", h.Identity.Identity.Email);
        Assert.Equal(EmailChangeStatus.Verified, h.Changes.Items[0].Status);
        Assert.NotNull(h.Changes.Items[0].ConsumedAtUtc);
        Assert.Contains(AuditEventType.EmailChanged, h.Audit.Events);
    }

    [Fact]
    public async Task Verify_reports_an_expired_link_and_marks_it_expired()
    {
        var h = new Harness();
        await h.Service.RequestAsync(1, "ashish", new ChangeEmailRequest { NewEmail = "new@mail.com" });
        var token = h.LastToken();

        typeof(MemberEmailChange)
            .GetProperty(nameof(MemberEmailChange.ExpiresAtUtc))!
            .SetValue(h.Changes.Items[0], DateTime.UtcNow.AddHours(-1));

        var result = await h.Service.VerifyAsync(token);

        Assert.False(result.Success);
        Assert.Equal(410, result.StatusCode);
        Assert.Equal("EMAIL_TOKEN_EXPIRED", result.ErrorCode);
        Assert.Equal(EmailChangeStatus.Expired, h.Changes.Items[0].Status);
    }

    [Fact]
    public async Task Verify_reports_a_used_token()
    {
        var h = new Harness();
        await h.Service.RequestAsync(1, "ashish", new ChangeEmailRequest { NewEmail = "new@mail.com" });
        var token = h.LastToken();
        await h.Service.VerifyAsync(token);

        var second = await h.Service.VerifyAsync(token);

        Assert.False(second.Success);
        Assert.Equal(409, second.StatusCode);
        Assert.Equal("EMAIL_TOKEN_USED", second.ErrorCode);
    }
}
