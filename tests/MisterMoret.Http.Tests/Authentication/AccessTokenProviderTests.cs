using MisterMoret.Http.Authentication;

namespace MisterMoret.Http.Tests.Authentication;

public sealed class AccessTokenProviderTests
{
    private readonly AccessTokenProvider _provider = new();

    [Fact]
    public void RemoveAccessToken_Named_RemovesOnlyThatToken()
    {
        _provider.SetAccessToken("Intervals", "token-a");
        _provider.SetAccessToken("Other", "token-b");
        _provider.SetAccessToken("global");

        bool removed = _provider.RemoveAccessToken("Intervals");

        Assert.True(removed);
        Assert.Null(_provider.GetAccessToken("Intervals"));
        Assert.Equal("token-b", _provider.GetAccessToken("Other"));
        Assert.Equal("global", _provider.GetAccessToken());
    }

    [Fact]
    public void RemoveAccessToken_NamedWithoutToken_ReturnsFalse()
    {
        _provider.SetAccessToken("Other", "token-b");

        Assert.False(_provider.RemoveAccessToken("Intervals"));
        Assert.Equal("token-b", _provider.GetAccessToken("Other"));
    }

    [Fact]
    public void RemoveAccessToken_NamedTwice_ReturnsFalseTheSecondTime()
    {
        _provider.SetAccessToken("Intervals", "token-a");

        Assert.True(_provider.RemoveAccessToken("Intervals"));
        Assert.False(_provider.RemoveAccessToken("Intervals"));
    }

    [Fact]
    public void RemoveAccessToken_Global_RemovesOnlyTheGlobalToken()
    {
        _provider.SetAccessToken("global");
        _provider.SetAccessToken("Intervals", "token-a");

        bool removed = _provider.RemoveAccessToken();

        Assert.True(removed);
        Assert.Null(_provider.GetAccessToken());
        Assert.Equal("token-a", _provider.GetAccessToken("Intervals"));
    }

    [Fact]
    public void RemoveAccessToken_GlobalWithoutToken_ReturnsFalse()
    {
        Assert.False(_provider.RemoveAccessToken());
        Assert.Null(_provider.GetAccessToken());
    }

    [Fact]
    public void SetAccessToken_AfterRemove_StoresTheNewToken()
    {
        _provider.SetAccessToken("Intervals", "old");
        _provider.RemoveAccessToken("Intervals");
        _provider.SetAccessToken("Intervals", "new");

        Assert.Equal("new", _provider.GetAccessToken("Intervals"));
    }

    [Fact]
    public async Task RemoveAccessToken_Concurrent_ExactlyOneCallReturnsTrue()
    {
        for (var round = 0; round < 100; round++)
        {
            _provider.SetAccessToken("Intervals", "token");
            _provider.SetAccessToken("global");
            using var start = new ManualResetEventSlim();

            var named = Enumerable.Range(0, 8).Select(_ => Task.Run(() => { start.Wait(); return _provider.RemoveAccessToken("Intervals"); })).ToArray();
            var global = Enumerable.Range(0, 8).Select(_ => Task.Run(() => { start.Wait(); return _provider.RemoveAccessToken(); })).ToArray();
            start.Set();

            Assert.Single(await Task.WhenAll(named), removed => removed);
            Assert.Single(await Task.WhenAll(global), removed => removed);
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public void SetAccessToken_EmptyOrWhitespaceToken_Throws(string token)
    {
        Assert.Throws<ArgumentException>(() => _provider.SetAccessToken("Intervals", token));
        Assert.Throws<ArgumentException>(() => _provider.SetAccessToken(token));
    }

    [Fact]
    public void SetAccessToken_NullToken_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => _provider.SetAccessToken("Intervals", null!));
        Assert.Throws<ArgumentNullException>(() => _provider.SetAccessToken(null!));
    }

    [Fact]
    public void SetAccessToken_RejectedToken_KeepsThePreviousToken()
    {
        _provider.SetAccessToken("Intervals", "token-a");
        _provider.SetAccessToken("global");

        Assert.Throws<ArgumentException>(() => _provider.SetAccessToken("Intervals", ""));
        Assert.Throws<ArgumentException>(() => _provider.SetAccessToken(""));

        Assert.Equal("token-a", _provider.GetAccessToken("Intervals"));
        Assert.Equal("global", _provider.GetAccessToken());
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void ClientName_EmptyOrWhitespace_Throws(string clientName)
    {
        Assert.Throws<ArgumentException>(() => _provider.GetAccessToken(clientName));
        Assert.Throws<ArgumentException>(() => _provider.SetAccessToken(clientName, "token"));
        Assert.Throws<ArgumentException>(() => _provider.RemoveAccessToken(clientName));
    }

    [Fact]
    public void ClientName_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => _provider.GetAccessToken(null!));
        Assert.Throws<ArgumentNullException>(() => _provider.SetAccessToken(null!, "token"));
        Assert.Throws<ArgumentNullException>(() => _provider.RemoveAccessToken(null!));
    }
}
