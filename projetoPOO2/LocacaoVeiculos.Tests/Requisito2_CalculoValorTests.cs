using LocacaoVeiculos.Core.Controllers;
using LocacaoVeiculos.Core.Models;
using LocacaoVeiculos.Tests.Fakes;

namespace LocacaoVeiculos.Tests;

/// <summary>
/// REQUISITO 2 · Calcular o valor da locação
/// A diária parte do valor base da categoria. Carro automático paga 15% a mais.
/// Moto até 300 cc paga 80% da base e acima disso 110%. O total é
/// diária × quantidade de diárias, somando todos os veículos.
/// Código testado: Carro/Moto.CalcularDiaria (ITarifa), Locacao.CalcularDiarias
/// e LocacaoController.CalcularOrcamento.
/// </summary>
public class Requisito2_CalculoValorTests
{
    // ---------- Diária por tipo de veículo (polimorfismo) ----------

    [Fact]
    public void Carro_Manual_PagaADiariaBaseDaCategoria()
    {
        var carro = Dados.Carro(1, "ABC1234", automatico: false);

        Assert.Equal(120m, carro.CalcularDiaria());
    }

    [Fact]
    public void Carro_Automatico_Paga15PorCentoAMais()
    {
        var carro = Dados.Carro(1, "ABC1234", automatico: true, categoria: Dados.Suv());

        Assert.Equal(287.50m, carro.CalcularDiaria());
    }

    [Theory]
    [InlineData(160, 64.00)]   // 80% de 80
    [InlineData(300, 64.00)]   // limite: 300 cc ainda é baixa cilindrada
    [InlineData(301, 88.00)]   // 110% de 80
    [InlineData(650, 88.00)]
    public void Moto_DiariaDependeDaCilindrada(int cilindradas, double esperado)
    {
        var moto = Dados.Moto(1, "MOT1A23", cilindradas);

        Assert.Equal((decimal)esperado, moto.CalcularDiaria());
    }

    [Fact]
    public void Veiculos_SaoUsadosPelaInterfaceITarifa()
    {
        ITarifa[] frota = { Dados.Carro(1, "ABC1234"), Dados.Moto(2, "MOT1A23", 160) };

        var soma = frota.Sum(v => v.CalcularDiaria());

        Assert.Equal(184m, soma);
    }

    [Fact]
    public void Veiculo_SemCategoriaCarregada_LancaErroExplicativo()
    {
        var carro = Dados.Carro(1, "ABC1234");
        carro.Categoria = null;

        var erro = Assert.Throws<InvalidOperationException>(() => carro.CalcularDiaria());
        Assert.Contains("ABC1234", erro.Message);
    }

    // ---------- Quantidade de diárias ----------

    [Theory]
    [InlineData(1, 1)]
    [InlineData(3, 3)]
    [InlineData(30, 30)]
    public void CalcularDiarias_ContaOsDiasEntreRetiradaEDevolucao(int dias, int esperado)
    {
        var retirada = new DateTime(2026, 11, 20);

        Assert.Equal(esperado, Locacao.CalcularDiarias(retirada, retirada.AddDays(dias)));
    }

    [Fact]
    public void CalcularDiarias_IgnoraOHorario()
    {
        var retirada = new DateTime(2026, 11, 20, 18, 0, 0);
        var devolucao = new DateTime(2026, 11, 22, 8, 0, 0);

        Assert.Equal(2, Locacao.CalcularDiarias(retirada, devolucao));
    }

    [Fact]
    public void CalcularDiarias_NuncaRetornaMenosQueUma()
    {
        var dia = new DateTime(2026, 11, 20);

        Assert.Equal(1, Locacao.CalcularDiarias(dia, dia.AddDays(-5)));
    }

    // ---------- Orçamento do controller ----------

    private static LocacaoController CriarController(params Veiculo[] veiculos) =>
        new(new LocacaoRepositorioFalso(), new ClienteRepositorioFalso(), new VeiculoRepositorioFalso(veiculos));

    [Fact]
    public void CalcularOrcamento_SomaTodosOsVeiculos()
    {
        var controller = CriarController(
            Dados.Carro(1, "ABC1234", automatico: true),   // 138,00
            Dados.Moto(2, "MOT1A23", 650));                // 88,00
        var retirada = new DateTime(2026, 11, 20);

        var orcamento = controller.CalcularOrcamento(new[] { 1, 2 }, retirada, retirada.AddDays(4));

        Assert.Equal(4, orcamento.Diarias);
        Assert.Equal(2, orcamento.Itens.Count);
        Assert.Equal(552m, orcamento.Itens[0].Subtotal);
        Assert.Equal(352m, orcamento.Itens[1].Subtotal);
        Assert.Equal(904m, orcamento.Total);
    }

    [Fact]
    public void CalcularOrcamento_SemVeiculos_RetornaVazio()
    {
        var controller = CriarController(Dados.Carro(1, "ABC1234"));

        var orcamento = controller.CalcularOrcamento(Array.Empty<int>(), DateTime.Today, DateTime.Today.AddDays(2));

        Assert.Equal(0, orcamento.Diarias);
        Assert.Equal(0m, orcamento.Total);
    }

    [Fact]
    public void CalcularOrcamento_IgnoraVeiculoAlugado()
    {
        var alugado = Dados.Carro(2, "DEF5G67");
        alugado.Status = StatusVeiculo.Alugado;
        var controller = CriarController(Dados.Carro(1, "ABC1234"), alugado);

        var orcamento = controller.CalcularOrcamento(new[] { 1, 2 }, DateTime.Today, DateTime.Today.AddDays(1));

        Assert.Single(orcamento.Itens);
        Assert.Equal(120m, orcamento.Total);
    }

    // INCONSISTÊNCIA (falha esperada): Math.Round usa o "arredondamento do banqueiro"
    // (MidpointRounding.ToEven). 100,30 × 1,15 = 115,345 vira 115,34,
    // mas no arredondamento comercial o valor cobrado seria 115,35.
    [Fact]
    public void CalcularOrcamento_ArredondaADiariaComoValorEmDinheiro()
    {
        var categoria = new Categoria { Id = 9, Nome = "Teste", ValorDiariaBase = 100.30m };
        var controller = CriarController(Dados.Carro(1, "ABC1234", automatico: true, categoria: categoria));
        var retirada = new DateTime(2026, 11, 20);

        var orcamento = controller.CalcularOrcamento(new[] { 1 }, retirada, retirada.AddDays(1));

        Assert.Equal(115.35m, orcamento.Itens[0].ValorDiaria);
    }

    // INCONSISTÊNCIA (falha esperada): com devolução no mesmo dia o resumo da tela
    // mostra 1 diária e um valor, mas o Registrar recusa essas mesmas datas.
    [Fact]
    public void CalcularOrcamento_ComDevolucaoNoMesmoDia_DeveriaSerConsistenteComRegistrar()
    {
        var controller = CriarController(Dados.Carro(1, "ABC1234"));
        var dia = new DateTime(2026, 11, 20);

        var orcamento = controller.CalcularOrcamento(new[] { 1 }, dia, dia);

        Assert.Equal(0m, orcamento.Total);
    }
}
