using System;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Jobbr.Server.WebAPI;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using Container = SimpleInjector.Container;

namespace Jobbr.Dashboard.Tests
{
    [TestClass]
    public class DashboardResponseTests
    {
        private DashboardBackend _host;
        private HttpClient _client;

        [TestInitialize]
        public void Startup()
        {
            var config = new DashboardConfiguration
            {
                BackendAddress = $"http://localhost:{TcpPortHelper.NextFreeTcpPort()}",
                SoftDeleteJobRunOnRetry = true
            };

            var serviceContainer = new Container();
            serviceContainer.RegisterInstance(new JobbrWebApiConfiguration { BackendAddress = "http://localhost:1234/api" });
            serviceContainer.RegisterInstance(config);

            _host = new DashboardBackend(new NullLoggerFactory(), serviceContainer, config);
            _host.Start();

            _client = new HttpClient { BaseAddress = new Uri(config.BackendAddress) };
        }

        [TestCleanup]
        public void Cleanup()
        {
            _client?.Dispose();
            _host?.Dispose();
        }

        [TestMethod]
        public async Task Config_Get_ReturnsApiAndSoftDeleteSetting()
        {
            // Act
            var json = await _client.GetStringAsync("/config");

            // Assert
            json.ShouldBe("{\"api\":\"http://localhost:1234/api\",\"softDeleteJobRunOnRetry\":true}");
        }

        [TestMethod]
        public async Task Cron_ValidExpression_ReturnsParseSuccess()
        {
            // Act
            var json = await _client.GetStringAsync("/cron/?cron=" + Uri.EscapeDataString("*/5 * * * *"));

            // Assert
            json.ShouldBe("{\"parseSuccess\":true}");
        }

        [TestMethod]
        public async Task Cron_InvalidExpression_ReturnsNoParseSuccess()
        {
            // Act
            var json = await _client.GetStringAsync("/cron/?cron=invalid");

            // Assert
            json.ShouldBe("{\"parseSuccess\":false}");
        }

        [TestMethod]
        [OSCondition(OperatingSystems.Windows)]
        public async Task SystemMemory_Get_ReturnsTotalAndFreeMemory()
        {
            // Act
            var json = await _client.GetStringAsync("/system/memory");

            // Assert
            using var document = JsonDocument.Parse(json);
            var properties = document.RootElement.EnumerateObject().ToList();

            properties.Select(p => p.Name).ShouldBe(new[] { "totalPhysicalMemory", "freeMemory" });
            properties.ShouldAllBe(p => p.Value.ValueKind == JsonValueKind.Number);
        }
    }
}
