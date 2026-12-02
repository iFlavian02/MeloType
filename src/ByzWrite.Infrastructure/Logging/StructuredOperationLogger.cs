using ByzWrite.Application.Logging;
using ByzWrite.Core.Results;
using Microsoft.Extensions.Logging;

namespace ByzWrite.Infrastructure.Logging;

/// <summary>
/// Production <see cref="IOperationLogger"/> backed by <see cref="ILogger{TCategoryName}"/> with secret redaction.
/// </summary>
public sealed partial class StructuredOperationLogger : IOperationLogger
{
    private readonly ILogger<StructuredOperationLogger> _logger;

    public StructuredOperationLogger(ILogger<StructuredOperationLogger> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    public OperationId BeginOperation(string operationName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(operationName);
        var id = OperationId.New();
        if (_logger.IsEnabled(LogLevel.Information))
        {
            var sanitizedOp = LogSanitizer.Sanitize(operationName);
            LogOperationStarted(_logger, id.Value, sanitizedOp);
        }

        return id;
    }

    public void CompleteOperation(OperationId operationId, string operationName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(operationName);
        if (_logger.IsEnabled(LogLevel.Information))
        {
            var sanitizedOp = LogSanitizer.Sanitize(operationName);
            LogOperationCompleted(_logger, operationId.Value, sanitizedOp);
        }
    }

    public void LogDiagnostic(OperationId operationId, string operationName, Diagnostic diagnostic)
    {
        ArgumentNullException.ThrowIfNull(diagnostic);
        var logLevel = diagnostic.Severity switch
        {
            DiagnosticSeverity.Error => LogLevel.Error,
            DiagnosticSeverity.Warning => LogLevel.Warning,
            _ => LogLevel.Information,
        };

        if (!_logger.IsEnabled(logLevel))
        {
            return;
        }

        var sanitizedOp = LogSanitizer.Sanitize(operationName);
        var sanitizedMessage = LogSanitizer.Sanitize(diagnostic.Message);

        switch (diagnostic.Severity)
        {
            case DiagnosticSeverity.Error:
                LogDiagnosticError(_logger, operationId.Value, sanitizedOp, diagnostic.Code, sanitizedMessage);
                break;
            case DiagnosticSeverity.Warning:
                LogDiagnosticWarning(_logger, operationId.Value, sanitizedOp, diagnostic.Code, sanitizedMessage);
                break;
            default:
                LogDiagnosticInfo(_logger, operationId.Value, sanitizedOp, diagnostic.Code, sanitizedMessage);
                break;
        }
    }

    public void LogError(OperationId operationId, string operationName, string errorCode, Exception exception)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(errorCode);
        ArgumentNullException.ThrowIfNull(exception);

        if (!_logger.IsEnabled(LogLevel.Error))
        {
            return;
        }

        var sanitizedOp = LogSanitizer.Sanitize(operationName);
        var sanitizedMessage = LogSanitizer.Sanitize(exception.Message);
        LogOperationException(_logger, exception.GetType().Name, operationId.Value, sanitizedOp, errorCode, sanitizedMessage);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "OperationStarted OperationId={OperationId} Operation={OperationName}")]
    private static partial void LogOperationStarted(ILogger logger, string operationId, string operationName);

    [LoggerMessage(Level = LogLevel.Information, Message = "OperationCompleted OperationId={OperationId} Operation={OperationName}")]
    private static partial void LogOperationCompleted(ILogger logger, string operationId, string operationName);

    [LoggerMessage(Level = LogLevel.Information, Message = "Diagnostic OperationId={OperationId} Operation={OperationName} Code={DiagnosticCode} Message={DiagnosticMessage}")]
    private static partial void LogDiagnosticInfo(ILogger logger, string operationId, string operationName, string diagnosticCode, string diagnosticMessage);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Diagnostic OperationId={OperationId} Operation={OperationName} Code={DiagnosticCode} Message={DiagnosticMessage}")]
    private static partial void LogDiagnosticWarning(ILogger logger, string operationId, string operationName, string diagnosticCode, string diagnosticMessage);

    [LoggerMessage(Level = LogLevel.Error, Message = "Diagnostic OperationId={OperationId} Operation={OperationName} Code={DiagnosticCode} Message={DiagnosticMessage}")]
    private static partial void LogDiagnosticError(ILogger logger, string operationId, string operationName, string diagnosticCode, string diagnosticMessage);

    [LoggerMessage(Level = LogLevel.Error, Message = "OperationFailed OperationId={OperationId} Operation={OperationName} ErrorCode={ErrorCode} ExceptionType={ExceptionType} Message={SanitizedMessage}")]
    private static partial void LogOperationException(ILogger logger, string exceptionType, string operationId, string operationName, string errorCode, string sanitizedMessage);
}
