using CollectionManager.Models;
using CollectionManager.Services;
using CollectionManager.ViewModels;

namespace CollectionManager.Views;

public partial class CollectionDetailPage : ContentPage
{
    private readonly CollectionDetailViewModel _viewModel;
    private readonly Collection _collection;

    private static readonly Dictionary<ItemStatus, Color> StatusColors = new()
    {
        { ItemStatus.New,       Color.FromArgb("#4ECDC4") },
        { ItemStatus.Used,    Color.FromArgb("#A0A8C0") },
        { ItemStatus.ForSale, Color.FromArgb("#E8A838") },
        { ItemStatus.Sold,  Color.FromArgb("#606880") },
        { ItemStatus.WantToBuy,  Color.FromArgb("#E85D50") },
    };

    private static readonly Dictionary<ItemStatus, string> StatusLabels = new()
    {
        { ItemStatus.New,       "New" },
        { ItemStatus.Used,    "Used" },
        { ItemStatus.ForSale, "For sale" },
        { ItemStatus.Sold,  "Sold" },
        { ItemStatus.WantToBuy,  "want to buy" },
    };

    public CollectionDetailPage(Collection collection)
    {
        InitializeComponent();
        _collection = collection;
        _viewModel = new CollectionDetailViewModel(App.DataService);
        _viewModel.Collection = collection;

        Title = $"{collection.IconEmoji} {collection.Name}";
        BindingContext = _viewModel;

        SetupItemsView();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        RefreshView();
    }

    private void RefreshView()
    {
        _viewModel.RefreshItems();
        SummaryBar.Text = _viewModel.SummaryText;
        SetupItemsView();
    }

    private void SetupItemsView()
    {
        ItemsView.ItemsSource = _viewModel.FilteredItems;
    }

    private View CreateItemRow(CollectionItem item)
    {
        bool isSold = item.Status == ItemStatus.Sold;
        double opacity = isSold ? 0.45 : 1.0;

        var frame = new Frame
        {
            BackgroundColor = Color.FromArgb("#0F3460"),
            BorderColor = Color.FromArgb("#2A3550"),
            CornerRadius = 14,
            Padding = new Thickness(12, 10),
            HasShadow = false,
            Margin = new Thickness(0, 4),
            Opacity = opacity
        };

        var mainGrid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = new GridLength(80) },
                new ColumnDefinition { Width = new GridLength(36) },
                new ColumnDefinition { Width = new GridLength(36) }
            },
            RowDefinitions =
            {
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto }
            },
            ColumnSpacing = 8,
            RowSpacing = 4
        };

        if (!string.IsNullOrEmpty(item.ImagePath) && File.Exists(item.ImagePath))
        {
            var img = new Image
            {
                Source = ImageSource.FromFile(item.ImagePath),
                WidthRequest = 48,
                HeightRequest = 48,
                Aspect = Aspect.AspectFill
            };
            var imgFrame = new Frame
            {
                Content = img,
                CornerRadius = 8,
                Padding = 0,
                IsClippedToBounds = true,
                WidthRequest = 48,
                HeightRequest = 48,
                HasShadow = false,
                BorderColor = Color.FromArgb("#2A3550")
            };
            var imgGrid = new Grid { ColumnDefinitions = { new ColumnDefinition { Width = new GridLength(56) }, new ColumnDefinition { Width = GridLength.Star } } };
            imgGrid.Add(imgFrame, 0, 0);

            var contentStack = BuildItemContentStack(item);
            imgGrid.Add(contentStack, 1, 0);

            frame.Content = BuildRowWithButtons(imgGrid, item);
        }
        else
        {
            var nameLabel = new Label
            {
                Text = item.Name,
                FontSize = 16,
                FontAttributes = FontAttributes.Bold,
                TextColor = isSold ? Color.FromArgb("#606880") : Color.FromArgb("#F0F0F5"),
                LineBreakMode = LineBreakMode.TailTruncation
            };
            mainGrid.Add(nameLabel, 0, 0);

            var statusBadge = new Frame
            {
                BackgroundColor = StatusColors.GetValueOrDefault(item.Status, Color.FromArgb("#606880")),
                CornerRadius = 8,
                Padding = new Thickness(6, 2),
                HasShadow = false
            };
            statusBadge.Content = new Label
            {
                Text = StatusLabels.GetValueOrDefault(item.Status, ""),
                FontSize = 11,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#F0F0F5"),
                HorizontalOptions = LayoutOptions.Center
            };
            mainGrid.Add(statusBadge, 1, 0);

            var detailsLabel = new Label
            {
                FontSize = 13,
                TextColor = Color.FromArgb("#A0A8C0")
            };
            detailsLabel.FormattedText = new FormattedString();
            detailsLabel.FormattedText.Spans.Add(new Span { Text = $"💰 {item.Price:F2} zł  ", TextColor = Color.FromArgb("#E8A838") });
            detailsLabel.FormattedText.Spans.Add(new Span { Text = $"⭐ {item.Rating}/10", TextColor = Color.FromArgb("#4ECDC4") });
            mainGrid.Add(detailsLabel, 0, 1);
            Grid.SetColumnSpan(detailsLabel, 2);

            if (!string.IsNullOrWhiteSpace(item.Comment))
            {
                var commentLabel = new Label
                {
                    Text = $"💬 {item.Comment}",
                    FontSize = 12,
                    TextColor = Color.FromArgb("#606880"),
                    LineBreakMode = LineBreakMode.TailTruncation
                };
                mainGrid.Add(commentLabel, 0, 2);
                Grid.SetColumnSpan(commentLabel, 2);
            }

            if (item.CustomValues.Count > 0)
            {
                var customText = string.Join("  •  ", item.CustomValues.Select(kv => $"{kv.Key}: {kv.Value}"));
                var customLabel = new Label
                {
                    Text = customText,
                    FontSize = 11,
                    TextColor = Color.FromArgb("#A0A8C0"),
                    LineBreakMode = LineBreakMode.TailTruncation
                };
                mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                mainGrid.Add(customLabel, 0, 3);
                Grid.SetColumnSpan(customLabel, 2);
            }

            var editBtn = new Button
            {
                Text = "✏",
                FontSize = 16,
                BackgroundColor = Color.FromArgb("#1E2A45"),
                TextColor = Color.FromArgb("#E8A838"),
                CornerRadius = 8,
                Padding = new Thickness(0),
                WidthRequest = 36,
                HeightRequest = 36
            };
            editBtn.Clicked += OnEditItemClicked;
            editBtn.BindingContext = item;
            mainGrid.Add(editBtn, 2, 0);
            Grid.SetRowSpan(editBtn, 2);

            var deleteBtn = new Button
            {
                Text = "🗑",
                FontSize = 16,
                BackgroundColor = Color.FromArgb("#1E2A45"),
                TextColor = Color.FromArgb("#E85D50"),
                CornerRadius = 8,
                Padding = new Thickness(0),
                WidthRequest = 36,
                HeightRequest = 36
            };
            deleteBtn.Clicked += OnDeleteItemClicked;
            deleteBtn.BindingContext = item;
            mainGrid.Add(deleteBtn, 3, 0);
            Grid.SetRowSpan(deleteBtn, 2);

            frame.Content = mainGrid;
        }

        return frame;
    }

    private StackLayout BuildItemContentStack(CollectionItem item)
    {
        bool isSold = item.Status == ItemStatus.Sold;
        var stack = new StackLayout { Spacing = 2, Margin = new Thickness(8, 0, 0, 0) };

        stack.Children.Add(new Label
        {
            Text = item.Name,
            FontSize = 16,
            FontAttributes = FontAttributes.Bold,
            TextColor = isSold ? Color.FromArgb("#606880") : Color.FromArgb("#F0F0F5")
        });

        var detailLabel = new Label { FontSize = 13 };
        detailLabel.FormattedText = new FormattedString();
        detailLabel.FormattedText.Spans.Add(new Span { Text = $"💰 {item.Price:F2} zł  ", TextColor = Color.FromArgb("#E8A838") });
        detailLabel.FormattedText.Spans.Add(new Span { Text = $"⭐ {item.Rating}/10", TextColor = Color.FromArgb("#4ECDC4") });
        stack.Children.Add(detailLabel);

        return stack;
    }

    private View BuildRowWithButtons(View content, CollectionItem item)
    {
        var outerGrid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = new GridLength(36) },
                new ColumnDefinition { Width = new GridLength(36) }
            }
        };

        outerGrid.Add(content, 0, 0);

        var editBtn = new Button
        {
            Text = "✏",
            FontSize = 16,
            BackgroundColor = Color.FromArgb("#1E2A45"),
            TextColor = Color.FromArgb("#E8A838"),
            CornerRadius = 8,
            Padding = new Thickness(0),
            WidthRequest = 36,
            HeightRequest = 36
        };
        editBtn.Clicked += OnEditItemClicked;
        editBtn.BindingContext = item;
        outerGrid.Add(editBtn, 1, 0);

        var deleteBtn = new Button
        {
            Text = "🗑",
            FontSize = 16,
            BackgroundColor = Color.FromArgb("#1E2A45"),
            TextColor = Color.FromArgb("#E85D50"),
            CornerRadius = 8,
            Padding = new Thickness(0),
            WidthRequest = 36,
            HeightRequest = 36
        };
        deleteBtn.Clicked += OnDeleteItemClicked;
        deleteBtn.BindingContext = item;
        outerGrid.Add(deleteBtn, 2, 0);

        return outerGrid;
    }

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        _viewModel.SearchText = e.NewTextValue;
        SetupItemsView();
    }

    private async void OnAddItemClicked(object sender, EventArgs e)
    {
        var page = new AddEditItemPage(_collection, null);
        page.ItemSaved += async (item) =>
        {
            if (_viewModel.ItemNameExists(item.Name))
            {
                bool proceed = await DisplayAlert(
                    "Duplicated item!",
                    $"Item with name\"{item.Name}\" already exists in collection.\nAre you sure you want to add it again?",
                    "Add anyway",
                    "Cancel");
                if (!proceed) return;
            }
            await _viewModel.AddItemAsync(item);
            RefreshView();
        };
        await Navigation.PushAsync(page);
    }

    private CollectionItem? GetItemFromSender(object sender)
    {
        if (sender is Button btn && btn.BindingContext is CollectionItem item)
            return item;
        return null;
    }

    private async void OnEditItemClicked(object sender, EventArgs e)
    {
        var item = GetItemFromSender(sender);
        if (item == null) return;

        var page = new AddEditItemPage(_collection, item);
        page.ItemSaved += async (updatedItem) =>
        {
            await _viewModel.UpdateItemAsync(updatedItem);
            RefreshView();
        };
        await Navigation.PushAsync(page);
    }

    private async void OnDeleteItemClicked(object sender, EventArgs e)
    {
        var item = GetItemFromSender(sender);
        if (item == null) return;

        bool confirm = await DisplayAlert(
            "Delete item",
            $"Are you sure\"{item.Name}\"?",
            "Delete",
            "Cancel");

        if (confirm)
        {
            _collection.Items.Remove(item);
            await _viewModel.SaveAsync();
            RefreshView();
        }
    }

    private async void OnEditCollectionClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new AddEditCollectionPage(_collection));
    }

    private async void OnSummaryClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new CollectionSummaryPage(_collection));
    }

    private async void OnExportClicked(object sender, EventArgs e)
    {
        try
        {
            var exportPath = await _viewModel.ExportAsync();
            await DisplayAlert("Export finished",
                $"Colection saved to:\n{exportPath}", "OK");

            // Share file
            await Share.RequestAsync(new ShareFileRequest
            {
                Title = $"Export: {_collection.Name}",
                File = new ShareFile(exportPath)
            });
        }
        catch (Exception ex)
        {
            await DisplayAlert("Export error", ex.Message, "OK");
        }
    }

    private async void OnImportClicked(object sender, EventArgs e)
    {
        try
        {
            var result = await FilePicker.PickAsync(new PickOptions
            {
                PickerTitle = "Select export file (.txt)",
                FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
                {
                    { DevicePlatform.iOS, new[] { "public.plain-text" } },
                    { DevicePlatform.Android, new[] { "text/plain" } },
                    { DevicePlatform.WinUI, new[] { ".txt" } },
                    { DevicePlatform.macOS, new[] { "txt" } },
                })
            });

            if (result == null) return;

            var (added, skipped) = await _viewModel.ImportAsync(result.FullPath);
            await DisplayAlert("Import finished",
                $"Added: {added} items\nSkipped (duplicates): {skipped}", "OK");

            RefreshView();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Import error", ex.Message, "OK");
        }
    }
}
