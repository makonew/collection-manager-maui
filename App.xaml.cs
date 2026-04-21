using CollectionManager.Services;
using CollectionManager.ViewModels;
using CollectionManager.Views;

namespace CollectionManager;

public partial class App : Application
{
    public static DataService DataService { get; private set; } = null!;
    public static MainViewModel MainViewModel { get; private set; } = null!;

    public App()
    {
        InitializeComponent();

        DataService = new DataService();
        MainViewModel = new MainViewModel(DataService);

        MainPage = new NavigationPage(new MainPage())
        {
            BarBackgroundColor = Color.FromArgb("#16213E"),
            BarTextColor = Color.FromArgb("#F0F0F5")
        };
    }
}
