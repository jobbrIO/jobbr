# Jobbr

Jobbr is a .NET job server. It is designed to reduce artificial complexity when a job server is needed in a project.
Jobbr tries to get out of your way as much as possible so that you can focus on business logic.
Job implementations have no dependency to Jobbr which makes it easy to integrate Jobbr in any .NET project.

> [!IMPORTANT]
> This mono-repo continues the development of Jobbr while drastically reducing the overhead in development.
> All other Jobbr repositories have been merged into this repository and are now obsolete.

## Main Features

- Isolation of Jobs on process-level
- REST API to manage and trigger Jobs and watch the execution state
- Provides a typed client to consume the REST API
- Persists created files from running jobs in an artefact store.
- Supports CRON expressions for recurring triggers
- Embeddable in your own C# application (JobServer and Runner)
- Easily testable
- IOC for your jobs
- Extendable (jobstorage providers, artefact storage providers, execution etc)
- Progress tracking via stdout (`Console.WriteLine()`)

## QuickStart

The best way to get started is to check out the [demo repo](https://github.com/jobbrIO/demo) to see a running example of Jobbr.

## Implementing a job

Good news!
All your C#-Code is compatible with jobbr as long as the CLR-type can be instantiated and has at least a public `Run()`- Method.

```c#
public class SampleJob
{
    public void Run()
    {
        const int iterations = 15;

        for (var i = 0; i < iterations; i++)
        {
            Thread.Sleep(500);

            Console.WriteLine("##jobbr[progress percent='{0:0.00}']", (double)(i + 1) / iterations * 100); // optional: report progress
        }
    }
}
```

## Configuring job with triggers

To define jobs use the `AddJobs` extension method:

```c#
jobbrBuilder.AddJobs(loggerFactory, repo =>
{
    // define one job with two triggers
    repo.Define("SampleJob", "Quickstart.SampleJob")
        .WithTrigger(DateTime.UtcNow.AddHours(2)) /* run once in two hours */
        .WithTrigger("* * * * *"); /* run every minute */
});
```

## Logging

Jobbr logs through `Microsoft.Extensions.Logging` and doesn't ship a logging provider.
Create an `ILoggerFactory` with the provider of your choice and pass it to the `JobbrBuilder`.
The builder registers the factory in its container, so the storage, execution, WebAPI and dashboard components log through it as well.
`AddJobs` takes the same factory as its first argument.

The following example logs to the console and to a daily log file with Serilog.
It uses the packages `Serilog.Extensions.Logging`, `Serilog.Sinks.Console` and `Serilog.Sinks.File`.

```c#
using Jobbr.Server.Builder;
using Jobbr.Server.JobRegistry;
using Microsoft.Extensions.Logging;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .WriteTo.File("logs/jobbr-.log", rollingInterval: RollingInterval.Day)
    .CreateLogger();

// dispose: true flushes and closes Log.Logger when the factory gets disposed
using var loggerFactory = LoggerFactory.Create(builder => builder.AddSerilog(dispose: true));

var jobbrBuilder = new JobbrBuilder(loggerFactory);
jobbrBuilder.AddJobs(loggerFactory, repo =>
{
    repo.Define("SampleJob", "Quickstart.SampleJob")
        .WithTrigger("* * * * *");
});

// Add the execution, storage and other components here

using var server = jobbrBuilder.Create();
server.Start();

Console.ReadLine();
```

Other providers work the same way: add the package and call its extension method on the `ILoggingBuilder`:

- NLog: `NLog.Extensions.Logging` with `builder.AddNLog()`, configured in `nlog.config`
- log4net: `Microsoft.Extensions.Logging.Log4Net.AspNetCore` with `builder.AddLog4Net()`, configured in `log4net.config`
- Console: `Microsoft.Extensions.Logging.Console` with `builder.AddConsole()`

If you host Jobbr in a .NET Generic Host or an ASP.NET Core app, configure the logging there and pass the host's factory instead, see [`Sample.Jobbr.Server`](samples/Sample.Jobbr.Server/Program.cs):

```c#
var loggerFactory = app.Services.GetRequiredService<ILoggerFactory>();
```

### Runner

The forked runner is a separate process and needs its own logger factory, which you pass to the `ForkedRuntime`:

```c#
using Jobbr.Runtime;
using Jobbr.Runtime.ForkedExecution;
using Microsoft.Extensions.Logging;
using NLog.Extensions.Logging;

public static void Main(string[] args)
{
    using var loggerFactory = LoggerFactory.Create(builder => builder.AddNLog());

    var runtime = new ForkedRuntime(loggerFactory, new RuntimeConfiguration { JobTypeSearchAssemblies = new[] { typeof(SampleJob).Assembly } });
    runtime.Run(args);
}
```

Keep in mind:

- The server reads the runner's standard output to pick up progress messages and drops everything else, so log to a file or to standard error.
  With the console provider, `builder.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace)` writes everything to standard error, see [`Sample.JobRunner`](samples/Sample.JobRunner/Program.cs).
- The runner starts in the working directory of its job run (`<JobRunDirectory>/jobbr-<id>/work`) and uploads every file in it as an artefact once the job is done.
  As such, write log files to an absolute path, or to a subdirectory to get a separate log file for each run.

# License

This software is licenced under GPLv3, see the [LICENSE](LICENSE) file for more details.

## Credits

This application was built by the following awesome developers:

- [Michael Schnyder](https://github.com/michaelschnyder)
- [Oliver Zürcher](https://github.com/olibanjoli)
- [Peter Gfader](https://twitter.com/peitor)
- [Mark Odermatt](https://github.com/mo85)
- [Steven Giesel](https://github.com/linkdotnet)
- [David Fiebig](https://github.com/david-fiebig)
- [Martin Bundschuh](https://github.com/chuma2150)
- [Lukas Dürrenberger](https://github.com/eXpl0it3r)
- [Roope Kivioja](https://github.com/RKivioja)
- [Maria Huminiuc](https://github.com/mara-huminiuc)
