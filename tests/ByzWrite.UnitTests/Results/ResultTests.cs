using System.Collections.Immutable;
using ByzWrite.Core.Results;
using Xunit;

namespace ByzWrite.UnitTests.Results;

public sealed class ResultTests
{
    [Fact]
    public void Ok_creates_successful_result_with_value()
    {
        var result = Result.Ok(42);

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Equal(42, result.Value);
        Assert.True(result.TryGetValue(out var value));
        Assert.Equal(42, value);
        Assert.False(result.TryGetError(out _));
        Assert.Throws<InvalidOperationException>(() => _ = result.Error);
    }

    [Fact]
    public void Ok_unit_creates_successful_unit_result()
    {
        var result = Result.Ok();

        Assert.True(result.IsSuccess);
        Assert.Equal(Unit.Value, result.Value);
    }

    [Fact]
    public void Fail_creates_failed_result_with_diagnostic()
    {
        var result = Result.Fail<string>("ERR_CODE", "Something went wrong", "node-1");

        Assert.False(result.IsSuccess);
        Assert.True(result.IsFailure);
        Assert.True(result.TryGetError(out var error));
        Assert.Equal("ERR_CODE", error.Code);
        Assert.Equal("Something went wrong", error.Message);
        Assert.Equal("node-1", error.SourceId);
        Assert.Equal(DiagnosticSeverity.Error, error.Severity);
        Assert.False(result.TryGetValue(out _));
        Assert.Throws<InvalidOperationException>(() => _ = result.Value);
    }

    [Fact]
    public void Uninitialized_default_result_is_failure_and_guards_access()
    {
        Result<int, Diagnostic> uninitialized = default;

        Assert.False(uninitialized.IsSuccess);
        Assert.True(uninitialized.IsFailure);
        Assert.False(uninitialized.TryGetValue(out _));
        Assert.False(uninitialized.TryGetError(out _));
        Assert.Throws<InvalidOperationException>(() => _ = uninitialized.Value);
        Assert.Throws<InvalidOperationException>(() => _ = uninitialized.Error);
        Assert.Throws<InvalidOperationException>(() => uninitialized.Map(static x => x + 1));
        Assert.Throws<InvalidOperationException>(() => uninitialized.Bind(static x => Result.Ok(x + 1)));
        Assert.Throws<InvalidOperationException>(() => uninitialized.Match(static x => x, static _ => 0));
    }

    [Fact]
    public void Map_bind_and_match_propagate_success_and_failure()
    {
        var mapped = Result.Ok(10).Map(static x => x * 2).Bind(static x => Result.Ok(x.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        Assert.Equal("20", mapped.Match(static s => s, static _ => "fail"));

        var failed = Result.Fail<int>("E1", "bad").Map(static x => x * 2).Bind(static x => Result.Ok(x + 1));
        Assert.True(failed.IsFailure);
        Assert.Equal("E1", failed.Match(static _ => "ok", static e => e.Code));
    }

    [Fact]
    public void FailMulti_requires_non_empty_diagnostics_and_preserves_order()
    {
        Assert.Throws<ArgumentException>(() => Result.FailMulti<int>(ImmutableArray<Diagnostic>.Empty));

        var diagnostics = ImmutableArray.Create(
            Diagnostic.Warning("W1", "First warning"),
            Diagnostic.Error("E1", "Second error"));

        var result = Result.FailMulti<int>(diagnostics);
        Assert.True(result.IsFailure);
        Assert.Equal(2, result.Error.Length);
        Assert.Equal("W1", result.Error[0].Code);
        Assert.Equal("E1", result.Error[1].Code);
    }
}
