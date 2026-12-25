using System.Windows;
using MagicShoes.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace MagicShoes.UI;

public partial class App : Application
{
    private const string ConnectionString =
        "Server=localhost;Database=MagicShoesDb;Trusted_Connection=True;TrustServerCertificate=True;";

    public static MagicShoesDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<MagicShoesDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;

        return new MagicShoesDbContext(options);
    }
}