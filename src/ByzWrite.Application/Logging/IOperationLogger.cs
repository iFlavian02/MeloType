using ByzWrite.Core.Results;

namespace ByzWrite.Application.Logging;

/// <summary>
/// Structured logger that records operation IDs and sanitized diagnostics without document text or secrets.
/// </summary>
public interface IOperationLogger
{
    OperationId BeginOperation(string operationName);

    void CompleteOperation(OperationId operationId, string operationName);

    void LogDiagnostic(OperationId operationId, string operationName, Diagnostic diagnostic);

    void LogError(OperationId operationId, string operationName, string errorCode, Exception exception);
}
