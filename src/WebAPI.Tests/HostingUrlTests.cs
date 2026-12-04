using System;
using System.Net;
using System.Net.Http;
using Jobbr.Client;
using Jobbr.Server.Builder;
using Jobbr.Server.WebAPI;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Jobbr.WebAPI.Tests
{
    [TestClass]
    public class HostingUrlTests : IntegrationTestBase
    {
        [TestMethod]
        public void ServerWithRootedHostPlain_AccessHostRootPlain_NoError()
        {
            var host = $"http://localhost:{NextFreeTcpPort()}";

            GivenRunningServerWithWebApi(host);
            var client = new JobbrClient(host);

            Assert.IsTrue(client.IsAvailable());
        }

        [TestMethod]
        public void ServerWithRootedHostPlain_AccessHostRootDash_NoError()
        {
            var host = $"http://localhost:{NextFreeTcpPort()}";

            GivenRunningServerWithWebApi(host);
            var client = new JobbrClient(host + "/");

            Assert.IsTrue(client.IsAvailable());
        }

        [TestMethod]
        public void ServerWithRootedHostDash_AccessHostRootPlain_NoError()
        {
            var host = $"http://localhost:{NextFreeTcpPort()}";

            GivenRunningServerWithWebApi(host + "/");
            var client = new JobbrClient(host);

            Assert.IsTrue(client.IsAvailable());
        }

        [TestMethod]
        public void ServerWithRootedHostDash_AccessHostRootDash_NoError()
        {
            var host = $"http://localhost:{NextFreeTcpPort()}";

            GivenRunningServerWithWebApi(host + "/");
            var client = new JobbrClient(host + "/");

            Assert.IsTrue(client.IsAvailable());
        }

        [TestMethod]
        public void ServerWithHostPathPlain_AccessHostPathPlain_NoError()
        {
            var host = $"http://localhost:{NextFreeTcpPort()}";

            GivenRunningServerWithWebApi(host + "/path");
            var client = new JobbrClient(host + "/path");

            Assert.IsTrue(client.IsAvailable());
        }

        [TestMethod]
        public void ServerWithHostPathPlain_AccessHostPathDash_NoError()
        {
            var host = $"http://localhost:{NextFreeTcpPort()}";

            GivenRunningServerWithWebApi(host + "/path");
            var client = new JobbrClient(host + "/path/");

            Assert.IsTrue(client.IsAvailable());
        }

        [TestMethod]
        public void ServerWithHostPathDash_AccessHostPathPlain_NoError()
        {
            var host = $"http://localhost:{NextFreeTcpPort()}";

            GivenRunningServerWithWebApi(host + "/path/");
            var client = new JobbrClient(host + "/path");

            Assert.IsTrue(client.IsAvailable());
        }

        [TestMethod]
        public void ServerWithHostPathDash_AccessHostRootDash_NoError()
        {
            var host = $"http://localhost:{NextFreeTcpPort()}";

            GivenRunningServerWithWebApi(host + "/path/");
            var client = new JobbrClient(host + "/path");

            Assert.IsTrue(client.IsAvailable());
        }

        [TestMethod]
        public void ServerAddressWithoutScheme_ShouldThrowException()
        {
            var host = $"localhost:{NextFreeTcpPort()}";

            Assert.Throws<FormatException>(() => GivenRunningServerWithWebApi(host + "/path/"));
        }

        [TestMethod]
        public void ServerWithoutBackendAddress_AccessStatusOnRandomPort_NoError()
        {
            JobbrWebApiConfiguration configuration = null;
            var builder = new JobbrBuilder(NullLoggerFactory.Instance);
            builder.AddWebApi(conf => configuration = conf);

            using var server = builder.Create();
            Assert.IsTrue(server.Start(waitForStartupTimeout: 30000), "Jobbr didn't start within 30s");

            StringAssert.StartsWith(configuration.BackendAddress, "http://localhost:");

            using var httpClient = new HttpClient();
            var response = httpClient.GetAsync(configuration.BackendAddress + "status").Result;

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        }
    }
}
