using DeHetWoorden.Client.Theory;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace DeHetWoorden.Client.Components;

/// <summary>A lesson text (see <see cref="TheoryMarkup.Text"/>) with the Dutch fragments of its block put in.</summary>
public sealed class TheoryText : ComponentBase
{
    [Parameter, EditorRequired] public string Text { get; set; } = "";

    [Parameter] public IReadOnlyList<string> Dutch { get; set; } = [];

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        foreach (var segment in TheoryMarkup.Text(Text))
        {
            builder.OpenRegion(0);
            if (segment.Bold) builder.OpenElement(0, "strong");
            if (segment.Kind == SegmentKind.Dutch)
            {
                builder.OpenRegion(1);
                DutchText.Render(builder, Dutch[segment.Index]);
                builder.CloseRegion();
            }
            else
            {
                builder.AddContent(2, segment.Text);
            }

            if (segment.Bold) builder.CloseElement();
            builder.CloseRegion();
        }
    }
}
