using MagicShoes.Data.Models;

namespace MagicShoes.Core.Session;

public static class UserSession
{
    public static Users? CurrentUser { get; set; }

    public static string FullName =>
        CurrentUser is null
            ? string.Empty
            : $"{CurrentUser.Surname} {CurrentUser.Name} {CurrentUser.Patronymic}";
}