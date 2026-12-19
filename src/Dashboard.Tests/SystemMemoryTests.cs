using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;

namespace Jobbr.Dashboard.Tests
{
    [TestClass]
    public class SystemMemoryTests
    {
        private const string MemInfo =
            "MemTotal:       16314276 kB\n" +
            "MemFree:         1234567 kB\n" +
            "MemAvailable:    8157138 kB\n" +
            "Buffers:          345678 kB\n" +
            "Cached:          4567890 kB\n" +
            "HugePages_Total:       0\n" +
            "Hugepagesize:       2048 kB\n";

        [TestMethod]
        public void TryParseMemInfo_ValidContent_ReturnsTotalAndAvailableBytes()
        {
            // Act
            var success = SystemMemory.TryParseMemInfo(MemInfo, out var totalBytes, out var availableBytes);

            // Assert
            success.ShouldBeTrue();
            totalBytes.ShouldBe(16314276UL * 1024);
            availableBytes.ShouldBe(8157138UL * 1024);
        }

        [TestMethod]
        public void TryParseMemInfo_WindowsLineEndings_ReturnsTotalAndAvailableBytes()
        {
            // Act
            var success = SystemMemory.TryParseMemInfo(MemInfo.Replace("\n", "\r\n"), out var totalBytes, out var availableBytes);

            // Assert
            success.ShouldBeTrue();
            totalBytes.ShouldBe(16314276UL * 1024);
            availableBytes.ShouldBe(8157138UL * 1024);
        }

        [TestMethod]
        public void TryParseMemInfo_NoMemAvailable_ReturnsFalse()
        {
            // Arrange
            var content = "MemTotal:       16314276 kB\nMemFree:         1234567 kB\n";

            // Act
            var success = SystemMemory.TryParseMemInfo(content, out _, out _);

            // Assert
            success.ShouldBeFalse();
        }

        [TestMethod]
        public void TryParseMemInfo_InvalidContent_ReturnsFalse()
        {
            // Act
            var success = SystemMemory.TryParseMemInfo("MemTotal: lots\nMemAvailable: some\n", out _, out _);

            // Assert
            success.ShouldBeFalse();
        }

        [TestMethod]
        public void TryParseMemInfo_NoContent_ReturnsFalse()
        {
            // Act
            var success = SystemMemory.TryParseMemInfo(null, out _, out _);

            // Assert
            success.ShouldBeFalse();
        }

        [TestMethod]
        public void Get_CurrentPlatform_ReturnsPlausibleValues()
        {
            // Act
            var (total, available) = SystemMemory.Get();

            // Assert
            total.ShouldBeGreaterThan(0);
            available.ShouldBeInRange(0, total);
        }
    }
}
