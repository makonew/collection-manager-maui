using CollectionManager.Models;
using CollectionManager.Services;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace CollectionManager.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    private readonly DataService _dataService;
    private bool _isLoading;

    public ObservableCollection<Collection> Collections { get; } = new();

    public bool IsLoading
    {
        get => _isLoading;
        set { _isLoading = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsNotLoading)); }
    }

    public bool IsNotLoading => !_isLoading;
    public bool IsEmpty => !IsLoading && Collections.Count == 0;

    public string DataPath => _dataService.DataDirectory;

    public ICommand LoadCollectionsCommand { get; }
    public ICommand DeleteCollectionCommand { get; }

    public MainViewModel(DataService dataService)
    {
        _dataService = dataService;
        LoadCollectionsCommand = new Command(async () => await LoadCollectionsAsync());
        DeleteCollectionCommand = new Command<Collection>(async (c) => await DeleteCollectionAsync(c));
    }

    public async Task LoadCollectionsAsync()
    {
        IsLoading = true;
        Collections.Clear();

        var collections = await _dataService.LoadAllCollectionsAsync();
        foreach (var c in collections)
            Collections.Add(c);

        IsLoading = false;
        OnPropertyChanged(nameof(IsEmpty));
    }

    public async Task AddOrUpdateCollectionAsync(Collection collection)
    {
        await _dataService.SaveCollectionAsync(collection);
        var existing = Collections.FirstOrDefault(c => c.Id == collection.Id);
        if (existing != null)
        {
            var idx = Collections.IndexOf(existing);
            Collections[idx] = collection;
        }
        else
        {
            Collections.Add(collection);
        }
        OnPropertyChanged(nameof(IsEmpty));
    }

    private async Task DeleteCollectionAsync(Collection collection)
    {
        await _dataService.DeleteCollectionAsync(collection.Id);
        Collections.Remove(collection);
        OnPropertyChanged(nameof(IsEmpty));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
