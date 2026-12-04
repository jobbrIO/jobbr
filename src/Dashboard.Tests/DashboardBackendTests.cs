using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Jobbr.Server.WebAPI;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using Container = SimpleInjector.Container;

namespace Jobbr.Dashboard.Tests
{
    [TestClass]
    public class DashboardBackendTests
    {
        private Container _serviceContainer;

        [TestInitialize]
        public void Startup()
        {
            _serviceContainer = new Container();
            _serviceContainer.Register<JobbrWebApiConfiguration>();
            _serviceContainer.Register<DashboardConfiguration>();
        }

        [TestMethod]
        public async Task DashboardBackend_Start_ConfigUrlIsAvailable()
        {
            // Arrange
            var config = new DashboardConfiguration
            {
                BackendAddress = $"http://localhost:{TcpPortHelper.NextFreeTcpPort()}"
            };

            var host = new DashboardBackend(new NullLoggerFactory(), _serviceContainer, config);
            host.Start();

            // Act
            var response = await new HttpClient().GetAsync(config.BackendAddress + "/config");

            // Assert
            response.IsSuccessStatusCode.ShouldBeTrue();
        }

        [TestMethod]
        public async Task DashboardBackend_ParallelAssetRequests_AllReturnCompleteContent()
        {
            // Arrange
            var config = new DashboardConfiguration
            {
                BackendAddress = $"http://localhost:{TcpPortHelper.NextFreeTcpPort()}"
            };

            using var host = new DashboardBackend(new NullLoggerFactory(), _serviceContainer, config);
            host.Start();

            using var client = new HttpClient();
            var index = await client.GetStringAsync(config.BackendAddress + "/");
            var assets = Regex.Matches(index, "(?:src|href)=\"/?(assets/[^\"]+)\"")
                .Select(m => m.Groups[1].Value)
                .ToList();

            assets.ShouldNotBeEmpty();

            var expectedLengths = new Dictionary<string, int>();

            foreach (var asset in assets)
            {
                expectedLengths[asset] = (await client.GetByteArrayAsync($"{config.BackendAddress}/{asset}")).Length;
            }

            // Act
            var requests = Enumerable.Range(0, 20)
                .SelectMany(_ => assets)
                .Select(async asset =>
                {
                    using var response = await client.GetAsync($"{config.BackendAddress}/{asset}");
                    return (Asset: asset, response.StatusCode, Length: (await response.Content.ReadAsByteArrayAsync()).Length);
                });

            var results = await Task.WhenAll(requests);

            // Assert
            foreach (var result in results)
            {
                result.StatusCode.ShouldBe(HttpStatusCode.OK, result.Asset);
                result.Length.ShouldBe(expectedLengths[result.Asset], result.Asset);
            }
        }

        [TestMethod]
        public async Task DashboardBackend_UnknownRoute_ServesIndexHtml()
        {
            // Arrange
            var config = new DashboardConfiguration
            {
                BackendAddress = $"http://localhost:{TcpPortHelper.NextFreeTcpPort()}"
            };

            using var host = new DashboardBackend(new NullLoggerFactory(), _serviceContainer, config);
            host.Start();

            using var client = new HttpClient();

            // Act
            var index = await client.GetStringAsync(config.BackendAddress + "/");
            var route = await client.GetStringAsync(config.BackendAddress + "/jobs/1");

            // Assert
            index.ShouldContain("<div id=\"root\">");
            route.ShouldBe(index);
        }

        [TestMethod]
        public async Task DashboardBackend_AfterStop_IsNotAvailable()
        {
            // Arrange
            var config = new DashboardConfiguration
            {
                BackendAddress = $"http://localhost:{TcpPortHelper.NextFreeTcpPort()}"
            };

            var host = new DashboardBackend(new NullLoggerFactory(), _serviceContainer, config);

            host.Start();
            host.Stop();

            // Act
            // Assert
            var ex = await Should.ThrowAsync<Exception>(() => new HttpClient().GetAsync(config.BackendAddress + "/config"));
            ex.InnerException.ShouldBeOfType<SocketException>();
        }

        [TestMethod]
        public void DashboardBackend_StartedTwice_RaisesException()
        {
            // Arrange
            var config = new DashboardConfiguration
            {
                BackendAddress = $"http://localhost:{TcpPortHelper.NextFreeTcpPort()}"
            };

            var host = new DashboardBackend(new NullLoggerFactory(), _serviceContainer, config);

            // Act
            // Assert
            host.Start();

            Assert.Throws<InvalidOperationException>(() => host.Start());
        }

        [TestMethod]
        public async Task DashboardBackend_AfterDisposal_IsNotAvailable()
        {
            // Arrange
            var config = new DashboardConfiguration
            {
                BackendAddress = $"http://localhost:{TcpPortHelper.NextFreeTcpPort()}"
            };

            var host = new DashboardBackend(new NullLoggerFactory(), _serviceContainer, config);

            host.Start();
            host.Dispose();

            // On Linux the disposal seems to take a bit longer
            await Task.Delay(TimeSpan.FromMilliseconds(200));

            var ex = await Should.ThrowAsync<Exception>(() => new HttpClient().GetAsync(config.BackendAddress + "/config"));
            ex.InnerException.ShouldBeOfType<SocketException>();
        }
    }
}
