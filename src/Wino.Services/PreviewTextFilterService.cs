using System.Collections.Generic;
using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.Messaging;
using Wino.Core.Domain.Interfaces;
using Wino.Core.Domain.Messaging.Client.Shell;
using Wino.Core.Domain.Models.MailItem;

namespace Wino.Services;

/// <summary>
/// Holds the compiled preview text filter. The patterns are compiled once and again only after
/// one of the two filter preferences changed.
/// </summary>
public sealed class PreviewTextFilterService : IPreviewTextFilterService, IRecipient<PreferenceChangedMessage>
{
    private readonly IPreferencesService _preferencesService;
    private readonly object _lock = new();
    private IReadOnlyList<Regex>? _patterns;

    public PreviewTextFilterService(IPreferencesService preferencesService, IMessenger messenger)
    {
        _preferencesService = preferencesService;
        messenger.Register(this);
    }

    public string Apply(string previewText)
    {
        if (string.IsNullOrEmpty(previewText)) return previewText;

        return PreviewTextFilter.Apply(previewText, GetPatterns());
    }

    public void Receive(PreferenceChangedMessage message)
    {
        if (message.PropertyName is nameof(IPreferencesService.PreviewTextFilterPatterns) or nameof(IPreferencesService.PreviewTextFilterUseRegex))
        {
            lock (_lock)
                _patterns = null;
        }
    }

    private IReadOnlyList<Regex> GetPatterns()
    {
        lock (_lock)
        {
            return _patterns ??= PreviewTextFilter.Compile(
                _preferencesService.PreviewTextFilterPatterns,
                _preferencesService.PreviewTextFilterUseRegex);
        }
    }
}
