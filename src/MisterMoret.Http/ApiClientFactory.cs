using System.Net.Http;
using System.Text.Json;
using Microsoft.Extensions.Options;
using MisterMoret.Http.Configuration;

namespace MisterMoret.Http;

/// <summary>
/// Creates <see cref="IApiClient"/> instances by resolving named <see cref="HttpClient"/> instances from the
/// underlying <see cref="IHttpClientFactory"/>.
/// </summary>
public class ApiClientFactory : IApiClientFactory
{
    private static readonly JsonSerializerOptions DefaultJsonSerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IOptionsMonitor<ApiClientOptions> _optionsMonitor;

    /// <summary>
    /// Initializes a new instance of <see cref="ApiClientFactory"/> with the supplied HTTP client factory and
    /// client options.
    /// </summary>
    /// <param name="httpClientFactory">
    /// The factory used to create <see cref="HttpClient"/> instances by name. Must not be <see langword="null"/>.
    /// </param>
    /// <param name="optionsMonitor">
    /// The monitor that supplies the <see cref="ApiClientOptions"/> registered for each client. Must not be
    /// <see langword="null"/>.
    /// </param>
    public ApiClientFactory(IHttpClientFactory httpClientFactory, IOptionsMonitor<ApiClientOptions> optionsMonitor)
    {
        _httpClientFactory = httpClientFactory;
        _optionsMonitor = optionsMonitor;
    }

    /// <inheritdoc/>
    public IApiClient CreateClient(string name)
    {
        HttpClient httpClient = _httpClientFactory.CreateClient(name);
        return new ApiClient(httpClient, GetOptions(name).JsonSerializerOptions ?? DefaultJsonSerializerOptions);
    }

    /// <inheritdoc/>
    public IApiClient CreateClient() => CreateClient(ApiClientNames.Default);

    // The unnamed AddApiClient overload stores its options under Options.DefaultName, not ApiClientNames.Default.
    private ApiClientOptions GetOptions(string name) =>
        _optionsMonitor.Get(name == ApiClientNames.Default ? Options.DefaultName : name);
}
