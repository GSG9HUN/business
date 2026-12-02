using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DC_bot.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSkipVoteProjection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "skip_vote_count",
                table: "guild_playback_state",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "skip_votes_required",
                table: "guild_playback_state",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "skip_votes_updated_at_utc",
                table: "guild_playback_state",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "skip_vote_count",
                table: "guild_playback_state");

            migrationBuilder.DropColumn(
                name: "skip_votes_required",
                table: "guild_playback_state");

            migrationBuilder.DropColumn(
                name: "skip_votes_updated_at_utc",
                table: "guild_playback_state");
        }
    }
}
