using DeHetWoorden.Client.Theory;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace DeHetWoorden.Client.Components;

/// <summary>
/// Dutch text of a lesson (see <see cref="TheoryMarkup.Dutch"/>): always left to right, also in Arabic, with the
/// articles in their colour. Written in C# rather than Razor so no stray spaces appear between the pieces.
/// </summary>
public sealed class DutchText : ComponentBase
{
    [Parameter, EditorRequired] public string Value { get; set; } = "";

    protected override void BuildRenderTree(RenderTreeBuilder builder) => Render(builder, Value);

    public static void Render(RenderTreeBuilder builder, string dutch)
    {
        builder.OpenElement(0, "bdi");
        builder.AddAttribute(1, "class", "nl");
        builder.AddAttribute(2, "lang", "nl");
        builder.AddAttribute(3, "dir", "ltr");
        foreach (var segment in TheoryMarkup.Dutch(dutch))
        {
            builder.OpenRegion(4);
            if (segment.Bold) builder.OpenElement(0, "strong");
            if (segment.Kind == SegmentKind.Article)
            {
                builder.OpenElement(1, "span");
                builder.AddAttribute(2, "class", segment.ArticleValue == Core.Words.Article.Het ? "het" : "de");
                builder.AddContent(3, segment.Text);
                builder.CloseElement();
            }
            else
            {
                builder.AddContent(4, segment.Text);
            }

            if (segment.Bold) builder.CloseElement();
            builder.CloseRegion();
        }

        builder.CloseElement();
    }
}
