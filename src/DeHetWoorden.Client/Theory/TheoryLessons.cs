using DeHetWoorden.Client.Services;
using DeHetWoorden.Core.Training;

namespace DeHetWoorden.Client.Theory;

/// <summary>
/// The two reading lessons of the Theory section, with all their Dutch. The texts around the Dutch are in
/// TheoryTexts.{Language}.cs. The third part of the section, the dictionary (Pages/Dictionary.razor), is built
/// from the word list.
/// </summary>
public static class TheoryLessons
{
    public static readonly Lesson Basics = new("basics",
    [
        new Paragraph("basics.intro", "**{de}**", "**{het}**"),

        new Heading("basics.genders"),
        new Paragraph("basics.genders.p1", "**{de}**", "**{het}**"),
        new Paragraph("basics.genders.share"),
        new Examples("basics.genders.ex", Ex("{de} stoel"), Ex("{de} vrouw"), Ex("{het} boek"), Ex("{het} huis")),
        new Paragraph("basics.genders.een", "**een**", "een stoel, een boek", "een", "{de}", "{het}"),
        new Tip("basics.genders.tip", "{de}"),

        new Heading("basics.rules"),
        new Paragraph("basics.rules.plural", "{de}"),
        new Examples("basics.rules.plural.ex", Plain("{het} boek → {de} boeken"), Plain("{het} huis → {de} huizen"), Plain("{de} stoel → {de} stoelen")),
        new Paragraph("basics.rules.diminutive", "{het}"),
        new Examples("basics.rules.diminutive.ex", Ex("{de} tafel → {het} tafeltje"), Ex("{de} man → {het} mannetje")),
        new Paragraph("basics.rules.meisje", "**{het} meisje**"),
        new RuleLinks("basics.rules.cards", "-je"),

        new Heading("basics.hints"),
        new Paragraph("basics.hints.p"),
        new Bullet("basics.hints.suffixes", ["**‑heid, ‑ing, ‑tie, ‑teit**", "{de}", "{de} vrijheid, {de} vergadering, {de} informatie, {de} universiteit"], "-heid", "-ing", "-tie", "-teit"),
        new Bullet("basics.hints.people", ["{de}", "{de} man, {de} leraar", "{het} kind, {het} meisje"], "persoon"),
        new Bullet("basics.hints.ge", ["ge-", "{het}", "{het} gesprek, {het} gebouw"], "ge-"),
        new Bullet("basics.hints.um", ["**‑um**", "{het}", "{het} museum"], "-um"),
        new Bullet("basics.hints.isme", ["**‑isme**", "{het}", "{het} toerisme"], "-isme"),
        new Bullet("basics.hints.verbs", ["{het}", "{het} eten", "{het} leven"], "infinitief"),
        new Bullet("basics.hints.more", ["{het} Nederlands, {het} Engels", "{het} goud, {het} ijzer", "{het}"]),

        new Heading("basics.compounds"),
        new Paragraph("basics.compounds.p"),
        new Examples("basics.compounds.ex1", Ex("{het} huis + {de} deur → **{de}** huisdeur")),
        new Examples("basics.compounds.ex2", Ex("{de} school + {het} boek → **{het}** schoolboek")),

        new Heading("basics.pairs"),
        new Paragraph("basics.pairs.p"),
        new Examples("basics.pairs.bal", Ex("{de} bal"), Ex("{het} bal")),
        new Examples("basics.pairs.stof", Ex("{de} stof"), Ex("{het} stof")),
        new Examples("basics.pairs.pad", Ex("{de} pad"), Ex("{het} pad")),
        new Examples("basics.pairs.portier", Ex("{de} portier"), Ex("{het} portier")),

        new Heading("basics.regions"),
        new Paragraph("basics.regions.p"),
        new Paragraph("basics.regions.pronouns", "hij", "hem", "ze/zij", "haar", "{de} kat", "ze", "hij"),
        new Paragraph("basics.regions.both", "{de} filter", "{het} filter", "{de} soort", "{het} soort"),
        new Tip("basics.regions.tip", "{het} filter → dit filter, een fijn filter"),

        new Heading("basics.learn"),
        new Bullet("basics.learn.article", ["stoel", "{de} stoel"]),
        new Bullet("basics.learn.gender", []),
        new Bullet("basics.learn.colour", ["{de}", "{het}"]),
        new Bullet("basics.learn.aloud", ["{het} boek, {het} boek"]),
        new Bullet("basics.learn.often", []),

        new Actions("basics.actions",
            new LessonAction("theory.practise", TrainingLinks.For(TrainingMode.Quick)),
            new LessonAction("rules.title", "rules")),
    ]);

    public static readonly Lesson Grammar = new("grammar",
    [
        new Paragraph("grammar.intro", "**dit goede boek**", "deze goede boek"),
        new Paragraph("grammar.pair", "**{de} stoel**", "**{het} boek**"),
        new Comparison("grammar.table",
            new ComparisonRow("article", "{de} stoel", "{het} boek"),
            new ComparisonRow("plural", "{de} stoelen", "{de} boeken"),
            new ComparisonRow("this", "deze stoel · die stoel", "dit boek · dat boek"),
            new ComparisonRow("which", "{de} stoel die…", "{het} boek dat…"),
            new ComparisonRow("adjDef", "{de} grote stoel", "{het} grote boek"),
            new ComparisonRow("adjEen", "een grote stoel", "een **groot** boek"),
            new ComparisonRow("what", "welke stoel", "welk boek"),
            new ComparisonRow("every", "elke stoel · iedere stoel", "elk boek · ieder boek"),
            new ComparisonRow("our", "onze stoel", "ons boek"),
            new ComparisonRow("pronoun", "hij · hem", "het")),

        new Heading("grammar.plural"),
        new Paragraph("grammar.plural.p", "{het}", "{de}"),
        new Examples("grammar.plural.ex1", Ex("{De} stoel staat in {de} keuken.")),
        new Examples("grammar.plural.ex2", Ex("{Het} boek ligt op tafel.")),
        new Examples("grammar.plural.ex3", Ex("{De} boeken liggen op tafel.")),

        new Heading("grammar.this", "deze, die", "dit, dat"),
        new Paragraph("grammar.this.p", "deze", "die", "dit", "dat"),
        new Examples("grammar.this.ex1", Ex("Is deze stoel vrij?")),
        new Examples("grammar.this.ex2", Ex("Dit boek is van mij.")),
        new Examples("grammar.this.ex3", Ex("Deze boeken zijn nieuw.")),

        new Heading("grammar.which", "die", "dat"),
        new Paragraph("grammar.which.p", "die", "dat"),
        new Examples("grammar.which.ex1", Ex("{De} stoel die in {de} keuken staat, is oud.")),
        new Examples("grammar.which.ex2", Ex("{Het} boek dat ik lees, is spannend.")),

        new Heading("grammar.adjective"),
        new Paragraph("grammar.adjective.with", "{de}", "{het}", "deze/dit", "die/dat", "mijn, jouw, ons"),
        new Examples("grammar.adjective.with.ex", Plain("{de} grote stoel"), Plain("{het} grote boek"), Plain("mijn grote boek")),
        new Paragraph("grammar.adjective.without", "een, geen, elk, ieder, zo'n, welk, veel"),
        new Examples("grammar.adjective.without.ex1", Plain("een grote stoel"), Plain("een **groot** boek")),
        new Examples("grammar.adjective.without.ex2", Plain("geen **groot** boek"), Plain("zo'n **groot** boek"), Plain("elk **groot** boek")),
        new Tip("grammar.adjective.tip", "een grote boek", "een **groot** boek"),
        new Paragraph("grammar.adjective.bare"),
        new Examples("grammar.adjective.bare.ex1", new Example("Ik drink koude melk.", Note: "{de} melk")),
        new Examples("grammar.adjective.bare.ex2", new Example("Ik drink koud water.", Note: "{het} water")),
        new Paragraph("grammar.adjective.never", "een houten stoel", "open", "{de} open deur", "oranje, roze, gratis"),

        new Heading("grammar.what", "welke — welk", "elke — elk"),
        new Examples("grammar.what.ex1", Ex("Welke stoel is vrij?")),
        new Examples("grammar.what.ex2", Ex("Welk boek lees je?")),
        new Examples("grammar.what.ex3", Plain("elke stoel, iedere stoel"), Plain("elk boek, ieder boek")),

        new Heading("grammar.our", "onze — ons"),
        new Examples("grammar.our.ex", Plain("onze stoel"), Plain("ons boek")),
        new Paragraph("grammar.our.plural", "onze", "onze boeken"),

        new Heading("grammar.pronoun", "hij — het"),
        new Paragraph("grammar.pronoun.p", "hij", "het"),
        new Examples("grammar.pronoun.ex1", Ex("Waar is {de} stoel? Hij staat in {de} keuken.")),
        new Examples("grammar.pronoun.ex2", Ex("Waar is {het} boek? Het ligt op tafel.")),
        new Examples("grammar.pronoun.ex3", Ex("Ik zie hem."), Ex("Ik zie het.")),
        new Paragraph("grammar.pronoun.feminine", "ze/zij", "haar"),
        new Examples("grammar.pronoun.feminine.ex", Ex("{De} vergadering? Ze begint om negen uur.")),
        new Paragraph("grammar.pronoun.people"),
        new Examples("grammar.pronoun.people.ex", Ex("{Het} meisje pakt haar tas.")),

        new Tip("grammar.tip"),
        new Paragraph("grammar.practise", "de/het, deze/dit, die/dat"),
        new Actions("grammar.actions",
            new LessonAction("rules.practise", TrainingLinks.For(TrainingMode.Sentences), ArgumentKey: "home.sentence")),
    ]);

    /// <summary>The lessons in reading order.</summary>
    public static readonly IReadOnlyList<Lesson> All = [Basics, Grammar];

    /// <summary>Address of the dictionary (/theory/words), the part of the section that follows the lessons.</summary>
    public const string DictionarySlug = "words";

    /// <summary>The parts of the section in reading order, for "previous / next": the lessons, then the dictionary.</summary>
    public static readonly IReadOnlyList<string> Order = [.. All.Select(l => l.Slug), DictionarySlug];

    public static Lesson? Find(string? slug) => All.FirstOrDefault(l => l.Slug == slug);

    private static Example Ex(string dutch) => new(dutch);

    private static Example Plain(string dutch) => new(dutch, Translated: false);
}
