using System;
using Jobbr.Server.WebAPI;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Jobbr.WebAPI.Tests
{
    [TestClass]
    public class WebApiConfigurationValidatorTests
    {
        [TestMethod]
        public void Validate_WithoutBackendAddress_FallsBackToLocalhostWithFreePort()
        {
            var validator = new WebApiConfigurationValidator(NullLoggerFactory.Instance);
            var configuration = new JobbrWebApiConfiguration();

            var result = validator.Validate(configuration);

            Assert.IsTrue(result);
            var uri = new Uri(configuration.BackendAddress);
            Assert.AreEqual($"http://localhost:{uri.Port}/", configuration.BackendAddress);
            Assert.IsTrue(uri.Port > 0);
        }

        [TestMethod]
        public void Validate_WithBackendAddress_KeepsBackendAddress()
        {
            var validator = new WebApiConfigurationValidator(NullLoggerFactory.Instance);
            var configuration = new JobbrWebApiConfiguration { BackendAddress = "http://localhost:1234/path" };

            var result = validator.Validate(configuration);

            Assert.IsTrue(result);
            Assert.AreEqual("http://localhost:1234/path", configuration.BackendAddress);
        }
    }
}
