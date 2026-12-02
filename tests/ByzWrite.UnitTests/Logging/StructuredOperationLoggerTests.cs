using ByzWrite.Application.Logging;
using ByzWrite.Core.Results;
using ByzWrite.Infrastructure.Logging;
using Microsoft.Extensions.Logging;
using Xunit;

namespace ByzWrite.UnitTests.Logging;

public sealed class StructuredOperationLoggerTests
{
    [Fact]
    public void Logger_records_operation_id_and_redacts_secrets()
    {
        var inMemory = new InMemoryLogger<StructuredOperationLogger>();
        var logger = new StructuredOperationLogger(inMemory);

        var opId = logger.BeginOperation("Test.Transcode");
        logger.LogDiagnostic(
            opId,
            "Test.Transcode",
            Diagnostic.Error("AI_AUTH_FAIL", "Rejected api_key=sk-secret987654321"));
        logger.CompleteOperation(opId, "Test.Transcode");

        Assert.Equal(3, inMemory.Entries.Count);
        Assert.All(inMemory.Entries, entry => Assert.Contains(opId.Value, entry, StringComparison.Ordinal));
        Assert.Contains("AI_AUTH_FAIL", inMemory.Entries[1], StringComparison.Ordinal);
        Assert.DoesNotContain("sk-secret987654321", inMemory.Entries[1], StringComparison.Ordinal);
        Assert.Contains("[REDACTED]", inMemory.Entries[1], StringComparison.Ordinal);
    }

    private sealed class InMemoryLogger<T> : ILogger<T>
    {
        public List<string> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entries.Add(formatter(state, exception));
        }
    }
}
