using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.WebAPI.Queue.Continuous
{
    internal sealed class ContinuousRateLimiter
    {
        private readonly TimeSpan _minimumInterval;
        private readonly TimeProvider _timeProvider;

        private readonly Dictionary<ContinuousControlKey, long> _lastStarted = new();

        internal ContinuousRateLimiter(
            double updatesPerSecond,
            TimeProvider? timeProvider = null)
        {
            if (!double.IsFinite(updatesPerSecond) ||
                updatesPerSecond < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(updatesPerSecond));
            }

            _minimumInterval = updatesPerSecond == 0
                ? TimeSpan.Zero
                : TimeSpan.FromSeconds(
                    1.0 / updatesPerSecond);

            _timeProvider =
                timeProvider ?? TimeProvider.System;
        }

        internal void RecordStart(ContinuousControlKey key)
        {
            if (_minimumInterval == TimeSpan.Zero)
                return;

            long now = _timeProvider.GetTimestamp();

            var expiredKeys = _lastStarted
                .Where(entry =>
                    _timeProvider.GetElapsedTime(
                        entry.Value, now) >= _minimumInterval)
                .Select(entry => entry.Key)
                .ToArray();

            foreach (var expiredKey in expiredKeys)
                _lastStarted.Remove(expiredKey);
            
            _lastStarted[key] = now;
        }

        internal TimeSpan GetRemainingDelay(ContinuousControlKey key)
        {
            if (_minimumInterval == TimeSpan.Zero)
                return TimeSpan.Zero;

            if (!_lastStarted.TryGetValue(
                key, out long timestamp))
            {
                return TimeSpan.Zero;
            }

            TimeSpan elapsed    = _timeProvider.GetElapsedTime(timestamp);
            TimeSpan remaining  = _minimumInterval - elapsed;

            return remaining > TimeSpan.Zero
                ? remaining
                : TimeSpan.Zero;
        }

        internal void Clear()
        {
            _lastStarted.Clear();
        }
    }
}
