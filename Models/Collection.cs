namespace CollectionManager.Models;

public class Collection
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;
    public string IconEmoji { get; set; } = "📦";
    public DateTime DateCreated { get; set; } = DateTime.Now;
    public List<CollectionItem> Items { get; set; } = new();
    public List<CustomColumnDefinition> CustomColumns { get; set; } = new();

    public int TotalCount => Items.Count;
    public int OwnedCount => Items.Count(i => i.Status != ItemStatus.Sold && i.Status != ItemStatus.WantToBuy);
    public int SoldCount => Items.Count(i => i.Status == ItemStatus.Sold);
    public int ForSaleCount => Items.Count(i => i.Status == ItemStatus.ForSale);
    public int WantCount => Items.Count(i => i.Status == ItemStatus.WantToBuy);
    public decimal TotalValue => Items.Where(i => i.Status != ItemStatus.Sold).Sum(i => i.Price);


    public string SerializeHeader()
    {
        return $"COLLECTION|{Id}|{EscapeField(Name)}|{EscapeField(Category)}|{EscapeField(Description)}|{EscapeField(IconEmoji)}|{DateCreated:yyyy-MM-dd HH:mm:ss}";
    }


    public string SerializeCustomColumns()
    {
        return "COLUMNS|" + string.Join("~", CustomColumns.Select(c => c.Serialize()));
    }

    private static string EscapeField(string s) =>
        s.Replace("\\", "\\\\").Replace("|", "\\|").Replace("\n", "\\n");

    private static string UnescapeField(string s) =>
        s.Replace("\\n", "\n").Replace("\\|", "|").Replace("\\\\", "\\");

    public static Collection? DeserializeHeader(string line)
    {
        if (!line.StartsWith("COLLECTION|")) return null;
        var parts = line[11..].Split('|');
        if (parts.Length < 6) return null;

        return new Collection
        {
            Id = parts[0],
            Name = UnescapeField(parts[1]),
            Category = UnescapeField(parts[2]),
            Description = UnescapeField(parts[3]),
            IconEmoji = UnescapeField(parts[4]),
            DateCreated = DateTime.TryParse(parts[5], out var d) ? d : DateTime.Now
        };
    }

    public static List<CustomColumnDefinition> DeserializeCustomColumns(string line)
    {
        if (!line.StartsWith("COLUMNS|")) return new();
        var data = line[8..];
        if (string.IsNullOrEmpty(data)) return new();
        return data.Split('~', StringSplitOptions.RemoveEmptyEntries)
                   .Select(CustomColumnDefinition.Deserialize)
                   .ToList();
    }
}
