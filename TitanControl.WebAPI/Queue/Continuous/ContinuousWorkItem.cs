using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.WebAPI.Queue;

namespace TitanControl.WebAPI.Queue.Continuous
{
    internal sealed class CoalescedWorkItem : IWorkItem
    {
        private WorkItem<ContinuousUpdateResult> _current;

        public ContinuousControlKey Key { get; }

        public string OperationName => _current.OperationName;

        internal CoalescedWorkItem(
            ContinuousControlKey key,
            WorkItem<ContinuousUpdateResult> initial)
        {
            Key = key;
            _current = initial;
        }

        internal bool Replace(
            WorkItem<ContinuousUpdateResult> replacement)
        {
            var previous = _current;

            _current = replacement;

            previous.TryComplete(
                ContinuousUpdateResult.Superseded);

            return previous.Task.IsCompletedSuccessfully &&
                previous.Task.Result ==
                    ContinuousUpdateResult.Superseded;
        }

        public Task ExecuteAsync(
            CancellationToken queueCancellationToken)
        {
            return _current.ExecuteAsync(
                queueCancellationToken);
        }

        public void Cancel(
            CancellationToken cancellationToken)
        {
            _current.Cancel(cancellationToken);
        }

        public void Fail(Exception exception)
        {
            _current.Fail(exception);
        }
    }
}
