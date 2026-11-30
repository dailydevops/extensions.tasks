namespace NetEvolve.Extensions.Tasks;

public static partial class ValueTaskExtensions
{
    extension(ValueTask)
    {
        /// <summary>
        /// Creates a <see cref="ValueTask"/> that completes when both of the supplied tasks have completed.
        /// </summary>
        /// <param name="task1">The first task to wait on for completion.</param>
        /// <param name="task2">The second task to wait on for completion.</param>
        /// <returns>A <see cref="ValueTask"/> that represents the completion of all of the supplied tasks.</returns>
        /// <remarks>
        /// No array is allocated. Every supplied <see cref="ValueTask"/> is awaited exactly once, even if an earlier one faulted or was canceled.
        /// Each supplied <see cref="ValueTask"/> is consumed by this method and must not be awaited again by the caller.
        /// </remarks>
        /// <exception cref="AggregateException">Two or more of the supplied tasks failed and at least one of them faulted. The exceptions are contained in input order.</exception>
        /// <exception cref="Exception">Exactly one of the supplied tasks faulted or was canceled, or all failed tasks were canceled. The original (first) exception is rethrown with its stack trace preserved.</exception>
        public static ValueTask WhenAll(ValueTask task1, ValueTask task2) => WhenAll(task1, task2, default);

        /// <summary>
        /// Creates a <see cref="ValueTask"/> that completes when all three of the supplied tasks have completed.
        /// </summary>
        /// <param name="task1">The first task to wait on for completion.</param>
        /// <param name="task2">The second task to wait on for completion.</param>
        /// <param name="task3">The third task to wait on for completion.</param>
        /// <returns>A <see cref="ValueTask"/> that represents the completion of all of the supplied tasks.</returns>
        /// <remarks>
        /// No array is allocated. Every supplied <see cref="ValueTask"/> is awaited exactly once, even if an earlier one faulted or was canceled.
        /// Each supplied <see cref="ValueTask"/> is consumed by this method and must not be awaited again by the caller.
        /// </remarks>
        /// <exception cref="AggregateException">Two or more of the supplied tasks failed and at least one of them faulted. The exceptions are contained in input order.</exception>
        /// <exception cref="Exception">Exactly one of the supplied tasks faulted or was canceled, or all failed tasks were canceled. The original (first) exception is rethrown with its stack trace preserved.</exception>
        // Awaits once per supplied task: compiler generated state machines resume cheaper than Runtime Async here.
        [System.Runtime.CompilerServices.RuntimeAsyncMethodGeneration(false)]
        public static async ValueTask WhenAll(ValueTask task1, ValueTask task2, ValueTask task3)
        {
            List<Exception>? exceptions = null;

            try
            {
                await task1.ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                exceptions = [ex];
            }

            try
            {
                await task2.ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                (exceptions ??= []).Add(ex);
            }

            try
            {
                await task3.ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                (exceptions ??= []).Add(ex);
            }

            ThrowIfAny(exceptions);
        }

        /// <summary>
        /// Creates a <see cref="ValueTask{TResult}"/> that completes when both of the supplied tasks have completed.
        /// </summary>
        /// <typeparam name="T1">The result type of the first task.</typeparam>
        /// <typeparam name="T2">The result type of the second task.</typeparam>
        /// <param name="task1">The first task to wait on for completion.</param>
        /// <param name="task2">The second task to wait on for completion.</param>
        /// <returns>A <see cref="ValueTask{TResult}"/> that represents the completion of all of the supplied tasks. The results are in the same order as the supplied tasks.</returns>
        /// <remarks>
        /// Every supplied <see cref="ValueTask{TResult}"/> is awaited exactly once, even if an earlier one faulted or was canceled.
        /// Each supplied <see cref="ValueTask{TResult}"/> is consumed by this method and must not be awaited again by the caller.
        /// </remarks>
        /// <exception cref="AggregateException">Two or more of the supplied tasks failed and at least one of them faulted. The exceptions are contained in input order.</exception>
        /// <exception cref="Exception">Exactly one of the supplied tasks faulted or was canceled, or all failed tasks were canceled. The original (first) exception is rethrown with its stack trace preserved.</exception>
        // Awaits once per supplied task: compiler generated state machines resume cheaper than Runtime Async here.
        [System.Runtime.CompilerServices.RuntimeAsyncMethodGeneration(false)]
        public static async ValueTask<(T1, T2)> WhenAll<T1, T2>(ValueTask<T1> task1, ValueTask<T2> task2)
        {
            T1 result1 = default!;
            T2 result2 = default!;
            List<Exception>? exceptions = null;

            try
            {
                result1 = await task1.ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                exceptions = [ex];
            }

            try
            {
                result2 = await task2.ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                (exceptions ??= []).Add(ex);
            }

            ThrowIfAny(exceptions);

            return (result1, result2);
        }

        /// <summary>
        /// Creates a <see cref="ValueTask{TResult}"/> that completes when all three of the supplied tasks have completed.
        /// </summary>
        /// <typeparam name="T1">The result type of the first task.</typeparam>
        /// <typeparam name="T2">The result type of the second task.</typeparam>
        /// <typeparam name="T3">The result type of the third task.</typeparam>
        /// <param name="task1">The first task to wait on for completion.</param>
        /// <param name="task2">The second task to wait on for completion.</param>
        /// <param name="task3">The third task to wait on for completion.</param>
        /// <returns>A <see cref="ValueTask{TResult}"/> that represents the completion of all of the supplied tasks. The results are in the same order as the supplied tasks.</returns>
        /// <remarks>
        /// Every supplied <see cref="ValueTask{TResult}"/> is awaited exactly once, even if an earlier one faulted or was canceled.
        /// Each supplied <see cref="ValueTask{TResult}"/> is consumed by this method and must not be awaited again by the caller.
        /// </remarks>
        /// <exception cref="AggregateException">Two or more of the supplied tasks failed and at least one of them faulted. The exceptions are contained in input order.</exception>
        /// <exception cref="Exception">Exactly one of the supplied tasks faulted or was canceled, or all failed tasks were canceled. The original (first) exception is rethrown with its stack trace preserved.</exception>
        // Awaits once per supplied task: compiler generated state machines resume cheaper than Runtime Async here.
        [System.Runtime.CompilerServices.RuntimeAsyncMethodGeneration(false)]
        public static async ValueTask<(T1, T2, T3)> WhenAll<T1, T2, T3>(
            ValueTask<T1> task1,
            ValueTask<T2> task2,
            ValueTask<T3> task3
        )
        {
            T1 result1 = default!;
            T2 result2 = default!;
            T3 result3 = default!;
            List<Exception>? exceptions = null;

            try
            {
                result1 = await task1.ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                exceptions = [ex];
            }

            try
            {
                result2 = await task2.ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                (exceptions ??= []).Add(ex);
            }

            try
            {
                result3 = await task3.ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                (exceptions ??= []).Add(ex);
            }

            ThrowIfAny(exceptions);

            return (result1, result2, result3);
        }

        /// <summary>
        /// Creates a <see cref="ValueTask{TResult}"/> that completes when all four of the supplied tasks have completed.
        /// </summary>
        /// <typeparam name="T1">The result type of the first task.</typeparam>
        /// <typeparam name="T2">The result type of the second task.</typeparam>
        /// <typeparam name="T3">The result type of the third task.</typeparam>
        /// <typeparam name="T4">The result type of the fourth task.</typeparam>
        /// <param name="task1">The first task to wait on for completion.</param>
        /// <param name="task2">The second task to wait on for completion.</param>
        /// <param name="task3">The third task to wait on for completion.</param>
        /// <param name="task4">The fourth task to wait on for completion.</param>
        /// <returns>A <see cref="ValueTask{TResult}"/> that represents the completion of all of the supplied tasks. The results are in the same order as the supplied tasks.</returns>
        /// <remarks>
        /// Every supplied <see cref="ValueTask{TResult}"/> is awaited exactly once, even if an earlier one faulted or was canceled.
        /// Each supplied <see cref="ValueTask{TResult}"/> is consumed by this method and must not be awaited again by the caller.
        /// </remarks>
        /// <exception cref="AggregateException">Two or more of the supplied tasks failed and at least one of them faulted. The exceptions are contained in input order.</exception>
        /// <exception cref="Exception">Exactly one of the supplied tasks faulted or was canceled, or all failed tasks were canceled. The original (first) exception is rethrown with its stack trace preserved.</exception>
        // Awaits once per supplied task: compiler generated state machines resume cheaper than Runtime Async here.
        [System.Runtime.CompilerServices.RuntimeAsyncMethodGeneration(false)]
        public static async ValueTask<(T1, T2, T3, T4)> WhenAll<T1, T2, T3, T4>(
            ValueTask<T1> task1,
            ValueTask<T2> task2,
            ValueTask<T3> task3,
            ValueTask<T4> task4
        )
        {
            T1 result1 = default!;
            T2 result2 = default!;
            T3 result3 = default!;
            T4 result4 = default!;
            List<Exception>? exceptions = null;

            try
            {
                result1 = await task1.ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                exceptions = [ex];
            }

            try
            {
                result2 = await task2.ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                (exceptions ??= []).Add(ex);
            }

            try
            {
                result3 = await task3.ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                (exceptions ??= []).Add(ex);
            }

            try
            {
                result4 = await task4.ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                (exceptions ??= []).Add(ex);
            }

            ThrowIfAny(exceptions);

            return (result1, result2, result3, result4);
        }
    }

    extension<TResult>(ValueTask<TResult>)
    {
        /// <summary>
        /// Creates a <see cref="ValueTask{TResult}"/> that completes when both of the supplied tasks have completed.
        /// </summary>
        /// <param name="task1">The first task to wait on for completion.</param>
        /// <param name="task2">The second task to wait on for completion.</param>
        /// <returns>A <see cref="ValueTask{TResult}"/> that represents the completion of all of the supplied tasks. The results are in the same order as the supplied tasks.</returns>
        /// <remarks>
        /// No argument array is allocated. Every supplied <see cref="ValueTask{TResult}"/> is awaited exactly once, even if an earlier one faulted or was canceled.
        /// Each supplied <see cref="ValueTask{TResult}"/> is consumed by this method and must not be awaited again by the caller.
        /// </remarks>
        /// <exception cref="AggregateException">Two or more of the supplied tasks failed and at least one of them faulted. The exceptions are contained in input order.</exception>
        /// <exception cref="Exception">Exactly one of the supplied tasks faulted or was canceled, or all failed tasks were canceled. The original (first) exception is rethrown with its stack trace preserved.</exception>
        // Keeps ValueTaskExtensions.WhenAll(x, y) with equal result types bound to the array-returning overload.
        [System.Runtime.CompilerServices.OverloadResolutionPriority(1)]
        public static ValueTask<TResult[]> WhenAll(ValueTask<TResult> task1, ValueTask<TResult> task2) =>
            WhenAllCore(new TResult[2], task1, task2, default);

        /// <summary>
        /// Creates a <see cref="ValueTask{TResult}"/> that completes when all three of the supplied tasks have completed.
        /// </summary>
        /// <param name="task1">The first task to wait on for completion.</param>
        /// <param name="task2">The second task to wait on for completion.</param>
        /// <param name="task3">The third task to wait on for completion.</param>
        /// <returns>A <see cref="ValueTask{TResult}"/> that represents the completion of all of the supplied tasks. The results are in the same order as the supplied tasks.</returns>
        /// <remarks>
        /// No argument array is allocated. Every supplied <see cref="ValueTask{TResult}"/> is awaited exactly once, even if an earlier one faulted or was canceled.
        /// Each supplied <see cref="ValueTask{TResult}"/> is consumed by this method and must not be awaited again by the caller.
        /// </remarks>
        /// <exception cref="AggregateException">Two or more of the supplied tasks failed and at least one of them faulted. The exceptions are contained in input order.</exception>
        /// <exception cref="Exception">Exactly one of the supplied tasks faulted or was canceled, or all failed tasks were canceled. The original (first) exception is rethrown with its stack trace preserved.</exception>
        // Keeps ValueTaskExtensions.WhenAll(x, y) with equal result types bound to the array-returning overload.
        [System.Runtime.CompilerServices.OverloadResolutionPriority(1)]
        public static ValueTask<TResult[]> WhenAll(
            ValueTask<TResult> task1,
            ValueTask<TResult> task2,
            ValueTask<TResult> task3
        ) => WhenAllCore(new TResult[3], task1, task2, task3);

        // The two-task overload passes a completed default task3 and a results array of length 2.
        // Awaits once per supplied task: compiler generated state machines resume cheaper than Runtime Async here.
        [System.Runtime.CompilerServices.RuntimeAsyncMethodGeneration(false)]
        private static async ValueTask<TResult[]> WhenAllCore(
            TResult[] results,
            ValueTask<TResult> task1,
            ValueTask<TResult> task2,
            ValueTask<TResult> task3
        )
        {
            List<Exception>? exceptions = null;

            try
            {
                results[0] = await task1.ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                exceptions = [ex];
            }

            try
            {
                results[1] = await task2.ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                (exceptions ??= []).Add(ex);
            }

            try
            {
                var result3 = await task3.ConfigureAwait(false);

                if (results.Length > 2)
                {
                    results[2] = result3;
                }
            }
            catch (Exception ex)
            {
                (exceptions ??= []).Add(ex);
            }

            ThrowIfAny(exceptions);

            return results;
        }
    }
}
