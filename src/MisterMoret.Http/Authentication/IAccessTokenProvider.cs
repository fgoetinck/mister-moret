namespace MisterMoret.Http.Authentication;

/// <summary>
/// Defines storage, retrieval and removal of bearer access tokens, keyed either by client name or as a global
/// default, for use by <see cref="AuthenticationHandler"/> when injecting authorization headers into outgoing requests.
/// </summary>
public interface IAccessTokenProvider
{
    /// <summary>
    /// Retrieves the access token stored for the specified client name.
    /// </summary>
    /// <param name="clientName">
    /// The name of the client whose token should be retrieved. Must not be <see langword="null"/>, empty, or whitespace.
    /// </param>
    /// <returns>
    /// The access token previously set for <paramref name="clientName"/>, or <see langword="null"/> if no token
    /// has been stored for that client or it has been removed.
    /// </returns>
    /// <exception cref="System.ArgumentException">
    /// Thrown when <paramref name="clientName"/> is <see langword="null"/>, empty, or whitespace.
    /// </exception>
    string? GetAccessToken(string clientName);

    /// <summary>
    /// Retrieves the global default access token, used when no client-specific token is required.
    /// </summary>
    /// <returns>
    /// The global access token previously set via <see cref="SetAccessToken(string)"/>, or
    /// <see langword="null"/> if none has been set or it has been removed.
    /// </returns>
    string? GetAccessToken();

    /// <summary>
    /// Stores an access token for the specified client name, replacing any previously stored value.
    /// </summary>
    /// <param name="clientName">
    /// The name of the client to associate the token with. Must not be <see langword="null"/>, empty, or whitespace.
    /// </param>
    /// <param name="accessToken">
    /// The access token to store. Must not be <see langword="null"/>, empty, or whitespace; use
    /// <see cref="RemoveAccessToken(string)"/> to clear a token.
    /// </param>
    /// <exception cref="System.ArgumentException">
    /// Thrown when <paramref name="clientName"/> or <paramref name="accessToken"/> is <see langword="null"/>, empty,
    /// or whitespace.
    /// </exception>
    void SetAccessToken(string clientName, string accessToken);

    /// <summary>
    /// Stores a global default access token, replacing any previously stored global value.
    /// </summary>
    /// <param name="accessToken">
    /// The access token to store. Must not be <see langword="null"/>, empty, or whitespace; use
    /// <see cref="RemoveAccessToken()"/> to clear the token.
    /// </param>
    /// <exception cref="System.ArgumentException">
    /// Thrown when <paramref name="accessToken"/> is <see langword="null"/>, empty, or whitespace.
    /// </exception>
    void SetAccessToken(string accessToken);

    /// <summary>
    /// Removes the access token stored for the specified client name. Afterwards
    /// <see cref="GetAccessToken(string)"/> returns <see langword="null"/> for that client, so
    /// <see cref="AuthenticationHandler"/> sends its requests without an <c>Authorization</c> header.
    /// </summary>
    /// <param name="clientName">
    /// The name of the client whose token should be removed. Must not be <see langword="null"/>, empty, or whitespace.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if a token was stored for <paramref name="clientName"/> and has been removed;
    /// <see langword="false"/> if there was none.
    /// </returns>
    /// <exception cref="System.ArgumentException">
    /// Thrown when <paramref name="clientName"/> is <see langword="null"/>, empty, or whitespace.
    /// </exception>
    bool RemoveAccessToken(string clientName);

    /// <summary>
    /// Removes the global default access token. Afterwards <see cref="GetAccessToken()"/> returns
    /// <see langword="null"/>, so <see cref="AuthenticationHandler"/> sends requests of the default client without an
    /// <c>Authorization</c> header.
    /// </summary>
    /// <returns>
    /// <see langword="true"/> if a global token was set and has been removed; <see langword="false"/> if there was none.
    /// </returns>
    bool RemoveAccessToken();
}
