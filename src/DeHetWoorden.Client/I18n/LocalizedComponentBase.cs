using Microsoft.AspNetCore.Components;

namespace DeHetWoorden.Client.I18n;

/// <summary>Something that shows texts and must re-render when the interface language changes.</summary>
public interface ILanguageAware
{
    void LanguageChanged();
}

/// <summary>
/// Base class of every component (set with @inherits in _Imports.razor). When the language changes,
/// the component re-renders in place: the page keeps its state (a training session, a live game connection)
/// instead of reloading.
/// </summary>
public abstract class LocalizedComponentBase : ComponentBase, ILanguageAware
{
    [Inject] private Loc Language { get; set; } = default!;

    private bool _tracked;

    public override Task SetParametersAsync(ParameterView parameters)
    {
        if (!_tracked)
        {
            Language.Track(this);
            _tracked = true;
        }

        return base.SetParametersAsync(parameters);
    }

    void ILanguageAware.LanguageChanged() => _ = InvokeAsync(StateHasChanged);
}
