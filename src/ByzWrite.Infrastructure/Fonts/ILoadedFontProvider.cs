using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Layout.Contracts;

namespace ByzWrite.Infrastructure.Fonts;

/// <summary>
/// Provides synchronized <see cref="LoadedFontHandle"/> instances for shaping and rendering
/// so measurement and drawing always share the exact same effective font binary.
/// </summary>
public interface ILoadedFontProvider
{
    Result<LoadedFontHandle, Diagnostic> ResolveLoadedFont(ResolvedFontRef fontRef);

    Result<LoadedFontHandle, Diagnostic> ResolveLoadedSubFont(FontProfileId profileId, string subFontId);
}
