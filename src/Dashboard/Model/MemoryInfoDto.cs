namespace Jobbr.Dashboard.Model
{
    /// <summary>
    /// Memory usage data transfer object.
    /// </summary>
    public class MemoryInfoDto
    {
        /// <summary>
        /// Total physical memory in megabytes.
        /// </summary>
        public double TotalPhysicalMemory { get; set; }

        /// <summary>
        /// Free memory in megabytes.
        /// </summary>
        public double FreeMemory { get; set; }
    }
}
