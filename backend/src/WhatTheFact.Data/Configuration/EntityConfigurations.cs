using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WhatTheFact.Data.Entities;

namespace WhatTheFact.Data.Configuration;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.HasIndex(x => x.PublicId).IsUnique();
        b.Property(x => x.DisplayName).HasMaxLength(40).IsRequired();
    }
}

internal sealed class UserSessionConfiguration : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> b)
    {
        b.Property(x => x.TokenHash).HasMaxLength(64).IsFixedLength().IsUnicode(false).IsRequired();
        b.HasIndex(x => x.TokenHash).IsUnique();
        b.HasOne(x => x.User).WithMany(x => x.Sessions).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> b)
    {
        b.HasIndex(x => x.PublicId).IsUnique();
        b.HasMany(x => x.Translations).WithOne(x => x.Category).HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Cascade);
        // A category with tags cannot be deleted; move or delete the tags first.
        b.HasMany(x => x.Tags).WithOne(x => x.Category).HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class CategoryTranslationConfiguration : IEntityTypeConfiguration<CategoryTranslation>
{
    public void Configure(EntityTypeBuilder<CategoryTranslation> b)
    {
        b.HasKey(x => new { x.CategoryId, x.Language });
        b.Property(x => x.Language).HasMaxLength(10).IsUnicode(false).IsRequired();
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.Description).HasMaxLength(500);
    }
}

internal sealed class TagConfiguration : IEntityTypeConfiguration<Tag>
{
    public void Configure(EntityTypeBuilder<Tag> b)
    {
        b.HasIndex(x => x.PublicId).IsUnique();
        b.Property(x => x.Name).HasMaxLength(150).IsRequired();
        b.HasIndex(x => new { x.CategoryId, x.Name }).IsUnique();
        // Target of the questions' (CategoryId, TagId) foreign key.
        b.HasAlternateKey(x => new { x.CategoryId, x.Id });
    }
}

internal sealed class QuestionConfiguration : IEntityTypeConfiguration<Question>
{
    public void Configure(EntityTypeBuilder<Question> b)
    {
        b.Property(x => x.Text).HasMaxLength(1000).IsRequired();
        b.Property(x => x.CorrectAnswer).HasMaxLength(500).IsRequired();
        b.Property(x => x.WrongAnswer1).HasMaxLength(500).IsRequired();
        b.Property(x => x.WrongAnswer2).HasMaxLength(500).IsRequired();
        b.Property(x => x.WrongAnswer3).HasMaxLength(500).IsRequired();

        b.HasOne(x => x.Category).WithMany(x => x.Questions).HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        // (CategoryId, TagId) → Tags(CategoryId, Id): the database itself rejects a tag from another category.
        b.HasOne(x => x.Tag).WithMany(x => x.Questions)
            .HasForeignKey(x => new { x.CategoryId, x.TagId })
            .HasPrincipalKey(x => new { x.CategoryId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);

        // A picture in use cannot be deleted; remove it from the questions first.
        b.HasOne(x => x.Image).WithMany().HasForeignKey(x => x.ImageId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.CorrectAnswerImage).WithMany().HasForeignKey(x => x.CorrectAnswerImageId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.WrongAnswer1Image).WithMany().HasForeignKey(x => x.WrongAnswer1ImageId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.WrongAnswer2Image).WithMany().HasForeignKey(x => x.WrongAnswer2ImageId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.WrongAnswer3Image).WithMany().HasForeignKey(x => x.WrongAnswer3ImageId).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => new { x.CategoryId, x.TagId, x.Level });
        b.HasIndex(x => x.Level);
        b.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Questions_Level", "\"Level\" BETWEEN 1 AND 5");
            t.HasCheckConstraint("CK_Questions_Type", "\"Type\" BETWEEN 0 AND 2");
        });
    }
}

internal sealed class MediaAssetConfiguration : IEntityTypeConfiguration<MediaAsset>
{
    public void Configure(EntityTypeBuilder<MediaAsset> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.ContentType).HasMaxLength(100).IsUnicode(false).IsRequired();
        b.Property(x => x.Data).IsRequired();
        b.Property(x => x.Sha256).HasMaxLength(64).IsFixedLength().IsUnicode(false).IsRequired();
        b.HasIndex(x => x.Sha256).IsUnique();
        b.Property(x => x.Name).HasMaxLength(200);
        b.Property(x => x.SourceUrl).HasMaxLength(1000);
        b.Property(x => x.License).HasMaxLength(100);
        b.Property(x => x.Author).HasMaxLength(200);
    }
}

internal sealed class UserQuestionHistoryConfiguration : IEntityTypeConfiguration<UserQuestionHistory>
{
    public void Configure(EntityTypeBuilder<UserQuestionHistory> b)
    {
        b.HasKey(x => new { x.UserId, x.QuestionId });
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Question).WithMany().HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => x.QuestionId);
    }
}

internal sealed class PlayedGameConfiguration : IEntityTypeConfiguration<PlayedGame>
{
    public void Configure(EntityTypeBuilder<PlayedGame> b)
    {
        b.HasIndex(x => x.PublicId).IsUnique();
        b.Property(x => x.RoomCode).HasMaxLength(10).IsRequired();
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.HasIndex(x => x.FinishedAtUtc);
    }
}

internal sealed class PlayedGamePlayerConfiguration : IEntityTypeConfiguration<PlayedGamePlayer>
{
    public void Configure(EntityTypeBuilder<PlayedGamePlayer> b)
    {
        b.Property(x => x.DisplayName).HasMaxLength(40).IsRequired();
        b.HasOne(x => x.PlayedGame).WithMany(x => x.Players).HasForeignKey(x => x.PlayedGameId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => new { x.PlayedGameId, x.UserId }).IsUnique();
        b.HasIndex(x => x.UserId);
    }
}
