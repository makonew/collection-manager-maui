using CollectionManager.Models;
using CollectionManager.Services;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace CollectionManager.ViewModels;

public class CollectionDetailViewModel : INotifyPropertyChanged
{
    private readonly DataService _dataService;
    private Collection _collection = new();
    private string _searchText = string.Empty;
    private ObservableCollection<CollectionItem> _filteredItems = new();

    public Collection Collection
    {
        get => _collection;
        set
        {
            _collection = value;
            OnPropertyChanged();
            RefreshItems();
            OnPropertyChanged(nameof(SummaryText));
        }
    }

    public ObservableCollection<CollectionItem> FilteredItems
    {
        get => _filteredItems;
        private set { _filteredItems = value; OnPropertyChanged(); }
    }

    public string SearchText
    {
        get => _searchText;
        set { _searchText = value; OnPropertyChanged(); RefreshItems(); }
    }

    public string SummaryText =>
        $"Total: {Collection.TotalCount} | Owned: {Collection.OwnedCount} | Sold: {Collection.SoldCount} | For sale: {Collection.ForSaleCount} | Wanted: {Collection.WantCount}";

    public ICommand DeleteItemCommand { get; }
    public ICommand SaveCollectionCommand { get; }

    public CollectionDetailViewModel(DataService dataService)
    {
        _dataService = dataService;
        DeleteItemCommand = new Command<CollectionItem>(async (item) => await DeleteItemAsync(item));
        SaveCollectionCommand = new Command(async () => await SaveAsync());
    }

    public void RefreshItems()
    {
        var query = _collection.Items.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(_searchText))
            query = query.Where(i => i.Name.Contains(_searchText, StringComparison.OrdinalIgnoreCase)
                                  || i.Comment.Contains(_searchText, StringComparison.OrdinalIgnoreCase));

        query = query.OrderBy(i => i.Status == ItemStatus.Sold ? 1 : 0)
                     .ThenBy(i => i.Name);

        FilteredItems = new ObservableCollection<CollectionItem>(query);
        OnPropertyChanged(nameof(SummaryText));
    }

    public async Task AddItemAsync(CollectionItem item)
    {
        _collection.Items.Add(item);
        await SaveAsync();
        RefreshItems();
    }

    public async Task UpdateItemAsync(CollectionItem updatedItem)
    {
        var existing = _collection.Items.FirstOrDefault(i => i.Id == updatedItem.Id);
        if (existing != null)
        {
            var idx = _collection.Items.IndexOf(existing);
            _collection.Items[idx] = updatedItem;
        }
        else
        {
            _collection.Items.Add(updatedItem);
        }
        await SaveAsync();
        RefreshItems();
    }

    private async Task DeleteItemAsync(CollectionItem item)
    {
        _collection.Items.Remove(item);
        await SaveAsync();
        RefreshItems();
    }

    public async Task SaveAsync()
    {
        await _dataService.SaveCollectionAsync(_collection);
        OnPropertyChanged(nameof(SummaryText));
    }

    public bool ItemNameExists(string name, string? excludeId = null)
    {
        return _collection.Items.Any(i =>
            i.Name.Equals(name, StringComparison.OrdinalIgnoreCase) &&
            (excludeId == null || i.Id != excludeId));
    }

    public async Task<string> ExportAsync() => await _dataService.ExportCollectionAsync(_collection);

    public async Task<(int added, int skipped)> ImportAsync(string filePath)
    {
        var (_, added, skipped) = await _dataService.ImportCollectionAsync(filePath, _collection);
        RefreshItems();
        return (added, skipped);
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}