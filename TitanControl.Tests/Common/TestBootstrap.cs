using Microsoft.Extensions.Configuration.UserSecrets;
using Microsoft.VisualStudio.TestPlatform.ObjectModel;
using System.Runtime.CompilerServices;
using TitanControl.Logging;
using TitanControl.Tests.Common.Attributes;

[assembly: TestLogging]

namespace TitanControl.Tests.Common;


internal static class TestBootstrap
{


    [ModuleInitializer]
    internal static void Initialise()
    {
        InitialiseLogging();
    }

    private static void InitialiseLogging()
    {
        Log.Initialize(new LoggerOptions
        {
            MinimumLevel = LogLevel.Debug,

            FlushInterval = TimeSpan.FromSeconds(999),

            ImmediateFlushLevel = LogLevel.Error,
            DurableFlushOnCritical = true,

            InstallGlobalExceptionHandlers = true,
            ObserveUnobservedTaskExceptions = true,

            OpenConsoleOnStart = true,
            WriteToConsole = true,

            RecentEntryCapacity = 500,
            RetainedFileCount = 10,

            FirstChanceExceptionFilter = exception => exception is InvalidCastException,
            CaptureFirstChanceExceptions = true
        });
    }
}