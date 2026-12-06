using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DeHetWoorden.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSpanishArabicChineseTranslations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TranslationAr",
                table: "Words",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TranslationEs",
                table: "Words",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TranslationZh",
                table: "Words",
                type: "TEXT",
                nullable: true);

            // Existing databases already hold the starter words: give them these translations too
            // (only where they are still empty, so an admin's own translations are kept).
            foreach (var (text, spanish, arabic, chinese) in StarterWords)
            {
                foreach (var (column, value) in new[] { ("TranslationEs", spanish), ("TranslationAr", arabic), ("TranslationZh", chinese) })
                {
                    migrationBuilder.Sql(
                        $"UPDATE \"Words\" SET \"{column}\" = '{value}' WHERE \"Text\" = '{text}' AND \"{column}\" IS NULL;");
                }
            }
        }

        // A copy of words.csv as it was when this migration was written:
        // a migration must do the same thing whenever it runs, so it does not read the current file.
        private static readonly (string Text, string Spanish, string Arabic, string Chinese)[] StarterWords =
        [
                ("huis", "casa", "منزل", "房子"),
                ("deur", "puerta", "باب", "门"),
                ("raam", "ventana", "نافذة", "窗户"),
                ("tafel", "mesa", "طاولة", "桌子"),
                ("stoel", "silla", "كرسي", "椅子"),
                ("keuken", "cocina", "مطبخ", "厨房"),
                ("bed", "cama", "سرير", "床"),
                ("boek", "libro", "كتاب", "书"),
                ("school", "escuela", "مدرسة", "学校"),
                ("les", "clase", "درس", "课"),
                ("universiteit", "universidad", "جامعة", "大学"),
                ("leraar", "profesor", "معلّم", "老师"),
                ("werk", "trabajo", "عمل", "工作"),
                ("kantoor", "oficina", "مكتب", "办公室"),
                ("vergadering", "reunión", "اجتماع", "会议"),
                ("gesprek", "conversación", "محادثة", "谈话"),
                ("man", "hombre", "رجل", "男人"),
                ("vrouw", "mujer", "امرأة", "女人"),
                ("kind", "niño", "طفل", "孩子"),
                ("meisje", "niña", "فتاة", "女孩"),
                ("broodje", "panecillo", "رغيف صغير", "小面包"),
                ("brood", "pan", "خبز", "面包"),
                ("kaas", "queso", "جبن", "奶酪"),
                ("appel", "manzana", "تفاحة", "苹果"),
                ("melk", "leche", "حليب", "牛奶"),
                ("water", "agua", "ماء", "水"),
                ("eten", "comida", "طعام", "食物"),
                ("stad", "ciudad", "مدينة", "城市"),
                ("gebouw", "edificio", "مبنى", "建筑"),
                ("museum", "museo", "متحف", "博物馆"),
                ("station", "estación", "محطة", "车站"),
                ("trein", "tren", "قطار", "火车"),
                ("fiets", "bicicleta", "دراجة", "自行车"),
                ("auto", "coche", "سيارة", "汽车"),
                ("jaar", "año", "سنة", "年"),
                ("week", "semana", "أسبوع", "星期"),
                ("dag", "día", "يوم", "天"),
                ("boom", "árbol", "شجرة", "树"),
                ("weer", "tiempo", "طقس", "天气"),
                ("land", "país", "بلد", "国家"),
                ("vrijheid", "libertad", "حرية", "自由"),
                ("informatie", "información", "معلومات", "信息"),
                ("toerisme", "turismo", "سياحة", "旅游业")
        ];

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TranslationAr",
                table: "Words");

            migrationBuilder.DropColumn(
                name: "TranslationEs",
                table: "Words");

            migrationBuilder.DropColumn(
                name: "TranslationZh",
                table: "Words");
        }
    }
}
