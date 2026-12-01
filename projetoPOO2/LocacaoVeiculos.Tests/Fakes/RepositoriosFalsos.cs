using LocacaoVeiculos.Core.Models;
using LocacaoVeiculos.Core.Repositories;

namespace LocacaoVeiculos.Tests.Fakes;

// Repositórios em memória usados no lugar do banco.
// Como os controllers dependem só das interfaces (DIP), dá para testar
// as regras de negócio sem SQL Server e sem Entity Framework.

public class ClienteRepositorioFalso : IClienteRepository
{
    private readonly List<Cliente> _clientes = new();

    public ClienteRepositorioFalso(params Cliente[] clientes) => _clientes.AddRange(clientes);

    public IReadOnlyList<Cliente> ListarTodos() => _clientes;

    public Cliente? ObterPorId(int id) => _clientes.FirstOrDefault(c => c.Id == id);
}

public class CategoriaRepositorioFalso : ICategoriaRepository
{
    public List<Categoria> Categorias { get; } = new();

    public CategoriaRepositorioFalso(params Categoria[] categorias) => Categorias.AddRange(categorias);

    public IReadOnlyList<Categoria> ListarTodos() => Categorias;
    public Categoria? ObterPorId(int id) => Categorias.FirstOrDefault(c => c.Id == id);
    public void Adicionar(Categoria entidade) => Categorias.Add(entidade);
    public void Atualizar(Categoria entidade) { }
    public void Remover(int id) => Categorias.RemoveAll(c => c.Id == id);
    public bool PossuiVeiculos(int categoriaId) => false;
}

public class VeiculoRepositorioFalso : IVeiculoRepository
{
    public List<Veiculo> Veiculos { get; } = new();
    public HashSet<int> VeiculosComHistorico { get; } = new();
    public List<Veiculo> Adicionados { get; } = new();
    public List<Veiculo> Atualizados { get; } = new();
    public List<int> Removidos { get; } = new();

    public VeiculoRepositorioFalso(params Veiculo[] veiculos) => Veiculos.AddRange(veiculos);

    public IReadOnlyList<Veiculo> ListarTodos() => Veiculos;
    public IReadOnlyList<Veiculo> ListarComCategoria() => Veiculos;
    public IReadOnlyList<Veiculo> ListarDisponiveis() => Veiculos.Where(v => v.EstaDisponivel()).ToList();
    public Veiculo? ObterPorId(int id) => Veiculos.FirstOrDefault(v => v.Id == id);

    public void Adicionar(Veiculo entidade)
    {
        Adicionados.Add(entidade);
        Veiculos.Add(entidade);
    }

    public void Atualizar(Veiculo entidade) => Atualizados.Add(entidade);

    public void Remover(int id)
    {
        Removidos.Add(id);
        Veiculos.RemoveAll(v => v.Id == id);
    }

    public bool PlacaJaCadastrada(string placa, int ignorarVeiculoId) =>
        Veiculos.Any(v => v.Placa == placa && v.Id != ignorarVeiculoId);

    public bool PossuiLocacoes(int veiculoId) => VeiculosComHistorico.Contains(veiculoId);

    public int ContarPorStatus(StatusVeiculo status) => Veiculos.Count(v => v.Status == status);
}

public class LocacaoRepositorioFalso : ILocacaoRepository
{
    public List<Locacao> Registradas { get; } = new();

    /// <summary>Quando preenchida, simula o repositório SQL desfazendo a transação.</summary>
    public string? ErroAoRegistrar { get; set; }

    public int Registrar(Locacao locacao)
    {
        if (ErroAoRegistrar is not null)
            throw new InvalidOperationException(ErroAoRegistrar);

        locacao.Id = Registradas.Count + 1;
        Registradas.Add(locacao);
        return locacao.Id;
    }

    public Locacao? ObterPorId(int locacaoId) => Registradas.FirstOrDefault(l => l.Id == locacaoId);

    public bool Finalizar(int locacaoId, DateTime dataDevolucao, decimal valorFinal)
    {
        var locacao = ObterPorId(locacaoId);
        if (locacao is null || locacao.Status != StatusLocacao.Ativa)
            return false;

        locacao.Status = StatusLocacao.Finalizada;
        locacao.DataDevolucao = dataDevolucao;
        locacao.ValorTotal = valorFinal;
        return true;
    }

    public bool Cancelar(int locacaoId) => true;
    public IReadOnlyList<LocacaoResumo> Consultar(FiltroLocacao filtro) => Array.Empty<LocacaoResumo>();
    public IReadOnlyList<LocacaoResumo> ListarDevolucoesPrevistas(DateTime dia) => Array.Empty<LocacaoResumo>();
    public int ContarAtivas() => Registradas.Count;
    public int ContarAtrasadas(DateTime hoje) => 0;
}

/// <summary>Dados de teste parecidos com o seed (DadosIniciais.cs).</summary>
public static class Dados
{
    public static readonly DateTime Hoje = DateTime.Today;

    public static Categoria Economico() => new() { Id = 1, Nome = "Econômico", ValorDiariaBase = 120m };
    public static Categoria Suv() => new() { Id = 2, Nome = "SUV", ValorDiariaBase = 250m };
    public static Categoria MotoUrbana() => new() { Id = 3, Nome = "Moto Urbana", ValorDiariaBase = 80m };

    public static PessoaFisica ClienteValido(int id = 1) => new()
    {
        Id = id, Nome = "Cliente Teste PF", Cpf = "52998224725", Cnh = "12345678900",
        ValidadeCnh = Hoje.AddYears(3)
    };

    public static PessoaFisica ClienteCnhVencida(int id = 3) => new()
    {
        Id = id, Nome = "Cliente CNH Vencida", Cpf = "52998224725", Cnh = "12345678900",
        ValidadeCnh = new DateTime(2020, 1, 31)
    };

    public static Carro Carro(int id, string placa, bool automatico = false, Categoria? categoria = null)
    {
        categoria ??= Economico();
        return new Carro
        {
            Id = id, Placa = placa, Marca = "Fiat", Modelo = "Argo", Ano = 2023,
            QuantidadePortas = 4, CambioAutomatico = automatico,
            CategoriaId = categoria.Id, Categoria = categoria
        };
    }

    /// <summary>Locação ativa com um item por diária informada (um veículo por valor).</summary>
    public static Locacao LocacaoAtiva(int id, DateTime retirada, int quantidadeDiarias, params decimal[] diarias) => new()
    {
        Id = id,
        ClienteId = 1,
        FuncionarioId = 1,
        DataRetirada = retirada.Date,
        DataPrevistaDevolucao = retirada.Date.AddDays(quantidadeDiarias),
        ValorTotal = diarias.Sum() * quantidadeDiarias,
        Status = StatusLocacao.Ativa,
        Itens = diarias
            .Select((valor, i) => new LocacaoVeiculo { VeiculoId = i + 1, ValorDiaria = valor })
            .ToList()
    };

    public static Moto Moto(int id, string placa, int cilindradas, Categoria? categoria = null)
    {
        categoria ??= MotoUrbana();
        return new Moto
        {
            Id = id, Placa = placa, Marca = "Honda", Modelo = "CG", Ano = 2023,
            Cilindradas = cilindradas, CategoriaId = categoria.Id, Categoria = categoria
        };
    }
}
