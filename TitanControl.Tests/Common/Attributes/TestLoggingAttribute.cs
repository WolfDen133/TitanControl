using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using TitanControl.Logging;
using Xunit.Sdk;

namespace TitanControl.Tests.Common.Attributes
{
    [AttributeUsage(
        AttributeTargets.Assembly |
        AttributeTargets.Class |
        AttributeTargets.Method)]
    public sealed class TestLoggingAttribute
    : BeforeAfterTestAttribute
    {
        private readonly AsyncLocal<long> _started = new();

        public override void Before(MethodInfo methodUnderTest)
        {
            Log.Debug(
                $"Starting test: {GetTestName(methodUnderTest)}",
                category: "UnitTest");

            _started.Value = Stopwatch.GetTimestamp();
        }

        public override void After(MethodInfo methodUnderTest)
        {
            var elapsed = Stopwatch.GetElapsedTime(
                _started.Value);

            Log.Debug(
                $"Finished test: {GetTestName(methodUnderTest)} " +
                $"({elapsed.TotalMilliseconds:F2}ms)",
                category: "UnitTest");
        }

        private static string GetTestName(MethodInfo method)
        {
            return $"{method.DeclaringType?.Name}.{method.Name}";
        }
    }
}
