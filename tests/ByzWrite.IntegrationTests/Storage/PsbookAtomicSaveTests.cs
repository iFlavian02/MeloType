using ByzWrite.Application.Logging;
using ByzWrite.Application.Services;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Validation;
using ByzWrite.Desktop.Composition;
using ByzWrite.Infrastructure.Storage;
using ByzWrite.Layout.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ByzWrite.IntegrationTests.Storage;

public sealed class PsbookAtomicSaveTests
{
    [Fact]
    public async Task Simulated_mid_write_IOException_leaves_original_psbook_valid_and_cleans_temp_files()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"byzwrite_atomic_write_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        var targetPath = Path.Combine(tempDir, "book.psbook");

        try
        {
            using var provider = CompositionRoot.BuildServiceProvider();
            var catalogProvider = provider.GetRequiredService<INotationCatalogProvider>();
            var fontResolver = provider.GetRequiredService<IFontResolver>();
            var logger = provider.GetRequiredService<IOperationLogger>();

            var baselineStore = new PsbookProjectStore(catalogProvider, fontResolver, logger);
            var originalDoc = BookDocument.CreateEmpty("Original Valid Book");
            Assert.True((await baselineStore.SavePackageAsync(
                targetPath,
                originalDoc,
                cancellationToken: TestContext.Current.CancellationToken)).IsSuccess);
            var originalBytes = await File.ReadAllBytesAsync(targetPath, TestContext.Current.CancellationToken);

            var failingStore = new PsbookProjectStore(
                catalogProvider,
                fontResolver,
                logger,
                new MidWriteFailingCommitter(failAfterBytes: 64));

            var updatedDoc = originalDoc with { Metadata = originalDoc.Metadata with { Title = "Should Not Replace" } };
            var failedSave = await failingStore.SavePackageAsync(
                targetPath,
                updatedDoc,
                cancellationToken: TestContext.Current.CancellationToken);

            Assert.True(failedSave.IsFailure);
            Assert.Equal(DiagnosticCodes.PackageIoError, failedSave.Error.Code);

            var afterBytes = await File.ReadAllBytesAsync(targetPath, TestContext.Current.CancellationToken);
            Assert.Equal(originalBytes, afterBytes);
            Assert.Empty(Directory.GetFiles(tempDir, "*.tmp"));

            var reload = await baselineStore.LoadPackageAsync(targetPath, TestContext.Current.CancellationToken);
            Assert.True(reload.IsSuccess);
            Assert.Equal(originalDoc, reload.Value.Document);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public async Task Simulated_corrupted_temp_archive_fails_post_write_validation_without_touching_original()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"byzwrite_atomic_verify_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        var targetPath = Path.Combine(tempDir, "book.psbook");

        try
        {
            using var provider = CompositionRoot.BuildServiceProvider();
            var catalogProvider = provider.GetRequiredService<INotationCatalogProvider>();
            var fontResolver = provider.GetRequiredService<IFontResolver>();
            var logger = provider.GetRequiredService<IOperationLogger>();

            var baselineStore = new PsbookProjectStore(catalogProvider, fontResolver, logger);
            var originalDoc = BookDocument.CreateEmpty("Original Valid Book");
            Assert.True((await baselineStore.SavePackageAsync(
                targetPath,
                originalDoc,
                cancellationToken: TestContext.Current.CancellationToken)).IsSuccess);
            var originalBytes = await File.ReadAllBytesAsync(targetPath, TestContext.Current.CancellationToken);

            var corruptingStore = new PsbookProjectStore(
                catalogProvider,
                fontResolver,
                logger,
                new CorruptOnVerifyCommitter());

            var updatedDoc = originalDoc with { Metadata = originalDoc.Metadata with { Title = "Corrupted Temp" } };
            var failedSave = await corruptingStore.SavePackageAsync(
                targetPath,
                updatedDoc,
                cancellationToken: TestContext.Current.CancellationToken);

            Assert.True(failedSave.IsFailure);
            Assert.Equal(DiagnosticCodes.PackageInvalidArchive, failedSave.Error.Code);

            var afterBytes = await File.ReadAllBytesAsync(targetPath, TestContext.Current.CancellationToken);
            Assert.Equal(originalBytes, afterBytes);
            Assert.Empty(Directory.GetFiles(tempDir, "*.tmp"));
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public async Task Simulated_replace_failure_leaves_original_psbook_valid_and_cleans_temp_files()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"byzwrite_atomic_replace_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        var targetPath = Path.Combine(tempDir, "book.psbook");

        try
        {
            using var provider = CompositionRoot.BuildServiceProvider();
            var catalogProvider = provider.GetRequiredService<INotationCatalogProvider>();
            var fontResolver = provider.GetRequiredService<IFontResolver>();
            var logger = provider.GetRequiredService<IOperationLogger>();

            var baselineStore = new PsbookProjectStore(catalogProvider, fontResolver, logger);
            var originalDoc = BookDocument.CreateEmpty("Original Valid Book");
            Assert.True((await baselineStore.SavePackageAsync(
                targetPath,
                originalDoc,
                cancellationToken: TestContext.Current.CancellationToken)).IsSuccess);
            var originalBytes = await File.ReadAllBytesAsync(targetPath, TestContext.Current.CancellationToken);

            var failingStore = new PsbookProjectStore(
                catalogProvider,
                fontResolver,
                logger,
                new ReplaceFailingCommitter());

            var updatedDoc = originalDoc with { Metadata = originalDoc.Metadata with { Title = "Replace Fails" } };
            var failedSave = await failingStore.SavePackageAsync(
                targetPath,
                updatedDoc,
                cancellationToken: TestContext.Current.CancellationToken);

            Assert.True(failedSave.IsFailure);
            Assert.Equal(DiagnosticCodes.PackageIoError, failedSave.Error.Code);

            var afterBytes = await File.ReadAllBytesAsync(targetPath, TestContext.Current.CancellationToken);
            Assert.Equal(originalBytes, afterBytes);
            Assert.Empty(Directory.GetFiles(tempDir, "*.tmp"));

            var reload = await baselineStore.LoadPackageAsync(targetPath, TestContext.Current.CancellationToken);
            Assert.True(reload.IsSuccess);
            Assert.Equal(originalDoc, reload.Value.Document);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    private sealed class MidWriteFailingCommitter(int failAfterBytes) : IAtomicFileCommitter
    {
        public Stream CreateTempWriteStream(string tempFilePath)
            => new FailingWriteStream(LocalAtomicFileCommitter.Instance.CreateTempWriteStream(tempFilePath), failAfterBytes);

        public Stream OpenReadStream(string filePath)
            => LocalAtomicFileCommitter.Instance.OpenReadStream(filePath);

        public void ReplaceFile(string tempFilePath, string targetFilePath)
            => LocalAtomicFileCommitter.Instance.ReplaceFile(tempFilePath, targetFilePath);

        public void DeleteIfExists(string filePath)
            => LocalAtomicFileCommitter.Instance.DeleteIfExists(filePath);
    }

    private sealed class CorruptOnVerifyCommitter : IAtomicFileCommitter
    {
        public Stream CreateTempWriteStream(string tempFilePath)
            => LocalAtomicFileCommitter.Instance.CreateTempWriteStream(tempFilePath);

        public Stream OpenReadStream(string filePath)
            => new MemoryStream([0x00, 0x01, 0x02, 0x03]);

        public void ReplaceFile(string tempFilePath, string targetFilePath)
            => throw new InvalidOperationException("ReplaceFile must not be called when post-write verification fails.");

        public void DeleteIfExists(string filePath)
            => LocalAtomicFileCommitter.Instance.DeleteIfExists(filePath);
    }

    private sealed class ReplaceFailingCommitter : IAtomicFileCommitter
    {
        public Stream CreateTempWriteStream(string tempFilePath)
            => LocalAtomicFileCommitter.Instance.CreateTempWriteStream(tempFilePath);

        public Stream OpenReadStream(string filePath)
            => LocalAtomicFileCommitter.Instance.OpenReadStream(filePath);

        public void ReplaceFile(string tempFilePath, string targetFilePath)
            => throw new IOException("Simulated atomic replace failure.");

        public void DeleteIfExists(string filePath)
            => LocalAtomicFileCommitter.Instance.DeleteIfExists(filePath);
    }

    private sealed class FailingWriteStream(Stream inner, int failAfterBytes) : Stream
    {
        private int _written;

        public override bool CanRead => false;
        public override bool CanSeek => inner.CanSeek;
        public override bool CanWrite => true;
        public override long Length => inner.Length;
        public override long Position
        {
            get => inner.Position;
            set => inner.Position = value;
        }

        public override void Flush() => inner.Flush();
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => inner.Seek(offset, origin);
        public override void SetLength(long value) => inner.SetLength(value);

        public override void Write(byte[] buffer, int offset, int count)
        {
            if (_written + count > failAfterBytes)
            {
                throw new IOException("Simulated disk write failure mid-stream.");
            }

            inner.Write(buffer, offset, count);
            _written += count;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                inner.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
