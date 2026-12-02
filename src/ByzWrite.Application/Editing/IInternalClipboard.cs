using ByzWrite.Core.Editing;

namespace ByzWrite.Application.Editing;

public interface IInternalClipboard
{
    ClipboardPayload? CurrentPayload { get; }

    void SetPayload(ClipboardPayload payload);

    void Clear();
}
