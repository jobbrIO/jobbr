using System;
using System.Globalization;
using System.IO;

namespace Jobbr.Dashboard;

/// <summary>
/// Reads the total and available physical memory of the system.
/// </summary>
internal static class SystemMemory
{
    private const string MemInfoPath = "/proc/meminfo";
    private const double BytesPerMegabyte = 1024 * 1024;

    /// <summary>
    /// Gets the total and available physical memory in megabytes.
    /// </summary>
    /// <returns>The total and available memory.</returns>
    public static (double TotalMegabytes, double AvailableMegabytes) Get()
    {
        if (OperatingSystem.IsWindows())
        {
            var status = new MemoryStatusEx();

            if (NativeMethods.GlobalMemoryStatusEx(status))
            {
                return (status.ullTotalPhys / BytesPerMegabyte, status.ullAvailPhys / BytesPerMegabyte);
            }
        }
        else if (OperatingSystem.IsLinux() && TryParseMemInfo(ReadMemInfo(), out var totalBytes, out var availableBytes))
        {
            return (totalBytes / BytesPerMegabyte, availableBytes / BytesPerMegabyte);
        }

        // The GC only knows the memory load of its last collection, so this is an estimate
        var gcInfo = GC.GetGCMemoryInfo();
        var available = Math.Max(0, gcInfo.TotalAvailableMemoryBytes - gcInfo.MemoryLoadBytes);

        return (gcInfo.TotalAvailableMemoryBytes / BytesPerMegabyte, available / BytesPerMegabyte);
    }

    /// <summary>
    /// Parses MemTotal and MemAvailable from the content of /proc/meminfo.
    /// </summary>
    /// <param name="content">Content of /proc/meminfo.</param>
    /// <param name="totalBytes">Total memory in bytes.</param>
    /// <param name="availableBytes">Available memory in bytes.</param>
    /// <returns>If both values were found.</returns>
    internal static bool TryParseMemInfo(string content, out ulong totalBytes, out ulong availableBytes)
    {
        ulong? total = null;
        ulong? available = null;

        foreach (var line in (content ?? string.Empty).Split('\n'))
        {
            var parts = line.Split(new[] { ':', ' ', '\t', '\r' }, StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length < 2 || !ulong.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var value))
            {
                continue;
            }

            var bytes = parts.Length > 2 && parts[2] == "kB" ? value * 1024 : value;

            switch (parts[0])
            {
                case "MemTotal":
                    total = bytes;
                    break;
                case "MemAvailable":
                    available = bytes;
                    break;
            }
        }

        totalBytes = total ?? 0;
        availableBytes = available ?? 0;

        return total.HasValue && available.HasValue;
    }

    private static string ReadMemInfo()
    {
        try
        {
            return File.ReadAllText(MemInfoPath);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
