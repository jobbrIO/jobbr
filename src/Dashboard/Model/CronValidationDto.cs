namespace Jobbr.Dashboard.Model
{
    /// <summary>
    /// CRON expression validation data transfer object.
    /// </summary>
    public class CronValidationDto
    {
        /// <summary>
        /// If the CRON expression is parseable.
        /// </summary>
        public bool ParseSuccess { get; set; }
    }
}
