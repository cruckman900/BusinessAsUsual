namespace BusinessAsUsual.Admin.Services.Localization;

/// <summary>
/// A single translatable row: a resource key, its English baseline text, and the current
/// translated text (if any) for the destination culture being edited.
/// </summary>
public class LocalizationEntry
{
    public required string Key { get; init; }

    public required string EnglishValue { get; init; }

    /// <summary>
    /// The current value in the destination culture's .resx file, or empty string if the key
    /// has not been translated yet (untranslated keys are still shown so they can be filled in).
    /// </summary>
    public string TranslatedValue { get; set; } = string.Empty;

    /// <summary>
    /// True if this key already exists in the destination culture's .resx file.
    /// </summary>
    public bool HasTranslation { get; init; }
}
