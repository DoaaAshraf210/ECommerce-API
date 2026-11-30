using ECommerce.Infrastructure.Identity;
using Xunit;
public class TokenCodecTests
{
    [Fact]
    public void TokenCodec_RoundTrip_ReturnsOriginal()
    {
        const string original = "abc+/=123";

        var encoded = TokenCodec.Encode(original);
        var ok = TokenCodec.TryDecode(encoded, out var decoded);

        Assert.True(ok);
        Assert.Equal(original, decoded);
    }

    [Fact]
    public void TokenCodec_InvalidInput_ReturnsFalse()
    {
        Assert.False(TokenCodec.TryDecode("not valid***", out _));
    }
}