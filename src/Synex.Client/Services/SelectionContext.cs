using CommunityToolkit.Mvvm.ComponentModel;
using Synex.Core.Detection;
using Synex.Shared.GameDefinitions;

namespace Synex.Client.Services;

/// <summary>A game together with the account whose settings are being worked on.</summary>
public sealed record GameSelection(GameDefinition Definition, GameAccount Account);

/// <summary>Holds the picker's choice for the later screens (E2 onwards).</summary>
public sealed class SelectionContext : ObservableObject
{
    private GameSelection? _current;

    public GameSelection? Current
    {
        get => _current;
        set => SetProperty(ref _current, value);
    }
}
