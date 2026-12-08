using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DeHetWoorden.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AnswerBelongsToParticipant : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // SQLite cannot add a foreign key to an existing table, so the table is rebuilt.
            // EF's own rebuild turns foreign keys off, which cannot happen inside a transaction;
            // no other table points at Answers, so it is done here by hand, all in the migration's
            // transaction: if anything fails, the database stays as it was.
            //
            // Answers left behind when a reused room code removed its old participants (REVIEW #12)
            // belong to no one and would break the new key, so they go first.
            migrationBuilder.Sql("""
                DELETE FROM "Answers" WHERE "ParticipantId" NOT IN (SELECT "Id" FROM "Participants");

                CREATE TABLE "ef_temp_Answers" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_Answers" PRIMARY KEY AUTOINCREMENT,
                    "AnsweredAt" TEXT NOT NULL,
                    "Chosen" TEXT NOT NULL,
                    "Index" INTEGER NOT NULL,
                    "IsCorrect" INTEGER NOT NULL,
                    "ParticipantId" TEXT NOT NULL,
                    "Points" INTEGER NOT NULL,
                    "ResponseMs" INTEGER NOT NULL,
                    CONSTRAINT "FK_Answers_Participants_ParticipantId" FOREIGN KEY ("ParticipantId") REFERENCES "Participants" ("Id") ON DELETE CASCADE
                );

                INSERT INTO "ef_temp_Answers" ("Id", "AnsweredAt", "Chosen", "Index", "IsCorrect", "ParticipantId", "Points", "ResponseMs")
                SELECT "Id", "AnsweredAt", "Chosen", "Index", "IsCorrect", "ParticipantId", "Points", "ResponseMs"
                FROM "Answers";

                DROP TABLE "Answers";

                ALTER TABLE "ef_temp_Answers" RENAME TO "Answers";

                CREATE INDEX "IX_Answers_ParticipantId" ON "Answers" ("ParticipantId");
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Answers_Participants_ParticipantId",
                table: "Answers");

            migrationBuilder.DropIndex(
                name: "IX_Answers_ParticipantId",
                table: "Answers");
        }
    }
}
