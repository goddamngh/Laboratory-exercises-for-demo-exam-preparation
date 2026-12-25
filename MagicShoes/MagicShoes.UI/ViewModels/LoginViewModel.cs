using System.ComponentModel;
using System.Runtime.CompilerServices;
using MagicShoes.Core.Session;
using MagicShoes.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace MagicShoes.UI.ViewModels;

public class LoginViewModel : INotifyPropertyChanged
{
    private string _login = string.Empty;

    public string Login
    {
        get => _login;
        set { _login = value; OnPropertyChanged(); }
    }

    public bool TryLogin(out string error)
    {
        error = string.Empty;

        if (string.IsNullOrWhiteSpace(Login))
        {
            error = "Введите логин.";
            return false;
        }

        try
        {
            using var db = App.CreateContext();
            var user = db.Users
                .Include(u => u.Role)
                .FirstOrDefault(u => u.Login == Login.Trim());

            if (user is null)
            {
                error = "Пользователь с таким логином не найден.";
                return false;
            }

            UserSession.CurrentUser = user;
            return true;
        }
        catch (Exception ex)
        {
            error = $"Ошибка подключения к базе данных: {ex.Message}";
            return false;
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}