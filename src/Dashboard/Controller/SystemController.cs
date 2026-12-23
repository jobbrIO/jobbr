using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using Jobbr.Dashboard.Model;
using Microsoft.AspNetCore.Mvc;

namespace Jobbr.Dashboard.Controller
{
    /// <summary>
    /// System controller.
    /// </summary>
    [ApiController]
    public class SystemController : ControllerBase
    {
        private static readonly Lazy<PerformanceCounter> Cpu = new(() => new PerformanceCounter("Processor", "% Processor Time", "_Total"));

        /// <summary>
        /// Get current CPU load.
        /// </summary>
        /// <returns>Current CPU load as a float, or no content if the performance counters aren't available.</returns>
        [HttpGet("system/cpu")]
        public IActionResult GetCpuLoad()
        {
            if (!OperatingSystem.IsWindows())
            {
                return NoContent();
            }

            try
            {
                return Ok(Cpu.Value.NextValue());
            }
            catch (Exception e) when (e is InvalidOperationException or UnauthorizedAccessException or Win32Exception)
            {
                return NoContent();
            }
        }

        /// <summary>
        /// Get current memory usage.
        /// </summary>
        /// <returns>Total physical memory and free memory.</returns>
        [HttpGet("system/memory")]
        public IActionResult GetMemoryUsage()
        {
            var (totalPhysicalMemory, freeMemory) = SystemMemory.Get();

            return Ok(new MemoryInfoDto
            {
                TotalPhysicalMemory = totalPhysicalMemory,
                FreeMemory = freeMemory
            });
        }

        /// <summary>
        /// Get hard drive usage.
        /// </summary>
        /// <returns>Drive information.</returns>
        [HttpGet("system/disks")]
        public IActionResult GetDiskUsage()
        {
            var driveInfos = new List<DiskInfoDto>();

            foreach (var drive in DriveInfo.GetDrives())
            {
                var dto = new DiskInfoDto
                {
                    Name = drive.Name,
                    FreeSpace = drive.AvailableFreeSpace,
                    FreeSpacePercentage = drive.TotalFreeSpace / (double)drive.TotalSize * 100,
                    TotalSpace = drive.TotalSize,
                    Type = drive.DriveType.ToString()
                };

                driveInfos.Add(dto);
            }

            return Ok(driveInfos);
        }

        /// <summary>
        /// Trigger Signal R test endpoint.
        /// </summary>
        /// <returns>Empty Ok.</returns>
        [HttpGet("signalr/trigger")]
        public IActionResult TriggerSignalR()
        {
            return Ok();
        }
    }
}
