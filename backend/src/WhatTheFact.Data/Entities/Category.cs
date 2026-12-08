namespace WhatTheFact.Data.Entities;

/// <summary>
/// A question category (dictionary, about ten rows). Its name and description live in
/// <see cref="Translations"/>, one row per UI language; Polish is the fallback.
/// </summary>
public sealed class Category : PublicEntity
{
    /// <summary>Position in lists (1 = first).</summary>
    public int SortOrder { get; set; }
    public List<CategoryTranslation> Translations { get; set; } = [];
    public List<Tag> Tags { get; set; } = [];
    public List<Question> Questions { get; set; } = [];

    public const string FallbackLanguage = "pl";

    /// <summary>The translation for <paramref name="language"/>, else Polish, else any.</summary>
    public static CategoryTranslation? Pick(IEnumerable<CategoryTranslation> translations, string? language)
    {
        var list = translations as IReadOnlyCollection<CategoryTranslation> ?? [.. translations];
        return list.FirstOrDefault(t => t.Language == language)
            ?? list.FirstOrDefault(t => t.Language == FallbackLanguage)
            ?? list.FirstOrDefault();
    }
}

/// <summary>Name and description of a <see cref="Category"/> in one language ("pl", "en").</summary>
public sealed class CategoryTranslation
{
    public long CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public string Language { get; set; } = Category.FallbackLanguage;
    public string Name { get; set; } = string.Empty;
    /// <summary>What belongs to the category; helps authors pick the right one.</summary>
    public string? Description { get; set; }
}
