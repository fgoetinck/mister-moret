using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;

namespace MisterMoret.Http.Authentication;

/// <summary>
/// An in-memory implementation of <see cref="IAccessTokenProvider"/> that stores access tokens in a dictionary
/// keyed by client name, plus a separate field for the global default token.
/// </summary>
/// <remarks>
/// This class is registered as a singleton service when an authentication scheme is configured via
/// <c>AddApiClient</c>. All members are thread-safe and can be called concurrently from multiple threads; when
/// several threads remove the same token at once, exactly one of them gets <see langword="true"/>.
/// </remarks>
public class AccessTokenProvider : IAccessTokenProvider
{
    private readonly ConcurrentDictionary<string, string> _tokens;
    private volatile string? _token;

    /// <summary>
    /// Initializes a new instance of <see cref="AccessTokenProvider"/> with an empty token store.
    /// </summary>
    public AccessTokenProvider()
    {
        _tokens = new ConcurrentDictionary<string, string>();
    }

    /// <inheritdoc/>
    public string? GetAccessToken(string clientName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(clientName);

        return _tokens.GetValueOrDefault(clientName);
    }

    /// <inheritdoc/>
    public string? GetAccessToken() =>
        _token;

    /// <inheritdoc/>
    public void SetAccessToken(string clientName, string accessToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(clientName);
        ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);

        _tokens[clientName] = accessToken;
    }

    /// <inheritdoc/>
    public void SetAccessToken(string accessToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);

        _token = accessToken;
    }

    /// <inheritdoc/>
    public bool RemoveAccessToken(string clientName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(clientName);

        return _tokens.TryRemove(clientName, out _);
    }

    /// <inheritdoc/>
    public bool RemoveAccessToken() =>
        Interlocked.Exchange(ref _token, null) != null;
}
