using CollectionManager.Models;
using System.Diagnostics;

namespace CollectionManager.Services;

public class DataService
{
    private readonly string _dataDirectory;
    private readonly string _indexFilePath;

    public DataService()
    {
        _dataDirectory = Path.Combine(FileSystem.AppDataDirectory, "Collections");
        _indexFilePath = Path.Combine(_dataDirectory, "index.txt");

        Directory.CreateDirectory(_dataDirectory);

        Debug.WriteLine($"[CollectionManager] App data path: {_dataDirectory}");
        System.Diagnostics.Trace.WriteLine($"[CollectionManager] DataDirectory = {_dataDirectory}");
    }

    public string DataDirectory => _dataDirectory;

    public async Task<List<Collection>> LoadAllCollectionsAsync()
    {
        var collections = new List<Collection>();

        if (!File.Exists(_indexFilePath))
        {
            Debug.WriteLine("[CollectionManager] Index file not found - first initialization");
            return collections;
        }

        var indexLines = await File.ReadAllLinesAsync(_indexFilePath);

        foreach (var collectionId in indexLines.Where(l => !string.IsNullOrWhiteSpace(l)))
        {
            var collection = await LoadCollectionAsync(collectionId.Trim());
            if (collection != null)
                collections.Add(collection);
        }

        Debug.WriteLine($"[CollectionManager] Loaded {collections.Count} collections from {_dataDirectory}");
        return collections;
    }

    public async Task<Collection?> LoadCollectionAsync(string collectionId)
    {
        var filePath = GetCollectionFilePath(collectionId);
        if (!File.Exists(filePath)) return null;

        Collection? collection = null;

        try
        {
            var lines = await File.ReadAllLinesAsync(filePath);

            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                if (line.StartsWith("COLLECTION|"))
                {
                    collection = Collection.DeserializeHeader(line);
                }
                else if (line.StartsWith("COLUMNS|") && collection != null)
                {
                    collection.CustomColumns = Collection.DeserializeCustomColumns(line);
                }
                else if (line.StartsWith("ITEM|") && collection != null)
                {
                    var item = CollectionItem.Deserialize(line[5..]);
                    if (item != null)
                        collection.Items.Add(item);
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[CollectionManager] Error loading collection {collectionId}: {ex.Message}");
        }

        return collection;
    }

    public async Task SaveCollectionAsync(Collection collection)
    {
        var filePath = GetCollectionFilePath(collection.Id);
        var lines = new List<string>();

        lines.Add(collection.SerializeHeader());
        lines.Add(collection.SerializeCustomColumns());

        foreach (var item in collection.Items)
            lines.Add($"ITEM|{item.Serialize()}");

        await File.WriteAllLinesAsync(filePath, lines);
        await UpdateIndexAsync();

        Debug.WriteLine($"[CollectionManager] Saved collection '{collection.Name}' -> {filePath}");
    }

    public async Task DeleteCollectionAsync(string collectionId)
    {
        var filePath = GetCollectionFilePath(collectionId);
        if (File.Exists(filePath))
            File.Delete(filePath);

        await UpdateIndexAsync();
        Debug.WriteLine($"[CollectionManager] Deleted collection {collectionId}");
    }

    public async Task<string> ExportCollectionAsync(Collection collection)
    {
        var lines = new List<string>();
        lines.Add("# CollectionManager Export v1.0");
        lines.Add($"# Exported: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        lines.Add(collection.SerializeHeader());
        lines.Add(collection.SerializeCustomColumns());

        foreach (var item in collection.Items)
            lines.Add($"ITEM|{item.Serialize()}");

        var content = string.Join(Environment.NewLine, lines);

        var exportPath = Path.Combine(_dataDirectory, $"export_{collection.Id}_{DateTime.Now:yyyyMMdd_HHmmss}.txt");
        await File.WriteAllTextAsync(exportPath, content);

        Debug.WriteLine($"[CollectionManager] Exported collection '{collection.Name}' -> {exportPath}");
        return exportPath;
    }

    public async Task<(Collection? imported, int added, int skipped)> ImportCollectionAsync(string filePath, Collection? existingCollection = null)
    {
        if (!File.Exists(filePath))
            return (null, 0, 0);

        var lines = await File.ReadAllLinesAsync(filePath);
        Collection? imported = null;
        int added = 0, skipped = 0;

        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#")) continue;

            if (line.StartsWith("COLLECTION|"))
                imported = Collection.DeserializeHeader(line);
            else if (line.StartsWith("COLUMNS|") && imported != null)
                imported.CustomColumns = Collection.DeserializeCustomColumns(line);
            else if (line.StartsWith("ITEM|") && imported != null)
            {
                var item = CollectionItem.Deserialize(line[5..]);
                if (item != null) imported.Items.Add(item);
            }
        }

        if (imported == null) return (null, 0, 0);

        if (existingCollection != null)
        {
            var existingIds = existingCollection.Items.Select(i => i.Id).ToHashSet();
            foreach (var item in imported.Items)
            {
                if (!existingIds.Contains(item.Id))
                {
                    existingCollection.Items.Add(item);
                    added++;
                }
                else
                {
                    skipped++;
                }
            }

            var existingColNames = existingCollection.CustomColumns.Select(c => c.Name).ToHashSet();
            foreach (var col in imported.CustomColumns)
            {
                if (!existingColNames.Contains(col.Name))
                    existingCollection.CustomColumns.Add(col);
            }

            await SaveCollectionAsync(existingCollection);
            return (existingCollection, added, skipped);
        }

        await SaveCollectionAsync(imported);
        return (imported, imported.Items.Count, 0);
    }

    private async Task UpdateIndexAsync()
    {
        var collectionFiles = Directory.GetFiles(_dataDirectory, "col_*.txt");
        var ids = collectionFiles
            .Select(f => Path.GetFileNameWithoutExtension(f)[4..])
            .ToList();
        await File.WriteAllLinesAsync(_indexFilePath, ids);
    }

    private string GetCollectionFilePath(string collectionId) =>
        Path.Combine(_dataDirectory, $"col_{collectionId}.txt");
}