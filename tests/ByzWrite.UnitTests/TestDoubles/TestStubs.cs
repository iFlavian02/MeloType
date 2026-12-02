using System.Collections.Immutable;
using ByzWrite.Application.Logging;
using ByzWrite.Application.Services;
using ByzWrite.Core.Results;

namespace ByzWrite.UnitTests.TestDoubles;

internal sealed class NullOperationLogger : IOperationLogger
{
    public static NullOperationLogger Instance { get; } = new();

    public OperationId BeginOperation(string operationName) => OperationId.New();

    public void CompleteOperation(OperationId operationId, string operationName)
    {
    }

    public void LogDiagnostic(OperationId operationId, string operationName, Diagnostic diagnostic)
    {
    }

    public void LogError(OperationId operationId, string operationName, string errorCode, Exception exception)
    {
    }
}

internal sealed class StubBackendRuntimeRegistry : IBackendRuntimeRegistry
{
    public ImmutableArray<BackendRuntimeInfo> GetAllBackends() =>
    [
        new BackendRuntimeInfo("Storage", "StubStorage", "1.0.0", true, "Stub ready"),
        new BackendRuntimeInfo("Fonts", "StubFonts", "1.0.0", true, "Stub ready"),
        new BackendRuntimeInfo("Pdf", "StubPdf", "1.0.0", true, "Stub ready"),
        new BackendRuntimeInfo("Audio", "StubAudio", "1.0.0", true, "Stub ready"),
    ];
}
