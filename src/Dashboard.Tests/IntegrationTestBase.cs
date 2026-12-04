using Jobbr.Server;
using Jobbr.Server.Builder;
using Jobbr.Server.WebAPI;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Jobbr.Dashboard.Tests;

public class IntegrationTestBase
{
    public string WebApiAddress { get; private set; }

    public string BackendAddress { get; private set; }

    protected JobbrServer CreateTestJobServer()
    {
        WebApiAddress = $"http://localhost:{TcpPortHelper.NextFreeTcpPort()}";
        BackendAddress = $"http://localhost:{TcpPortHelper.NextFreeTcpPort()}";

        var builder = new JobbrBuilder(new NullLoggerFactory());

        builder.AddWebApi(conf => conf.BackendAddress = WebApiAddress);
        builder.AddDashboard(conf => conf.BackendAddress = BackendAddress);

        var server = builder.Create();

        Assert.IsTrue(server.Start(waitForStartupTimeout: 30000), "Jobbr didn't start within 30s");

        return server;
    }
}