namespace WhatTheFact.Data.Entities;

public abstract class BaseEntity
{
    public long Id { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? ModifiedAtUtc { get; set; }
}

/// <summary>Database joins use <see cref="BaseEntity.Id"/>; API clients only see <see cref="PublicId"/>.</summary>
public abstract class PublicEntity : BaseEntity
{
    public Guid PublicId { get; set; } = Guid.NewGuid();
}
