using LocacaoVeiculos.Core.Controllers;
using LocacaoVeiculos.Core.Models;
using LocacaoVeiculos.Tests.Fakes;

namespace LocacaoVeiculos.Tests;

/// <summary>
/// REQUISITO 1 · Registrar nova locação
/// O funcionário escolhe um cliente já cadastrado, as datas e um ou mais veículos.
/// A locação só é registrada se o cliente puder locar, as datas forem válidas
/// e todos os veículos estiverem disponíveis.
/// Código testado: LocacaoController.Registrar e Cliente.PodeLocar.
/// </summary>
public class Requisito1_RegistroLocacaoTests
{
    private const int FuncionarioId = 1;

    private readonly ClienteRepositorioFalso _clientes;
    private readonly VeiculoRepositorioFalso _veiculos;
    private readonly LocacaoRepositorioFalso _locacoes = new();
    private readonly LocacaoController _controller;

    public Requisito1_RegistroLocacaoTests()
    {
        var pj = new PessoaJuridica { Id = 4, Nome = "Empresa Teste", Cnpj = "11.222.333/0001-81", RazaoSocial = "Empresa Teste Ltda" };
        _clientes = new ClienteRepositorioFalso(Dados.ClienteValido(id: 1), Dados.ClienteCnhVencida(id: 3), pj);
        _veiculos = new VeiculoRepositorioFalso(
            Dados.Carro(1, "ABC1234"),
            Dados.Carro(2, "DEF5G67", automatico: true),
            Dados.Moto(3, "MOT1A23", cilindradas: 160));
        _controller = new LocacaoController(_locacoes, _clientes, _veiculos);
    }

    private ResultadoOperacao Registrar(int clienteId, int dias, params int[] veiculos) =>
        _controller.Registrar(clienteId, FuncionarioId, Dados.Hoje, Dados.Hoje.AddDays(dias), veiculos);

    // ---------- Cliente.PodeLocar (Model) ----------

    [Fact]
    public void PessoaFisica_ComCnhValida_PodeLocar()
    {
        Assert.True(Dados.ClienteValido().PodeLocar(Dados.Hoje));
    }

    [Fact]
    public void PessoaFisica_ComCnhVencida_NaoPodeLocar()
    {
        Assert.False(Dados.ClienteCnhVencida().PodeLocar(Dados.Hoje));
    }

    [Fact]
    public void PessoaFisica_ComCnhVencendoHoje_AindaPodeLocar()
    {
        var cliente = Dados.ClienteValido();
        cliente.ValidadeCnh = Dados.Hoje;

        Assert.True(cliente.PodeLocar(Dados.Hoje));
    }

    [Fact]
    public void PessoaFisica_SemCnh_NaoPodeLocar()
    {
        var cliente = Dados.ClienteValido();
        cliente.Cnh = "   ";

        Assert.False(cliente.PodeLocar(Dados.Hoje));
    }

    [Theory]
    [InlineData("529.982.247-25", true)]   // com pontuação também vale
    [InlineData("5299822472", false)]      // 10 dígitos
    [InlineData("", false)]
    public void PessoaFisica_ValidaTamanhoDoCpf(string cpf, bool esperado)
    {
        var cliente = Dados.ClienteValido();
        cliente.Cpf = cpf;

        Assert.Equal(esperado, cliente.PodeLocar(Dados.Hoje));
    }

    [Theory]
    [InlineData("11.222.333/0001-81", true)]
    [InlineData("1122233300018", false)]   // 13 dígitos
    public void PessoaJuridica_ValidaTamanhoDoCnpj(string cnpj, bool esperado)
    {
        var cliente = new PessoaJuridica { Cnpj = cnpj };

        Assert.Equal(esperado, cliente.PodeLocar(Dados.Hoje));
    }

    // INCONSISTÊNCIA (falha esperada): só o tamanho do CPF é conferido,
    // então um CPF com dígitos verificadores errados é aceito.
    [Fact]
    public void PessoaFisica_ComCpfDeDigitosVerificadoresInvalidos_NaoDeveriaLocar()
    {
        var cliente = Dados.ClienteValido();
        cliente.Cpf = "11111111111";

        Assert.False(cliente.PodeLocar(Dados.Hoje));
    }

    // ---------- LocacaoController.Registrar (Controller) ----------

    [Fact]
    public void Registrar_ClienteValidoComDoisVeiculos_RegistraLocacao()
    {
        var resultado = Registrar(clienteId: 1, dias: 3, 1, 3);

        Assert.True(resultado.Sucesso, resultado.Mensagem);
        Assert.Equal("Locação #1 registrada.", resultado.Mensagem);

        var locacao = Assert.Single(_locacoes.Registradas);
        Assert.Equal(1, locacao.ClienteId);
        Assert.Equal(FuncionarioId, locacao.FuncionarioId);
        Assert.Equal(StatusLocacao.Ativa, locacao.Status);
        Assert.Equal(2, locacao.Itens.Count);                 // NxN: dois itens LocacaoVeiculo
        Assert.Equal(3 * 120m + 3 * 64m, locacao.ValorTotal); // carro 120/dia + moto 64/dia
    }

    [Fact]
    public void Registrar_PessoaJuridica_RegistraLocacao()
    {
        var resultado = Registrar(clienteId: 4, dias: 1, 1);

        Assert.True(resultado.Sucesso, resultado.Mensagem);
    }

    [Fact]
    public void Registrar_ClienteComCnhVencida_BloqueiaComMensagem()
    {
        var resultado = Registrar(clienteId: 3, dias: 2, 1);

        Assert.False(resultado.Sucesso);
        Assert.Equal("Cliente com documento inválido ou CNH vencida.", resultado.Mensagem);
        Assert.Empty(_locacoes.Registradas);
    }

    [Fact]
    public void Registrar_ClienteInexistente_PedeParaSelecionarCliente()
    {
        var resultado = Registrar(clienteId: 0, dias: 2, 1);

        Assert.False(resultado.Sucesso);
        Assert.Equal("Selecione um cliente.", resultado.Mensagem);
    }

    [Theory]
    [InlineData(0)]   // devolução no mesmo dia
    [InlineData(-2)]  // devolução antes da retirada
    public void Registrar_DevolucaoNaoPosteriorARetirada_Bloqueia(int dias)
    {
        var resultado = Registrar(clienteId: 1, dias: dias, 1);

        Assert.False(resultado.Sucesso);
        Assert.Equal("A devolução precisa ser depois da retirada.", resultado.Mensagem);
    }

    [Fact]
    public void Registrar_SemVeiculos_PedeAoMenosUm()
    {
        var resultado = Registrar(clienteId: 1, dias: 2);

        Assert.False(resultado.Sucesso);
        Assert.Equal("Selecione pelo menos um veículo.", resultado.Mensagem);
    }

    [Fact]
    public void Registrar_VeiculoJaAlugado_Bloqueia()
    {
        _veiculos.Veiculos[0].Status = StatusVeiculo.Alugado;

        var resultado = Registrar(clienteId: 1, dias: 2, 1, 2);

        Assert.False(resultado.Sucesso);
        Assert.Equal("Algum veículo selecionado não está mais disponível.", resultado.Mensagem);
        Assert.Empty(_locacoes.Registradas);
    }

    [Fact]
    public void Registrar_QuandoRepositorioDesfazTransacao_RetornaFalhaSemEstourarExcecao()
    {
        _locacoes.ErroAoRegistrar = "O veículo 1 não está mais disponível.";

        var resultado = Registrar(clienteId: 1, dias: 2, 1);

        Assert.False(resultado.Sucesso);
        Assert.Equal("O veículo 1 não está mais disponível.", resultado.Mensagem);
    }

    // INCONSISTÊNCIA (falha esperada): não existe validação para a data de retirada,
    // então dá para registrar uma locação que "começou" no passado.
    [Fact]
    public void Registrar_ComRetiradaNoPassado_DeveriaSerBloqueada()
    {
        var retirada = Dados.Hoje.AddDays(-30);

        var resultado = _controller.Registrar(1, FuncionarioId, retirada, retirada.AddDays(3), new[] { 1 });

        Assert.False(resultado.Sucesso);
    }

    // INCONSISTÊNCIA (falha esperada): um id repetido vira 1 item no orçamento (HashSet),
    // mas a contagem compara com a lista original e a mensagem fica errada.
    [Fact]
    public void Registrar_ComVeiculoRepetido_NaoDeveriaDizerQueEstaIndisponivel()
    {
        var resultado = Registrar(clienteId: 1, dias: 2, 1, 1);

        Assert.NotEqual("Algum veículo selecionado não está mais disponível.", resultado.Mensagem);
    }
}
