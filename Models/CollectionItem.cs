namespace CollectionManager.Models;

using System.ComponentModel;
using System.Runtime.CompilerServices;

public enum ItemStatus
{
    New,
    Used,
    ForSale,
    Sold,
    WantToBuy
}

public enum CustomColumnType
{
    Text,
    Number,
    SelectValues
}

public class CustomColumnDefinition
{
    public string Name { get; set; } = string.Empty;
    public CustomColumnType Type { get; set; } = CustomColumnType.Text;
    public List<string> SelectOptions { get; set; } = new();

    public string Serialize()
    {
        var options = string.Join("|", SelectOptions);
        return $"{Name}§{(int)Type}§{options}";
    }

    public static CustomColumnDefinition Deserialize(string data)
    {
        var parts = data.Split('§');
        var def = new CustomColumnDefinition
        {
            Name = parts.Length > 0 ? parts[0] : "",
            Type = parts.Length > 1 && int.TryParse(parts[1], out var t) ? (CustomColumnType)t : CustomColumnType.Text
        };
        if (parts.Length > 2 && !string.IsNullOrEmpty(parts[2]))
            def.SelectOptions = parts[2].Split('|').ToList();
        return def;
    }
}

public class CollectionItem : INotifyPropertyChanged
{
    private string _id = Guid.NewGuid().ToString();
    private string _name = string.Empty;
    private ItemStatus _status = ItemStatus.New;
    private decimal _price = 0;
    private int _rating = 5;
    private string _comment = string.Empty;
    private string _imagePath = string.Empty;
    private DateTime _dateAdded = DateTime.Now;
    private Dictionary<string, string> _customValues = new();

    public string Id
    {
        get => _id;
        set { _id = value; OnPropertyChanged(); }
    }

    public string Name
    {
        get => _name;
        set { _name = value; OnPropertyChanged(); }
    }

    public ItemStatus Status
    {
        get => _status;
        set { _status = value; OnPropertyChanged(); }
    }

    public decimal Price
    {
        get => _price;
        set { _price = value; OnPropertyChanged(); }
    }

    public int Rating
    {
        get => _rating;
        set { _rating = value; OnPropertyChanged(); }
    }

    public string Comment
    {
        get => _comment;
        set { _comment = value; OnPropertyChanged(); }
    }

    public string ImagePath
    {
        get => _imagePath;
        set { _imagePath = value; OnPropertyChanged(); }
    }

    public DateTime DateAdded
    {
        get => _dateAdded;
        set { _dateAdded = value; OnPropertyChanged(); }
    }

    public Dictionary<string, string> CustomValues
    {
        get => _customValues;
        set { _customValues = value; OnPropertyChanged(); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    public string Serialize()
    {
        var customPart = string.Join("¶", CustomValues.Select(kv => $"{EscapeField(kv.Key)}={EscapeField(kv.Value)}"));
        return string.Join("│",
            EscapeField(Id),
            EscapeField(Name),
            (int)Status,
            Price.ToString("F2", System.Globalization.CultureInfo.InvariantCulture),
            Rating,
            EscapeField(Comment),
            EscapeField(ImagePath),
            DateAdded.ToString("yyyy-MM-dd HH:mm:ss"),
            customPart
        );
    }

    public static CollectionItem? Deserialize(string line)
    {
        if (string.IsNullOrWhiteSpace(line)) return null;
        var parts = line.Split('│');
        if (parts.Length < 8) return null;

        var item = new CollectionItem
        {
            Id = UnescapeField(parts[0]),
            Name = UnescapeField(parts[1]),
            Status = int.TryParse(parts[2], out var s) ? (ItemStatus)s : ItemStatus.New,
            Price = decimal.TryParse(parts[3], System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out var p) ? p : 0,
            Rating = int.TryParse(parts[4], out var r) ? r : 5,
            Comment = UnescapeField(parts[5]),
            ImagePath = UnescapeField(parts[6]),
            DateAdded = DateTime.TryParse(parts[7], out var d) ? d : DateTime.Now
        };

        if (parts.Length > 8 && !string.IsNullOrEmpty(parts[8]))
        {
            foreach (var pair in parts[8].Split('¶'))
            {
                var eqIdx = pair.IndexOf('=');
                if (eqIdx > 0)
                {
                    var key = UnescapeField(pair[..eqIdx]);
                    var val = UnescapeField(pair[(eqIdx + 1)..]);
                    item.CustomValues[key] = val;
                }
            }
        }

        return item;
    }

    private static string EscapeField(string s) =>
        s.Replace("\\", "\\\\").Replace("│", "\\|").Replace("¶", "\\P").Replace("\n", "\\n");

    private static string UnescapeField(string s) =>
        s.Replace("\\n", "\n").Replace("\\P", "¶").Replace("\\|", "│").Replace("\\\\", "\\");
}
