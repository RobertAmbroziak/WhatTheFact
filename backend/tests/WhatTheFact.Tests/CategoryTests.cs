using WhatTheFact.Data.Entities;

namespace WhatTheFact.Tests;

public sealed class CategoryTests
{
    private static readonly CategoryTranslation[] Both =
    [
        new() { Language = "pl", Name = "Geografia i podróże" },
        new() { Language = "en", Name = "Geography & Travel" },
    ];

    [Theory]
    [InlineData("en", "Geography & Travel")]
    [InlineData("pl", "Geografia i podróże")]
    [InlineData("de", "Geografia i podróże")] // no German: Polish fallback
    [InlineData(null, "Geografia i podróże")]
    public void Pick_uses_the_language_then_polish(string? language, string expected)
        => Assert.Equal(expected, Category.Pick(Both, language)?.Name);

    [Fact]
    public void Pick_takes_any_translation_when_polish_is_missing()
        => Assert.Equal("Sport", Category.Pick([new CategoryTranslation { Language = "en", Name = "Sport" }], "de")?.Name);
}
