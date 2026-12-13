using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using WezzelNL.GlobalEvents.Runtime;
#if GLOBALEVENTS_UNITASK
using EventTask = Cysharp.Threading.Tasks.UniTask;
#else
using EventTask = System.Threading.Tasks.Task;
#endif

namespace WezzelNL.GlobalEvents.Tests.EditMode
{
    public class AsyncGlobalEventTests
    {
        private struct AddAsyncListenerTestEvent : IAsyncGlobalEvent
        {
            public int Value;
        }

        private struct RemoveAsyncListenerTestEvent : IAsyncGlobalEvent
        {
            public int Value;
        }

        private struct MultipleAsyncListenersTestEvent : IAsyncGlobalEvent
        {
            public int Value;
        }

        private struct NoAsyncListenersTestEvent : IAsyncGlobalEvent
        {
            public int Value;
        }

        private struct CancellationTestEvent : IAsyncGlobalEvent
        {
            public int Value;
        }

        /// <summary>
        /// Verifies that <see cref="GlobalEvent.InvokeAsync"/> calls a registered async listener and passes the event data correctly.
        /// </summary>
        [Test]
        public async Task InvokeAsyncCallsRegisteredListener()
        {
            var received = 0;
            async EventTask Handler(AddAsyncListenerTestEvent evt, CancellationToken ct)
            {
                await EventTask.Yield();
                received = evt.Value;
            }

            GlobalEvent.AddAsyncListener<AddAsyncListenerTestEvent>(Handler);
            await GlobalEvent.InvokeAsync(new AddAsyncListenerTestEvent { Value = 42 });

            Assert.AreEqual(42, received);
            GlobalEvent.RemoveAsyncListener<AddAsyncListenerTestEvent>(Handler);
        }

        /// <summary>
        /// Verifies that a listener removed via <see cref="GlobalEvent.RemoveAsyncListener"/> is no longer invoked when the event is raised.
        /// </summary>
        [Test]
        public async Task RemoveAsyncListenerStopsReceivingEvents()
        {
            var callCount = 0;
            EventTask Handler(RemoveAsyncListenerTestEvent evt, CancellationToken ct)
            {
                callCount++;
                return EventTask.CompletedTask;
            }

            GlobalEvent.AddAsyncListener<RemoveAsyncListenerTestEvent>(Handler);
            GlobalEvent.RemoveAsyncListener<RemoveAsyncListenerTestEvent>(Handler);
            await GlobalEvent.InvokeAsync(new RemoveAsyncListenerTestEvent());

            Assert.AreEqual(0, callCount);
        }

        /// <summary>
        /// Verifies that <see cref="GlobalEvent.InvokeAsync"/> does not throw when no listeners are registered.
        /// </summary>
        [Test]
        public async Task InvokeAsyncWithNoListenersDoesNotThrow()
        {
            await GlobalEvent.InvokeAsync(new NoAsyncListenersTestEvent());
        }

        /// <summary>
        /// Verifies that <see cref="GlobalEvent.InvokeAsync"/> awaits all registered listeners before completing.
        /// </summary>
        [Test]
        public async Task InvokeAsyncAwaitsAllListeners()
        {
            var firstCompleted = false;
            var secondCompleted = false;

            async EventTask First(MultipleAsyncListenersTestEvent evt, CancellationToken ct)
            {
                await EventTask.Yield();
                await EventTask.Yield();
                firstCompleted = true;
            }

            EventTask Second(MultipleAsyncListenersTestEvent evt, CancellationToken ct)
            {
                secondCompleted = true;
                return EventTask.CompletedTask;
            }

            GlobalEvent.AddAsyncListener<MultipleAsyncListenersTestEvent>(First);
            GlobalEvent.AddAsyncListener<MultipleAsyncListenersTestEvent>(Second);

            await GlobalEvent.InvokeAsync(new MultipleAsyncListenersTestEvent());

            Assert.IsTrue(firstCompleted);
            Assert.IsTrue(secondCompleted);

            GlobalEvent.RemoveAsyncListener<MultipleAsyncListenersTestEvent>(First);
            GlobalEvent.RemoveAsyncListener<MultipleAsyncListenersTestEvent>(Second);
        }

        /// <summary>
        /// Verifies that <see cref="GlobalEvent.InvokeAsync"/> runs all listeners concurrently rather than sequentially,
        /// so a slow listener does not block a fast listener from starting.
        /// </summary>
        [Test]
        public async Task InvokeAsyncRunsListenersConcurrentlyNotSequentially()
        {
            var executionOrder = new System.Collections.Generic.List<string>();

            async EventTask Slow(MultipleAsyncListenersTestEvent evt, CancellationToken ct)
            {
                executionOrder.Add("slow-start");
                await EventTask.Yield();
                await EventTask.Yield();
                executionOrder.Add("slow-end");
            }

            EventTask Fast(MultipleAsyncListenersTestEvent evt, CancellationToken ct)
            {
                executionOrder.Add("fast-start");
                executionOrder.Add("fast-end");
                return EventTask.CompletedTask;
            }

            GlobalEvent.AddAsyncListener<MultipleAsyncListenersTestEvent>(Slow);
            GlobalEvent.AddAsyncListener<MultipleAsyncListenersTestEvent>(Fast);

            await GlobalEvent.InvokeAsync(new MultipleAsyncListenersTestEvent());

            // If handlers ran sequentially, order would be slow-start, slow-end, fast-start, fast-end.
            // Concurrently, "fast" finishes entirely before "slow" resumes past its first yield.
            CollectionAssert.AreEqual(
                new[] { "slow-start", "fast-start", "fast-end", "slow-end" },
                executionOrder
            );

            GlobalEvent.RemoveAsyncListener<MultipleAsyncListenersTestEvent>(Slow);
            GlobalEvent.RemoveAsyncListener<MultipleAsyncListenersTestEvent>(Fast);
        }

        /// <summary>
        /// Verifies that the <see cref="CancellationToken"/> passed to <see cref="GlobalEvent.InvokeAsync"/> is forwarded to all registered listeners.
        /// </summary>
        [Test]
        public async Task InvokeAsyncPassesCancellationTokenToListener()
        {
            using var cts = new CancellationTokenSource();
            var receivedToken = CancellationToken.None;

            EventTask Handler(CancellationTestEvent evt, CancellationToken ct)
            {
                receivedToken = ct;
                return EventTask.CompletedTask;
            }

            GlobalEvent.AddAsyncListener<CancellationTestEvent>(Handler);
            await GlobalEvent.InvokeAsync(new CancellationTestEvent(), cts.Token);

            Assert.AreEqual(cts.Token, receivedToken);
            GlobalEvent.RemoveAsyncListener<CancellationTestEvent>(Handler);
        }
    }
}
