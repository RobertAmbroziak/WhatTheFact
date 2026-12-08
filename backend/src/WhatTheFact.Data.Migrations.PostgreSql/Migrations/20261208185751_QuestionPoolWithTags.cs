using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace WhatTheFact.Data.Migrations.PostgreSql.Migrations
{
    /// <inheritdoc />
    public partial class QuestionPoolWithTags : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The built-in seed (test quiz, its pictures, the ten categories) is gone from the code: remove its rows
            // before the questions get a required tag. Users, sessions and the game history stay.
            migrationBuilder.Sql("DELETE FROM \"Answers\";");
            migrationBuilder.Sql("DELETE FROM \"UserQuestionHistory\";");
            migrationBuilder.Sql("DELETE FROM \"Questions\";");
            migrationBuilder.Sql("UPDATE \"PlayedGames\" SET \"QuizId\" = NULL, \"CategoryId\" = NULL;");
            migrationBuilder.Sql("DELETE FROM \"Quizzes\";");
            migrationBuilder.Sql("DELETE FROM \"CategoryTranslations\";");
            migrationBuilder.Sql("DELETE FROM \"Categories\";");
            migrationBuilder.Sql("DELETE FROM \"MediaAssets\";");

            migrationBuilder.DropForeignKey(
                name: "FK_PlayedGames_Categories_CategoryId",
                table: "PlayedGames");

            migrationBuilder.DropForeignKey(
                name: "FK_PlayedGames_Quizzes_QuizId",
                table: "PlayedGames");

            migrationBuilder.DropForeignKey(
                name: "FK_Questions_Quizzes_QuizId",
                table: "Questions");

            migrationBuilder.DropTable(
                name: "Answers");

            migrationBuilder.DropTable(
                name: "Quizzes");

            migrationBuilder.DropIndex(
                name: "IX_Questions_CategoryId_Difficulty",
                table: "Questions");

            migrationBuilder.DropIndex(
                name: "IX_Questions_PublicId",
                table: "Questions");

            migrationBuilder.DropIndex(
                name: "IX_Questions_QuizId_Order",
                table: "Questions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Questions_Difficulty",
                table: "Questions");

            migrationBuilder.DropIndex(
                name: "IX_PlayedGames_CategoryId",
                table: "PlayedGames");

            migrationBuilder.DropIndex(
                name: "IX_PlayedGames_QuizId",
                table: "PlayedGames");

            migrationBuilder.DropIndex(
                name: "IX_Categories_Slug",
                table: "Categories");

            migrationBuilder.DropColumn(
                name: "Difficulty",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "PublicId",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "QuizId",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "CategoryId",
                table: "PlayedGames");

            migrationBuilder.DropColumn(
                name: "QuizId",
                table: "PlayedGames");

            migrationBuilder.DropColumn(
                name: "Slug",
                table: "Categories");

            migrationBuilder.RenameColumn(
                name: "Order",
                table: "Questions",
                newName: "Level");

            migrationBuilder.AddColumn<string>(
                name: "CorrectAnswer",
                table: "Questions",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "CorrectAnswerImageId",
                table: "Questions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "TagId",
                table: "Questions",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<string>(
                name: "WrongAnswer1",
                table: "Questions",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "WrongAnswer1ImageId",
                table: "Questions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WrongAnswer2",
                table: "Questions",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "WrongAnswer2ImageId",
                table: "Questions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WrongAnswer3",
                table: "Questions",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "WrongAnswer3ImageId",
                table: "Questions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Author",
                table: "MediaAssets",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "License",
                table: "MediaAssets",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceUrl",
                table: "MediaAssets",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Tags",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CategoryId = table.Column<long>(type: "bigint", nullable: false),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tags", x => x.Id);
                    table.UniqueConstraint("AK_Tags_CategoryId_Id", x => new { x.CategoryId, x.Id });
                    table.ForeignKey(
                        name: "FK_Tags_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Questions_CategoryId_TagId_Level",
                table: "Questions",
                columns: new[] { "CategoryId", "TagId", "Level" });

            migrationBuilder.CreateIndex(
                name: "IX_Questions_CorrectAnswerImageId",
                table: "Questions",
                column: "CorrectAnswerImageId");

            migrationBuilder.CreateIndex(
                name: "IX_Questions_Level",
                table: "Questions",
                column: "Level");

            migrationBuilder.CreateIndex(
                name: "IX_Questions_WrongAnswer1ImageId",
                table: "Questions",
                column: "WrongAnswer1ImageId");

            migrationBuilder.CreateIndex(
                name: "IX_Questions_WrongAnswer2ImageId",
                table: "Questions",
                column: "WrongAnswer2ImageId");

            migrationBuilder.CreateIndex(
                name: "IX_Questions_WrongAnswer3ImageId",
                table: "Questions",
                column: "WrongAnswer3ImageId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Questions_Level",
                table: "Questions",
                sql: "\"Level\" BETWEEN 1 AND 5");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Questions_Type",
                table: "Questions",
                sql: "\"Type\" BETWEEN 0 AND 2");

            migrationBuilder.CreateIndex(
                name: "IX_Tags_CategoryId_Name",
                table: "Tags",
                columns: new[] { "CategoryId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tags_PublicId",
                table: "Tags",
                column: "PublicId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Questions_MediaAssets_CorrectAnswerImageId",
                table: "Questions",
                column: "CorrectAnswerImageId",
                principalTable: "MediaAssets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Questions_MediaAssets_WrongAnswer1ImageId",
                table: "Questions",
                column: "WrongAnswer1ImageId",
                principalTable: "MediaAssets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Questions_MediaAssets_WrongAnswer2ImageId",
                table: "Questions",
                column: "WrongAnswer2ImageId",
                principalTable: "MediaAssets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Questions_MediaAssets_WrongAnswer3ImageId",
                table: "Questions",
                column: "WrongAnswer3ImageId",
                principalTable: "MediaAssets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Questions_Tags_CategoryId_TagId",
                table: "Questions",
                columns: new[] { "CategoryId", "TagId" },
                principalTable: "Tags",
                principalColumns: new[] { "CategoryId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Questions_MediaAssets_CorrectAnswerImageId",
                table: "Questions");

            migrationBuilder.DropForeignKey(
                name: "FK_Questions_MediaAssets_WrongAnswer1ImageId",
                table: "Questions");

            migrationBuilder.DropForeignKey(
                name: "FK_Questions_MediaAssets_WrongAnswer2ImageId",
                table: "Questions");

            migrationBuilder.DropForeignKey(
                name: "FK_Questions_MediaAssets_WrongAnswer3ImageId",
                table: "Questions");

            migrationBuilder.DropForeignKey(
                name: "FK_Questions_Tags_CategoryId_TagId",
                table: "Questions");

            migrationBuilder.DropTable(
                name: "Tags");

            migrationBuilder.DropIndex(
                name: "IX_Questions_CategoryId_TagId_Level",
                table: "Questions");

            migrationBuilder.DropIndex(
                name: "IX_Questions_CorrectAnswerImageId",
                table: "Questions");

            migrationBuilder.DropIndex(
                name: "IX_Questions_Level",
                table: "Questions");

            migrationBuilder.DropIndex(
                name: "IX_Questions_WrongAnswer1ImageId",
                table: "Questions");

            migrationBuilder.DropIndex(
                name: "IX_Questions_WrongAnswer2ImageId",
                table: "Questions");

            migrationBuilder.DropIndex(
                name: "IX_Questions_WrongAnswer3ImageId",
                table: "Questions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Questions_Level",
                table: "Questions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Questions_Type",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "CorrectAnswer",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "CorrectAnswerImageId",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "TagId",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "WrongAnswer1",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "WrongAnswer1ImageId",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "WrongAnswer2",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "WrongAnswer2ImageId",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "WrongAnswer3",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "WrongAnswer3ImageId",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "Author",
                table: "MediaAssets");

            migrationBuilder.DropColumn(
                name: "License",
                table: "MediaAssets");

            migrationBuilder.DropColumn(
                name: "SourceUrl",
                table: "MediaAssets");

            migrationBuilder.RenameColumn(
                name: "Level",
                table: "Questions",
                newName: "Order");

            migrationBuilder.AddColumn<int>(
                name: "Difficulty",
                table: "Questions",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "PublicId",
                table: "Questions",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<long>(
                name: "QuizId",
                table: "Questions",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "CategoryId",
                table: "PlayedGames",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "QuizId",
                table: "PlayedGames",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Slug",
                table: "Categories",
                type: "character varying(100)",
                unicode: false,
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "Answers",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ImageId = table.Column<Guid>(type: "uuid", nullable: true),
                    QuestionId = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    IsCorrect = table.Column<bool>(type: "boolean", nullable: false),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Order = table.Column<int>(type: "integer", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Text = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Answers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Answers_MediaAssets_ImageId",
                        column: x => x.ImageId,
                        principalTable: "MediaAssets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Answers_Questions_QuestionId",
                        column: x => x.QuestionId,
                        principalTable: "Questions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Quizzes",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AuthorUserId = table.Column<long>(type: "bigint", nullable: true),
                    AnswersPerQuestion = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    IsPublished = table.Column<bool>(type: "boolean", nullable: false),
                    Language = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Quizzes", x => x.Id);
                    table.CheckConstraint("CK_Quizzes_AnswersPerQuestion", "\"AnswersPerQuestion\" BETWEEN 2 AND 6");
                    table.ForeignKey(
                        name: "FK_Quizzes_Users_AuthorUserId",
                        column: x => x.AuthorUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Questions_CategoryId_Difficulty",
                table: "Questions",
                columns: new[] { "CategoryId", "Difficulty" });

            migrationBuilder.CreateIndex(
                name: "IX_Questions_PublicId",
                table: "Questions",
                column: "PublicId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Questions_QuizId_Order",
                table: "Questions",
                columns: new[] { "QuizId", "Order" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Questions_Difficulty",
                table: "Questions",
                sql: "\"Difficulty\" BETWEEN 1 AND 5");

            migrationBuilder.CreateIndex(
                name: "IX_PlayedGames_CategoryId",
                table: "PlayedGames",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_PlayedGames_QuizId",
                table: "PlayedGames",
                column: "QuizId");

            migrationBuilder.CreateIndex(
                name: "IX_Categories_Slug",
                table: "Categories",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Answers_ImageId",
                table: "Answers",
                column: "ImageId");

            migrationBuilder.CreateIndex(
                name: "IX_Answers_PublicId",
                table: "Answers",
                column: "PublicId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Answers_QuestionId",
                table: "Answers",
                column: "QuestionId");

            migrationBuilder.CreateIndex(
                name: "IX_Quizzes_AuthorUserId",
                table: "Quizzes",
                column: "AuthorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Quizzes_PublicId",
                table: "Quizzes",
                column: "PublicId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_PlayedGames_Categories_CategoryId",
                table: "PlayedGames",
                column: "CategoryId",
                principalTable: "Categories",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_PlayedGames_Quizzes_QuizId",
                table: "PlayedGames",
                column: "QuizId",
                principalTable: "Quizzes",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Questions_Quizzes_QuizId",
                table: "Questions",
                column: "QuizId",
                principalTable: "Quizzes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
