using System;
using System.Text.Json;

namespace MisterMoret.Http.Configuration;

/// <summary>
/// Holds configuration values applied to a registered <see cref="System.Net.Http.HttpClient"/> instance
/// when an API client is added via <c>AddApiClient</c>.
/// </summary>
public class ApiClientOptions
{
    /// <summary>
    /// Gets or sets the base address of the API. Must be a valid absolute URI.
    /// </summary>
    /// <remarks>
    /// This value is required. Registration will throw <see cref="ArgumentException"/> at startup if it is
    /// null, empty, whitespace, or not a well-formed absolute URI.
    /// </remarks>
    public string BaseAddress { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the duration the underlying <see cref="System.Net.Http.HttpClient"/> waits before timing
    /// out a request. Defaults to 100 seconds.
    /// </summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(100);

    /// <summary>
    /// Gets or sets the value sent as the <c>User-Agent</c> request header. When <see langword="null"/> or
    /// empty, no <c>User-Agent</c> header is added to outgoing requests.
    /// </summary>
    public string? UserAgent { get; set; }

    /// <summary>
    /// Gets or sets the options used to serialize request bodies and deserialize response bodies. When
    /// <see langword="null"/>, <see cref="JsonSerializerDefaults.Web"/> is used: camelCase property names,
    /// case-insensitive reading and numbers accepted as strings.
    /// </summary>
    /// <remarks>
    /// Set a <see cref="JsonNamingPolicy"/> (e.g. <see cref="JsonNamingPolicy.SnakeCaseLower"/>) to match the API's
    /// naming without <c>[JsonPropertyName]</c> on every DTO. For trimmed or AOT builds, set
    /// <see cref="JsonSerializerOptions.TypeInfoResolver"/> to a source-generated <c>JsonSerializerContext</c> that
    /// includes every request and response type. Error bodies are read independently of these options.
    /// </remarks>
    public JsonSerializerOptions? JsonSerializerOptions { get; set; }
}