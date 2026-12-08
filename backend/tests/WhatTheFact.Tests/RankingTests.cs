using WhatTheFact.Api.Game;

namespace WhatTheFact.Tests;

public sealed class RankingTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 7, 20, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Four_players_get_three_two_one_zero_ranking_points()
    {
        var ranked = Ranking.Rank([(1, "A", 5), (2, "B", 4), (3, "C", 2), (4, "D", 0)]);
        Assert.Equal([3, 2, 1, 0], ranked.Select(r => r.PlacementPoints));
        Assert.All(ranked, r => Assert.Equal(3, r.MaxPlacementPoints));
        Assert.True(ranked[0].IsWinner);
        Assert.False(ranked[1].IsWinner);
    }

    [Fact]
    public void Two_players_second_place_gets_zero()
    {
        var ranked = Ranking.Rank([(1, "A", 1), (2, "B", 3)]);
        Assert.Equal(2, ranked[0].UserId);
        Assert.Equal([1, 0], ranked.Select(r => r.PlacementPoints));
    }

    [Fact]
    public void Seven_players_get_six_down_to_zero()
    {
        var ranked = Ranking.Rank(Enumerable.Range(1, 7).Select(i => ((long)i, $"P{i}", 10 - i)));
        Assert.Equal([6, 5, 4, 3, 2, 1, 0], ranked.Select(r => r.PlacementPoints));
    }

    [Fact]
    public void Equal_scores_share_the_place_and_both_win_when_first()
    {
        var ranked = Ranking.Rank([(1, "A", 3), (2, "B", 3), (3, "C", 1), (4, "D", 1)]);
        Assert.Equal([1, 1, 3, 3], ranked.Select(r => r.Rank));
        Assert.Equal([3, 3, 1, 1], ranked.Select(r => r.PlacementPoints));
        Assert.Equal(2, ranked.Count(r => r.IsWinner));
    }

    [Fact]
    public void Solo_game_is_not_a_win()
    {
        var ranked = Ranking.Rank([(1, "A", 3)]);
        Assert.Equal(0, ranked[0].MaxPlacementPoints);
        Assert.False(ranked[0].IsWinner);
    }

    [Fact]
    public void Final_result_exists_only_after_the_game_ends()
    {
        var room = new GameRoom("ABCDE", T0);
        room.Join(1, "Alice", "c1", T0);
        room.Join(2, "Bob", "c2", T0);
        var answers = Enumerable.Range(0, 4).Select(i => new GameAnswerOption(Guid.NewGuid(), $"A{i}", null, i == 0)).ToList();
        room.Start(1, [new GameQuestion(1, "Q1", null, answers), new GameQuestion(2, "Q2", null, answers)], T0);
        Assert.Null(room.FinalResult());

        room.SubmitAnswer(1, 0, room.CurrentQuestion!.CorrectAnswerId, T0.AddSeconds(1));
        room.SubmitAnswer(2, 0, answers[1].Id, T0.AddSeconds(2));
        room.EndGame(1, T0.AddSeconds(3));

        var result = room.FinalResult()!;
        Assert.Equal(2, result.Players.Count);
        Assert.Equal(2, result.QuestionCount);
        Assert.Equal(1, result.QuestionsPlayed);
        Assert.Equal((1L, 1, 1), (result.Players[0].UserId, result.Players[0].Score, result.Players[0].PlacementPoints));
        Assert.Equal(room.GameId, result.GameId);
    }
}
