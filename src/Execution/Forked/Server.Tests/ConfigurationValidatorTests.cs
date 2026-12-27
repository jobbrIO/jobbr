using System;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Jobbr.Server.ForkedExecution.Tests
{
    [TestClass]
    public class ConfigurationValidatorTests
    {
        private readonly ConfigurationValidator _workingConfigurationValidator;
        private readonly ForkedExecutionConfiguration _workingConfiguration;

        public ConfigurationValidatorTests()
        {
            var loggerFactory = new LoggerFactory();
            _workingConfigurationValidator = new ConfigurationValidator(loggerFactory);
            _workingConfiguration = GetWorkingConfiguration();
        }

        [TestMethod]
        public void WorkingConfiguration_Validated_IsFine()
        {
            // Arrange
            // Act
            var validationResult = _workingConfigurationValidator.Validate(_workingConfiguration);

            // Assert
            Assert.IsTrue(validationResult);
        }

        [TestMethod]
        public void RunnerExecutable_IsNull_ValidationThrowsException()
        {
            // Arrange
            // Act
            _workingConfiguration.JobRunnerExecutable = null;

            // Assert
            Assert.Throws<ArgumentException>(() => _workingConfigurationValidator.Validate(_workingConfiguration));
        }

        [TestMethod]
        public void RunnerExecutable_Empty_ValidationThrowsException()
        {
            // Arrange
            // Act
            _workingConfiguration.JobRunnerExecutable = string.Empty;

            // Assert
            Assert.Throws<ArgumentException>(() => _workingConfigurationValidator.Validate(_workingConfiguration));
        }

        [TestMethod]
        public void RunnerExecutable_IsInvalidPath_ValidationThrowsException()
        {
            // Arrange
            // Act
            _workingConfiguration.JobRunnerExecutable = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "bla", "blupp.exe");

            // Assert
            Assert.Throws<ArgumentException>(() => _workingConfigurationValidator.Validate(_workingConfiguration));
        }

        [TestMethod]
        public void JobRunDirectory_IsNull_ValidationThrowsException()
        {
            // Arrange
            // Act
            _workingConfiguration.JobRunDirectory = null;

            // Assert
            Assert.Throws<ArgumentException>(() => _workingConfigurationValidator.Validate(_workingConfiguration));
        }

        [TestMethod]
        public void JobRunDirectory_Empty_ValidationThrowsException()
        {
            // Arrange
            // Act
            _workingConfiguration.JobRunDirectory = string.Empty;

            // Assert
            Assert.Throws<ArgumentException>(() => _workingConfigurationValidator.Validate(_workingConfiguration));
        }

        [TestMethod]
        public void JobRunDirectory_IsInvalidPath_ValidationThrowsException()
        {
            // Arrange
            var file = Path.GetTempFileName();

            try
            {
                // Act
                // A directory below a file can't be created on any OS
                _workingConfiguration.JobRunDirectory = Path.Combine(file, "bla");

                // Assert
                Assert.Throws<ArgumentException>(() => _workingConfigurationValidator.Validate(_workingConfiguration));
            }
            finally
            {
                File.Delete(file);
            }
        }

        [TestMethod]
        public void JobRunDirectory_DoesNotExist_DirectoryIsCreated()
        {
            // Arrange
            var parentDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            var jobRunDirectory = Path.Combine(parentDirectory, "runs");
            _workingConfiguration.JobRunDirectory = jobRunDirectory;

            try
            {
                // Act
                var validationResult = _workingConfigurationValidator.Validate(_workingConfiguration);

                // Assert
                Assert.IsTrue(validationResult);
                Assert.IsTrue(Directory.Exists(jobRunDirectory));
            }
            finally
            {
                if (Directory.Exists(parentDirectory))
                {
                    Directory.Delete(parentDirectory, true);
                }
            }
        }

        [TestMethod]
        public void JobRunDirectory_DoesNotExistAndRunnerExecutableIsMissing_DirectoryIsNotCreated()
        {
            // Arrange
            var jobRunDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            _workingConfiguration.JobRunDirectory = jobRunDirectory;
            _workingConfiguration.JobRunnerExecutable = null;

            // Act
            Assert.Throws<ArgumentException>(() => _workingConfigurationValidator.Validate(_workingConfiguration));

            // Assert
            Assert.IsFalse(Directory.Exists(jobRunDirectory));
        }

        private static ForkedExecutionConfiguration GetWorkingConfiguration()
        {
            return new ForkedExecutionConfiguration
            {
                JobRunnerExecutable = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "cmd.exe") : "/bin/sh",
                BackendAddress = "http://localhost:1234",
                JobRunDirectory = Directory.GetCurrentDirectory(),
                MaxConcurrentProcesses = 4
            };
        }
    }
}
