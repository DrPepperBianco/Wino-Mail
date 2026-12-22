namespace Wino.Core.Domain.Interfaces;

/// <summary>Strips the user's preview text filter patterns from a mail preview at display time.</summary>
public interface IPreviewTextFilterService
{
    /// <summary>The preview without the filtered snippets; the text itself when no patterns are set.</summary>
    string Apply(string previewText);
}
