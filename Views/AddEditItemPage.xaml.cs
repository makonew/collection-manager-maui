using CollectionManager.Models;

namespace CollectionManager.Views;

public partial class AddEditItemPage : ContentPage
{
    private readonly Collection _collection;
    private readonly CollectionItem? _editingItem;
    private string _selectedImagePath = string.Empty;
    private readonly Dictionary<string, View> _customFieldViews = new();

    public event Action<CollectionItem>? ItemSaved;

    public AddEditItemPage(Collection collection, CollectionItem? editingItem)
    {
        InitializeComponent();
        _collection = collection;
        _editingItem = editingItem;

        if (editingItem != null)
        {
            Title = "Edit Item";
            SaveButton.Text = "Save changes";
            PopulateForm(editingItem);
        }
        else
        {
            StatusPicker.SelectedIndex = 0;
        }

        BuildCustomFields();
    }

    private void PopulateForm(CollectionItem item)
    {
        NameEntry.Text = item.Name;
        StatusPicker.SelectedIndex = (int)item.Status;
        PriceEntry.Text = item.Price.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
        RatingSlider.Value = item.Rating;
        RatingLabel.Text = $"Rating: {item.Rating}/10";
        CommentEditor.Text = item.Comment;
        _selectedImagePath = item.ImagePath;

        if (!string.IsNullOrEmpty(item.ImagePath) && File.Exists(item.ImagePath))
        {
            ImagePreview.Source = ImageSource.FromFile(item.ImagePath);
            ImagePreview.IsVisible = true;
            ClearImageBtn.IsVisible = true;
        }
    }

    private void BuildCustomFields()
    {
        CustomFieldsStack.Children.Clear();
        _customFieldViews.Clear();

        if (_collection.CustomColumns.Count == 0)
        {
            CustomFieldsStack.Children.Add(new Label
            {
                Text = "No custom fields for this collection.\n",
                Style = (Style)Application.Current!.Resources["SubtitleLabel"],
                Margin = new Thickness(0, 4)
            });
            return;
        }

        foreach (var col in _collection.CustomColumns)
        {
            var label = new Label
            {
                Text = col.Name.ToUpper(),
                Style = (Style)Application.Current!.Resources["FormLabel"]
            };
            CustomFieldsStack.Children.Add(label);

            View fieldView;

            switch (col.Type)
            {
                case CustomColumnType.Number:
                    var numEntry = new Entry
                    {
                        Style = (Style)Application.Current!.Resources["StyledEntry"],
                        Placeholder = "0",
                        Keyboard = Keyboard.Numeric,
                        Text = _editingItem?.CustomValues.GetValueOrDefault(col.Name, "") ?? ""
                    };
                    fieldView = numEntry;
                    break;

                case CustomColumnType.SelectValues:
                    var picker = new Picker
                    {
                        Style = (Style)Application.Current!.Resources["StyledPicker"],
                        Title = $"Select {col.Name}"
                    };
                    foreach (var opt in col.SelectOptions)
                        picker.Items.Add(opt);

                    var existingVal = _editingItem?.CustomValues.GetValueOrDefault(col.Name, "");
                    if (!string.IsNullOrEmpty(existingVal))
                    {
                        var idx = col.SelectOptions.IndexOf(existingVal);
                        if (idx >= 0) picker.SelectedIndex = idx;
                    }
                    fieldView = picker;
                    break;

                default: // Text
                    var textEntry = new Entry
                    {
                        Style = (Style)Application.Current!.Resources["StyledEntry"],
                        Placeholder = $"Enter {col.Name}...",
                        Text = _editingItem?.CustomValues.GetValueOrDefault(col.Name, "") ?? ""
                    };
                    fieldView = textEntry;
                    break;
            }

            _customFieldViews[col.Name] = fieldView;
            CustomFieldsStack.Children.Add(fieldView);
        }
    }

    private void OnRatingChanged(object sender, ValueChangedEventArgs e)
    {
        var rating = (int)Math.Round(e.NewValue);
        RatingLabel.Text = $"Rating: {rating}/10";
    }

    private async void OnSelectImageClicked(object sender, EventArgs e)
    {
        try
        {
            var result = await MediaPicker.PickPhotoAsync(new MediaPickerOptions
            {
                Title = "Select item image"
            });

            if (result == null) return;

            var destDir = Path.Combine(FileSystem.AppDataDirectory, "Images");
            Directory.CreateDirectory(destDir);

            var destPath = Path.Combine(destDir, $"{Guid.NewGuid()}{Path.GetExtension(result.FileName)}");
            using var srcStream = await result.OpenReadAsync();
            using var destStream = File.OpenWrite(destPath);
            await srcStream.CopyToAsync(destStream);

            _selectedImagePath = destPath;
            ImagePreview.Source = ImageSource.FromFile(destPath);
            ImagePreview.IsVisible = true;
            ClearImageBtn.IsVisible = true;
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Failed to select image: {ex.Message}", "OK");
        }
    }

    private void OnClearImageClicked(object sender, EventArgs e)
    {
        _selectedImagePath = string.Empty;
        ImagePreview.Source = null;
        ImagePreview.IsVisible = false;
        ClearImageBtn.IsVisible = false;
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NameEntry.Text))
        {
            await DisplayAlert("Error", "Item name is required.", "OK");
            return;
        }

        var item = _editingItem ?? new CollectionItem();
        item.Name = NameEntry.Text.Trim();
        item.Status = (ItemStatus)(StatusPicker.SelectedIndex >= 0 ? StatusPicker.SelectedIndex : 0);
        item.Price = decimal.TryParse(PriceEntry.Text?.Replace(',', '.'),
            System.Globalization.NumberStyles.Any,
            System.Globalization.CultureInfo.InvariantCulture,
            out var p) ? p : 0;
        item.Rating = (int)Math.Round(RatingSlider.Value);
        item.Comment = CommentEditor.Text?.Trim() ?? "";
        item.ImagePath = _selectedImagePath;

        item.CustomValues.Clear();
        foreach (var (colName, view) in _customFieldViews)
        {
            string value = view switch
            {
                Entry entry => entry.Text?.Trim() ?? "",
                Picker picker => picker.SelectedItem?.ToString() ?? "",
                _ => ""
            };
            if (!string.IsNullOrEmpty(value))
                item.CustomValues[colName] = value;
        }

        ItemSaved?.Invoke(item);
        await Navigation.PopAsync();
    }
}
