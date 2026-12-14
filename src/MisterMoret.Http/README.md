# MisterMoret.Http

![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)
[![NuGet](https://img.shields.io/nuget/vpre/MisterMoret.Http.svg)](https://www.nuget.org/packages/MisterMoret.Http)
![.NET 8.0](https://img.shields.io/badge/.NET-8.0-512bd4.svg?logo=dotnet)
![.NET 9.0](https://img.shields.io/badge/.NET-9.0-512bd4.svg?logo=dotnet)
![.NET 10.0](https://img.shields.io/badge/.NET-10.0-512bd4.svg?logo=dotnet)
[![NuGet](https://img.shields.io/badge/NuGet-fgoetinck-blue.svg?logo=nuget)](https://www.nuget.org/profiles/fgoetinck)
[![GitHub](https://img.shields.io/badge/GitHub-fgoetinck-181717.svg?logo=github)](https://github.com/fgoetinck)

A simple and extensible **API client wrapper** for .NET, built on top of `IHttpClientFactory` and integrated with `MisterMoret.Results` for robust error handling and status code management.

> [!NOTE]
> This package is currently in **beta** and available via [NuGet.org](https://www.nuget.org/).

## ✨ Features

- **Named API Clients**: Easily register and use multiple API clients via `IApiClientFactory`.
- **Typed Responses**: Automatic JSON (de)serialization into typed objects.
- **Result Pattern Integration**: Returns `HttpResult<T>` instead of throwing for non-success status codes and transport failures. An `HttpRequestException` becomes a failed result with its `StatusCode` when set, otherwise 503 (connection, DNS, premature end of response, unknown) or 502 (other errors such as TLS/certificate or invalid responses), with the fixed message "Failed to reach the server.". An `HttpClient` timeout becomes 408 with "The request timed out.". Cancellation requested through the caller's `CancellationToken` still throws `OperationCanceledException`. When a JSON error body has an `errors` member (an array of strings or the ASP.NET Core `ValidationProblemDetails` form), those errors are surfaced directly; otherwise a generic failure is returned. Results carry the server's status code, including on success (e.g. 201 or 204).
- **Query Parameter Support**: Simplified way to pass query parameters via anonymous objects, classes or key-value pairs, formatted independently of the culture.
- **Cancellation Support**: Every HTTP verb method accepts an optional `CancellationToken` as its last parameter.
- **Authentication Support**: Built-in bearer token injection via `IAccessTokenProvider`, designed for global/machine tokens (e.g. client credentials, API keys). Extensible for per-user scenarios via a custom `IAccessTokenProvider`.
- **Configurable Options**: Control base address, timeout, user-agent and JSON serialization through `ApiClientOptions`.
- **Trimming-Friendly JSON**: Pass a source-generated `JsonSerializerContext` for trimmed or AOT builds such as .NET MAUI Release apps.
- **Dependency Injection Ready**: Seamlessly integrates with `IServiceCollection`.
- **Modern .NET Support**: Targets **.NET 8.0, 9.0, and 10.0**.

## 🚀 Installation

Install the package via the NuGet CLI:

```bash
dotnet add package MisterMoret.Http --version 1.0.0-beta.15
```

## 💡 Usage

### 1. Registration

Register your API client in `Program.cs` or `Startup.cs`:

```csharp
using MisterMoret.Http.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Register a named client
builder.Services.AddApiClient("MyService", options =>
{
    options.BaseAddress = "https://api.example.com/v1/";
    options.Timeout = TimeSpan.FromSeconds(30); // optional, default is 100s
    options.UserAgent = "MyApp/1.0";            // optional
});

// Register a default (unnamed) client
builder.Services.AddApiClient(options =>
{
    options.BaseAddress = "https://api.example.com/v1/";
});
```

### 2. Basic Usage

Inject `IApiClientFactory` and create a client by name:

```csharp
using MisterMoret.Http;

public class MyService
{
    private readonly IApiClientFactory _apiClientFactory;

    public MyService(IApiClientFactory apiClientFactory)
    {
        _apiClientFactory = apiClientFactory;
    }

    public async Task<string?> GetUserName(int userId, CancellationToken cancellationToken = default)
    {
        var client = _apiClientFactory.CreateClient("MyService");

        // Returns an HttpResult<User>
        var result = await client.GetAsync<User>($"users/{userId}", cancellationToken);

        if (result.IsSuccess)
        {
            return result.Value.Name;
        }

        // Handle failure — result.Errors contains messages from the server's error body
        // if it returned a structured HttpResult, or a generic fallback message otherwise.
        return null;
    }
}
```

When using the default client, call `CreateClient()` without arguments:

```csharp
var client = apiClientFactory.CreateClient();
```

### 3. POST/PUT with JSON

Use the two-type-parameter overloads when the server returns a response body you want to deserialize:

```csharp
var newUser = new User { Name = "John Doe" };
HttpResult<User> result = await client.PostAsync<User, User>("users", newUser);

if (result.IsSuccess)
{
    var created = result.Value;
}
```

Use the single-type-parameter overloads when no response body is expected:

```csharp
var updated = new User { Name = "Jane Doe" };

// POST — returns HttpResult (no response body)
HttpResult postResult = await client.PostAsync<User>("users/1/deactivate", updated);

// PUT — returns HttpResult (no response body)
HttpResult putResult = await client.PutAsync<User>("users/1", updated);

if (postResult.IsSuccess)
{
    // Accepted, nothing to deserialize
}
```

### 4. PATCH

Use the two-type-parameter overload when the server returns a response body:

```csharp
var patch = new UserPatch { Name = "Jane Doe" };
HttpResult<User> result = await client.PatchAsync<UserPatch, User>("users/1", patch);

if (result.IsSuccess)
{
    var patched = result.Value;
}
```

Use the single-type-parameter overload when no response body is expected:

```csharp
HttpResult result = await client.PatchAsync<UserPatch>("users/1", patch);

if (result.IsSuccess)
{
    // Accepted, nothing to deserialize
}
```

### 5. POST with Raw Content

Use the `HttpContent` overload to post non-JSON content, such as a multipart form upload:

```csharp
using var stream = File.OpenRead("photo.jpg");
using var multipart = new MultipartFormDataContent();
multipart.Add(new StreamContent(stream), "file", "photo.jpg");

var result = await client.PostAsync<UploadResponse>("users/1/photo", multipart);
```

The part name passed to `Add` (here `"file"`) must match the `IFormFile` parameter name on the receiving server action.

### 6. GET with Query Parameters

Pass an object; its public properties become query parameters (`?Search=Fr%C3%A9d%C3%A9ric&Page=1`):

```csharp
var query = new { Search = "Frédéric", Page = 1 };
var result = await client.GetAsync<List<User>, object>("users", query);
```

- Properties with a `null` value are left out.
- Rename a parameter with `[JsonPropertyName("page_size")]` on the property.
- Values are culture-independent: numbers use the invariant culture (`1.5`, never `1,5`), and `DateTime`, `DateTimeOffset`, `DateOnly` and `TimeOnly` are sent as ISO 8601 (`2026-12-09`, `2026-12-09T10:30:00.0000000Z`).

This overload uses reflection. For full control over names and values, or for trimmed or AOT builds, pass key-value pairs instead. Names and values are sent as given (URL-escaped) and `null` values are left out:

```csharp
var query = new Dictionary<string, string?>
{
    ["search"] = "Frédéric",
    ["page[size]"] = "20"
};
var result = await client.GetAsync<List<User>>("users", query);
```

The parameter type is `IEnumerable<KeyValuePair<string, string?>>`. Passing a `Dictionary<string, string>` works, but with nullable reference types enabled the compiler warns about it (CS8620); declare it as `Dictionary<string, string?>` instead.

### 7. JSON Serialization

By default, request and response bodies use `JsonSerializerDefaults.Web`: camelCase property names, case-insensitive reading and numbers accepted as strings. Set `JsonSerializerOptions` per client to change this. The same options are used for reading and writing.

Match an API's naming without `[JsonPropertyName]` on every DTO:

```csharp
builder.Services.AddApiClient("MyService", options =>
{
    options.BaseAddress = "https://api.example.com/v1/";
    options.JsonSerializerOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };
});
```

For trimmed or AOT builds (for example a .NET MAUI Android Release build), reflection-based serialization can fail because unused DTO members are trimmed away. Use a source-generated context that lists every request and response type:

```csharp
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(User))]
[JsonSerializable(typeof(List<User>))]
[JsonSerializable(typeof(CreateUserRequest))]
internal partial class AppJsonContext : JsonSerializerContext;

builder.Services.AddApiClient("MyService", options =>
{
    options.BaseAddress = "https://api.example.com/v1/";
    options.JsonSerializerOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
    {
        TypeInfoResolver = AppJsonContext.Default
    };
});
```

Error bodies (the `errors` member) are read independently of these options, so they don't need to be in your context.

### 8. Authentication

Pass an authentication scheme when registering a client to enable bearer token injection:

```csharp
builder.Services.AddApiClient("MyService", options =>
{
    options.BaseAddress = "https://api.example.com/v1/";
}, "Bearer");
```

This registers `IAccessTokenProvider` as a singleton service. Inject it wherever you obtain a token and store it for the client:

```csharp
using MisterMoret.Http.Authentication;

public class AuthService
{
    private readonly IAccessTokenProvider _tokenProvider;

    public AuthService(IAccessTokenProvider tokenProvider)
    {
        _tokenProvider = tokenProvider;
    }

    public void StoreToken(string token)
    {
        // For a specific named client
        _tokenProvider.SetAccessToken("MyService", token);

        // Or globally, for clients registered without a name
        _tokenProvider.SetAccessToken(token);
    }

    public void SignOut()
    {
        // Returns true if a token was removed, false if there was none
        _tokenProvider.RemoveAccessToken("MyService");

        // Or the global token
        _tokenProvider.RemoveAccessToken();
    }
}
```

The `AuthenticationHandler` automatically reads the token and attaches it as an `Authorization` header on every outgoing request for that client. When there is no token (never set, or removed), the request is sent without an `Authorization` header.

`SetAccessToken` rejects a `null`, empty or whitespace token with an `ArgumentException`: use `RemoveAccessToken` to clear a token. A `null`, empty or whitespace client name is rejected by every method. For custom providers that return an empty or whitespace token, the handler also sends no `Authorization` header.

#### Built-in `AccessTokenProvider` — intended use cases

The built-in `AccessTokenProvider` stores **one token per named client** (plus one global token for the default client) for the lifetime of the application. This makes it suitable for:

- **Machine-to-machine authentication** — a single shared token for all requests (e.g. client credentials OAuth flow, API key)
- **Desktop / mobile apps** (e.g. MAUI) — one logged-in user for the entire app session
- **Background services / workers** — a service account token set once at startup or refreshed by a background task

#### Per-user scenarios (MVC, Blazor) — use a custom `IAccessTokenProvider`

The built-in implementation is **not suitable** for web apps where each user has their own token. Because it is a singleton with a single token per client, tokens from concurrent requests would overwrite each other, causing users to send each other's tokens.

For per-user scenarios, implement `IAccessTokenProvider` to read the token from the current HTTP context and register it **before** calling `AddApiClient` (so `TryAddSingleton` skips the built-in one):

```csharp
// In MVC — reads the access token stored in the authentication cookie
public class UserAccessTokenProvider : IAccessTokenProvider
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public UserAccessTokenProvider(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public string? GetAccessToken() =>
        _httpContextAccessor.HttpContext?
            .GetTokenAsync("access_token")
            .GetAwaiter().GetResult();

    public string? GetAccessToken(string clientName) => GetAccessToken();

    public void SetAccessToken(string accessToken) { }
    public void SetAccessToken(string clientName, string accessToken) { }

    // The token lives in the authentication cookie; signing out removes it there.
    public bool RemoveAccessToken() => false;
    public bool RemoveAccessToken(string clientName) => false;
}
```

```csharp
// Register before AddApiClient so TryAddSingleton skips the built-in implementation
builder.Services.AddSingleton<IAccessTokenProvider, UserAccessTokenProvider>();
builder.Services.AddApiClient("MyService", options =>
{
    options.BaseAddress = "https://api.example.com/v1/";
}, "Bearer");
```

> [!NOTE]
> In **Blazor Server**, `IHttpContextAccessor` is unreliable inside components after the initial HTTP handshake (the connection switches to SignalR). Capture the token during the initial request and store it in a scoped service instead.
>
> In **Blazor WebAssembly**, there is no server-side HTTP context. Tokens are managed in the browser and typically obtained via `IAccessTokenProvider` from `Microsoft.AspNetCore.Components.WebAssembly.Authentication`, which you can wrap.

## ⚖️ License

This project is licensed under the **MIT License** - see the [LICENSE](../../LICENSE) file for details.

## 👤 Author

**Frédéric Goetinck-Moret**
- [NuGet Profile](https://www.nuget.org/profiles/fgoetinck)
- [GitHub Profile](https://github.com/fgoetinck)
