using ByzWrite.Core.Editing;

namespace ByzWrite.Application.Editing;

public sealed class InMemoryClipboard : IInternalClipboard
{
    private ClipboardPayload? _payload;

    public ClipboardPayload? CurrentPayload => _payload;

    public void SetPayload(ClipboardPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);
        _payload = payload;
    }

    public void Clear() => _payload = null;
}
