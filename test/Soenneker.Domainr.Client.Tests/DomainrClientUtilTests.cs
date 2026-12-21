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
