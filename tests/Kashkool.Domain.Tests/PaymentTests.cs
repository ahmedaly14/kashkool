using Kashkool.Domain.Common;
using Kashkool.Domain.Entities;
using Xunit;

namespace Kashkool.Domain.Tests;

public class PaymentTests
{
    [Fact]
    public void Create_StoresPeriod()
    {
        var payment = Payment.Create(Guid.NewGuid(), Guid.NewGuid(), 2026, 12, 400m);
        Assert.Equal("2026-12", payment.Period);
        Assert.Equal(400m, payment.Amount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(13)]
    public void Create_RejectsBadMonth(int month)
    {
        Assert.Throws<DomainException>(() => Payment.Create(Guid.NewGuid(), Guid.NewGuid(), 2026, month, 100m));
    }

    [Fact]
    public void Create_RejectsZeroAmount()
    {
        Assert.Throws<DomainException>(() => Payment.Create(Guid.NewGuid(), Guid.NewGuid(), 2026, 1, 0m));
    }

    [Fact]
    public void RefreshToken_RevokeIsIdempotent()
    {
        var token = RefreshToken.Issue(Guid.NewGuid(), "abc", DateTimeOffset.UtcNow.AddDays(1));
        token.Revoke();
        var firstRevoke = token.RevokedAt;
        token.Revoke();
        Assert.Equal(firstRevoke, token.RevokedAt);
        Assert.False(token.IsActive);
    }
}
