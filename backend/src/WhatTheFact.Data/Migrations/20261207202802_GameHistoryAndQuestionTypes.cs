using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WhatTheFact.Data.Migrations
{
    /// <inheritdoc />
    public partial class GameHistoryAndQuestionTypes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Type",
                table: "Questions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "PlayedGames",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoomCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    QuizId = table.Column<long>(type: "bigint", nullable: true),
                    CategoryId = table.Column<long>(type: "bigint", nullable: true),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FinishedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    QuestionCount = table.Column<int>(type: "int", nullable: false),
                    QuestionsPlayed = table.Column<int>(type: "int", nullable: false),
                    PlayerCount = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    PublicId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayedGames", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlayedGames_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Categories",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PlayedGames_Quizzes_QuizId",
                        column: x => x.QuizId,
                        principalTable: "Quizzes",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "PlayedGamePlayers",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PlayedGameId = table.Column<long>(type: "bigint", nullable: false),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Score = table.Column<int>(type: "int", nullable: false),
                    Rank = table.Column<int>(type: "int", nullable: false),
                    PlacementPoints = table.Column<int>(type: "int", nullable: false),
                    MaxPlacementPoints = table.Column<int>(type: "int", nullable: false),
                    IsWinner = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayedGamePlayers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlayedGamePlayers_PlayedGames_PlayedGameId",
                        column: x => x.PlayedGameId,
                        principalTable: "PlayedGames",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PlayedGamePlayers_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PlayedGamePlayers_PlayedGameId_UserId",
                table: "PlayedGamePlayers",
                columns: new[] { "PlayedGameId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlayedGamePlayers_UserId",
                table: "PlayedGamePlayers",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_PlayedGames_CategoryId",
                table: "PlayedGames",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_PlayedGames_FinishedAtUtc",
                table: "PlayedGames",
                column: "FinishedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_PlayedGames_PublicId",
                table: "PlayedGames",
                column: "PublicId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlayedGames_QuizId",
                table: "PlayedGames",
                column: "QuizId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PlayedGamePlayers");

            migrationBuilder.DropTable(
                name: "PlayedGames");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "Questions");
        }
    }
}
