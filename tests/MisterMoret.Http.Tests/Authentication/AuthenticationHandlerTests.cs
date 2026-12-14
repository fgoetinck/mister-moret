using System.Net;
using System.Net.Http.Headers;
using MisterMoret.Http.Authentication;

namespace MisterMoret.Http.Tests.Authentication;

public sealed class AuthenticationHandlerTests
{
    private readonly AccessTokenProvider _provider = new();

    [Fact]
    public async Task Named_WithToken_SendsAuthorizationHeader()
    {
        _provider.SetAccessToken("Intervals", "token-a");

        var header = await SendAsync(new AuthenticationHandler(_provider, "Bearer", "Intervals"));

        Assert.Equal(new AuthenticationHeaderValue("Bearer", "token-a"), header);
    }

    [Fact]
    public async Task Named_AfterRemove_SendsNoAuthorizationHeader()
    {
        _provider.SetAccessToken("Intervals", "token-a");
        _provider.SetAccessToken("global");
        _provider.RemoveAccessToken("Intervals");

        var header = await SendAsync(new AuthenticationHandler(_provider, "Bearer", "Intervals"));

        Assert.Null(header);
    }

    [Fact]
    public async Task Global_WithToken_SendsAuthorizationHeader()
    {
        _provider.SetAccessToken("global");

        var header = await SendAsync(new AuthenticationHandler(_provider, "Bearer"));

        Assert.Equal(new AuthenticationHeaderValue("Bearer", "global"), header);
    }

    [Fact]
    public async Task Global_AfterRemove_SendsNoAuthorizationHeader()
    {
        _provider.SetAccessToken("global");
        _provider.SetAccessToken("Intervals", "token-a");
        _provider.RemoveAccessToken();

        var header = await SendAsync(new AuthenticationHandler(_provider, "Bearer"));

        Assert.Null(header);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CustomProvider_NoUsableToken_SendsNoAuthorizationHeader(string? token)
    {
        var provider = new FixedTokenProvider(token);

        Assert.Null(await SendAsync(new AuthenticationHandler(provider, "Bearer", "Intervals")));
        Assert.Null(await SendAsync(new AuthenticationHandler(provider, "Bearer")));
    }

    private static async Task<AuthenticationHeaderValue?> SendAsync(AuthenticationHandler handler)
    {
        var inner = new CapturingHandler();
        handler.InnerHandler = inner;
        using var invoker = new HttpMessageInvoker(handler);
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://example.test/");

        using var response = await invoker.SendAsync(request, CancellationToken.None);

        return inner.Authorization;
    }

    private sealed class CapturingHandler : HttpMessageHandler
    {
        public AuthenticationHeaderValue? Authorization { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Authorization = request.Headers.Authorization;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }

    private sealed class FixedTokenProvider : IAccessTokenProvider
    {
        private readonly string? _token;

        public FixedTokenProvider(string? token)
        {
            _token = token;
        }

        public string? GetAccessToken(string clientName) => _token;
        public string? GetAccessToken() => _token;
        public void SetAccessToken(string clientName, string accessToken) { }
        public void SetAccessToken(string accessToken) { }
        public bool RemoveAccessToken(string clientName) => false;
        public bool RemoveAccessToken() => false;
    }
}
