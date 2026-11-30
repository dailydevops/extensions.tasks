namespace NetEvolve.Extensions.Tasks;

using System.Diagnostics.CodeAnalysis;
using System.Runtime.ExceptionServices;

/// <summary>
/// Provides extension methods for <see cref="ValueTask"/> and <see cref="ValueTask{TResult}"/>.
/// </summary>
[SuppressMessage(
    "Design",
    "CA1000:Do not declare static members on generic types",
    Justification = "Static extension members require static declaration."
)]
[SuppressMessage(
    "Style",
    "VSTHRD200:Use \"Async\" suffix for async methods",
    Justification = "Matching Task.WhenAll naming convention."
)]
public static partial class ValueTaskExtensions
{
    extension(ValueTask)
    {
        /// <summary>
        /// Creates a <see cref="ValueTask"/> that completes when all of the <see cref="ValueTask"/> objects in an enumerable collection have completed.
        /// </summary>
        /// <param name="tasks">The tasks to wait on for completion.</param>
        /// <returns>A <see cref="ValueTask"/> that represents the completion of all of the supplied tasks.</returns>
        /// <remarks>
        /// The sequence is enumerated exactly once and copied. Every supplied <see cref="ValueTask"/> is awaited exactly once, even if an earlier one
        /// faulted or was canceled. Each supplied <see cref="ValueTask"/> is consumed by this method and must not be awaited again by the caller.
        /// </remarks>
        /// <exception cref="ArgumentNullException">The <paramref name="tasks"/> argument was <see langword="null"/>.</exception>
        /// <exception cref="AggregateException">Two or more of the supplied tasks failed and at least one of them faulted. The exceptions are contained in input order.</exception>
        /// <exception cref="Exception">Exactly one of the supplied tasks faulted or was canceled, or all failed tasks were canceled. The original (first) exception is rethrown with its stack trace preserved.</exception>
        public static ValueTask WhenAll(IEnumerable<ValueTask> tasks)
        {
            ArgumentNullException.ThrowIfNull(tasks);

            ValueTask[] snapshot = [.. tasks];

            return snapshot.Length == 0 ? default : WhenAllCore(snapshot);
        }

#if NET9_0_OR_GREATER
        /// <summary>
        /// Creates a <see cref="ValueTask"/> that completes when all of the supplied tasks have completed.
        /// </summary>
        /// <param name="tasks">The tasks to wait on for completion.</param>
        /// <returns>A <see cref="ValueTask"/> that represents the completion of all of the supplied tasks.</returns>
        /// <remarks>
        /// The span is copied before the first await. Every supplied <see cref="ValueTask"/> is awaited exactly once, even if an earlier one
        /// faulted or was canceled. Each supplied <see cref="ValueTask"/> is consumed by this method and must not be awaited again by the caller.
        /// </remarks>
        /// <exception cref="AggregateException">Two or more of the supplied tasks failed and at least one of them faulted. The exceptions are contained in input order.</exception>
        /// <exception cref="Exception">Exactly one of the supplied tasks faulted or was canceled, or all failed tasks were canceled. The original (first) exception is rethrown with its stack trace preserved.</exception>
        public static ValueTask WhenAll(scoped ReadOnlySpan<ValueTask> tasks) =>
            tasks.Length == 0 ? default : WhenAllCore(tasks.ToArray());
#endif

        /// <summary>
        /// Creates a <see cref="ValueTask"/> that completes when all of the <see cref="ValueTask"/> objects in an array have completed.
        /// </summary>
        /// <param name="tasks">The tasks to wait on for completion.</param>
        /// <returns>A <see cref="ValueTask"/> that represents the completion of all of the supplied tasks.</returns>
        /// <remarks>
        /// The array is copied before the first await. Every supplied <see cref="ValueTask"/> is awaited exactly once, even if an earlier one faulted or was canceled.
        /// Each supplied <see cref="ValueTask"/> is consumed by this method and must not be awaited again by the caller.
        /// </remarks>
        /// <exception cref="ArgumentNullException">The <paramref name="tasks"/> argument was <see langword="null"/>.</exception>
        /// <exception cref="AggregateException">Two or more of the supplied tasks failed and at least one of them faulted. The exceptions are contained in input order.</exception>
        /// <exception cref="Exception">Exactly one of the supplied tasks faulted or was canceled, or all failed tasks were canceled. The original (first) exception is rethrown with its stack trace preserved.</exception>
        public static ValueTask WhenAll(params ValueTask[] tasks)
        {
            ArgumentNullException.ThrowIfNull(tasks);

            return tasks.Length == 0 ? default : WhenAllCore([.. tasks]);
        }

        // Awaits once per supplied task: compiler generated state machines resume cheaper than Runtime Async here.

        [System.Runtime.CompilerServices.RuntimeAsyncMethodGeneration(false)]
        private static async ValueTask WhenAllCore(ValueTask[] tasks)
        {
            List<Exception>? exceptions = null;

            for (var i = 0; i < tasks.Length; i++)
            {
                try
                {
                    await tasks[i].ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    (exceptions ??= []).Add(ex);
                }
            }

            ThrowIfAny(exceptions);
        }
    }

    extension<TResult>(ValueTask<TResult>)
    {
        /// <summary>
        /// Creates a <see cref="ValueTask{TResult}"/> that completes when all of the <see cref="ValueTask{TResult}"/> objects in an enumerable collection have completed.
        /// </summary>
        /// <param name="tasks">The tasks to wait on for completion.</param>
        /// <returns>A <see cref="ValueTask{TResult}"/> that represents the completion of all of the supplied tasks. The results are in the same order as the supplied tasks.</returns>
        /// <remarks>
        /// The sequence is enumerated exactly once and copied. Every supplied <see cref="ValueTask{TResult}"/> is awaited exactly once, even if an earlier one
        /// faulted or was canceled. Each supplied <see cref="ValueTask{TResult}"/> is consumed by this method and must not be awaited again by the caller.
        /// </remarks>
        /// <exception cref="ArgumentNullException">The <paramref name="tasks"/> argument was <see langword="null"/>.</exception>
        /// <exception cref="AggregateException">Two or more of the supplied tasks failed and at least one of them faulted. The exceptions are contained in input order.</exception>
        /// <exception cref="Exception">Exactly one of the supplied tasks faulted or was canceled, or all failed tasks were canceled. The original (first) exception is rethrown with its stack trace preserved.</exception>
        public static ValueTask<TResult[]> WhenAll(IEnumerable<ValueTask<TResult>> tasks)
        {
            ArgumentNullException.ThrowIfNull(tasks);

            ValueTask<TResult>[] snapshot = [.. tasks];

            return snapshot.Length == 0 ? new ValueTask<TResult[]>([]) : WhenAllCore(snapshot);
        }

#if NET9_0_OR_GREATER
        /// <summary>
        /// Creates a <see cref="ValueTask{TResult}"/> that completes when all of the supplied tasks have completed.
        /// </summary>
        /// <param name="tasks">The tasks to wait on for completion.</param>
        /// <returns>A <see cref="ValueTask{TResult}"/> that represents the completion of all of the supplied tasks. The results are in the same order as the supplied tasks.</returns>
        /// <remarks>
        /// The span is copied before the first await. Every supplied <see cref="ValueTask{TResult}"/> is awaited exactly once, even if an earlier one
        /// faulted or was canceled. Each supplied <see cref="ValueTask{TResult}"/> is consumed by this method and must not be awaited again by the caller.
        /// </remarks>
        /// <exception cref="AggregateException">Two or more of the supplied tasks failed and at least one of them faulted. The exceptions are contained in input order.</exception>
        /// <exception cref="Exception">Exactly one of the supplied tasks faulted or was canceled, or all failed tasks were canceled. The original (first) exception is rethrown with its stack trace preserved.</exception>
        public static ValueTask<TResult[]> WhenAll(scoped ReadOnlySpan<ValueTask<TResult>> tasks) =>
            tasks.Length == 0 ? new ValueTask<TResult[]>([]) : WhenAllCore(tasks.ToArray());
#endif

        /// <summary>
        /// Creates a <see cref="ValueTask{TResult}"/> that completes when all of the <see cref="ValueTask{TResult}"/> objects in an array have completed.
        /// </summary>
        /// <param name="tasks">The tasks to wait on for completion.</param>
        /// <returns>A <see cref="ValueTask{TResult}"/> that represents the completion of all of the supplied tasks. The results are in the same order as the supplied tasks.</returns>
        /// <remarks>
        /// The array is copied before the first await. Every supplied <see cref="ValueTask{TResult}"/> is awaited exactly once, even if an earlier one faulted or was canceled.
        /// Each supplied <see cref="ValueTask{TResult}"/> is consumed by this method and must not be awaited again by the caller.
        /// </remarks>
        /// <exception cref="ArgumentNullException">The <paramref name="tasks"/> argument was <see langword="null"/>.</exception>
        /// <exception cref="AggregateException">Two or more of the supplied tasks failed and at least one of them faulted. The exceptions are contained in input order.</exception>
        /// <exception cref="Exception">Exactly one of the supplied tasks faulted or was canceled, or all failed tasks were canceled. The original (first) exception is rethrown with its stack trace preserved.</exception>
        public static ValueTask<TResult[]> WhenAll(params ValueTask<TResult>[] tasks)
        {
            ArgumentNullException.ThrowIfNull(tasks);

            return tasks.Length == 0 ? new ValueTask<TResult[]>([]) : WhenAllCore([.. tasks]);
        }

        // Awaits once per supplied task: compiler generated state machines resume cheaper than Runtime Async here.

        [System.Runtime.CompilerServices.RuntimeAsyncMethodGeneration(false)]
        private static async ValueTask<TResult[]> WhenAllCore(ValueTask<TResult>[] tasks)
        {
            var results = new TResult[tasks.Length];
            List<Exception>? exceptions = null;

            for (var i = 0; i < tasks.Length; i++)
            {
                try
                {
                    results[i] = await tasks[i].ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    (exceptions ??= []).Add(ex);
                }
            }

            ThrowIfAny(exceptions);

            return results;
        }
    }

    private static void ThrowIfAny(List<Exception>? exceptions)
    {
        if (exceptions is null)
        {
            return;
        }

        // Mirrors Task.WhenAll: if every failure is a cancellation, the result is canceled, not faulted.
        if (exceptions.Count == 1 || exceptions.TrueForAll(static ex => ex is OperationCanceledException))
        {
            ExceptionDispatchInfo.Capture(exceptions[0]).Throw();
        }

        throw new AggregateException(exceptions);
    }
}
