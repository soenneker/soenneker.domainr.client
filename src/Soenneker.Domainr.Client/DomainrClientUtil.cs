using Microsoft.Extensions.Configuration;
using Soenneker.Domainr.Client.Abstract;
using Soenneker.Utils.HttpClientCache.Abstract;
using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Soenneker.Dtos.HttpClientOptions;
using Soenneker.Extensions.Configuration;

namespace Soenneker.Domainr.Client;

/// <inheritdoc cref="IDomainrClientUtil" />
public sealed class DomainrClientUtil : IDomainrClientUtil
{
    private readonly IHttpClientCache _httpClientCache;
    private readonly string _host;
    private readonly string _apiKey;

    private readonly string _clientId = Guid.NewGuid().ToString("N");

    public DomainrClientUtil(IHttpClientCache httpClientCache, IConfiguration configuration)
    {
        _httpClientCache = httpClientCache;
        _host = configuration.GetStringStrict("Domainr:Host");
        _apiKey = configuration.GetStringStrict("Domainr:ApiKey");
    }

    public ValueTask<HttpClient> Get(CancellationToken cancellationToken = default)
    {
        // No closure: state passed explicitly + static lambda
        return _httpClientCache.Get(_clientId, this, static provider => new HttpClientOptions
        {
            BaseAddress = new Uri("https://" + provider._host + "/v2/"),
            AllowAutoRedirect = false,
            DefaultRequestHeaders = new System.Collections.Generic.Dictionary<string, string>
            {
                { "x-rapidapi-key", provider._apiKey },
                { "x-rapidapi-host", provider._host }
            }
        }, cancellationToken);
    }

    /// <summary>
    /// Releases resources used by the current instance.
    /// </summary>
    public void Dispose()
    {
        _httpClientCache.RemoveSync(_clientId);
    }

    /// <summary>
    /// Asynchronously releases resources used by the current instance.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public ValueTask DisposeAsync()
    {
        return _httpClientCache.Remove(_clientId);
    }
}
