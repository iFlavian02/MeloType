namespace ByzWrite.Core.Results;

/// <summary>
/// Immutable diagnostic describing an error, warning, or informational event.
/// </summary>
public sealed record Diagnostic
{
    public Diagnostic(
        string code,
        string message,
        DiagnosticSeverity severity = DiagnosticSeverity.Error,
        string? sourceId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        Code = code;
        Message = message;
        Severity = severity;
        SourceId = string.IsNullOrWhiteSpace(sourceId) ? null : sourceId;
    }

    public string Code { get; }

    public string Message { get; }

    public DiagnosticSeverity Severity { get; }

    public string? SourceId { get; }

    public static Diagnostic Error(string code, string message, string? sourceId = null)
        => new(code, message, DiagnosticSeverity.Error, sourceId);

    public static Diagnostic Warning(string code, string message, string? sourceId = null)
        => new(code, message, DiagnosticSeverity.Warning, sourceId);

    public static Diagnostic Info(string code, string message, string? sourceId = null)
        => new(code, message, DiagnosticSeverity.Info, sourceId);
}
