using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Panex.Models;
using Panex.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;

namespace Panex.ViewModels;

public partial class MaterialLibraryViewModel : ObservableObject
{
    private readonly PeriodicTableService _ptService;
    private readonly string _userFilePath;

    public event Action<string, string>? ShowAlert;
    public event Func<string, string, string, Task<bool>>? RequestConfirmation;

    [ObservableProperty] private Material? selectedMaterial;
    [ObservableProperty] private Material? selectedLibraryMaterial;
    [ObservableProperty] private string librarySearchText = "";
    [ObservableProperty] private bool showCustomMaterials = false;
    [ObservableProperty] private bool isRenamingCustomMaterial = false;

    public ObservableCollection<Material> Materials { get; } = new();
    public ObservableCollection<Material> MaterialLibrary { get; } = new();
    private readonly LibraryResults _results = new();
    public ObservableCollection<Material> FilteredLibrary => _results;
    private Material[]? _orderedLibrary;

    private string _currentSortColumn = "Name";
    private bool _isSortAscending = true;
    private string _pendingName = "";
    public string PendingName
    {
        get => _pendingName;
        set => SetProperty(ref _pendingName, value);
    }

    public bool IsNotRenamingCustomMaterial => !IsRenamingCustomMaterial;
    public bool HasSelectedLibraryMaterial => SelectedLibraryMaterial != null;
    public bool CanDeleteMaterial => SelectedMaterial != null;

    public MaterialLibraryViewModel(PeriodicTableService ptService)
        : this(ptService, System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Panex", "Data", "Material_User.json")) { }

    internal MaterialLibraryViewModel(PeriodicTableService ptService, string userFilePath)
    {
        _ptService = ptService;
        _userFilePath = userFilePath;
        MaterialLibrary.CollectionChanged += (_, _) => _orderedLibrary = null;
    }

    partial void OnLibrarySearchTextChanged(string value) => ApplyLibraryFilter();
    partial void OnShowCustomMaterialsChanged(bool value) => ApplyLibraryFilter();
    partial void OnIsRenamingCustomMaterialChanged(bool value) => OnPropertyChanged(nameof(IsNotRenamingCustomMaterial));

    partial void OnSelectedLibraryMaterialChanged(Material? value)
    {
        IsRenamingCustomMaterial = false;
        OnPropertyChanged(nameof(HasSelectedLibraryMaterial));
    }

    public void LoadLibraries(IEnumerable<string> jsonFilePaths)
    {
        foreach (var file in jsonFilePaths)
        {
            foreach (var mat in _ptService.LoadMaterialsFromJson(file))
            {
                MaterialLibrary.Add(mat);
            }
        }
        ApplyLibraryFilter();
    }

    public void SortLibrary(string columnName, bool ascending)
    {
        _currentSortColumn = columnName;
        _isSortAscending = ascending;
        _orderedLibrary = null;
        ApplyLibraryFilter();
    }

    private Material[] OrderLibrary()
    {
        IOrderedEnumerable<Material> OrderBy<TKey>(Func<Material, TKey> key) =>
            _isSortAscending ? MaterialLibrary.OrderBy(key) : MaterialLibrary.OrderByDescending(key);

        var ordered = _currentSortColumn switch
        {
            "Category" => OrderBy(m => m.Category).ThenBy(m => m.Name),
            "Density" => OrderBy(m => m.Density ?? 0).ThenBy(m => m.Name),
            "Reference" => OrderBy(m => m.Reference).ThenBy(m => m.Name),
            _ => OrderBy(m => m.Name),
        };
        return ordered.ToArray();
    }

    private void ApplyLibraryFilter()
    {
        var previousSelection = SelectedLibraryMaterial;
        var query = LibrarySearchText.Trim();
        _orderedLibrary ??= OrderLibrary();
        var matches = _orderedLibrary.Where(m =>
            (m.Category == "My Custom Materials") == ShowCustomMaterials &&
            m.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();

        _results.ReplaceAll(matches);
        SelectedLibraryMaterial = previousSelection != null && matches.Contains(previousSelection)
            ? previousSelection : matches.FirstOrDefault();
    }

    // Keep the grid bound to the same collection and rebuild its rows only once.
    private sealed class LibraryResults : ObservableCollection<Material>
    {
        public void ReplaceAll(List<Material> matches)
        {
            if (this.SequenceEqual(matches)) return;
            CheckReentrancy();
            Items.Clear();
            foreach (var material in matches) Items.Add(material);
            OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
            OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
            OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        }
    }

    [RelayCommand]
    private void DeleteMaterial(Material? materialToDelete)
    {
        var target = materialToDelete ?? SelectedMaterial;
        if (target != null)
        {
            Materials.Remove(target);
            if (SelectedMaterial == target) SelectedMaterial = null;
        }
    }

    [RelayCommand]
    private async Task SaveMaterialToLibrary(Material? materialToSave)
    {
        var target = materialToSave ?? SelectedMaterial;
        if (target == null) return;

        try
        {
            var savedCopy = new Material
            {
                Name = target.Name,
                Density = target.Density,
                Category = "My Custom Materials",
                Reference = "Material_User",
                Citation = target.Citation,
                Composition = new Dictionary<Element, double>(target.Composition)
            };

            var existing = MaterialLibrary.FirstOrDefault(m => string.Equals(m.Name, savedCopy.Name, StringComparison.OrdinalIgnoreCase) && m.Category == "My Custom Materials");
            if (existing != null)
            {
                if (RequestConfirmation != null)
                {
                    bool confirm = await RequestConfirmation.Invoke("Overwrite Material", $"A custom material named '{savedCopy.Name}' already exists. Do you want to overwrite it?", "Overwrite");
                    if (!confirm) return;
                }
            }

            SaveCustomLibrary(MaterialLibrary.Where(m => m != existing).Append(savedCopy));
            if (existing != null) MaterialLibrary.Remove(existing);
            MaterialLibrary.Add(savedCopy);
            LibrarySearchText = "";
            ShowCustomMaterials = true;
            ApplyLibraryFilter();
            SelectedLibraryMaterial = savedCopy;

            ShowAlert?.Invoke($"'{savedCopy.Name}' saved to your custom library!", "Success");
        }
        catch (Exception ex)
        {
            ShowAlert?.Invoke($"Could not save material:\n{ex.Message}", "Error");
        }
    }

    private void SaveCustomLibrary(IEnumerable<Material> materials)
    {
        var customMaterials = materials.Where(m => m.Category == "My Custom Materials");
        _ptService.SaveMaterialsToJson(customMaterials, _userFilePath);
    }

    [RelayCommand]
    private void BeginRenameCustomMaterial()
    {
        if (SelectedLibraryMaterial?.Category == "My Custom Materials")
        {
            PendingName = SelectedLibraryMaterial.Name;
            IsRenamingCustomMaterial = true;
        }
    }

    [RelayCommand]
    private void CancelRenameCustomMaterial()
    {
        IsRenamingCustomMaterial = false;
    }

    [RelayCommand]
    private async Task DeleteLibraryMaterial(Material mat)
    {
        if (mat == null || mat.Category != "My Custom Materials") return;
        if (RequestConfirmation != null)
        {
            bool confirm = await RequestConfirmation.Invoke("Delete Custom Material", $"Are you sure you want to permanently delete '{mat.Name}'? This action cannot be undone.", "Delete");
            if (!confirm) return;
        }

        try
        {
            SaveCustomLibrary(MaterialLibrary.Where(m => m != mat));
            MaterialLibrary.Remove(mat);
            ApplyLibraryFilter();
        }
        catch (Exception ex)
        {
            ShowAlert?.Invoke($"Could not delete the material.\n{ex.Message}", "Library error");
        }
    }

    [RelayCommand]
    private void SaveCustomMaterialName()
    {
        var target = SelectedLibraryMaterial;
        if (!IsRenamingCustomMaterial || target?.Category != "My Custom Materials") return;
        string name = PendingName.Trim();
        if (name.Length == 0 || MaterialLibrary.Any(m => m != target && m.Category == target.Category &&
            string.Equals(m.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            ShowAlert?.Invoke("Enter a unique, nonempty name for this material.", "Check material name");
            return;
        }

        string previousName = target.Name;
        target.Name = name;
        try
        {
            SaveCustomLibrary(MaterialLibrary);
        }
        catch (Exception ex)
        {
            target.Name = previousName;
            ShowAlert?.Invoke($"Could not save custom material library:\n{ex.Message}", "Error");
            return;
        }
        IsRenamingCustomMaterial = false;
        _orderedLibrary = null;
        LibrarySearchText = "";
        ApplyLibraryFilter();
        SelectedLibraryMaterial = target;
    }
}
