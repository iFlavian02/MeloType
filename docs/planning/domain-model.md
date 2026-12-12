# Domain model

## DM-01 Semantic document

[Core Documents](../../src/ByzWrite.Core/Documents) are canonical. BookDocument holds document identity, metadata, PageSettings, styles, ordered blocks, music sections and asset references. FlowParagraph can mix NeumeCluster, TextRun, MartyriaNode, MusicContextNode, InlineImage and SoftLineBreak. ChapterBreakBlock, PageBreakBlock, DecorationBlock and TocBlock already have semantic types. Their presence does not imply paged behavior. A paragraph owns alignment and heading/keep properties. A TextRun owns font/size/color through its style. [Original domain details](../../PLAN/domain-model.md)

## DM-02 Music and logical position

A cluster holds a stable ID, base SignId, attached components, section, lyric, local ison change, font profile and visual overrides. Ison Set continues until another Set/Stop or explicit section policy. Free text, image, soft break, chapter and page geometry do not implicitly start a chant. StartNewChant is an existing reducer operation. A section cannot recur as A → B → A. A cluster may produce multiple events. A temporal sign can affect neighbors. [Musical constraints](../../PLAN/contracts.md)

## DM-03 Caret, anchors and fonts

Caret and selection use block/inline IDs, grapheme positions and affinity. Insert/paste remaps copied IDs. Original anchors remain stable. Lyrics attach to the cluster. Empty lyrics stay null. Space advances only within the section, skipping intervening inline types, and active IME owns Space. UI adapters convert grapheme positions explicitly to UTF-16 for platform APIs.

Semantic SignIds survive compatible profile changes. Profiles version mapping, finite geometry, composition strategy and font hashes. The working EZ profile uses geometric anchors. Pure OpenType and hybrid remain profile strategies whose support must be verified before claims. Layout uses pt. Adjustment overrides use em. Explicit space and intentional visual shifts are distinct. [Catalog and open issues](../notation-catalog.md) · [Font and anchor details](../../PLAN/domain-model.md)
