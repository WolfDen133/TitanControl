using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.WebAPI.Queue.Scheduling
{
    internal sealed class EligibleWorkScheduler
    {
        public int Count => _items.Count;

        private readonly List<(
            IWorkItem Item, 
            (int Priority, long Sequence) Order)> _items = new();




        internal void Enqueue(
            IWorkItem item,
            (int Priority, long Sequence) order)
        {
            int index = _items.FindIndex(
                entry => entry.Order.CompareTo(order) > 0);

            if (index == -1)
            {
                _items.Add((item, order));
            }
            else
            {
                _items.Insert(index, (item, order));
            }
        }

        internal bool TryDequeueEligible(
            Func<IWorkItem, TimeSpan> getRemainingDelay,
            out IWorkItem? item,
            out TimeSpan nextDelay)
        {
            item = null;

            nextDelay = Timeout.InfiniteTimeSpan;

            for (int i = 0; i < _items.Count; i++)
            {
                var candidate = _items[i].Item;

                TimeSpan remaining =
                    getRemainingDelay(candidate);

                if (remaining <= TimeSpan.Zero)
                {
                    item = candidate;

                    _items.RemoveAt(i);

                    return true;
                }

                if (nextDelay == Timeout.InfiniteTimeSpan ||
                    remaining < nextDelay)
                {
                    nextDelay = remaining;
                }
            }

            return false;
        }

        internal IWorkItem Dequeue()
        {
            if (_items.Count == 0)
            {
                throw new InvalidOperationException(
                    "The scheduler is empty.");
            }

            var item = _items[0].Item;

            _items.RemoveAt(0);

            return item;
        }
    }
}
