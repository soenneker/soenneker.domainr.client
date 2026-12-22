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

    private string? _clientId;

    public DomainrClientUtil(IHttpClientCache httpClientCache, IConfiguration configuration)
    {
        _httpClientCache = httpClientCache;
        _host = configuration.GetStringStrict("Domainr:Host");
        _apiKey = configuration.GetStringStrict("Domainr:ApiKey");
    }

    public ValueTask<HttpClient> Get(CancellationToken cancellationToken = default)
    {
        // No closure: state passed explicitly + static lambda
        return _httpClientCache.Get(Volatile.Read(ref _clientId) ?? InitializeCacheKey(), this, static provider => new HttpClientOptions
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

    private string InitializeCacheKey()
    {
        Span<byte> bytes = stackalloc byte[16];
        Guid.NewGuid().TryWriteBytes(bytes);
        string key = System.Buffers.Text.Base64Url.EncodeToString(bytes);
        return Interlocked.CompareExchange(ref _clientId, key, null) ?? key;
    }

    public void Dispose()
    {
        if (Volatile.Read(ref _clientId) is { } key)
            _httpClientCache.RemoveSync(key);
    }

    public ValueTask DisposeAsync()
    {
        return Volatile.Read(ref _clientId) is { } key ? _httpClientCache.Remove(key) : default;
    }
}
