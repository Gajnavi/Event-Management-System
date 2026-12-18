using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    // Helpers for the v0.5 async tests.
    // Async methods put their errors inside the Task, so we must "await" them to see the error.
    internal static class AsyncTestHelpers
    {
        // Passes only if awaiting the action throws exactly TException.
        public static async Task AssertThrowsAsync<TException>(Func<Task> action) where TException : Exception
        {
            try
            {
                await action();
            }
            catch (Exception ex)
            {
                if (ex.GetType() == typeof(TException))
                {
                    return;
                }
                Assert.Fail("Expected " + typeof(TException).Name + " but got " + ex.GetType().Name);
            }
            Assert.Fail("Expected " + typeof(TException).Name + " but no exception was thrown");
        }

        // Passes if the action was cancelled (OperationCanceledException or TaskCanceledException).
        public static async Task AssertCancelledAsync(Func<Task> action)
        {
            try
            {
                await action();
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception ex)
            {
                Assert.Fail("Expected the operation to be cancelled but got " + ex.GetType().Name);
            }
            Assert.Fail("Expected the operation to be cancelled but it finished normally");
        }

        // A token that is already cancelled.
        public static CancellationToken CancelledToken()
        {
            CancellationTokenSource source = new CancellationTokenSource();
            source.Cancel();
            return source.Token;
        }
    }
}
