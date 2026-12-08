using WhatTheFact.Api.Game;
using WhatTheFact.Data.Entities;

namespace WhatTheFact.Tests;

public sealed class SettingsTests
{
    [Fact]
    public void Defaults_are_ten_questions_every_category_every_level_ranking_hidden()
    {
        var s = new GameSettings().Normalized();
        Assert.Equal(10, s.QuestionCount);
        Assert.Empty(s.CategoryIds!);
        Assert.Empty(s.TagIds!);
        Assert.Equal((1, 5), (s.LevelMin, s.LevelMax));
        Assert.False(s.ShowRanking);
    }

    [Theory]
    [InlineData(4, 2, 2, 4)] // swapped
    [InlineData(0, 9, 1, 5)] // clamped
    [InlineData(5, 5, 5, 5)]
    public void Level_range_is_ordered_and_clamped(int min, int max, int expectedMin, int expectedMax)
    {
        var s = new GameSettings(LevelMin: min, LevelMax: max).Normalized();
        Assert.Equal((expectedMin, expectedMax), (s.LevelMin, s.LevelMax));
    }

    [Fact]
    public void Ids_are_deduplicated_and_null_lists_become_empty()
    {
        var id = Guid.NewGuid();
        var s = new GameSettings(CategoryIds: [id, id], TagIds: null).Normalized();
        Assert.Equal([id], s.CategoryIds!);
        Assert.Empty(s.TagIds!);
    }

    [Fact]
    public void Media_credit_joins_author_and_license()
    {
        Assert.Equal("Diliff · CC BY-SA 3.0", MediaAsset.Credit("Diliff", "CC BY-SA 3.0"));
        Assert.Equal("Public domain", MediaAsset.Credit(" ", "Public domain"));
        Assert.Null(MediaAsset.Credit(null, null));
    }
}
