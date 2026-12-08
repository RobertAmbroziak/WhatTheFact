using WhatTheFact.Api.Game;
using WhatTheFact.Data.Entities;

namespace WhatTheFact.Tests;

public sealed class QuestionSelectionTests
{
    [Fact]
    public void Unseen_questions_come_first_then_least_seen()
    {
        long[] candidates = [1, 2, 3, 4, 5];
        var seen = new Dictionary<long, int> { [1] = 2, [2] = 1, [3] = 3 };

        var picked = QuestionProvider.PickQuestionIds(candidates, seen, 3, new Random(42));

        Assert.Equal([4L, 5L], picked.Take(2).Order());
        Assert.Equal(2L, picked[2]); // seen by only one player
    }

    [Fact]
    public void Game_question_has_the_correct_answer_and_three_wrong_ones_shuffled()
    {
        var question = new Question
        {
            Id = 7, Text = "Stolica Francji?", Level = 1,
            CorrectAnswer = "Paryż", WrongAnswer1 = "Lyon", WrongAnswer2 = "Marsylia", WrongAnswer3 = "Nicea",
        };
        var firstPositions = new HashSet<string>();
        for (var seed = 0; seed < 30; seed++)
        {
            var game = QuestionProvider.ToGameQuestion(question, random: new Random(seed));
            Assert.Equal(4, game.Answers.Count);
            Assert.Equal("Paryż", game.Answers.Single(a => a.IsCorrect).Text);
            Assert.Equal(["Lyon", "Marsylia", "Nicea", "Paryż"], game.Answers.Select(a => a.Text).Order());
            Assert.Equal(4, game.Answers.Select(a => a.Id).Distinct().Count());
            Assert.Equal(1, game.Level);
            firstPositions.Add(game.Answers[0].Text);
        }
        Assert.True(firstPositions.Count > 1); // the correct answer is not always in the same place
    }

    [Fact]
    public void Picture_answers_and_credit_are_passed_on()
    {
        var picture = Guid.NewGuid();
        var question = new Question
        {
            Type = QuestionType.ImageQuestion, Text = "Jakie to miasto?", ImageId = picture,
            CorrectAnswer = "Kraków", WrongAnswer1 = "Gdańsk", WrongAnswer2 = "Lublin", WrongAnswer3 = "Toruń",
            CorrectAnswerImageId = picture,
        };
        var game = QuestionProvider.ToGameQuestion(question, "Jan Kowalski · CC BY-SA 4.0");
        Assert.Equal($"/api/media/{picture}", game.ImageUrl);
        Assert.Equal($"/api/media/{picture}", game.Answers.Single(a => a.IsCorrect).ImageUrl);
        Assert.All(game.Answers.Where(a => !a.IsCorrect), a => Assert.Null(a.ImageUrl));
        Assert.Equal("Jan Kowalski · CC BY-SA 4.0", game.ImageCredit);
    }
}
