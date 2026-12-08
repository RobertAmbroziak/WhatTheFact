namespace WhatTheFact.Data.Entities;

/// <summary>
/// A subcategory narrowing a <see cref="Category"/> (e.g. Sport → "Formuła 1").
/// Every tag belongs to exactly one category; the name is unique within it.
/// </summary>
public sealed class Tag : PublicEntity
{
    public long CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    /// <summary>Position within the category (1 = first).</summary>
    public int SortOrder { get; set; }
    public List<Question> Questions { get; set; } = [];
}
