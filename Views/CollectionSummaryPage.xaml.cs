using CollectionManager.Models;

namespace CollectionManager.Views;

public partial class CollectionSummaryPage : ContentPage
{
    private readonly Collection _collection;

    private static readonly Dictionary<ItemStatus, string> StatusLabels = new()
    {
        { ItemStatus.New,       "Nowy" },
        { ItemStatus.Used,    "Używany" },
        { ItemStatus.ForSale, "Na sprzedaż" },
        { ItemStatus.Sold,  "Sprzedany" },
        { ItemStatus.WantToBuy,  "Chcę kupić" },
    };

    private static readonly Dictionary<ItemStatus, Color> StatusColors = new()
    {
        { ItemStatus.New,       Color.FromArgb("#4ECDC4") },
        { ItemStatus.Used,    Color.FromArgb("#A0A8C0") },
        { ItemStatus.ForSale, Color.FromArgb("#E8A838") },
        { ItemStatus.Sold,  Color.FromArgb("#606880") },
        { ItemStatus.WantToBuy,  Color.FromArgb("#E85D50") },
    };

    public CollectionSummaryPage(Collection collection)
    {
        InitializeComponent();
        _collection = collection;
        BuildSummary();
    }

    private void BuildSummary()
    {
        var c = _collection;

        CollectionTitle.Text = $"{c.IconEmoji} {c.Name}";
        CollectionCategory.Text = c.Category;
        DateLabel.Text = $"Kolekcja utworzona: {c.DateCreated:dd.MM.yyyy}";

        TotalCountLabel.Text = c.TotalCount.ToString();
        OwnedCountLabel.Text = c.OwnedCount.ToString();
        SoldCountLabel.Text = c.SoldCount.ToString();
        ForSaleCountLabel.Text = c.ForSaleCount.ToString();
        WantCountLabel.Text = c.WantCount.ToString();
        TotalValueLabel.Text = $"{c.TotalValue:N2} zł";

        var ratedItems = c.Items.Where(i => i.Rating > 0).ToList();
        AvgRatingLabel.Text = ratedItems.Count > 0
            ? $"{ratedItems.Average(i => i.Rating):F1}/10"
            : "–";

        // Paski statusów
        StatusBarsStack.Children.Clear();
        if (c.TotalCount > 0)
        {
            foreach (var status in Enum.GetValues<ItemStatus>())
            {
                int count = c.Items.Count(i => i.Status == status);
                if (count == 0) continue;

                double ratio = (double)count / c.TotalCount;
                var color = StatusColors.GetValueOrDefault(status, Color.FromArgb("#606880"));

                var row = new Grid
                {
                    ColumnDefinitions =
                    {
                        new ColumnDefinition { Width = new GridLength(110) },
                        new ColumnDefinition { Width = GridLength.Star },
                        new ColumnDefinition { Width = new GridLength(40) }
                    },
                    ColumnSpacing = 10
                };

                row.Add(new Label
                {
                    Text = StatusLabels[status],
                    FontSize = 13,
                    TextColor = color,
                    VerticalOptions = LayoutOptions.Center
                }, 0, 0);

                var barBg = new Frame
                {
                    BackgroundColor = Color.FromArgb("#1E2A45"),
                    CornerRadius = 6,
                    Padding = 0,
                    HasShadow = false,
                    HeightRequest = 16,
                    VerticalOptions = LayoutOptions.Center
                };

                var barFill = new BoxView
                {
                    Color = color,
                    CornerRadius = 6,
                    HeightRequest = 16,
                    HorizontalOptions = LayoutOptions.Start,
                    WidthRequest = 0 // będzie ustawione po renderze
                };

                barBg.Content = barFill;
                row.Add(barBg, 1, 0);

                // Ustaw szerokość paska po zmierzeniu
                barBg.SizeChanged += (s, e) =>
                {
                    barFill.WidthRequest = barBg.Width * ratio;
                };

                row.Add(new Label
                {
                    Text = count.ToString(),
                    FontSize = 13,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = color,
                    HorizontalOptions = LayoutOptions.End,
                    VerticalOptions = LayoutOptions.Center
                }, 2, 0);

                StatusBarsStack.Children.Add(row);
            }
        }
        else
        {
            StatusBarsStack.Children.Add(new Label
            {
                Text = "Brak przedmiotów w kolekcji.",
                Style = (Style)Application.Current!.Resources["SubtitleLabel"]
            });
        }

        // Top 3 najlepiej ocenianych
        TopItemsStack.Children.Clear();
        var top3 = c.Items
            .Where(i => i.Status != ItemStatus.Sold)
            .OrderByDescending(i => i.Rating)
            .Take(3)
            .ToList();

        if (top3.Count == 0)
        {
            TopItemsStack.Children.Add(new Label
            {
                Text = "Brak ocenionych przedmiotów.",
                Style = (Style)Application.Current!.Resources["SubtitleLabel"]
            });
        }
        else
        {
            string[] medals = { "🥇", "🥈", "🥉" };
            for (int i = 0; i < top3.Count; i++)
            {
                var item = top3[i];
                var row = new Frame
                {
                    BackgroundColor = Color.FromArgb("#0F3460"),
                    BorderColor = Color.FromArgb("#2A3550"),
                    CornerRadius = 12,
                    Padding = new Thickness(12, 8),
                    HasShadow = false
                };

                var grid = new Grid
                {
                    ColumnDefinitions =
                    {
                        new ColumnDefinition { Width = new GridLength(36) },
                        new ColumnDefinition { Width = GridLength.Star },
                        new ColumnDefinition { Width = new GridLength(60) }
                    }
                };

                grid.Add(new Label
                {
                    Text = medals[i],
                    FontSize = 24,
                    VerticalOptions = LayoutOptions.Center,
                    HorizontalOptions = LayoutOptions.Center
                }, 0, 0);

                grid.Add(new Label
                {
                    Text = item.Name,
                    FontSize = 15,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#F0F0F5"),
                    VerticalOptions = LayoutOptions.Center,
                    Margin = new Thickness(8, 0, 0, 0)
                }, 1, 0);

                grid.Add(new Label
                {
                    Text = $"⭐ {item.Rating}/10",
                    FontSize = 14,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#4ECDC4"),
                    VerticalOptions = LayoutOptions.Center,
                    HorizontalOptions = LayoutOptions.End
                }, 2, 0);

                row.Content = grid;
                TopItemsStack.Children.Add(row);
            }
        }
    }
}
