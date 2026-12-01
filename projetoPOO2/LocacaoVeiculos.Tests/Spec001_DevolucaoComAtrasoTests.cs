using LocacaoVeiculos.Core.Controllers;
using LocacaoVeiculos.Core.Models;
using LocacaoVeiculos.Tests.Fakes;

namespace LocacaoVeiculos.Tests;

/// <summary>
/// SPEC 001 · Devolução com cobrança de atraso (specs/001-devolucao-com-atraso/spec.md)
/// Cada teste corresponde a um critério de aceite (CAxx) da spec.
/// No Visual Studio: Gerenciador de Testes → Agrupar por → Características (Traits) → "Spec".
/// No terminal: dotnet test --filter "Spec=001-CA03"
/// </summary>
public class Spec001_DevolucaoComAtrasoTests
{
    private const int LocacaoId = 1;
    private const decimal DiariaCarro = 120m;
    private const decimal DiariaMoto = 64m;

    // Cenário-base da spec: retirada em D, 3 diárias, devolução prevista em D+3.
    // D fica no passado para que as devoluções de teste nunca sejam "futuras" (RN07).
    private static readonly DateTime D = Dados.Hoje.AddDays(-10);
    private static readonly DateTime Prevista = D.AddDays(3);

    private readonly LocacaoRepositorioFalso _locacoes = new();
    private readonly LocacaoController _controller;

    public Spec001_DevolucaoComAtrasoTests()
    {
        _controller = new LocacaoController(_locacoes, new ClienteRepositorioFalso(), new VeiculoRepositorioFalso());
    }

    private Locacao CadastrarLocacao(params decimal[] diarias)
    {
        var locacao = Dados.LocacaoAtiva(LocacaoId, D, quantidadeDiarias: 3, diarias);
        _locacoes.Registradas.Add(locacao);
        return locacao;
    }

    // ---------- Regra de cálculo (Model) ----------

    [Fact, Trait("Spec", "001-CA01")]
    public void CA01_DevolucaoNoPrazo_CobraSoOValorContratado()
    {
        var locacao = CadastrarLocacao(DiariaCarro);

        var devolucao = locacao.CalcularDevolucao(Prevista);

        Assert.Equal(0, devolucao.DiasAtraso);
        Assert.Equal(0m, devolucao.Multa);
        Assert.Equal(360m, devolucao.ValorFinal);
    }

    [Fact, Trait("Spec", "001-CA02")]
    public void CA02_DevolucaoAntecipada_NaoDaDesconto()
    {
        var locacao = CadastrarLocacao(DiariaCarro);

        var devolucao = locacao.CalcularDevolucao(Prevista.AddDays(-1));

        Assert.Equal(0, devolucao.DiasAtraso);
        Assert.Equal(360m, devolucao.ValorFinal);
    }

    [Fact, Trait("Spec", "001-CA03")]
    public void CA03_DoisDiasDeAtraso_CobraDiariasExtrasMaisMultaDe10PorCento()
    {
        var locacao = CadastrarLocacao(DiariaCarro);

        var devolucao = locacao.CalcularDevolucao(Prevista.AddDays(2));

        Assert.Equal(2, devolucao.DiasAtraso);
        Assert.Equal(240m, devolucao.ValorAtraso);
        Assert.Equal(24m, devolucao.Multa);
        Assert.Equal(624m, devolucao.ValorFinal);
    }

    [Fact, Trait("Spec", "001-CA04")]
    public void CA04_VariosVeiculos_SomaAsDiariasPraticadasDeTodos()
    {
        var locacao = CadastrarLocacao(DiariaCarro, DiariaMoto);

        var devolucao = locacao.CalcularDevolucao(Prevista.AddDays(1));

        Assert.Equal(552m, devolucao.ValorContratado);
        Assert.Equal(184m, devolucao.ValorAtraso);
        Assert.Equal(18.40m, devolucao.Multa);
        Assert.Equal(754.40m, devolucao.ValorFinal);
    }

    [Fact, Trait("Spec", "001-CA05")]
    public void CA05_Multa_UsaArredondamentoComercial()
    {
        var locacao = CadastrarLocacao(100.25m);

        var devolucao = locacao.CalcularDevolucao(Prevista.AddDays(1));

        Assert.Equal(10.03m, devolucao.Multa);   // 10,025 → 10,03 (o banqueiro daria 10,02)
    }

    [Fact, Trait("Spec", "001-CA01")]
    public void CA01_DevolucaoComHorario_ContaSoAData()
    {
        var locacao = CadastrarLocacao(DiariaCarro);

        var devolucao = locacao.CalcularDevolucao(Prevista.AddHours(23));

        Assert.Equal(0, devolucao.DiasAtraso);
    }

    // ---------- Validações e gravação (Controller) ----------

    [Fact, Trait("Spec", "001-CA06")]
    public void CA06_DevolucaoAntesDaRetirada_Recusa()
    {
        CadastrarLocacao(DiariaCarro);

        var resultado = _controller.Finalizar(LocacaoId, D.AddDays(-1));

        Assert.False(resultado.Sucesso);
        Assert.Equal("A data de devolução não pode ser anterior à retirada.", resultado.Mensagem);
        Assert.Equal(StatusLocacao.Ativa, _locacoes.Registradas[0].Status);
    }

    [Fact, Trait("Spec", "001-CA07")]
    public void CA07_DevolucaoNoFuturo_Recusa()
    {
        CadastrarLocacao(DiariaCarro);

        var resultado = _controller.Finalizar(LocacaoId, Dados.Hoje.AddDays(1));

        Assert.False(resultado.Sucesso);
        Assert.Equal("A data de devolução não pode ser futura.", resultado.Mensagem);
    }

    [Theory, Trait("Spec", "001-CA08")]
    [InlineData(StatusLocacao.Finalizada)]
    [InlineData(StatusLocacao.Cancelada)]
    public void CA08_LocacaoNaoAtiva_Recusa(StatusLocacao status)
    {
        CadastrarLocacao(DiariaCarro).Status = status;

        var resultado = _controller.Finalizar(LocacaoId, Prevista);

        Assert.False(resultado.Sucesso);
        Assert.Equal("Só é possível finalizar locações ativas.", resultado.Mensagem);
    }

    [Fact, Trait("Spec", "001-CA08")]
    public void CA08_LocacaoInexistente_Recusa()
    {
        var resultado = _controller.Finalizar(locacaoId: 99, Prevista);

        Assert.Equal("Só é possível finalizar locações ativas.", resultado.Mensagem);
    }

    [Fact, Trait("Spec", "001-CA09")]
    public void CA09_FinalizarComAtraso_GravaValorFinalEInformaNaMensagem()
    {
        var locacao = CadastrarLocacao(DiariaCarro);
        var devolvidaEm = Prevista.AddDays(2);

        var resultado = _controller.Finalizar(LocacaoId, devolvidaEm);

        Assert.True(resultado.Sucesso, resultado.Mensagem);
        Assert.Equal("Locação #1 finalizada. 2 dia(s) de atraso. Valor final: R$ 624,00.", resultado.Mensagem);
        Assert.Equal(StatusLocacao.Finalizada, locacao.Status);
        Assert.Equal(624m, locacao.ValorTotal);
        Assert.Equal(devolvidaEm, locacao.DataDevolucao);
    }

    [Fact, Trait("Spec", "001-CA09")]
    public void CA09_FinalizarNoPrazo_MensagemSemAtraso()
    {
        CadastrarLocacao(DiariaCarro);

        var resultado = _controller.Finalizar(LocacaoId, Prevista);

        Assert.Equal("Locação #1 finalizada. Valor final: R$ 360,00.", resultado.Mensagem);
    }

    [Fact, Trait("Spec", "001-CA10")]
    public void CA10_Previa_CalculaSemGravar()
    {
        var locacao = CadastrarLocacao(DiariaCarro);

        var previa = _controller.SimularDevolucao(LocacaoId, Prevista.AddDays(2));

        Assert.NotNull(previa);
        Assert.Equal(624m, previa.ValorFinal);
        Assert.Equal(StatusLocacao.Ativa, locacao.Status);
        Assert.Equal(360m, locacao.ValorTotal);
    }

    [Fact, Trait("Spec", "001-CA10")]
    public void CA10_PreviaDeLocacaoNaoAtiva_RetornaNulo()
    {
        CadastrarLocacao(DiariaCarro).Status = StatusLocacao.Finalizada;

        Assert.Null(_controller.SimularDevolucao(LocacaoId, Prevista));
    }
}
