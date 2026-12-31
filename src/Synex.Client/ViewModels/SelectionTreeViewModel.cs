using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Synex.Client.Localization;
using Synex.Core.Settings.Catalog;
using Synex.Core.Settings.Selection;

namespace Synex.Client.ViewModels;

/// <summary>A setting row of the selection tree.</summary>
public sealed class SettingLeafViewModel : ObservableObject
{
    private readonly Action _changed;
    private bool _isChecked;

    public SettingLeafViewModel(ClassifiedSettingEntry entry, bool isChecked, string note, Action changed)
    {
        Entry = entry;
        Note = note;
        _isChecked = isChecked;
        _changed = changed;
    }

    public ClassifiedSettingEntry Entry { get; }

    public string Name => Entry.Label ?? Entry.Entry.Path.ToString();

    public string Value => Entry.Entry.RawValue;

    public string Note { get; }

    public bool IsChecked
    {
        get => _isChecked;
        set
        {
            if (SetProperty(ref _isChecked, value))
            {
                _changed();
            }
        }
    }

    /// <summary>Sets the value without reporting back, for bulk changes.</summary>
    public void SetSilently(bool value) => SetProperty(ref _isChecked, value, nameof(IsChecked));

    public override string ToString() => Name;
}

/// <summary>A category row with its settings.</summary>
public sealed class CategoryNodeViewModel : ObservableObject
{
    private readonly SelectionTreeViewModel _tree;
    private bool _isExpanded;

    public CategoryNodeViewModel(SelectionTreeViewModel tree, string name)
    {
        _tree = tree;
        Name = name;
        ToggleCommand = new RelayCommand(() => IsExpanded = !IsExpanded);
    }

    public string Name { get; }

    public List<SettingLeafViewModel> Leaves { get; } = [];

    public IRelayCommand ToggleCommand { get; }

    public string CountText => $"({Leaves.Count(l => l.IsChecked)}/{Leaves.Count})";

    /// <summary>True, false, or null when only part of the category is ticked.</summary>
    public bool? IsChecked
    {
        get => SelectionTreeViewModel.StateOf(Leaves);
        // WPF reports a click on an indeterminate box as false; it means "select all".
        set => _tree.SetAll(Leaves, value == true || IsChecked is null);
    }

    public bool IsExpanded
    {
        get => _isExpanded;
        set
        {
            if (SetProperty(ref _isExpanded, value))
            {
                OnPropertyChanged(nameof(ExpandGlyph));
                _tree.ShowLeaves(this);
            }
        }
    }

    /// <summary>Accessible name of the expand button.</summary>
    public string ExpandName => _tree.ExpandName(Name);

    public string ExpandGlyph => IsExpanded ? "▾" : "◂";

    public void Refresh()
    {
        OnPropertyChanged(nameof(IsChecked));
        OnPropertyChanged(nameof(CountText));
    }

    public override string ToString() => Name;
}

/// <summary>
/// A two-level tri-state tree (category, setting), flattened into
/// <see cref="Rows"/> so a single virtualized list can show large files.
/// </summary>
public sealed class SelectionTreeViewModel : ObservableObject
{
    private readonly ILocalizationService _localization;
    private readonly List<CategoryNodeViewModel> _categories = [];
    private bool _bulkChange;

    public SelectionTreeViewModel(ILocalizationService localization)
    {
        _localization = localization;
    }

    /// <summary>Raised after any tick changes.</summary>
    public event EventHandler? SelectionChanged;

    public ObservableCollection<object> Rows { get; } = [];

    public string AllText => _localization.GetString("Category.All");

    public string ExpandName(string category) =>
        string.Format(_localization.GetString("Apply.Expand"), category);

    public bool? AllChecked
    {
        get => StateOf(Leaves.ToList());
        set => SetAll(Leaves.ToList(), value == true || AllChecked is null);
    }

    public SettingsSelection Selection =>
        SettingsSelection.Of(Leaves.Where(l => l.IsChecked).Select(l => l.Entry.Entry.Id));

    private IEnumerable<SettingLeafViewModel> Leaves => _categories.SelectMany(c => c.Leaves);

    public void Load(IReadOnlyList<ClassifiedSettingEntry> entries, SettingsSelection selection)
    {
        _categories.Clear();
        Rows.Clear();

        var machineNote = _localization.GetString("Viewer.MachineSpecific");

        foreach (var node in SettingSelectionTree.Build(entries, selection).Categories)
        {
            var category = new CategoryNodeViewModel(this, _localization.GetString($"Category.{node.Category}"));
            category.Leaves.AddRange(node.Leaves.Select(leaf => new SettingLeafViewModel(
                leaf.Entry,
                leaf.IsSelected,
                leaf.Entry.IsMachineSpecific ? machineNote : string.Empty,
                Changed)));
            _categories.Add(category);
            Rows.Add(category);
        }

        Changed();
    }

    public static bool? StateOf(IReadOnlyCollection<SettingLeafViewModel> leaves)
    {
        var selected = leaves.Count(l => l.IsChecked);
        return selected == 0 ? false : selected == leaves.Count ? true : null;
    }

    public void SetAll(IEnumerable<SettingLeafViewModel> leaves, bool value)
    {
        _bulkChange = true;
        foreach (var leaf in leaves)
        {
            leaf.SetSilently(value);
        }

        _bulkChange = false;
        Changed();
    }

    /// <summary>Adds or removes a category's rows below it, keeping the scroll position.</summary>
    public void ShowLeaves(CategoryNodeViewModel category)
    {
        var index = Rows.IndexOf(category) + 1;
        foreach (var leaf in category.Leaves)
        {
            if (category.IsExpanded)
            {
                Rows.Insert(index++, leaf);
            }
            else
            {
                Rows.Remove(leaf);
            }
        }
    }

    private void Changed()
    {
        if (_bulkChange)
        {
            return;
        }

        foreach (var category in _categories)
        {
            category.Refresh();
        }

        OnPropertyChanged(nameof(AllChecked));
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }
}
