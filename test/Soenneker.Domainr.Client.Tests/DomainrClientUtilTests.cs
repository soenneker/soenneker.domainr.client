using Soenneker.Utils.HttpClientCache;
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Soenneker.Domainr.Client.Abstract;
using Soenneker.Tests.HostedUnit;

namespace Soenneker.Domainr.Client.Tests;

[ClassDataSource<Host>(Shared = SharedType.PerTestSession)]
public class DomainrClientUtilTests : HostedUnitTest
{
    private readonly IDomainrClientUtil _util;

    public DomainrClientUtilTests(Host host) : base(host)
    {
        _util = Resolve<IDomainrClientUtil>(true);
    }

    [Test]
    public async Task ConcurrentFirstCallsShareOneClient(CancellationToken cancellationToken)
    {
        using var cache = new HttpClientCache();
        IConfiguration config = new ConfigurationBuilder().AddInMemoryCollection().Build();
        config["Domainr:Host"] = "example.invalid";
        config["Domainr:ApiKey"] = "test-key";
        await using var provider = new DomainrClientUtil(cache, config);
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<System.Net.Http.HttpClient> GetClient()
        {
            await start.Task;
            return await provider.Get(cancellationToken);
        }

        var calls = new Task<System.Net.Http.HttpClient>[16];
        for (int i = 0; i < calls.Length; i++)
            calls[i] = GetClient();

        start.SetResult();
        var clients = await Task.WhenAll(calls);
        foreach (var client in clients)
        {
            if (!ReferenceEquals(clients[0], client))
                throw new InvalidOperationException("Concurrent callers received different clients.");
        }
    }

    [Test]
    public void Default()
    {

    }

    [Test]
    public async System.Threading.Tasks.ValueTask Providers_do_not_share_hosts_or_credentials(System.Threading.CancellationToken cancellationToken)
    {
        using var cache = new Soenneker.Utils.HttpClientCache.HttpClientCache();
        var config = new Microsoft.Extensions.Configuration.ConfigurationManager();
        config["Domainr:Host"] = "one.invalid";
        config["Domainr:ApiKey"] = "first";
        using var first = new DomainrClientUtil(cache, config);
        var original = await first.Get(cancellationToken);

        config["Domainr:Host"] = "two.invalid";
        config["Domainr:ApiKey"] = "second";
        using (var second = new DomainrClientUtil(cache, config))
        {
            var client = await second.Get(cancellationToken);
            if (client.BaseAddress?.Host != "two.invalid" ||
                System.Linq.Enumerable.Single(client.DefaultRequestHeaders.GetValues("x-rapidapi-key")) != "second")
                throw new System.InvalidOperationException("The second provider used the first provider's configuration.");
        }

        if (!ReferenceEquals(original, await first.Get(cancellationToken)) || original.BaseAddress?.Host != "one.invalid")
            throw new System.InvalidOperationException("Disposing a provider evicted an unrelated client.");
    }
}
