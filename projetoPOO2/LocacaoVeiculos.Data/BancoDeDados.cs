using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace LocacaoVeiculos.Data;

/// <summary>Ponto único de criação do contexto e aplicação das migrations.</summary>
public static class BancoDeDados
{
    // SQL Server LocalDB (vem com o Visual Studio). Aparece no "Pesquisador de Objetos do SQL Server".
    public const string StringConexao =
        @"Server=(localdb)\MSSQLLocalDB;Database=LocacaoVeiculos;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True";

    public static AppDbContext CriarContexto()
    {
        var opcoes = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(StringConexao)
            .Options;

        return new AppDbContext(opcoes);
    }

    /// <summary>Cria/atualiza o banco aplicando as migrations (Code First).</summary>
    public static void AplicarMigrations(AppDbContext contexto)
    {
        if (!contexto.Database.GetMigrations().Any())
            throw new InvalidOperationException(
                "Nenhuma migration encontrada. Rode: dotnet ef migrations add Inicial --project LocacaoVeiculos.Data");

        contexto.Database.Migrate();
    }
}

/// <summary>
/// Usado só pelo comando "dotnet ef" para gerar migrations sem depender do projeto WinForms
/// (funciona no Windows e no Mac).
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args) => BancoDeDados.CriarContexto();
}
