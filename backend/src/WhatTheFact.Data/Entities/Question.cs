namespace WhatTheFact.Data.Entities;

/// <summary>
/// One question of the shared question pool: the correct answer and always three wrong ones.
/// Every question belongs to a <see cref="Category"/> and to one of its <see cref="Tag"/>s.
/// </summary>
public sealed class Question : BaseEntity
{
    public long CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    /// <summary>Must be a tag of <see cref="CategoryId"/>.</summary>
    public long TagId { get; set; }
    public Tag Tag { get; set; } = null!;
    /// <summary>Difficulty from 1 (fairly easy) to 5 (for experts).</summary>
    public int Level { get; set; } = DefaultLevel;
    public QuestionType Type { get; set; } = QuestionType.Text;

    public string Text { get; set; } = string.Empty;
    /// <summary>Picture shown with the question (<see cref="QuestionType.ImageQuestion"/>).</summary>
    public Guid? ImageId { get; set; }
    public MediaAsset? Image { get; set; }

    public string CorrectAnswer { get; set; } = string.Empty;
    public string WrongAnswer1 { get; set; } = string.Empty;
    public string WrongAnswer2 { get; set; } = string.Empty;
    public string WrongAnswer3 { get; set; } = string.Empty;

    /// <summary>Answer pictures (<see cref="QuestionType.ImageAnswers"/>); the answer text is then an optional caption.</summary>
    public Guid? CorrectAnswerImageId { get; set; }
    public MediaAsset? CorrectAnswerImage { get; set; }
    public Guid? WrongAnswer1ImageId { get; set; }
    public MediaAsset? WrongAnswer1Image { get; set; }
    public Guid? WrongAnswer2ImageId { get; set; }
    public MediaAsset? WrongAnswer2Image { get; set; }
    public Guid? WrongAnswer3ImageId { get; set; }
    public MediaAsset? WrongAnswer3Image { get; set; }

    public const int MinLevel = 1, MaxLevel = 5, DefaultLevel = 3;
}
