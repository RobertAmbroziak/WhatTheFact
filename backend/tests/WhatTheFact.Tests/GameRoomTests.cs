using WhatTheFact.Api.Game;

namespace WhatTheFact.Tests;

public sealed class GameRoomTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 6, 20, 0, 0, TimeSpan.Zero);
    private const long Alice = 1, Bob = 2, Carol = 3;

    private static GameQuestion Question(long id)
    {
        var answers = Enumerable.Range(0, 4)
            .Select(i => new GameAnswerOption(Guid.NewGuid(), $"A{i}", null, i == 0))
            .ToList();
        return new GameQuestion(id, $"Q{id}", null, answers);
    }

    private static GameRoom RoomWithPlayers(params long[] users)
    {
        var room = new GameRoom("ABCDE", T0);
        foreach (var user in users) room.Join(user, $"P{user}", $"conn-{user}", T0);
        return room;
    }

    private static Guid Correct(GameRoom room) => room.CurrentQuestion!.CorrectAnswerId;
    private static Guid Wrong(GameRoom room) => room.CurrentQuestion!.Answers.First(a => !a.IsCorrect).Id;

    [Fact]
    public void First_player_becomes_admin()
    {
        var room = RoomWithPlayers(Alice, Bob);
        Assert.True(room.IsAdmin(Alice));
        Assert.False(room.IsAdmin(Bob));
    }

    [Fact]
    public void Only_admin_can_start()
    {
        var room = RoomWithPlayers(Alice, Bob);
        var ex = Assert.Throws<GameException>(() => room.Start(Bob, [Question(1)], T0));
        Assert.Equal(GameErrors.NotAdmin, ex.Code);
    }

    [Fact]
    public void Correct_answer_scores_one_point_and_wrong_scores_zero()
    {
        var room = RoomWithPlayers(Alice, Bob);
        room.Start(Alice, [Question(1), Question(2)], T0);
        room.SubmitAnswer(Alice, 0, Correct(room), T0.AddSeconds(3));
        room.SubmitAnswer(Bob, 0, Wrong(room), T0.AddSeconds(4));

        Assert.Equal(GamePhase.Reveal, room.Phase); // everyone answered
        Assert.Equal(1, room.FindPlayerByUser(Alice)!.Score);
        Assert.Equal(0, room.FindPlayerByUser(Bob)!.Score);
    }

    [Fact]
    public void Timeout_reveals_and_late_answer_is_rejected()
    {
        var room = RoomWithPlayers(Alice, Bob);
        room.Start(Alice, [Question(1)], T0); // default 25 s
        room.SubmitAnswer(Alice, 0, Correct(room), T0.AddSeconds(10));

        Assert.False(room.Tick(T0.AddSeconds(24)));
        Assert.Throws<GameException>(() => room.SubmitAnswer(Bob, 0, Correct(room), T0.AddSeconds(26)));
        Assert.True(room.Tick(T0.AddSeconds(25)));
        Assert.Equal(GamePhase.Reveal, room.Phase);
        Assert.Equal(0, room.FindPlayerByUser(Bob)!.Score);
    }

    [Fact]
    public void Next_after_last_question_finishes_the_game()
    {
        var room = RoomWithPlayers(Alice);
        room.Start(Alice, [Question(1)], T0);
        room.SubmitAnswer(Alice, 0, Correct(room), T0.AddSeconds(1));
        Assert.False(room.Next(Alice, T0.AddSeconds(2)));
        Assert.Equal(GamePhase.Finished, room.Phase);
    }

    [Fact]
    public void Admin_can_edit_scores_and_transfer_admin()
    {
        var room = RoomWithPlayers(Alice, Bob);
        var bob = room.FindPlayerByUser(Bob)!;
        room.SetScore(Alice, bob.Id, 7, T0);
        room.TransferAdmin(Alice, bob.Id, T0);

        Assert.Equal(7, bob.Score);
        Assert.True(room.IsAdmin(Bob));
        Assert.Throws<GameException>(() => room.SetScore(Alice, bob.Id, 0, T0));
    }

    [Fact]
    public void Disconnected_admin_hands_over_after_timeout()
    {
        var room = RoomWithPlayers(Alice, Bob, Carol);
        room.Disconnect("conn-1", T0);
        Assert.False(room.Tick(T0.AddSeconds(29)));
        Assert.True(room.Tick(T0.AddSeconds(30)));
        Assert.True(room.IsAdmin(Bob));
    }

    [Fact]
    public void Rejoining_keeps_the_player_and_score()
    {
        var room = RoomWithPlayers(Alice, Bob);
        var bob = room.FindPlayerByUser(Bob)!;
        room.SetScore(Alice, bob.Id, 3, T0);
        room.Disconnect("conn-2", T0);
        room.Join(Bob, "Bobby", "conn-2b", T0.AddSeconds(5));

        Assert.Equal(2, room.Players.Count);
        Assert.Equal(3, room.FindPlayerByUser(Bob)!.Score);
        Assert.Equal("Bobby", room.FindPlayerByUser(Bob)!.Name);
    }

    [Fact]
    public void Player_snapshot_hides_correct_answer_until_reveal()
    {
        var room = RoomWithPlayers(Alice, Bob);
        room.Start(Alice, [Question(1)], T0);
        var bob = room.FindPlayerByUser(Bob)!;

        Assert.Null(room.SnapshotFor(bob, T0).Question!.CorrectAnswerId);
        room.Next(Alice, T0.AddSeconds(1)); // skip to reveal
        Assert.Equal(Correct(room), room.SnapshotFor(bob, T0.AddSeconds(1)).Question!.CorrectAnswerId);
    }

    [Fact]
    public void Banned_player_cannot_rejoin_by_account_or_device_until_unbanned()
    {
        var room = new GameRoom("ABCDE", T0);
        room.Join(Alice, "Alice", "c1", T0, "dev-a");
        var bob = room.Join(Bob, "Bob", "c2", T0, "dev-b");

        var connections = room.Ban(Alice, bob.Id, T0);
        Assert.Equal(["c2"], connections);
        Assert.Null(room.FindPlayerByUser(Bob));

        // Same account, or a fresh account ("forget me") on the same device: both refused.
        Assert.Equal(GameErrors.Banned, Assert.Throws<GameException>(() => room.Join(Bob, "Bob", "c3", T0, "dev-x")).Code);
        Assert.Equal(GameErrors.Banned, Assert.Throws<GameException>(() => room.Join(Carol, "Bob2", "c4", T0, "dev-b")).Code);

        room.Unban(Alice, bob.Id, T0);
        room.Join(Bob, "Bob", "c5", T0, "dev-b");
        Assert.NotNull(room.FindPlayerByUser(Bob));
    }

    [Fact]
    public void Admin_cannot_be_banned_and_only_admin_bans()
    {
        var room = RoomWithPlayers(Alice, Bob);
        var alice = room.FindPlayerByUser(Alice)!;
        Assert.Throws<GameException>(() => room.Ban(Alice, alice.Id, T0));
        Assert.Equal(GameErrors.NotAdmin, Assert.Throws<GameException>(() => room.Ban(Bob, alice.Id, T0)).Code);
    }

    [Fact]
    public void Room_language_starts_from_the_tv_and_only_admin_changes_it()
    {
        var room = new GameRoom("ABCDE", T0, "en-GB");
        Assert.Equal("en", room.Settings.Language);
        room.Join(Alice, "Alice", "c1", T0);
        room.Join(Bob, "Bob", "c2", T0);
        Assert.Equal(GameErrors.NotAdmin, Assert.Throws<GameException>(() => room.SetLanguage(Bob, "pl", T0)).Code);
        room.SetLanguage(Alice, "pl", T0);
        Assert.Equal("pl", room.Settings.Language);
        room.SetLanguage(Alice, "xx", T0);
        Assert.Equal("pl", room.Settings.Language); // unsupported → default
    }

    [Fact]
    public void Ban_list_is_only_in_the_admin_snapshot()
    {
        var room = RoomWithPlayers(Alice, Bob, Carol);
        room.Ban(Alice, room.FindPlayerByUser(Carol)!.Id, T0);
        Assert.Single(room.SnapshotFor(room.FindPlayerByUser(Alice), T0).Banned);
        Assert.Empty(room.SnapshotFor(room.FindPlayerByUser(Bob), T0).Banned);
        Assert.Empty(room.SnapshotFor(null, T0).Banned);
    }

    [Fact]
    public void Hidden_ranking_shows_only_own_points_until_the_results()
    {
        var room = RoomWithPlayers(Alice, Bob); // ShowRanking is off by default
        room.Start(Alice, [Question(1)], T0);
        room.SubmitAnswer(Alice, 0, Correct(room), T0.AddSeconds(1));
        room.SubmitAnswer(Bob, 0, Wrong(room), T0.AddSeconds(2)); // → reveal
        var alice = room.FindPlayerByUser(Alice)!;
        var bob = room.FindPlayerByUser(Bob)!;

        var adminView = room.SnapshotFor(alice, T0.AddSeconds(2)).Players;
        Assert.Equal(1, adminView.Single(p => p.Id == alice.Id).Score);
        Assert.True(adminView.Single(p => p.Id == alice.Id).LastAnswerCorrect);
        Assert.Null(adminView.Single(p => p.Id == bob.Id).Score); // even the admin does not see others
        Assert.Null(adminView.Single(p => p.Id == bob.Id).LastAnswerCorrect);
        Assert.All(room.SnapshotFor(null, T0.AddSeconds(2)).Players, p => Assert.Null(p.Score)); // TV

        room.Next(Alice, T0.AddSeconds(3)); // finished → everything is shown
        Assert.Equal(GamePhase.Finished, room.Phase);
        Assert.Equal(0, room.SnapshotFor(alice, T0.AddSeconds(3)).Players.Single(p => p.Id == bob.Id).Score);
    }

    [Fact]
    public void Visible_ranking_shows_everyone_after_each_question()
    {
        var room = RoomWithPlayers(Alice, Bob);
        room.UpdateSettings(Alice, new GameSettings(ShowRanking: true), null, T0);
        room.Start(Alice, [Question(1), Question(2)], T0);
        room.SubmitAnswer(Alice, 0, Correct(room), T0.AddSeconds(1));
        room.SubmitAnswer(Bob, 0, Wrong(room), T0.AddSeconds(2));

        var tv = room.SnapshotFor(null, T0.AddSeconds(2)).Players;
        Assert.Equal([1, 0], tv.Select(p => p.Score));
        Assert.Equal([true, false], tv.Select(p => p.LastAnswerCorrect));
    }

    [Fact]
    public void Players_who_join_after_the_start_are_not_in_the_audience()
    {
        var room = RoomWithPlayers(Alice, Bob);
        room.Start(Alice, [Question(1), Question(2)], T0);
        room.Join(Carol, "Carol", "conn-3", T0.AddSeconds(1));

        Assert.Equal([Alice, Bob], room.GameAudienceUserIds);
    }
}
