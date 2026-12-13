using DC_bot.Db;
using MelodiasMario.Playback.Persistence.Messaging;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DC_bot.Persistence.Migrations;

[DbContext(typeof(BotDbContext))]
[Migration("20261213090000_AddPlaybackOutbox")]
public sealed class AddPlaybackOutbox : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql(PlaybackOutboxSchema.CreateV1);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("DROP TABLE playback_outbox; DROP TABLE playback_streams;");
}
