using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Wino.Core.Domain.Models.MailItem;

/// <summary>
/// A pattern that failed to compile, surfaced to the settings UI so the user can fix it.
/// Only produced in regex mode; plain-text patterns are escaped and always compile.
/// </summary>
public readonly record struct PreviewFilterError(int Line, string Pattern, string Message);

/// <summary>
/// Pure helpers for the preview text filter. The active filter lives in <c>IPreviewTextFilterService</c>.
/// </summary>
public static class PreviewTextFilter
{
    /// <summary>
    /// Validates patterns without touching the active filter, so the settings UI can show live
    /// feedback while the user is still typing. Plain-text patterns are always valid; only regex
    /// mode can produce errors.
    /// </summary>
    public static IReadOnlyList<PreviewFilterError> Validate(string newlineDelimitedPatterns, bool useRegex)
    {
        var errors = new List<PreviewFilterError>();

        if (!useRegex || string.IsNullOrWhiteSpace(newlineDelimitedPatterns)) return errors;

        foreach (var (lineNumber, trimmed) in EnumeratePatternLines(newlineDelimitedPatterns))
        {
            try
            {
                _ = new Regex(trimmed);
            }
            catch (ArgumentException exc)
            {
                errors.Add(new PreviewFilterError(lineNumber, trimmed, exc.Message));
            }
        }

        return errors;
    }

    /// <summary>Compiles the patterns; invalid ones are skipped (the settings UI reports them via <see cref="Validate"/>).</summary>
    public static IReadOnlyList<Regex> Compile(string newlineDelimitedPatterns, bool useRegex)
    {
        var compiled = new List<Regex>();

        if (string.IsNullOrWhiteSpace(newlineDelimitedPatterns)) return compiled;

        foreach (var (_, trimmed) in EnumeratePatternLines(newlineDelimitedPatterns))
        {
            // In plain-text mode the pattern is matched literally, so escape every regex
            // metacharacter (e.g. "[EXTERNAL]" matches that literal text, not a char class).
            // In regex mode the pattern is used as the user typed it.
            var effectivePattern = useRegex ? trimmed : Regex.Escape(trimmed);

            try
            {
                compiled.Add(new Regex(effectivePattern, RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(50)));
            }
            catch (ArgumentException)
            {
            }
        }

        return compiled;
    }

    /// <summary>Removes every match of <paramref name="patterns"/> from <paramref name="previewText"/>.</summary>
    public static string Apply(string previewText, IReadOnlyList<Regex> patterns)
    {
        if (string.IsNullOrEmpty(previewText) || patterns.Count == 0) return previewText;

        foreach (var pattern in patterns)
        {
            try
            {
                previewText = pattern.Replace(previewText, string.Empty);
            }
            catch (RegexMatchTimeoutException)
            {
            }
        }

        return previewText.Trim();
    }

    /// <summary>
    /// Yields the 1-based line number and trimmed text of every non-empty, non-comment line.
    /// The WinUI multi-line TextBox reports line breaks as a bare '\r' (not '\n' or '\r\n';
    /// see microsoft-ui-xaml#1826), so all forms are normalized to '\n' for correct line numbers.
    /// </summary>
    private static IEnumerable<(int lineNumber, string trimmed)> EnumeratePatternLines(string newlineDelimitedPatterns)
    {
        var normalized = newlineDelimitedPatterns.Replace("\r\n", "\n").Replace('\r', '\n');
        var lines = normalized.Split('\n');

        for (var i = 0; i < lines.Length; i++)
        {
            var trimmed = lines[i].Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith('#')) continue;

            yield return (i + 1, trimmed);
        }
    }
}
