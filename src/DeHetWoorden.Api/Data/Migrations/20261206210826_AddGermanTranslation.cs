using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DeHetWoorden.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddGermanTranslation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TranslationDe",
                table: "Words",
                type: "TEXT",
                nullable: true);

            // Existing databases already hold the starter words: give them their German translation too
            // (only where it is still empty, so an admin's own translation is kept).
            foreach (var (text, german) in StarterWords)
            {
                migrationBuilder.Sql(
                    $"UPDATE \"Words\" SET \"TranslationDe\" = '{german}' WHERE \"Text\" = '{text}' AND \"TranslationDe\" IS NULL;");
            }
        }

        // A copy of the German column of words.csv as it was when this migration was written:
        // a migration must do the same thing whenever it runs, so it does not read the current file.
        private static readonly (string Text, string German)[] StarterWords =
        [
                ("huis", "Haus"),
                ("deur", "Tür"),
                ("raam", "Fenster"),
                ("tafel", "Tisch"),
                ("stoel", "Stuhl"),
                ("keuken", "Küche"),
                ("bed", "Bett"),
                ("boek", "Buch"),
                ("school", "Schule"),
                ("les", "Unterrichtsstunde"),
                ("universiteit", "Universität"),
                ("leraar", "Lehrer"),
                ("werk", "Arbeit"),
                ("kantoor", "Büro"),
                ("vergadering", "Besprechung"),
                ("gesprek", "Gespräch"),
                ("man", "Mann"),
                ("vrouw", "Frau"),
                ("kind", "Kind"),
                ("meisje", "Mädchen"),
                ("broodje", "Brötchen"),
                ("brood", "Brot"),
                ("kaas", "Käse"),
                ("appel", "Apfel"),
                ("melk", "Milch"),
                ("water", "Wasser"),
                ("eten", "Essen"),
                ("stad", "Stadt"),
                ("gebouw", "Gebäude"),
                ("museum", "Museum"),
                ("station", "Bahnhof"),
                ("trein", "Zug"),
                ("fiets", "Fahrrad"),
                ("auto", "Auto"),
                ("jaar", "Jahr"),
                ("week", "Woche"),
                ("dag", "Tag"),
                ("boom", "Baum"),
                ("weer", "Wetter"),
                ("land", "Land"),
                ("vrijheid", "Freiheit"),
                ("informatie", "Information"),
                ("toerisme", "Tourismus")
        ];

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TranslationDe",
                table: "Words");
        }
    }
}
