using CollectionManager.Models;
using CollectionManager.Services;
using CollectionManager.ViewModels;
using System.Diagnostics;

namespace CollectionManager.Views;

public partial class MainPage : ContentPage
{
    private readonly MainViewModel _viewModel;
    private readonly DataService _dataService;

    public MainPage()
    {
        InitializeComponent();
        _viewModel = App.MainViewModel;
        _dataService = App.DataService;

        DataPathLabel.Text = $"📁 {_dataService.DataDirectory}";
        Debug.WriteLine($"[MainPage] DataDirectory = {_dataService.DataDirectory}");
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadCollectionsAsync();
    }

    private async Task LoadCollectionsAsync()
    {
        LoadingIndicator.IsVisible = true;
        LoadingIndicator.IsRunning = true;

        await _viewModel.LoadCollectionsAsync();

        CollectionsView.ItemsSource = _viewModel.Collections;
        EmptyState.IsVisible = _viewModel.Collections.Count == 0;

        LoadingIndicator.IsVisible = false;
        LoadingIndicator.IsRunning = false;
    }

    private async void OnCollectionTapped(object sender, EventArgs e)
    {
        if (e is TappedEventArgs tappedEvent && tappedEvent.Parameter is Collection collection)
        {
            await Navigation.PushAsync(new CollectionDetailPage(collection));
        }
    }

    private async void OnAddCollectionClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new AddEditCollectionPage(null));
    }

    private async void OnDeleteCollectionClicked(object sender, EventArgs e)
    {
        if (sender is Button btn && btn.CommandParameter is Collection collection)
        {
            bool confirm = await DisplayAlert(
                "Usuń kolekcję",
                $"Czy na pewno chcesz usunąć kolekcję \"{collection.Name}\"?\nTa operacja jest nieodwracalna.",
                "Usuń",
                "Anuluj");

            if (confirm)
            {
                await _dataService.DeleteCollectionAsync(collection.Id);
                _viewModel.Collections.Remove(collection);
                CollectionsView.ItemsSource = null;
                CollectionsView.ItemsSource = _viewModel.Collections;
                EmptyState.IsVisible = _viewModel.Collections.Count == 0;
            }
        }
    }

    private async void OnImportClicked(object sender, EventArgs e)
    {
        try
        {
            var result = await FilePicker.PickAsync(new PickOptions
            {
                PickerTitle = "Wybierz plik eksportu (.txt)",
                FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
                {
                    { DevicePlatform.iOS, new[] { "public.plain-text" } },
                    { DevicePlatform.Android, new[] { "text/plain" } },
                    { DevicePlatform.WinUI, new[] { ".txt" } },
                    { DevicePlatform.macOS, new[] { "txt" } },
                })
            });

            if (result == null) return;

            var (imported, added, skipped) = await _dataService.ImportCollectionAsync(result.FullPath);

            if (imported != null)
            {
                await DisplayAlert("Import zakończony",
                    $"Zaimportowano kolekcję: {imported.Name}\nDodano: {added} przedmiotów\nPominięto (duplikaty): {skipped}",
                    "OK");
                await LoadCollectionsAsync();
            }
            else
            {
                await DisplayAlert("Błąd importu", "Nie udało się odczytać pliku kolekcji.", "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Błąd", $"Błąd podczas importu: {ex.Message}", "OK");
        }
    }
}
