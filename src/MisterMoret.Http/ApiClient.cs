using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using MisterMoret.Results;

namespace MisterMoret.Http;

/// <summary>
/// A sealed, typed HTTP client that executes REST verb operations against a pre-configured base address and maps
/// HTTP responses to <see cref="HttpResult{T}"/> or <see cref="HttpResult"/> values.
/// </summary>
/// <remarks>
/// Request and response bodies are serialized with <see cref="Configuration.ApiClientOptions.JsonSerializerOptions"/>
/// of the client, or <see cref="JsonSerializerDefaults.Web"/> when none are set.
/// On a non-success HTTP response, each method attempts to read the <c>errors</c> member of a JSON response body, either
/// an array of strings or the ASP.NET Core <c>ValidationProblemDetails</c> form (an object of string arrays, flattened into
/// one list). When one or more errors are present they are forwarded to the returned <see cref="HttpResult{T}"/> failure.
/// Otherwise (no errors, or an empty, malformed or non-JSON body) a generic fallback message is used. The HTTP status code
/// is preserved on all results, so a success carries the server's 2xx code (e.g. 201 or 204). When a success response body cannot be deserialized (empty, invalid JSON, non-JSON
/// content type or unsupported charset) the result is a failure with the message "Failed to deserialize data." and status
/// code 500, so a failed result never carries a 2xx code. Transport failures are also mapped to failed results instead
/// of being thrown, with fixed messages that never include the exception message. An <see cref="HttpRequestException"/>
/// yields its <see cref="HttpRequestException.StatusCode"/> when set; otherwise 503 (Service Unavailable) for connection,
/// name resolution, premature response end and unknown errors, and 502 (Bad Gateway) for every other
/// <see cref="HttpRequestException.HttpRequestError"/>, with the message "Failed to reach the server.". An HttpClient timeout
/// yields 408 (Request Timeout) with the message "The request timed out.". Cancellation requested through the caller's
/// <see cref="CancellationToken"/> still throws <see cref="OperationCanceledException"/>, as does any other cancellation.
/// Other exceptions, such as a <see cref="NotSupportedException"/> for an unsupported <c>TResponse</c>, are not caught.
/// Instances are created exclusively by <see cref="ApiClientFactory"/> and cannot be subclassed.
/// </remarks>
public sealed partial class ApiClient : IApiClient
{
    private const string GetErrorMessage = "Failed to get data.";
    private const string CreateErrorMessage = "Failed to create data.";
    private const string UpdateErrorMessage = "Failed to update data.";
    private const string DeleteErrorMessage = "Failed to delete data.";
    private const string JsonDeserializationErrorMessage = "Failed to deserialize data.";
    private const string UnreachableErrorMessage = "Failed to reach the server.";
    private const string TimeoutErrorMessage = "The request timed out.";

    private readonly HttpClient _httpClient;
    private readonly JsonSerializerOptions _jsonSerializerOptions;

    internal ApiClient(HttpClient httpClient, JsonSerializerOptions jsonSerializerOptions)
    {
        _httpClient = httpClient;
        _jsonSerializerOptions = jsonSerializerOptions;
    }

    /// <inheritdoc/>
    public Task<HttpResult<TResponse>> GetAsync<TResponse>(string endpoint, CancellationToken cancellationToken = default)
    {
        return SendAsync(async () =>
        {
            string url = CreateRelativeEndpoint(endpoint);
            using var response = await _httpClient.GetAsync(url, cancellationToken);
            return await HandleHttpResponse<TResponse>(response, GetErrorMessage, cancellationToken);
        }, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<HttpResult<TResponse>> GetAsync<TResponse, TQuery>(string endpoint, TQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        return GetAsync<TResponse>(endpoint, ReflectQueryParameters(query), cancellationToken);
    }

    /// <inheritdoc/>
    public Task<HttpResult<TResponse>> GetAsync<TResponse>(string endpoint, IEnumerable<KeyValuePair<string, string?>> query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        return SendAsync(async () =>
        {
            string url = AppendQueryString(CreateRelativeEndpoint(endpoint), query);
            using var response = await _httpClient.GetAsync(url, cancellationToken);
            return await HandleHttpResponse<TResponse>(response, GetErrorMessage, cancellationToken);
        }, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<HttpResult<TResponse>> PostAsync<TRequest, TResponse>(string endpoint, TRequest request, CancellationToken cancellationToken = default)
    {
        return SendAsync(async () =>
        {
            string url = CreateRelativeEndpoint(endpoint);
            using var response = await _httpClient.PostAsJsonAsync(url, request, _jsonSerializerOptions, cancellationToken);
            return await HandleHttpResponse<TResponse>(response, CreateErrorMessage, cancellationToken);
        }, cancellationToken);
    }
    
    /// <inheritdoc/>
    public Task<HttpResult<TResponse>> PostAsync<TResponse>(string endpoint, HttpContent content, CancellationToken cancellationToken = default)
    {
        return SendAsync(async () =>
        {
            string url = CreateRelativeEndpoint(endpoint);
            using var response = await _httpClient.PostAsync(url, content, cancellationToken);
            return await HandleHttpResponse<TResponse>(response, CreateErrorMessage, cancellationToken);
        }, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<HttpResult> PostAsync<TRequest>(string endpoint, TRequest request, CancellationToken cancellationToken = default)
    {
        return SendAsync(async () =>
        {
            string url = CreateRelativeEndpoint(endpoint);
            using var response = await _httpClient.PostAsJsonAsync(url, request, _jsonSerializerOptions, cancellationToken);
            return await HandleHttpResponse(response, CreateErrorMessage, cancellationToken);
        }, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<HttpResult<TResponse>> PutAsync<TRequest, TResponse>(string endpoint, TRequest request, CancellationToken cancellationToken = default)
    {
        return SendAsync(async () =>
        {
            string url = CreateRelativeEndpoint(endpoint);
            using var response = await _httpClient.PutAsJsonAsync(url, request, _jsonSerializerOptions, cancellationToken);
            return await HandleHttpResponse<TResponse>(response, UpdateErrorMessage, cancellationToken);
        }, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<HttpResult> PutAsync<TRequest>(string endpoint, TRequest request, CancellationToken cancellationToken = default)
    {
        return SendAsync(async () =>
        {
            string url = CreateRelativeEndpoint(endpoint);
            using var response = await _httpClient.PutAsJsonAsync(url, request, _jsonSerializerOptions, cancellationToken);
            return await HandleHttpResponse(response, UpdateErrorMessage, cancellationToken);
        }, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<HttpResult<TResponse>> PatchAsync<TRequest, TResponse>(string endpoint, TRequest request, CancellationToken cancellationToken = default)
    {
        return SendAsync(async () =>
        {
            string url = CreateRelativeEndpoint(endpoint);
            using var response = await _httpClient.PatchAsJsonAsync(url, request, _jsonSerializerOptions, cancellationToken);
            return await HandleHttpResponse<TResponse>(response, UpdateErrorMessage, cancellationToken);
        }, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<HttpResult> PatchAsync<TRequest>(string endpoint, TRequest request, CancellationToken cancellationToken = default)
    {
        return SendAsync(async () =>
        {
            string url = CreateRelativeEndpoint(endpoint);
            using var response = await _httpClient.PatchAsJsonAsync(url, request, _jsonSerializerOptions, cancellationToken);
            return await HandleHttpResponse(response, UpdateErrorMessage, cancellationToken);
        }, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<HttpResult<TResponse>> DeleteAsync<TResponse>(string endpoint, CancellationToken cancellationToken = default)
    {
        return SendAsync(async () =>
        {
            string url = CreateRelativeEndpoint(endpoint);
            using var response = await _httpClient.DeleteAsync(url, cancellationToken);
            return await HandleHttpResponse<TResponse>(response, DeleteErrorMessage, cancellationToken);
        }, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<HttpResult> DeleteAsync(string endpoint, CancellationToken cancellationToken = default)
    {
        return SendAsync(async () =>
        {
            string url = CreateRelativeEndpoint(endpoint);
            using var response = await _httpClient.DeleteAsync(url, cancellationToken);
            return await HandleHttpResponse(response, DeleteErrorMessage, cancellationToken);
        }, cancellationToken);
    }

    private static async Task<HttpResult<TResponse>> SendAsync<TResponse>(Func<Task<HttpResult<TResponse>>> operation, CancellationToken cancellationToken)
    {
        try
        {
            return await operation();
        }
        catch (Exception ex) when (TryMapTransportFailure(ex, cancellationToken, out string error, out HttpStatusCode statusCode))
        {
            return HttpResult<TResponse>.Failure(error, statusCode);
        }
    }

    private static async Task<HttpResult> SendAsync(Func<Task<HttpResult>> operation, CancellationToken cancellationToken)
    {
        try
        {
            return await operation();
        }
        catch (Exception ex) when (TryMapTransportFailure(ex, cancellationToken, out string error, out HttpStatusCode statusCode))
        {
            return HttpResult.Failure(error, statusCode);
        }
    }

    // Fixed messages only: exception messages can leak host, IP or port. An HttpClient timeout is a TaskCanceledException
    // wrapping a TimeoutException; any other cancellation (e.g. from a handler's own token) must propagate untouched.
    private static bool TryMapTransportFailure(Exception ex, CancellationToken cancellationToken, out string error, out HttpStatusCode statusCode)
    {
        switch (ex)
        {
            case TaskCanceledException { InnerException: TimeoutException } when !cancellationToken.IsCancellationRequested:
                error = TimeoutErrorMessage;
                statusCode = HttpStatusCode.RequestTimeout;
                return true;
            case HttpRequestException httpEx:
                error = UnreachableErrorMessage;
                statusCode = httpEx.StatusCode ?? httpEx.HttpRequestError switch
                {
                    HttpRequestError.ConnectionError or HttpRequestError.NameResolutionError
                        or HttpRequestError.ResponseEnded or HttpRequestError.Unknown => HttpStatusCode.ServiceUnavailable,
                    _ => HttpStatusCode.BadGateway
                };
                return true;
            default:
                error = string.Empty;
                statusCode = default;
                return false;
        }
    }

    // Source-generated, so error bodies still parse when the consumer's options only know their own types.
    [JsonSerializable(typeof(JsonElement))]
    private sealed partial class ErrorBodyJsonContext : JsonSerializerContext;

    private static async Task<HttpResult> HandleHttpResponse(HttpResponseMessage response, string errorMessage,
        CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode) return HttpResult.Success(response.StatusCode);

        var errors = await ReadErrorsAsync(response, cancellationToken);
        return errors.Count > 0
            ? HttpResult.Failure(errors, response.StatusCode)
            : HttpResult.Failure(errorMessage, response.StatusCode);
    }

    private async Task<HttpResult<TResponse>> HandleHttpResponse<TResponse>(HttpResponseMessage response,
        string errorMessage, CancellationToken cancellationToken)
    {
        if (!response.IsSuccessStatusCode)
        {
            var errors = await ReadErrorsAsync(response, cancellationToken);
            return errors.Count > 0
                ? HttpResult<TResponse>.Failure(errors, response.StatusCode)
                : HttpResult<TResponse>.Failure(errorMessage, response.StatusCode);
        }

        if (!IsReadableJson(response.Content))
            return HttpResult<TResponse>.Failure(JsonDeserializationErrorMessage, HttpStatusCode.InternalServerError);

        TResponse? data;
        try
        {
            data = await response.Content.ReadFromJsonAsync<TResponse>(_jsonSerializerOptions, cancellationToken);
        }
        // Fixed message only, as for transport failures: parser text exposes paths, type names and positions.
        catch (JsonException)
        {
            return HttpResult<TResponse>.Failure(JsonDeserializationErrorMessage, HttpStatusCode.InternalServerError);
        }

        if (data == null)
            return HttpResult<TResponse>.Failure(JsonDeserializationErrorMessage, HttpStatusCode.InternalServerError);

        return HttpResult<TResponse>.Success(data, response.StatusCode);
    }

    // Returns an empty list for an empty, non-JSON or malformed body, so callers fall back to their generic message.
    private static async Task<List<string>> ReadErrorsAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (!IsReadableJson(response.Content)) return [];

        try
        {
            var body = await response.Content.ReadFromJsonAsync(ErrorBodyJsonContext.Default.JsonElement, cancellationToken);
            return ExtractErrors(body);
        }
        catch (JsonException)
        {
            return [];
        }
    }

    // ReadFromJsonAsync throws for empty bodies, non-JSON types and unknown charsets, so check first.
    private static bool IsReadableJson(HttpContent content)
    {
        if (content.Headers.ContentLength == 0) return false;

        var contentType = content.Headers.ContentType;
        string? mediaType = contentType?.MediaType;
        if (mediaType == null) return false;
        if (!mediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase) &&
            !mediaType.EndsWith("+json", StringComparison.OrdinalIgnoreCase)) return false;

        string? charset = contentType!.CharSet;
        if (string.IsNullOrEmpty(charset)) return true;
        if (charset.Length > 2 && charset[0] == '"' && charset[^1] == '"') charset = charset[1..^1];
        try
        {
            _ = Encoding.GetEncoding(charset);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    // Accepts "errors": ["..."] and the ValidationProblemDetails form "errors": {"Field": ["..."]}, matching the
    // property name case-insensitively.
    private static List<string> ExtractErrors(JsonElement? body)
    {
        var errors = new List<string>();
        if (body is not { ValueKind: JsonValueKind.Object } root) return errors;

        JsonElement? errorsElement = null;
        foreach (var property in root.EnumerateObject())
        {
            if (property.Name.Equals("errors", StringComparison.OrdinalIgnoreCase))
            {
                errorsElement = property.Value;
                break;
            }
        }

        if (errorsElement is not { } value) return errors;

        switch (value.ValueKind)
        {
            case JsonValueKind.Array:
                AddStrings(value, errors);
                break;
            case JsonValueKind.Object:
                foreach (var property in value.EnumerateObject())
                {
                    if (property.Value.ValueKind == JsonValueKind.Array) AddStrings(property.Value, errors);
                    else if (property.Value.ValueKind == JsonValueKind.String) AddString(property.Value, errors);
                }
                break;
        }

        return errors;
    }

    private static void AddStrings(JsonElement array, List<string> errors)
    {
        foreach (var item in array.EnumerateArray()) AddString(item, errors);
    }

    private static void AddString(JsonElement item, List<string> errors)
    {
        if (item.ValueKind == JsonValueKind.String && item.GetString() is { Length: > 0 } text) errors.Add(text);
    }

    private string CreateRelativeEndpoint(string endpoint)
    {
        string trimmedEndpoint = endpoint.Trim('/');

        if (!_httpClient.BaseAddress!.ToString().EndsWith('/')) trimmedEndpoint = "/" + trimmedEndpoint;

        return trimmedEndpoint;
    }

    // The runtime type, not TQuery: callers often pass an anonymous object typed as object.
    private static List<KeyValuePair<string, string?>> ReflectQueryParameters(object query)
    {
        var parameters = new List<KeyValuePair<string, string?>>();
        foreach (var property in query.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.GetMethod is not { IsPublic: true } || property.GetIndexParameters().Length > 0) continue;

            string name = property.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? property.Name;
            parameters.Add(new(name, FormatQueryValue(property.GetValue(query))));
        }

        return parameters;
    }

    // ISO 8601 for dates and times: the invariant default ("12/09/2026 10:00:00") is ambiguous for servers.
    private static string? FormatQueryValue(object? value) => value switch
    {
        null => null,
        DateTime dateTime => dateTime.ToString("O", CultureInfo.InvariantCulture),
        DateTimeOffset dateTimeOffset => dateTimeOffset.ToString("O", CultureInfo.InvariantCulture),
        DateOnly date => date.ToString("O", CultureInfo.InvariantCulture),
        TimeOnly time => time.ToString("O", CultureInfo.InvariantCulture),
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? string.Empty
    };

    // The query goes before any fragment, since everything after '#' is never sent to the server.
    private static string AppendQueryString(string endpoint, IEnumerable<KeyValuePair<string, string?>> query)
    {
        int fragmentIndex = endpoint.IndexOf('#');
        string path = fragmentIndex == -1 ? endpoint : endpoint[..fragmentIndex];
        string fragment = fragmentIndex == -1 ? string.Empty : endpoint[fragmentIndex..];

        var builder = new StringBuilder(path);
        bool hasQuery = path.Contains('?');
        foreach (var (key, value) in query)
        {
            if (value == null) continue;

            builder.Append(hasQuery ? '&' : '?')
                .Append(Uri.EscapeDataString(key))
                .Append('=')
                .Append(Uri.EscapeDataString(value));
            hasQuery = true;
        }

        return builder.Append(fragment).ToString();
    }
}