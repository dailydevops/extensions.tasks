#pragma warning disable NE0002 // The compiler requires this exact namespace.
namespace System.Runtime.CompilerServices;

/// <summary>
/// Opts a single async method in or out of Runtime Async. The compiler recognizes the attribute by name;
/// it has no effect where the <c>runtime-async</c> feature is not enabled.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
internal sealed class RuntimeAsyncMethodGenerationAttribute(bool runtimeAsync) : Attribute
{
    public bool RuntimeAsync { get; } = runtimeAsync;
}
