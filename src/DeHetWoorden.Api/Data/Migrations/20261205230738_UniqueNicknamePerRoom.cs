using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DeHetWoorden.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class UniqueNicknamePerRoom : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Written by hand: EF cannot set a collation on an index column for SQLite,
            // and "Anna" and "anna" must count as the same nickname.
            migrationBuilder.Sql(
                """CREATE UNIQUE INDEX "IX_Participants_RoomId_Nickname" ON "Participants" ("RoomId", "Nickname" COLLATE NOCASE);""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Participants_RoomId_Nickname",
                table: "Participants");
        }
    }
}
