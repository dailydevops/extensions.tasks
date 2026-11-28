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
public class ValueTaskExtensionsWhenAllTests
{
    [Test]
    public async Task WhenAll_WithParamsArray_AllTasksComplete(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = new List<int>();

        await ValueTask
            .WhenAll(AddValueAsync(results, 1), AddValueAsync(results, 2), AddValueAsync(results, 3))
            .ConfigureAwait(false);

        _ = await Assert.That(results).Count().IsEqualTo(3);
        _ = await Assert.That(results).Contains(1);
        _ = await Assert.That(results).Contains(2);
        _ = await Assert.That(results).Contains(3);
    }

    [Test]
    public async Task WhenAll_WithEmptyArray_CompletesSynchronously(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var task = ValueTask.WhenAll(Array.Empty<ValueTask>());

        _ = await Assert.That(task.IsCompletedSuccessfully).IsTrue();
        await task.ConfigureAwait(false);
    }

    [Test]
    public async Task WhenAll_WithNullArray_ThrowsArgumentNullExceptionEagerly(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        ValueTask[]? tasks = null;

        var exception = Assert.Throws<ArgumentNullException>(() => _ = ValueTask.WhenAll(tasks!));

        _ = await Assert.That(exception!.ParamName).IsEqualTo("tasks");
    }

    [Test]
    public async Task WhenAll_WithIEnumerable_AllTasksComplete(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = new List<int>();
        IEnumerable<ValueTask> tasks =
        [
            AddValueAsync(results, 1),
            AddValueAsync(results, 2),
            AddValueAsync(results, 3),
        ];

        await ValueTask.WhenAll(tasks).ConfigureAwait(false);

        _ = await Assert.That(results).Count().IsEqualTo(3);
        _ = await Assert.That(results).Contains(1);
        _ = await Assert.That(results).Contains(2);
        _ = await Assert.That(results).Contains(3);
    }

    [Test]
    public async Task WhenAll_WithEmptyIEnumerable_CompletesSynchronously(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        IEnumerable<ValueTask> tasks = [];

        var task = ValueTask.WhenAll(tasks);

        _ = await Assert.That(task.IsCompletedSuccessfully).IsTrue();
        await task.ConfigureAwait(false);
    }

    [Test]
    public async Task WhenAll_WithNullIEnumerable_ThrowsArgumentNullExceptionEagerly(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        IEnumerable<ValueTask>? tasks = null;

        var exception = Assert.Throws<ArgumentNullException>(() => _ = ValueTask.WhenAll(tasks!));

        _ = await Assert.That(exception!.ParamName).IsEqualTo("tasks");
    }

    [Test]
    public async Task WhenAll_WithAlreadyCompletedTasks_CompletesSynchronously(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var task = ValueTask.WhenAll(ValueTask.CompletedTask, ValueTask.CompletedTask, ValueTask.CompletedTask);

        _ = await Assert.That(task.IsCompletedSuccessfully).IsTrue();
        await task.ConfigureAwait(false);
    }

    [Test]
    public async Task WhenAll_WithCompletedAndPendingTasks_WaitsForAllToComplete(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var first = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var second = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var task = ValueTask.WhenAll(
            ValueTask.CompletedTask,
            new ValueTask(first.Task),
            ValueTask.CompletedTask,
            new ValueTask(second.Task)
        );

        _ = await Assert.That(task.IsCompleted).IsFalse();

        second.SetResult();

        _ = await Assert.That(task.IsCompleted).IsFalse();

        first.SetResult();
        await task.ConfigureAwait(false);
    }

    [Test]
    public async Task WhenAll_WithSingleFaultedTask_ThrowsOriginalException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var expected = new InvalidOperationException("first");

        var testCode = async () =>
            await ValueTask
                .WhenAll(ValueTask.CompletedTask, ValueTask.FromException(expected), ValueTask.CompletedTask)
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
        IEnumerable<ValueTask> tasks = [ValueTask.CompletedTask, ValueTask.FromException(expected)];

        var testCode = async () => await ValueTask.WhenAll(tasks).ConfigureAwait(false);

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
            await ValueTask
                .WhenAll(ValueTask.CompletedTask, ValueTask.FromCanceled(canceled), ValueTask.CompletedTask)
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
            await ValueTask
                .WhenAll(ValueTask.FromException(first), ValueTask.CompletedTask, ValueTask.FromException(second))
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
        IEnumerable<ValueTask> tasks =
        [
            ValueTask.FromException(first),
            ValueTask.CompletedTask,
            ValueTask.FromException(second),
        ];

        var testCode = async () => await ValueTask.WhenAll(tasks).ConfigureAwait(false);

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
            await ValueTask
                .WhenAll(ValueTask.FromException(faulted), ValueTask.FromCanceled(canceled))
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
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var task = ValueTask.WhenAll(ValueTask.FromException(expected), new ValueTask(pending.Task));

        _ = await Assert.That(task.IsCompleted).IsFalse();

        pending.SetResult();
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
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        IEnumerable<ValueTask> tasks = [ValueTask.FromException(expected), new ValueTask(pending.Task)];

        var task = ValueTask.WhenAll(tasks);

        _ = await Assert.That(task.IsCompleted).IsFalse();

        pending.SetResult();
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
            await ValueTask
                .WhenAll(ValueTask.FromException(new InvalidOperationException("first")), new ValueTask(source, 0))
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

        await ValueTask.WhenAll(CreateTasks()).ConfigureAwait(false);

        _ = await Assert.That(enumerations).IsEqualTo(1);
        _ = await Assert.That(created).IsEqualTo(3);

        IEnumerable<ValueTask> CreateTasks()
        {
            enumerations++;

            for (var i = 0; i < 3; i++)
            {
                created++;
                yield return ValueTask.CompletedTask;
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

        var task = ValueTask.WhenAll(ValueTask.FromCanceled(canceled), ValueTask.FromCanceled(canceled));
        var testCode = async () => await task.ConfigureAwait(false);

        _ = await Assert.ThrowsAsync<OperationCanceledException>(testCode);
        _ = await Assert.That(task.IsCanceled).IsTrue();
    }

    [Test]
    public async Task WhenAll_WithArrayMutatedAfterCall_UsesSnapshot(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        ValueTask[] tasks = [new ValueTask(pending.Task), ValueTask.CompletedTask];
        var replacement = ValueTask.FromException(new InvalidOperationException("replaced after the call"));

        var paramsTask = ValueTask.WhenAll(tasks);
        tasks[1] = replacement;

        pending.SetResult();
        await paramsTask.ConfigureAwait(false);
    }

    [Test]
    public async Task WhenAll_WithSingleFaultedTask_PreservesStackTrace(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var testCode = async () => await ValueTask.WhenAll(ThrowAfterYieldAsync()).ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(testCode);
        _ = await Assert.That(exception!.StackTrace).Contains(nameof(ThrowAfterYieldAsync));
    }

    private static async ValueTask ThrowAfterYieldAsync()
    {
        await Task.Yield();
        throw new InvalidOperationException("thrown after yield");
    }

    [Test]
    public async Task WhenAll_WithListMutatedAfterCall_UsesSnapshot(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var tasks = new List<ValueTask> { new ValueTask(pending.Task), ValueTask.CompletedTask };

        var task = ValueTask.WhenAll(tasks);
        tasks[1] = ValueTask.FromException(new InvalidOperationException("added after the call"));
        tasks.Add(ValueTask.FromException(new InvalidOperationException("added after the call")));

        pending.SetResult();
        await task.ConfigureAwait(false);
    }

#if NET9_0_OR_GREATER
    [Test]
    public async Task WhenAll_WithReadOnlySpan_AllTasksComplete(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = new List<int>();
        ReadOnlySpan<ValueTask> tasks =
        [
            AddValueAsync(results, 1),
            AddValueAsync(results, 2),
            AddValueAsync(results, 3),
        ];

        await ValueTask.WhenAll(tasks).ConfigureAwait(false);

        _ = await Assert.That(results).Count().IsEqualTo(3);
        _ = await Assert.That(results).Contains(1);
        _ = await Assert.That(results).Contains(2);
        _ = await Assert.That(results).Contains(3);
    }

    [Test]
    public async Task WhenAll_WithEmptyReadOnlySpan_CompletesSynchronously(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var task = ValueTask.WhenAll(ReadOnlySpan<ValueTask>.Empty);

        _ = await Assert.That(task.IsCompletedSuccessfully).IsTrue();
        await task.ConfigureAwait(false);
    }

    [Test]
    public async Task WhenAll_WithReadOnlySpanMultipleFaultedTasks_ThrowsAggregateExceptionInInputOrder(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var first = new InvalidOperationException("first");
        var second = new NotSupportedException("second");
        ValueTask[] tasks = [ValueTask.FromException(first), ValueTask.CompletedTask, ValueTask.FromException(second)];

        var testCode = async () => await ValueTask.WhenAll(new ReadOnlySpan<ValueTask>(tasks)).ConfigureAwait(false);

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
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        ValueTask[] tasks = [ValueTask.FromException(expected), new ValueTask(pending.Task)];

        var task = ValueTask.WhenAll(new ReadOnlySpan<ValueTask>(tasks));

        _ = await Assert.That(task.IsCompleted).IsFalse();

        pending.SetResult();
        var testCode = async () => await task.ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(testCode);
        _ = await Assert.That(exception).IsSameReferenceAs(expected);
    }

    [Test]
    public async Task WhenAll_WithReadOnlySpanMutatedAfterCall_UsesCopy(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        ValueTask[] tasks = [new ValueTask(pending.Task), ValueTask.CompletedTask];

        var task = ValueTask.WhenAll(new ReadOnlySpan<ValueTask>(tasks));
        tasks[1] = ValueTask.FromException(new InvalidOperationException("replaced after the call"));

        pending.SetResult();
        await task.ConfigureAwait(false);
    }
#endif

    private static async ValueTask AddValueAsync(List<int> list, int value)
    {
        await Task.Yield();
        lock (list)
        {
            list.Add(value);
        }
    }

    private sealed class CountingValueTaskSource : IValueTaskSource
    {
        private int _getResultCalls;

        public int GetResultCalls => Volatile.Read(ref _getResultCalls);

        public void GetResult(short token) => _ = Interlocked.Increment(ref _getResultCalls);

        public ValueTaskSourceStatus GetStatus(short token) => ValueTaskSourceStatus.Succeeded;

        public void OnCompleted(
            Action<object?> continuation,
            object? state,
            short token,
            ValueTaskSourceOnCompletedFlags flags
        ) => continuation(state);
    }
}
