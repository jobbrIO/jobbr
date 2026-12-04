namespace Jobbr.Dashboard.Model
{
    /// <summary>
    /// Dashboard configuration data transfer object.
    /// </summary>
    public class DashboardConfigDto
    {
        /// <summary>
        /// Address of the Jobbr Web API.
        /// </summary>
        public string Api { get; set; }

        /// <summary>
        /// If job run should be soft-deleted on retry.
        /// </summary>
        public bool SoftDeleteJobRunOnRetry { get; set; }
    }
}
