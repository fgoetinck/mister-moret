# Changelog — MisterMoret.Http

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

## [1.0.0-beta.15] - 2026-12-14

### Added
- `IAccessTokenProvider.RemoveAccessToken(string clientName)` and `RemoveAccessToken()` remove the token for a named client or the global token, and return whether one was removed. Afterwards `GetAccessToken` returns `null` and `AuthenticationHandler` sends no `Authorization` header. `AccessTokenProvider` implements both atomically: when several threads remove the same token, exactly one gets `true`.

### Changed
- **Breaking for custom providers:** `IAccessTokenProvider` has two new members (`RemoveAccessToken`), so custom implementations must add them. They are not default interface members, because a default can't reach the provider's storage.
- `AccessTokenProvider.SetAccessToken` now throws `ArgumentException` for a `null`, empty or whitespace token. Code that cleared a token with `SetAccessToken(name, string.Empty)` must call `RemoveAccessToken(name)` instead.
- `AccessTokenProvider.GetAccessToken`, `SetAccessToken` and `RemoveAccessToken` throw `ArgumentException` for a `null`, empty or whitespace client name. Before, `null` threw from the internal dictionary and an empty or whitespace name was accepted.
- Documented that `AuthenticationHandler` sends no `Authorization` header when the provider returns a `null`, empty or whitespace token (the behaviour itself is unchanged).

## [1.0.0-beta.14] - 2026-12-10

### Added
- `GetAsync<TResponse>(endpoint, IEnumerable<KeyValuePair<string, string?>> query)`: query parameters as key-value pairs, sent with names and values as given (URL-escaped), skipping `null` values. It doesn't use reflection, so it is safe for trimmed and AOT builds.
- `GetAsync<TResponse, TQuery>` takes a parameter's name from `[JsonPropertyName]` when the property has one.
- `ApiClientOptions.JsonSerializerOptions`, set per client and used for both request and response bodies. Use a naming policy to match the API's naming without `[JsonPropertyName]` on every DTO, or a source-generated `JsonSerializerContext` as `TypeInfoResolver` for trimmed or AOT builds (e.g. .NET MAUI Release apps).

### Changed
- When no `JsonSerializerOptions` are set, responses are now read with `JsonSerializerDefaults.Web`, the same defaults requests were already written with. Reading stays case-insensitive; numbers sent as JSON strings (e.g. `"42"`) are now also accepted.
- The `errors` member of error bodies is now read without reflection, independently of the client's `JsonSerializerOptions`, so error bodies keep working with a source-generated resolver that only knows the consumer's own types.
- `ApiClientFactory`'s public constructor now also takes `IOptionsMonitor<ApiClientOptions>`. Only code that constructs the factory by hand is affected; `AddApiClient` registers it as before.
- Successful results now carry the server's status code (e.g. 201 Created or 204 No Content) instead of always 200 OK, for every method. Code that checks `Code == HttpStatusCode.OK` on a success should check `IsSuccess` instead.
- When a success response body is malformed JSON or doesn't match `TResponse`, `Errors` now contains only "Failed to deserialize data." (status 500). The `JsonException` message is no longer added, because it exposed internal parser details (JSON paths, type names, positions) to anything that displays `Errors`.

### Fixed
- `PostAsync<TRequest>`, `PutAsync<TRequest>`, `PatchAsync<TRequest>` and `DeleteAsync` (the overloads without a response body) now return the `errors` from the server's JSON error body, as the overloads with a response body already did, instead of always the generic message.
- `GetAsync<TResponse, TQuery>` read the properties of the declared `TQuery` instead of the object passed, so an anonymous object passed as `object` (as in the README example) sent no query parameters at all. It now reads the object's runtime type, public instance properties only, and throws `ArgumentNullException` for a `null` query.
- `GetAsync<TResponse, TQuery>` formatted values with the current culture, so a decimal became `1,5` on a Dutch or Belgian device. Numbers now use the invariant culture, and `DateTime`, `DateTimeOffset`, `DateOnly` and `TimeOnly` are sent as ISO 8601 (e.g. `2026-12-09T10:30:00.0000000Z`) instead of a culture-specific date string.

### Security
- Removed the dependency on `Microsoft.AspNetCore.WebUtilities`, whose version 8.0.27 has a high-severity advisory ([GHSA-x33c-w48q-qrgc](https://github.com/advisories/GHSA-x33c-w48q-qrgc), NU1903). Consumers no longer get this package or the warning. Query strings for `GetAsync<TResponse, TQuery>` are now built in-house with `Uri.EscapeDataString`.
- Removed the package reference to `System.Net.Http.Json` 10.0.8, which brought in `System.Text.Json` 10.0.8 with a high-severity advisory ([GHSA-jhxf-6qff-p2jg](https://github.com/advisories/GHSA-jhxf-6qff-p2jg), NU1903) for net8.0 and net9.0 consumers. Both are part of the shared framework on every supported target, so `System.Text.Json` now comes from the installed .NET runtime and is patched with it.

## [1.0.0-beta.13] - 2026-11-22

### Changed
- Built against `MisterMoret.Results` 1.0.0-beta.6, whose list-based `Failure` overloads take `IEnumerable<string>`. Earlier `MisterMoret.Http` versions combined with `MisterMoret.Results` 1.0.0-beta.6 or later throw `MissingMethodException` at runtime, so update both packages together.

## [1.0.0-beta.12] - 2026-10-31

### Changed
- `ApiClient` no longer throws `HttpRequestException` or a timeout (`TaskCanceledException`) for transport failures; it returns a failed result instead. An `HttpRequestException` yields its `StatusCode` when set, otherwise 503 (Service Unavailable) for connection, name-resolution, premature-response-end and unknown errors and 502 (Bad Gateway) for every other `HttpRequestError` (e.g. TLS/certificate errors, invalid responses), with the message "Failed to reach the server." only (the exception message is not included, so no host, IP or port leaks). An `HttpClient` timeout yields 408 (Request Timeout) with the message "The request timed out.". Cancellation requested through the caller's `CancellationToken` still throws `OperationCanceledException`, and other exceptions still propagate. Callers that caught `HttpRequestException` / `TaskCanceledException` must now check `IsSuccess` / `StatusCode`. Code that wraps `ApiClient` calls in `MisterMoret.Try`'s `TryHttpOperation` now gets the `ApiClient` status codes (and failed results) instead of the operation's exception mapper being applied to transport failures.

## [1.0.0-beta.11] - 2026-10-31

### Fixed
- `ApiClient` no longer throws on empty, malformed or non-JSON (e.g. `text/html`) response bodies, or on a JSON content type with an unsupported charset. A non-success response returns a failed `HttpResult<T>` with the status code and the fallback error message. A success response whose body cannot be deserialized returns a failure with status code 500 and the message "Failed to deserialize data." (plus the JSON error message when there is one), never a 2xx code.
- `ApiClient` now surfaces the `errors` of ASP.NET Core `ValidationProblemDetails` responses (an object of string arrays) in addition to the array form.

## [1.0.0-beta.10] - 2026-06-03

### Added
- `PostAsync<TResponse>(string endpoint, HttpContent content, CancellationToken)` overload on `IApiClient` / `ApiClient` for posting arbitrary HTTP content (e.g. `MultipartFormDataContent` for file uploads).
- `PostAsync<TRequest>(string endpoint, TRequest request, CancellationToken)` overload on `IApiClient` / `ApiClient` — POST with a JSON body when no response body is expected, returning `HttpResult`.
- `PutAsync<TRequest>(string endpoint, TRequest request, CancellationToken)` overload on `IApiClient` / `ApiClient` — PUT with a JSON body when no response body is expected, returning `HttpResult`.
- `PatchAsync<TRequest, TResponse>(string endpoint, TRequest request, CancellationToken)` overload on `IApiClient` / `ApiClient` — PATCH with a JSON body and a typed response, returning `HttpResult<TResponse>`.
- `PatchAsync<TRequest>(string endpoint, TRequest request, CancellationToken)` overload on `IApiClient` / `ApiClient` — PATCH with a JSON body when no response body is expected, returning `HttpResult`.

## [1.0.0-beta.9] - 2026-06-03

### Fixed
- `AccessTokenProvider` now uses `ConcurrentDictionary` instead of `Dictionary` for named token storage, making concurrent reads and writes from multiple threads safe.
- The global default token field is now `volatile`, ensuring all threads always observe the latest written value.

### Changed
- Package README updated to document that the built-in `AccessTokenProvider` is designed for global/machine tokens (client credentials, API keys, desktop/mobile apps) and is not suitable for per-user web scenarios. A custom `IAccessTokenProvider` pattern is now documented for MVC and Blazor.

## [1.0.0-beta.8] - 2026-06-03

### Fixed
- `IAccessTokenProvider` is now registered as a singleton instead of scoped. The previous scoped registration caused `AuthenticationHandler` to resolve a different instance than the one callers inject and call `SetAccessToken` on, because `IHttpClientFactory` creates its own isolated scope when building the handler pipeline — resulting in the bearer token never being injected into outgoing requests.

## [1.0.0-beta.7] - 2026-05-25

### Added
- All `IApiClient` / `ApiClient` methods now accept an optional `CancellationToken cancellationToken = default` as their last parameter: `GetAsync<TResponse>`, `GetAsync<TResponse, TQuery>`, `PostAsync<TRequest, TResponse>`, `PutAsync<TRequest, TResponse>`, `DeleteAsync<TResponse>`, and `DeleteAsync`.

## [1.0.0-beta.6] - 2026-05-24

### Fixed
- `ApiClient` no longer misreports non-success responses as successful. The previous approach deserialized error response bodies directly as `HttpResult<TResponse>`, but `protected init` setters prevented the JSON deserializer from populating `Errors`, causing every deserialized failure to appear as a success with no value. Error bodies are now deserialized into an intermediate `ApiErrorResponse` record, and the extracted errors are used to construct a correct `HttpResult<TResponse>.Failure`.

## [1.0.0-beta.5] - 2026-05-24

### Fixed
- `ApiClient` now attempts to deserialize non-success response bodies as `HttpResult<TResponse>` before falling back to a generic failure. This allows servers that return a structured `HttpResult` error payload to propagate their error messages directly to the caller.

## [1.0.0-beta.4] - 2026-05-21

### Fixed
- XML documentation file is now included in the NuGet package, enabling IntelliSense for consumers.

## [1.0.0-beta.3] - 2026-05-21

### Added
- `ApiClientOptions` class to configure `BaseAddress`, `Timeout` (default 100 s), and `UserAgent`.
- `AddApiClient` now accepts `Action<ApiClientOptions>` instead of a plain base address string.
- Unnamed/default client overload: `AddApiClient(Action<ApiClientOptions>, string?)` — accessible via `CreateClient()`.
- `ApiClientNames.Default` constant (`"default"`) for referencing the default client by name.
- `IAccessTokenProvider` and `AccessTokenProvider` for scoped, in-memory token storage (per-client and global).
- `AuthenticationHandler` (`DelegatingHandler`) for automatic bearer token injection on outgoing requests.
- Optional `authenticationScheme` parameter on both `AddApiClient` overloads to enable authentication.
- XML documentation comments on all public interfaces and classes.

### Changed
- `ApiClient` is now `sealed`.
- Interfaces moved from `MisterMoret.Http.Interfaces` to `MisterMoret.Http`.

## [1.0.0-beta.2] - 2026-05-17

### Fixed
- Updated package README to correctly reflect the available API.

## [1.0.0-beta.1] - 2026-05-17

### Added
- `IApiClient` with `GetAsync<T>`, `GetAsync<T, TQuery>`, `PostAsync`, `PutAsync`, `DeleteAsync<T>`, and `DeleteAsync`.
- `IApiClientFactory` with `CreateClient(string name)`.
- `AddApiClient(string name, string baseAddress)` extension method on `IServiceCollection`.
- Built-in JSON (de)serialization with case-insensitive property matching.
- Query parameter support via object reflection.
- All HTTP methods return `HttpResult<T>` — no exceptions thrown for non-success status codes.