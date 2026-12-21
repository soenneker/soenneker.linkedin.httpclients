using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Soenneker.Dtos.HttpClientOptions;
using Soenneker.Extensions.Configuration;
using Soenneker.LinkedIn.HttpClients.Abstract;
using Soenneker.Utils.HttpClientCache.Abstract;

namespace Soenneker.LinkedIn.HttpClients;

///<inheritdoc cref="ILinkedInOpenApiHttpClient"/>
public sealed class LinkedInOpenApiHttpClient : ILinkedInOpenApiHttpClient
{
    private const string _cacheKeyPrefix = nameof(LinkedInOpenApiHttpClient) + ":";
    private readonly string _httpClientCacheKey = string.Create(_cacheKeyPrefix.Length + 32, Guid.NewGuid(), static (buffer, id) =>
    {
        _cacheKeyPrefix.AsSpan().CopyTo(buffer);
        id.TryFormat(buffer[_cacheKeyPrefix.Length..], out _, "N");
    });

    private readonly IHttpClientCache _httpClientCache;
    private readonly IConfiguration _config;

    private static readonly Uri _prodBaseAddress = new("https://api.linkedin.com/");

    public LinkedInOpenApiHttpClient(IHttpClientCache httpClientCache, IConfiguration config)
    {
        _httpClientCache = httpClientCache;
        _config = config;
    }

    public ValueTask<HttpClient> Get(CancellationToken cancellationToken = default)
    {
        return _httpClientCache.Get(_httpClientCacheKey, _config, static config =>
        {
            string? baseUrl = config["LinkedIn:ClientBaseUrl"];
            var apiKey = config.GetStringStrict("LinkedIn:AccessToken");
            string authHeaderName = config["LinkedIn:AuthHeaderName"] ?? "Authorization";
            string? template = config["LinkedIn:AuthHeaderValueTemplate"];
            string authHeaderValue = template is null ? "Bearer " + apiKey : template.Replace("{token}", apiKey, StringComparison.Ordinal);

            return new HttpClientOptions
            {
                BaseAddress = baseUrl is null ? _prodBaseAddress : new Uri(baseUrl),
                DefaultRequestHeaders = new Dictionary<string, string>
                {
                    {authHeaderName, authHeaderValue},
                }
            };
        }, cancellationToken);
    }

    public void Dispose()
    {
        _httpClientCache.RemoveSync(_httpClientCacheKey);
    }

    public ValueTask DisposeAsync()
    {
        return _httpClientCache.Remove(_httpClientCacheKey);
    }
}
