using System.Windows;

namespace MiracleShoe.Desktop.Windows;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
    }

    private async void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        string login = LoginTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(login))
        {
            MessageBox.Show(
                "Введите логин пользователя для входа в систему или нажмите «Продолжить без авторизации (Гость)».",
                "Ошибка ввода",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        try
        {
            var user = await AppService.LoginAsync(login);
            if (user == null)
            {
                MessageBox.Show(
                    $"Пользователь с логином «{login}» не найден. Проверьте правильность ввода логина и повторите попытку.",
                    "Ошибка авторизации",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }

            OrderState.Reset();
            OrderState.CurrentUser = user;
            OpenMainWindow();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось подключиться к базе данных. Проверьте, что SQL Server запущен, и повторите попытку. Подробности: {ex.Message}",
                "Ошибка подключения",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void GuestButton_Click(object sender, RoutedEventArgs e)
    {
        OrderState.Reset();
        OpenMainWindow();
    }

    private void OpenMainWindow()
    {
        MainWindow mainWindow = new();
        mainWindow.Show();
        Close();
    }
}
