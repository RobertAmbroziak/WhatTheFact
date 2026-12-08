using Microsoft.EntityFrameworkCore;
using WhatTheFact.Data;
using WhatTheFact.Data.Entities;

namespace WhatTheFact.Api.Game;

/// <summary>Picks questions from the shared pool for a game and records which questions players have seen.</summary>
public sealed class QuestionProvider(AppDbContext db, TimeProvider clock)
{
    private static readonly Dictionary<string, string> AllCategories = new()
    {
        ["pl"] = "Wszystkie kategorie",
        ["en"] = "All categories",
    };

    /// <summary>The selection resolved to database ids. A tag's category counts as selected.</summary>
    private sealed record Selection(List<long> CategoryIds, List<long> TagIds, List<long> CategoriesNarrowedByTags);

    private async Task<Selection> ResolveAsync(GameSettings settings, CancellationToken ct)
    {
        var categoryPublicIds = settings.CategoryIds ?? [];
        var tagPublicIds = settings.TagIds ?? [];
        var tags = await db.Tags.AsNoTracking()
            .Where(t => tagPublicIds.Contains(t.PublicId))
            .Select(t => new { t.Id, t.CategoryId })
            .ToListAsync(ct);
        var categoryIds = await db.Categories.AsNoTracking()
            .Where(c => categoryPublicIds.Contains(c.PublicId))
            .Select(c => c.Id)
            .ToListAsync(ct);
        var narrowed = tags.Select(t => t.CategoryId).Distinct().ToList();
        return new Selection([.. categoryIds.Union(narrowed)], [.. tags.Select(t => t.Id)], narrowed);
    }

    /// <summary>Questions matching the selection and the level range.</summary>
    private IQueryable<Question> Pool(Selection selection, GameSettings settings)
    {
        var query = db.Questions.AsNoTracking()
            .Where(q => q.Level >= settings.LevelMin && q.Level <= settings.LevelMax);
        if (selection.CategoryIds.Count > 0)
        {
            var categories = selection.CategoryIds;
            var narrowed = selection.CategoriesNarrowedByTags;
            var tags = selection.TagIds;
            query = query.Where(q => categories.Contains(q.CategoryId)
                && (!narrowed.Contains(q.CategoryId) || tags.Contains(q.TagId)));
        }
        return query;
    }

    /// <summary>
    /// A readable name of the selection in the room language, e.g. "Sport (NBA, Formuła 1), Historia"
    /// or "Wszystkie kategorie". Stored with the finished game.
    /// </summary>
    public async Task<string> ResolveTitleAsync(GameSettings settings, CancellationToken ct)
    {
        var selection = await ResolveAsync(settings, ct);
        if (selection.CategoryIds.Count == 0)
            return AllCategories.GetValueOrDefault(settings.Language) ?? AllCategories[GameSettings.DefaultLanguage];
        var categories = await db.Categories.AsNoTracking()
            .Where(c => selection.CategoryIds.Contains(c.Id))
            .OrderBy(c => c.SortOrder)
            .Select(c => new { c.Id, c.Translations })
            .ToListAsync(ct);
        var tagNames = await db.Tags.AsNoTracking()
            .Where(t => selection.TagIds.Contains(t.Id))
            .OrderBy(t => t.SortOrder).ThenBy(t => t.Name)
            .Select(t => new { t.CategoryId, t.Name })
            .ToListAsync(ct);
        return string.Join(", ", categories.Select(c =>
        {
            var name = Category.Pick(c.Translations, settings.Language)?.Name ?? "?";
            var tags = tagNames.Where(t => t.CategoryId == c.Id).Select(t => t.Name).ToList();
            return tags.Count == 0 ? name : $"{name} ({string.Join(", ", tags)})";
        }));
    }

    /// <summary>
    /// Random questions from the pool. Questions nobody in the room has seen come first;
    /// when those run out, the least-seen ones fill the game.
    /// </summary>
    public async Task<IReadOnlyList<GameQuestion>> LoadAsync(GameSettings settings, IReadOnlyCollection<long> playerUserIds,
        CancellationToken ct)
    {
        var selection = await ResolveAsync(settings, ct);
        var players = playerUserIds.ToList();
        var candidates = await Pool(selection, settings)
            .Select(q => new
            {
                q.Id,
                Seen = db.UserQuestionHistory.Count(h => h.QuestionId == q.Id && players.Contains(h.UserId)),
            })
            .ToListAsync(ct);
        var chosen = PickQuestionIds(
            [.. candidates.Select(c => c.Id)],
            candidates.Where(c => c.Seen > 0).ToDictionary(c => c.Id, c => c.Seen),
            settings.QuestionCount, Random.Shared);
        var loaded = await db.Questions.AsNoTracking()
            .Where(q => chosen.Contains(q.Id))
            .Select(q => new { Question = q, ImageAuthor = q.Image!.Author, ImageLicense = q.Image!.License })
            .ToDictionaryAsync(x => x.Question.Id, ct);
        return [.. chosen.Select(id => loaded[id])
            .Select(x => ToGameQuestion(x.Question, MediaAsset.Credit(x.ImageAuthor, x.ImageLicense)))];
    }

    /// <summary>Orders by how many players already saw a question (fewest first), random within a tier.</summary>
    public static List<long> PickQuestionIds(IReadOnlyList<long> candidateIds, IReadOnlyDictionary<long, int> seenByPlayers,
        int count, Random random)
        => [.. candidateIds
            .Select(id => (id, seen: seenByPlayers.GetValueOrDefault(id), tiebreak: random.Next()))
            .OrderBy(x => x.seen).ThenBy(x => x.tiebreak)
            .Take(count)
            .Select(x => x.id)];

    /// <summary>The correct answer and the three wrong ones, shuffled. Answer ids are new for every game.</summary>
    public static GameQuestion ToGameQuestion(Question question, string? imageCredit = null, Random? random = null)
    {
        random ??= Random.Shared;
        GameAnswerOption Option(string text, Guid? imageId, bool correct)
            => new(Guid.NewGuid(), text, MediaStore.UrlFor(imageId), correct);
        GameAnswerOption[] options =
        [
            Option(question.CorrectAnswer, question.CorrectAnswerImageId, true),
            Option(question.WrongAnswer1, question.WrongAnswer1ImageId, false),
            Option(question.WrongAnswer2, question.WrongAnswer2ImageId, false),
            Option(question.WrongAnswer3, question.WrongAnswer3ImageId, false),
        ];
        return new GameQuestion(question.Id, question.Text, MediaStore.UrlFor(question.ImageId),
            [.. options.OrderBy(_ => random.Next())], question.Type, question.Level, imageCredit);
    }

    public async Task RecordSeenAsync(long questionId, IReadOnlyCollection<long> userIds, CancellationToken ct)
    {
        if (userIds.Count == 0) return;
        var now = clock.GetUtcNow();
        var existing = await db.UserQuestionHistory
            .Where(h => h.QuestionId == questionId && userIds.Contains(h.UserId))
            .ToListAsync(ct);
        foreach (var row in existing)
        {
            row.TimesSeen++;
            row.LastSeenAtUtc = now;
        }
        foreach (var userId in userIds.Except(existing.Select(e => e.UserId)))
            db.UserQuestionHistory.Add(new UserQuestionHistory
            {
                UserId = userId, QuestionId = questionId, TimesSeen = 1, FirstSeenAtUtc = now, LastSeenAtUtc = now
            });
        await db.SaveChangesAsync(ct);
    }
}
