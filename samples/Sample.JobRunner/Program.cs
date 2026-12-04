using Jobbr.Runtime;
using Jobbr.Runtime.ForkedExecution;
using Microsoft.Extensions.Logging;
using Sample.Jobbr.Server;

namespace Sample.JobRunner
{
    /// <summary>
    /// Program.
    /// </summary>
    public class Program
    {
        /// <summary>
        /// Main entry point.
        /// </summary>
        /// <param name="args">Execution arguments.</param>
        public static void Main(string[] args)
        {
            // The server reads standard output for progress messages, so log to standard error
            using var loggerFactory = LoggerFactory.Create(builder => builder
                .AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace));

            var runtime = new ForkedRuntime(loggerFactory, new RuntimeConfiguration { JobTypeSearchAssemblies = new[] { typeof(MinutelyJob).Assembly } });

            // Pass the arguments of the forked execution to the runtime
            runtime.Run(args);
        }
    }
}
