using System;
using System.Threading;
namespace AOC.ModernWarfare.Core
{
    /// <summary>Host-neutral dispatcher; capture only from an actual Unity main-thread callback.</summary>
    public sealed class UnityMainThreadDispatcher
    {
        private readonly SynchronizationContext _context;
        private readonly int _threadId;
        private UnityMainThreadDispatcher(SynchronizationContext context, int threadId) { _context = context; _threadId = threadId; }
        public static UnityMainThreadDispatcher CaptureCurrent()
        {
            var context = SynchronizationContext.Current;
            if (context == null) throw new InvalidOperationException("No SynchronizationContext is installed. Capture from a Unity host callback.");
            return new UnityMainThreadDispatcher(context, Thread.CurrentThread.ManagedThreadId);
        }
        public bool IsMainThread => Thread.CurrentThread.ManagedThreadId == _threadId;
        public void VerifyAccess()
        {
            if (!IsMainThread) throw new InvalidOperationException("Unity API access attempted from a non-main thread.");
        }
        public void Post(Action action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            _context.Post(_ => action(), null);
        }
        public void Send(Action action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            if (IsMainThread) { action(); return; }
            _context.Send(_ => action(), null);
        }
    }
}