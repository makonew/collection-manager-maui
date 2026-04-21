using CollectionManager.Models;
using CollectionManager.ViewModels;

namespace CollectionManager.Views;

public partial class AddEditCollectionPage : ContentPage
{
    private readonly Collection? _editingCollection;
    private readonly List<(Entry nameEntry, Picker typePicker, Entry optionsEntry, Label optionsLabel)> _customColumnRows = new();

    public AddEditCollectionPage(Collection? editingCollection)
    {
        InitializeComponent();
        _editingCollection = editingCollection;

        if (editingCollection != null)
        {
            Title = "Edit collection";
            SaveButton.Text = "Save changes";
            PopulateForm(editingCollection);
        }
    }

    private void PopulateForm(Collection collection)
    {
        EmojiEntry.Text = collection.IconEmoji;
        NameEntry.Text = collection.Name;
        CategoryEntry.Text = collection.Category;
        DescriptionEditor.Text = collection.Description;

        foreach (var col in collection.CustomColumns)
            AddCustomColumnRow(col);
    }

    private void OnEmojiPresetClicked(object sender, EventArgs e)
    {
        if (sender is Button btn && btn.CommandParameter is string emoji)
            EmojiEntry.Text = emoji;
    }

    private void OnCategoryPickerChanged(object sender, EventArgs e)
    {
        if (CategoryPicker.SelectedItem is string selected)
            CategoryEntry.Text = selected;
    }

    private void OnAddCustomColumnClicked(object sender, EventArgs e)
    {
        AddCustomColumnRow(null);
    }

    private void AddCustomColumnRow(CustomColumnDefinition? existing)
    {
        var rowFrame = new Frame
        {
            BackgroundColor = Color.FromArgb("#1E2A45"),
            BorderColor = Color.FromArgb("#2A3550"),
            CornerRadius = 12,
            Padding = 12,
            HasShadow = false,
            Margin = new Thickness(0, 4)
        };

        var rowGrid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = new GridLength(130) },
                new ColumnDefinition { Width = new GridLength(36) }
            },
            ColumnSpacing = 8
        };

        var nameEntry = new Entry
        {
            Placeholder = "Column name",
            BackgroundColor = Color.FromArgb("#0F3460"),
            TextColor = Color.FromArgb("#F0F0F5"),
            PlaceholderColor = Color.FromArgb("#606880"),
            FontSize = 14,
            HeightRequest = 44,
            Text = existing?.Name ?? ""
        };

        var typePicker = new Picker
        {
            BackgroundColor = Color.FromArgb("#0F3460"),
            TextColor = Color.FromArgb("#F0F0F5"),
            FontSize = 13,
            HeightRequest = 44,
            Title = "Typ"
        };
        typePicker.Items.Add("Text");
        typePicker.Items.Add("Count");
        typePicker.Items.Add("Worth");
        typePicker.SelectedIndex = existing != null ? (int)existing.Type : 0;

        var optionsLabel = new Label
        {
            Text = "Values (separate with comma):",
            FontSize = 12,
            TextColor = Color.FromArgb("#A0A8C0"),
            IsVisible = existing?.Type == CustomColumnType.SelectValues
        };

        var optionsEntry = new Entry
        {
            Placeholder = "np. New,Used",
            BackgroundColor = Color.FromArgb("#0F3460"),
            TextColor = Color.FromArgb("#F0F0F5"),
            PlaceholderColor = Color.FromArgb("#606880"),
            FontSize = 13,
            HeightRequest = 44,
            IsVisible = existing?.Type == CustomColumnType.SelectValues,
            Text = existing?.SelectOptions != null ? string.Join(",", existing.SelectOptions) : ""
        };

        typePicker.SelectedIndexChanged += (s, e) =>
        {
            var isSelect = typePicker.SelectedIndex == 2;
            optionsLabel.IsVisible = isSelect;
            optionsEntry.IsVisible = isSelect;
        };

        var removeBtn = new Button
        {
            Text = "x",
            FontSize = 14,
            BackgroundColor = Color.FromArgb("#E85D50"),
            TextColor = Color.FromArgb("#F0F0F5"),
            WidthRequest = 36,
            HeightRequest = 44,
            CornerRadius = 10,
            Padding = new Thickness(0)
        };

        var colStack = new StackLayout { Spacing = 4 };
        colStack.Children.Add(nameEntry);
        colStack.Children.Add(optionsLabel);
        colStack.Children.Add(optionsEntry);

        rowGrid.Add(colStack, 0, 0);
        rowGrid.Add(typePicker, 1, 0);
        rowGrid.Add(removeBtn, 2, 0);

        rowFrame.Content = rowGrid;

        removeBtn.Clicked += (s, e) =>
        {
            CustomColumnsStack.Children.Remove(rowFrame);
            var row = _customColumnRows.FirstOrDefault(r => r.nameEntry == nameEntry);
            _customColumnRows.Remove(row);
        };

        CustomColumnsStack.Children.Add(rowFrame);
        _customColumnRows.Add((nameEntry, typePicker, optionsEntry, optionsLabel));
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NameEntry.Text))
        {
            await DisplayAlert("Error", "Collection name is required.", "OK");
            return;
        }

        var collection = _editingCollection ?? new Collection();
        collection.Name = NameEntry.Text.Trim();
        collection.Category = CategoryEntry.Text?.Trim() ?? "";
        collection.Description = DescriptionEditor.Text?.Trim() ?? "";
        collection.IconEmoji = string.IsNullOrWhiteSpace(EmojiEntry.Text) ? "📦" : EmojiEntry.Text.Trim();

        collection.CustomColumns.Clear();
        foreach (var (nameEntry, typePicker, optionsEntry, _) in _customColumnRows)
        {
            if (string.IsNullOrWhiteSpace(nameEntry.Text)) continue;
            var colDef = new CustomColumnDefinition
            {
                Name = nameEntry.Text.Trim(),
                Type = typePicker.SelectedIndex switch
                {
                    1 => CustomColumnType.Number,
                    2 => CustomColumnType.SelectValues,
                    _ => CustomColumnType.Text
                }
            };
            if (colDef.Type == CustomColumnType.SelectValues && !string.IsNullOrWhiteSpace(optionsEntry.Text))
                colDef.SelectOptions = optionsEntry.Text.Split(',', StringSplitOptions.RemoveEmptyEntries)
                                                        .Select(s => s.Trim()).ToList();
            collection.CustomColumns.Add(colDef);
        }

        await App.MainViewModel.AddOrUpdateCollectionAsync(collection);
        await Navigation.PopAsync();
    }
}
