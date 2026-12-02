using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;

namespace ByzWrite.Core.Results;

/// <summary>
/// Discriminated union representing either a success value or a typed error.
/// </summary>
public readonly record struct Result<T, TError>
{
    private readonly bool _isInitialized;
    private readonly bool _isSuccess;
    private readonly T? _value;
    private readonly TError? _error;

    private Result(bool isSuccess, T? value, TError? error)
    {
        _isInitialized = true;
        _isSuccess = isSuccess;
        _value = value;
        _error = error;
    }

    public bool IsSuccess => _isInitialized && _isSuccess;

    public bool IsFailure => !_isInitialized || !_isSuccess;

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException(
            _isInitialized
                ? "Cannot access Value on a failed Result."
                : "Cannot access Value on an uninitialized Result.");

    public TError Error => _isInitialized && !_isSuccess
        ? _error!
        : throw new InvalidOperationException(
            _isInitialized
                ? "Cannot access Error on a successful Result."
                : "Cannot access Error on an uninitialized Result.");

    [SuppressMessage("Design", "CA1000:Do not declare static members on generic types", Justification = "Intentional discriminated union factory methods.")]
    public static Result<T, TError> Success(T value)
        => new(true, value, default);

    [SuppressMessage("Design", "CA1000:Do not declare static members on generic types", Justification = "Intentional discriminated union factory methods.")]
    public static Result<T, TError> Failure(TError error)
    {
        if (error is null)
        {
            throw new ArgumentNullException(nameof(error));
        }

        return new(false, default, error);
    }

    public bool TryGetValue([MaybeNullWhen(false)] out T value)
    {
        if (IsSuccess)
        {
            value = _value!;
            return true;
        }

        value = default;
        return false;
    }

    public bool TryGetError([MaybeNullWhen(false)] out TError error)
    {
        if (_isInitialized && !_isSuccess)
        {
            error = _error!;
            return true;
        }

        error = default;
        return false;
    }

    public Result<TOut, TError> Map<TOut>(Func<T, TOut> mapper)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        if (!_isInitialized)
        {
            throw new InvalidOperationException("Cannot call Map on an uninitialized Result.");
        }

        return _isSuccess
            ? Result<TOut, TError>.Success(mapper(_value!))
            : Result<TOut, TError>.Failure(_error!);
    }

    public Result<TOut, TError> Bind<TOut>(Func<T, Result<TOut, TError>> binder)
    {
        ArgumentNullException.ThrowIfNull(binder);
        if (!_isInitialized)
        {
            throw new InvalidOperationException("Cannot call Bind on an uninitialized Result.");
        }

        return _isSuccess
            ? binder(_value!)
            : Result<TOut, TError>.Failure(_error!);
    }

    public TResult Match<TResult>(Func<T, TResult> onSuccess, Func<TError, TResult> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        if (!_isInitialized)
        {
            throw new InvalidOperationException("Cannot call Match on an uninitialized Result.");
        }

        return _isSuccess ? onSuccess(_value!) : onFailure(_error!);
    }
}

/// <summary>
/// Factory helpers for creating <see cref="Result{T, TError}"/> instances.
/// </summary>
public static class Result
{
    public static Result<T, Diagnostic> Ok<T>(T value)
        => Result<T, Diagnostic>.Success(value);

    public static Result<Unit, Diagnostic> Ok()
        => Result<Unit, Diagnostic>.Success(Unit.Value);

    public static Result<T, Diagnostic> Fail<T>(Diagnostic error)
        => Result<T, Diagnostic>.Failure(error);

    public static Result<T, Diagnostic> Fail<T>(string code, string message, string? sourceId = null)
        => Result<T, Diagnostic>.Failure(Diagnostic.Error(code, message, sourceId));

    public static Result<T, ImmutableArray<Diagnostic>> OkMulti<T>(T value)
        => Result<T, ImmutableArray<Diagnostic>>.Success(value);

    public static Result<T, ImmutableArray<Diagnostic>> FailMulti<T>(ImmutableArray<Diagnostic> diagnostics)
    {
        if (diagnostics.IsDefaultOrEmpty)
        {
            throw new ArgumentException("Diagnostics must contain at least one item.", nameof(diagnostics));
        }

        return Result<T, ImmutableArray<Diagnostic>>.Failure(diagnostics);
    }
}
