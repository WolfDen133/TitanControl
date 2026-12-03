using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.WebAPI.Diagnostics
{
    public sealed class TitanDiagnostics
    {
        private const int SampleCapacity = 2048;
        private readonly object _sync = new();

        private readonly Queue<CommandMeasurement> _measurements = new(SampleCapacity);
        private readonly Queue<double> _httpMeasurements = new(SampleCapacity);

        private long _successfulCommands;
        private long _failedCommands;
        private long _cancelledCommands;
        private long _timedOutCommands;
        private long _expiredCommands;

        private long _httpFailures;
        private long _httpTimeouts;

        private long _continuousUpdatesSubmitted;
        private long _supersededCommands;

        private long _rejectedCommands;

        private long _rateLimitWaits;
        private long _rateLimitBypasses;

        public long SuccessfulCommands =>
            Interlocked.Read(ref _successfulCommands);

        public long FailedCommands =>
            Interlocked.Read(ref _failedCommands);

        public long CancelledCommands =>
            Interlocked.Read(ref _cancelledCommands);

        public long TimedOutCommands =>
            Interlocked.Read(ref _timedOutCommands);

        public long HttpFailures =>
            Interlocked.Read(ref _httpFailures);

        public long HttpTimeouts =>
            Interlocked.Read(ref _httpTimeouts);

        public long ContinuousUpdatesSubmitted =>
            Interlocked.Read(ref _continuousUpdatesSubmitted);

        public long SupersededCommands =>
            Interlocked.Read(ref _supersededCommands);

        public long RejectedCommands =>
            Interlocked.Read(ref _rejectedCommands);

        public long ExpiredCommands =>
            Interlocked.Read(ref _expiredCommands);

        public long RateLimitWaits =>
            Interlocked.Read(ref _rateLimitWaits);

        public long RateLimitBypasses =>
            Interlocked.Read(ref _rateLimitBypasses);

        internal void RecordHttpFailure() =>
            Interlocked.Increment(ref _httpFailures);

        internal void RecordHttpTimeout() =>
            Interlocked.Increment(ref _httpTimeouts);

        public double CoalescingPercentage
        {
            get
            {
                long superseded = SupersededCommands;

                long submitted =
                    ContinuousUpdatesSubmitted;

                if (submitted == 0)
                    return 0;

                return (double)superseded /
                    submitted * 100.0;
            }
        }


        internal void Record(CommandMeasurement measurement)
        {
            lock (_sync)
            {
                if (_measurements.Count >= SampleCapacity)
                    _measurements.Dequeue();

                _measurements.Enqueue(measurement);

                switch (measurement.Outcome)
                {
                    case CommandOutcome.Succeeded:
                        Interlocked.Increment(ref _successfulCommands);
                        break;

                    case CommandOutcome.Failed:
                        Interlocked.Increment(ref _failedCommands);
                        break;

                    case CommandOutcome.Cancelled:
                        Interlocked.Increment(ref _cancelledCommands);
                        break;

                    case CommandOutcome.TimedOut:
                        Interlocked.Increment(ref _timedOutCommands);
                        break;

                    case CommandOutcome.Expired:
                        Interlocked.Increment(ref _expiredCommands);
                        break;
                }
            }
        }

        internal void RecordHttpLatency(TimeSpan duration)
        {
            lock (_sync)
            {
                if (_httpMeasurements.Count >= SampleCapacity)
                    _httpMeasurements.Dequeue();

                _httpMeasurements.Enqueue(
                    duration.TotalMilliseconds);
            }
        }

        internal void RecordContinuousSubmission()
        {
            Interlocked.Increment(
                ref _continuousUpdatesSubmitted);
        }

        internal void RecordSupersededCommand()
        {
            Interlocked.Increment(
                ref _supersededCommands);
        }

        internal void RecordRejectedCommand()
        {
            Interlocked.Increment(
                ref _rejectedCommands);
        }

        internal void RecordRateLimitWait()
        {
            Interlocked.Increment(
                ref _rateLimitWaits);
        }

        internal void RecordRateLimitBypass()
        {
            Interlocked.Increment(
                ref _rateLimitBypasses);
        }

        private static LatencySnapshot CreateSnapshot(
            IEnumerable<double> samples)
        {
            double[] values = samples
                .OrderBy(value => value)
                .ToArray();

            if (values.Length == 0)
                return default;

            return new LatencySnapshot(
                SampleCount: values.Length,
                AverageMs: values.Average(),
                MinimumMs: values[0],
                MaximumMs: values[^1],
                P50Ms: Percentile(values, 0.50),
                P95Ms: Percentile(values, 0.95),
                P99Ms: Percentile(values, 0.99));
        }

        public CommandMeasurement[] GetMeasurements()
        {
            lock (_sync)
            {
                return _measurements.ToArray();
            }
        }

        public LatencySnapshot GetHttpLatency()
        {
            double[] samples;

            lock (_sync)
            {
                samples = _httpMeasurements.ToArray();
            }

            return CreateSnapshot(samples);
        }

        public LatencySnapshot GetOperationLatency(string operationName)
        {
            return CreateSnapshot(
                GetMeasurements()
                    .Where(x =>
                        x.OperationName == operationName &&
                        x.Outcome == CommandOutcome.Succeeded)
                    .Select(x => x.TotalDuration.TotalMilliseconds));
        }

        public LatencySnapshot GetQueueLatency(string queueName)
        {
            return CreateSnapshot(
                GetMeasurements()
                    .Where(x => x.QueueName == queueName)
                    .Select(x =>
                        x.QueueDuration.TotalMilliseconds));
        }

        public LatencySnapshot GetQueueLatency()
        {
            return CreateSnapshot(
                GetMeasurements()
                    .Select(x => x.QueueDuration.TotalMilliseconds));
        }

        public LatencySnapshot GetExecutionLatency()
        {
            return CreateSnapshot(
                GetMeasurements()
                    .Where(x => x.Outcome == CommandOutcome.Succeeded)
                    .Select(x => x.ExecutionDuration.TotalMilliseconds));
        }

        public LatencySnapshot GetTotalLatency()
        {
            return CreateSnapshot(
                GetMeasurements()
                    .Where(x => x.Outcome == CommandOutcome.Succeeded)
                    .Select(x => x.TotalDuration.TotalMilliseconds));
        }

        public LatencySnapshot GetTotalLatency(string queueName)
        {
            return CreateSnapshot(
                GetMeasurements()
                    .Where(x =>
                        x.QueueName == queueName &&
                        x.Outcome == CommandOutcome.Succeeded)
                    .Select(x =>
                        x.TotalDuration.TotalMilliseconds));
        }

        private static double Percentile(
            double[] sortedValues,
            double percentile)
        {
            if (sortedValues.Length == 0)
                return 0;

            double index =
                (sortedValues.Length - 1) * percentile;

            int lower = (int)Math.Floor(index);
            int upper = (int)Math.Ceiling(index);

            double fraction = index - lower;

            return sortedValues[lower] +
                (sortedValues[upper] - sortedValues[lower])
                * fraction;
        }

    }
}
