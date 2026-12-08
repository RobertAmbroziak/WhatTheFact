namespace WhatTheFact.Data.Entities;

/// <summary>What the question and its answers are made of. Stored as int; never renumber.</summary>
public enum QuestionType
{
    /// <summary>Text question, text answers.</summary>
    Text = 0,
    /// <summary>Text question, picture answers (e.g. "Which city is Toruń?").</summary>
    ImageAnswers = 1,
    /// <summary>Text question with a picture, text answers (e.g. "Which city is this?").</summary>
    ImageQuestion = 2,
}
