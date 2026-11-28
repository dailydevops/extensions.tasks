#pragma warning disable CA2012 // Use ValueTasks correctly - intentional for testing WhenAll behavior

namespace NetEvolve.Extensions.Tasks.Tests.Unit;

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using System.Threading.Tasks.Sources;
using NetEvolve.Extensions.TUnit;

[UnitTest]
[ExcludeFromCodeCoverage]
public class ValueTaskExtensionsWhenAllOfTTests
{
    [Test]
    public async Task WhenAll_WithParamsArray_ReturnsAllResults(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = await ValueTask<int>
            .WhenAll(GetValueAsync(1), GetValueAsync(2), GetValueAsync(3))
            .ConfigureAwait(false);

        _ = await Assert.That(results).Count().IsEqualTo(3);
        _ = await Assert.That(results[0]).IsEqualTo(1);
        _ = await Assert.That(results[1]).IsEqualTo(2);
        _ = await Assert.That(results[2]).IsEqualTo(3);
    }

    [Test]
    public async Task WhenAll_WithEmptyArray_CompletesSynchronouslyWithEmptyArray(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var task = ValueTask<int>.WhenAll(Array.Empty<ValueTask<int>>());

        _ = await Assert.That(task.IsCompletedSuccessfully).IsTrue();
        _ = await Assert.That(await task.ConfigureAwait(false)).IsEmpty();
    }

    [Test]
    public async Task WhenAll_WithNullArray_ThrowsArgumentNullExceptionEagerly(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        ValueTask<int>[]? tasks = null;

        var exception = Assert.Throws<ArgumentNullException>(() => _ = ValueTask<int>.WhenAll(tasks!));

        _ = await Assert.That(exception!.ParamName).IsEqualTo("tasks");
    }

    [Test]
    public async Task WhenAll_WithIEnumerable_ReturnsAllResults(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        IEnumerable<ValueTask<int>> tasks = [GetValueAsync(1), GetValueAsync(2), GetValueAsync(3)];

        var results = await ValueTask<int>.WhenAll(tasks).ConfigureAwait(false);

        _ = await Assert.That(results).Count().IsEqualTo(3);
        _ = await Assert.That(results[0]).IsEqualTo(1);
        _ = await Assert.That(results[1]).IsEqualTo(2);
        _ = await Assert.That(results[2]).IsEqualTo(3);
    }

    [Test]
    public async Task WhenAll_WithEmptyIEnumerable_CompletesSynchronouslyWithEmptyArray(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        IEnumerable<ValueTask<int>> tasks = [];

        var task = ValueTask<int>.WhenAll(tasks);

        _ = await Assert.That(task.IsCompletedSuccessfully).IsTrue();
        _ = await Assert.That(await task.ConfigureAwait(false)).IsEmpty();
    }

    [Test]
    public async Task WhenAll_WithNullIEnumerable_ThrowsArgumentNullExceptionEagerly(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        IEnumerable<ValueTask<int>>? tasks = null;

        var exception = Assert.Throws<ArgumentNullException>(() => _ = ValueTask<int>.WhenAll(tasks!));

        _ = await Assert.That(exception!.ParamName).IsEqualTo("tasks");
    }

    [Test]
    public async Task WhenAll_WithAlreadyCompletedTasks_ReturnsAllResults(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var task = ValueTask<int>.WhenAll(new ValueTask<int>(1), new ValueTask<int>(2), new ValueTask<int>(3));

        _ = await Assert.That(task.IsCompletedSuccessfully).IsTrue();

        var results = await task.ConfigureAwait(false);

        _ = await Assert.That(results).Count().IsEqualTo(3);
        _ = await Assert.That(results[0]).IsEqualTo(1);
        _ = await Assert.That(results[1]).IsEqualTo(2);
        _ = await Assert.That(results[2]).IsEqualTo(3);
    }

    [Test]
    public async Task WhenAll_WithTasksCompletingOutOfOrder_ReturnsResultsInInputOrder(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var first = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var second = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var third = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);

        var task = ValueTask<int>.WhenAll(
            new ValueTask<int>(first.Task),
            new ValueTask<int>(second.Task),
            new ValueTask<int>(third.Task)
        );

        third.SetResult(3);
        first.SetResult(1);
        second.SetResult(2);
        var results = await task.ConfigureAwait(false);

        _ = await Assert.That(results).Count().IsEqualTo(3);
        _ = await Assert.That(results[0]).IsEqualTo(1);
        _ = await Assert.That(results[1]).IsEqualTo(2);
        _ = await Assert.That(results[2]).IsEqualTo(3);
    }

    [Test]
    public async Task WhenAll_WithCompletedAndPendingTasks_WaitsForAllToComplete(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var pending = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);

        var task = ValueTask<int>.WhenAll(
            new ValueTask<int>(1),
            new ValueTask<int>(pending.Task),
            new ValueTask<int>(3)
        );

        _ = await Assert.That(task.IsCompleted).IsFalse();

        pending.SetResult(2);
        var results = await task.ConfigureAwait(false);

        _ = await Assert.That(results).Count().IsEqualTo(3);
        _ = await Assert.That(results[0]).IsEqualTo(1);
        _ = await Assert.That(results[1]).IsEqualTo(2);
        _ = await Assert.That(results[2]).IsEqualTo(3);
    }

    [Test]
    public async Task WhenAll_WithStringResults_ReturnsAllStrings(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = await ValueTask<string>
            .WhenAll(GetStringAsync("Hello"), GetStringAsync("World"), GetStringAsync("!"))
            .ConfigureAwait(false);

        _ = await Assert.That(results).Count().IsEqualTo(3);
        _ = await Assert.That(results[0]).IsEqualTo("Hello");
        _ = await Assert.That(results[1]).IsEqualTo("World");
        _ = await Assert.That(results[2]).IsEqualTo("!");
    }

    [Test]
    public async Task WhenAll_WithListAsIEnumerable_ReturnsAllResults(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var tasks = new List<ValueTask<int>> { GetValueAsync(10), GetValueAsync(20), GetValueAsync(30) };

        var results = await ValueTask<int>.WhenAll(tasks).ConfigureAwait(false);

        _ = await Assert.That(results).Count().IsEqualTo(3);
        _ = await Assert.That(results[0]).IsEqualTo(10);
        _ = await Assert.That(results[1]).IsEqualTo(20);
        _ = await Assert.That(results[2]).IsEqualTo(30);
    }

    [Test]
    public async Task WhenAll_WithSingleFaultedTask_ThrowsOriginalException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var expected = new InvalidOperationException("first");

        var testCode = async () =>
            await ValueTask<int>
                .WhenAll(new ValueTask<int>(1), ValueTask.FromException<int>(expected), new ValueTask<int>(3))
                .ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(testCode);
        _ = await Assert.That(exception).IsSameReferenceAs(expected);
    }

    [Test]
    public async Task WhenAll_WithIEnumerableSingleFaultedTask_ThrowsOriginalException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var expected = new InvalidOperationException("first");
        IEnumerable<ValueTask<int>> tasks = [new ValueTask<int>(1), ValueTask.FromException<int>(expected)];

        var testCode = async () => await ValueTask<int>.WhenAll(tasks).ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(testCode);
        _ = await Assert.That(exception).IsSameReferenceAs(expected);
    }

    [Test]
    public async Task WhenAll_WithSingleCanceledTask_ThrowsOperationCanceledException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var canceled = new CancellationToken(canceled: true);

        var testCode = async () =>
            await ValueTask<int>
                .WhenAll(new ValueTask<int>(1), ValueTask.FromCanceled<int>(canceled), new ValueTask<int>(3))
                .ConfigureAwait(false);

        _ = await Assert.ThrowsAsync<OperationCanceledException>(testCode);
    }

    [Test]
    public async Task WhenAll_WithMultipleFaultedTasks_ThrowsAggregateExceptionInInputOrder(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var first = new InvalidOperationException("first");
        var second = new NotSupportedException("second");

        var testCode = async () =>
            await ValueTask<int>
                .WhenAll(
                    ValueTask.FromException<int>(first),
                    new ValueTask<int>(2),
                    ValueTask.FromException<int>(second)
                )
                .ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<AggregateException>(testCode);
        _ = await Assert.That(exception!.InnerExceptions.Count).IsEqualTo(2);
        _ = await Assert.That(exception.InnerExceptions[0]).IsSameReferenceAs(first);
        _ = await Assert.That(exception.InnerExceptions[1]).IsSameReferenceAs(second);
    }

    [Test]
    public async Task WhenAll_WithIEnumerableMultipleFaultedTasks_ThrowsAggregateExceptionInInputOrder(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var first = new InvalidOperationException("first");
        var second = new NotSupportedException("second");
        IEnumerable<ValueTask<int>> tasks =
        [
            ValueTask.FromException<int>(first),
            new ValueTask<int>(2),
            ValueTask.FromException<int>(second),
        ];

        var testCode = async () => await ValueTask<int>.WhenAll(tasks).ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<AggregateException>(testCode);
        _ = await Assert.That(exception!.InnerExceptions.Count).IsEqualTo(2);
        _ = await Assert.That(exception.InnerExceptions[0]).IsSameReferenceAs(first);
        _ = await Assert.That(exception.InnerExceptions[1]).IsSameReferenceAs(second);
    }

    [Test]
    public async Task WhenAll_WithFaultedAndCanceledTasks_ThrowsAggregateExceptionInInputOrder(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var faulted = new InvalidOperationException("first");
        var canceled = new CancellationToken(canceled: true);

        var testCode = async () =>
            await ValueTask<int>
                .WhenAll(ValueTask.FromException<int>(faulted), ValueTask.FromCanceled<int>(canceled))
                .ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<AggregateException>(testCode);
        _ = await Assert.That(exception!.InnerExceptions.Count).IsEqualTo(2);
        _ = await Assert.That(exception.InnerExceptions[0]).IsSameReferenceAs(faulted);
        _ = await Assert.That(exception.InnerExceptions[1] is OperationCanceledException).IsTrue();
    }

    [Test]
    public async Task WhenAll_WithFirstTaskFaulted_AwaitsRemainingTasks(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var expected = new InvalidOperationException("first");
        var pending = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);

        var task = ValueTask<int>.WhenAll(ValueTask.FromException<int>(expected), new ValueTask<int>(pending.Task));

        _ = await Assert.That(task.IsCompleted).IsFalse();

        pending.SetResult(2);
        var testCode = async () => await task.ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(testCode);
        _ = await Assert.That(exception).IsSameReferenceAs(expected);
    }

    [Test]
    public async Task WhenAll_WithIEnumerableFirstTaskFaulted_AwaitsRemainingTasks(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var expected = new InvalidOperationException("first");
        var pending = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        IEnumerable<ValueTask<int>> tasks = [ValueTask.FromException<int>(expected), new ValueTask<int>(pending.Task)];

        var task = ValueTask<int>.WhenAll(tasks);

        _ = await Assert.That(task.IsCompleted).IsFalse();

        pending.SetResult(2);
        var testCode = async () => await task.ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(testCode);
        _ = await Assert.That(exception).IsSameReferenceAs(expected);
    }

    [Test]
    public async Task WhenAll_WithFirstTaskFaulted_ObservesRemainingTasksExactlyOnce(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var source = new CountingValueTaskSource();

        var testCode = async () =>
            await ValueTask<int>
                .WhenAll(
                    ValueTask.FromException<int>(new InvalidOperationException("first")),
                    new ValueTask<int>(source, 0)
                )
                .ConfigureAwait(false);

        _ = await Assert.ThrowsExactlyAsync<InvalidOperationException>(testCode);
        _ = await Assert.That(source.GetResultCalls).IsEqualTo(1);
    }

    [Test]
    public async Task WhenAll_WithLazyIEnumerable_EnumeratesExactlyOnce(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var enumerations = 0;
        var created = 0;

        var results = await ValueTask<int>.WhenAll(CreateTasks()).ConfigureAwait(false);

        _ = await Assert.That(enumerations).IsEqualTo(1);
        _ = await Assert.That(created).IsEqualTo(3);
        _ = await Assert.That(results).Count().IsEqualTo(3);
        _ = await Assert.That(results[0]).IsEqualTo(1);
        _ = await Assert.That(results[1]).IsEqualTo(2);
        _ = await Assert.That(results[2]).IsEqualTo(3);

        IEnumerable<ValueTask<int>> CreateTasks()
        {
            enumerations++;

            for (var i = 0; i < 3; i++)
            {
                created++;
                yield return new ValueTask<int>(created);
            }
        }
    }

    [Test]
    public async Task WhenAll_WithMultipleCanceledTasks_ThrowsOperationCanceledException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var canceled = new CancellationToken(canceled: true);

        var task = ValueTask<int>.WhenAll(ValueTask.FromCanceled<int>(canceled), ValueTask.FromCanceled<int>(canceled));
        var testCode = async () => await task.ConfigureAwait(false);

        _ = await Assert.ThrowsAsync<OperationCanceledException>(testCode);
        _ = await Assert.That(task.IsCanceled).IsTrue();
    }

    [Test]
    public async Task WhenAll_WithArrayMutatedAfterCall_UsesSnapshot(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var pending = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        ValueTask<int>[] tasks = [new ValueTask<int>(pending.Task), new ValueTask<int>(2)];
        var replacement = ValueTask.FromException<int>(new InvalidOperationException("replaced after the call"));

        var paramsTask = ValueTask<int>.WhenAll(tasks);
        tasks[1] = replacement;

        pending.SetResult(1);
        _ = await paramsTask.ConfigureAwait(false);
    }

    [Test]
    public async Task WhenAll_WithSingleFaultedTask_PreservesStackTrace(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var testCode = async () => await ValueTask<int>.WhenAll(ThrowAfterYieldAsync()).ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(testCode);
        _ = await Assert.That(exception!.StackTrace).Contains(nameof(ThrowAfterYieldAsync));
    }

    private static async ValueTask<int> ThrowAfterYieldAsync()
    {
        await Task.Yield();
        throw new InvalidOperationException("thrown after yield");
    }

    [Test]
    public async Task WhenAll_WithListMutatedAfterCall_UsesSnapshot(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var pending = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var tasks = new List<ValueTask<int>> { new ValueTask<int>(pending.Task), new ValueTask<int>(2) };

        var task = ValueTask<int>.WhenAll(tasks);
        tasks[1] = new ValueTask<int>(99);
        tasks.Add(new ValueTask<int>(100));

        pending.SetResult(1);
        var results = await task.ConfigureAwait(false);

        _ = await Assert.That(results).Count().IsEqualTo(2);
        _ = await Assert.That(results[0]).IsEqualTo(1);
        _ = await Assert.That(results[1]).IsEqualTo(2);
    }

#if NET9_0_OR_GREATER
    [Test]
    public async Task WhenAll_WithReadOnlySpan_ReturnsAllResults(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        ReadOnlySpan<ValueTask<int>> tasks = [GetValueAsync(1), GetValueAsync(2), GetValueAsync(3)];

        var results = await ValueTask<int>.WhenAll(tasks).ConfigureAwait(false);

        _ = await Assert.That(results).Count().IsEqualTo(3);
        _ = await Assert.That(results[0]).IsEqualTo(1);
        _ = await Assert.That(results[1]).IsEqualTo(2);
        _ = await Assert.That(results[2]).IsEqualTo(3);
    }

    [Test]
    public async Task WhenAll_WithEmptyReadOnlySpan_CompletesSynchronouslyWithEmptyArray(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var task = ValueTask<int>.WhenAll(ReadOnlySpan<ValueTask<int>>.Empty);

        _ = await Assert.That(task.IsCompletedSuccessfully).IsTrue();
        _ = await Assert.That(await task.ConfigureAwait(false)).IsEmpty();
    }

    [Test]
    public async Task WhenAll_WithReadOnlySpanMultipleFaultedTasks_ThrowsAggregateExceptionInInputOrder(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var first = new InvalidOperationException("first");
        var second = new NotSupportedException("second");
        ValueTask<int>[] tasks =
        [
            ValueTask.FromException<int>(first),
            new ValueTask<int>(2),
            ValueTask.FromException<int>(second),
        ];

        var testCode = async () =>
            await ValueTask<int>.WhenAll(new ReadOnlySpan<ValueTask<int>>(tasks)).ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<AggregateException>(testCode);
        _ = await Assert.That(exception!.InnerExceptions.Count).IsEqualTo(2);
        _ = await Assert.That(exception.InnerExceptions[0]).IsSameReferenceAs(first);
        _ = await Assert.That(exception.InnerExceptions[1]).IsSameReferenceAs(second);
    }

    [Test]
    public async Task WhenAll_WithReadOnlySpanFirstTaskFaulted_AwaitsRemainingTasks(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var expected = new InvalidOperationException("first");
        var pending = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        ValueTask<int>[] tasks = [ValueTask.FromException<int>(expected), new ValueTask<int>(pending.Task)];

        var task = ValueTask<int>.WhenAll(new ReadOnlySpan<ValueTask<int>>(tasks));

        _ = await Assert.That(task.IsCompleted).IsFalse();

        pending.SetResult(2);
        var testCode = async () => await task.ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(testCode);
        _ = await Assert.That(exception).IsSameReferenceAs(expected);
    }

    [Test]
    public async Task WhenAll_WithReadOnlySpanMutatedAfterCall_UsesCopy(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var pending = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        ValueTask<int>[] tasks = [new ValueTask<int>(pending.Task), new ValueTask<int>(2)];

        var task = ValueTask<int>.WhenAll(new ReadOnlySpan<ValueTask<int>>(tasks));
        tasks[1] = new ValueTask<int>(99);

        pending.SetResult(1);
        var results = await task.ConfigureAwait(false);

        _ = await Assert.That(results).Count().IsEqualTo(2);
        _ = await Assert.That(results[0]).IsEqualTo(1);
        _ = await Assert.That(results[1]).IsEqualTo(2);
    }
#endif

    private static async ValueTask<int> GetValueAsync(int value)
    {
        await Task.Yield();
        return value;
    }

    private static async ValueTask<string> GetStringAsync(string value)
    {
        await Task.Yield();
        return value;
    }

    private sealed class CountingValueTaskSource : IValueTaskSource<int>
    {
        private int _getResultCalls;

        public int GetResultCalls => Volatile.Read(ref _getResultCalls);

        public int GetResult(short token) => Interlocked.Increment(ref _getResultCalls);

        public ValueTaskSourceStatus GetStatus(short token) => ValueTaskSourceStatus.Succeeded;

        public void OnCompleted(
            Action<object?> continuation,
            object? state,
            short token,
            ValueTaskSourceOnCompletedFlags flags
        ) => continuation(state);
    }
}
