using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;

namespace ByzWrite.Application.Contracts;

public interface IProjectStore
{
    Task<Result<BookDocument, Diagnostic>> LoadAsync(
        string filePath,
        CancellationToken cancellationToken = default);

    Task<Result<Unit, Diagnostic>> SaveAsync(
        string filePath,
        BookDocument document,
        CancellationToken cancellationToken = default);
}
