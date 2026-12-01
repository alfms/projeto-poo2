using LocacaoVeiculos.Core.Controllers;
using LocacaoVeiculos.Core.Models;
using LocacaoVeiculos.Tests.Fakes;

namespace LocacaoVeiculos.Tests;

/// <summary>
/// REQUISITO 3 · Cadastrar, editar e excluir veículos
/// Placa no padrão antigo (ABC1234) ou Mercosul (ABC1D23), sem repetir;
/// marca e modelo obrigatórios; ano entre 1990 e o ano que vem; categoria existente;
/// carro com pelo menos 2 portas e moto com cilindradas. O status só muda pela locação.
/// Veículo alugado ou com histórico não pode ser excluído.
/// Código testado: VeiculoController.Salvar e VeiculoController.Excluir.
/// </summary>
public class Requisito3_CadastroVeiculoTests
{
    private readonly VeiculoRepositorioFalso _veiculos = new();
    private readonly CategoriaRepositorioFalso _categorias = new(Dados.Economico(), Dados.MotoUrbana());
    private readonly VeiculoController _controller;

    public Requisito3_CadastroVeiculoTests()
    {
        _controller = new VeiculoController(_veiculos, _categorias);
    }

    private static Carro NovoCarro(string placa = "ABC1234")
    {
        var carro = Dados.Carro(0, placa);
        carro.Categoria = null;
        return carro;
    }

    // ---------- Cadastro ----------

    [Fact]
    public void Salvar_CarroValido_CadastraComoDisponivel()
    {
        var carro = NovoCarro();
        carro.Status = StatusVeiculo.Alugado;   // a tela não decide o status

        var resultado = _controller.Salvar(carro);

        Assert.True(resultado.Sucesso, resultado.Mensagem);
        Assert.Equal("Veículo cadastrado.", resultado.Mensagem);
        Assert.Equal(StatusVeiculo.Disponivel, Assert.Single(_veiculos.Adicionados).Status);
    }

    [Theory]
    [InlineData("abc-1234", "ABC1234")]   // minúscula e hífen
    [InlineData(" abc1d23 ", "ABC1D23")]  // Mercosul com espaços nas pontas
    public void Salvar_NormalizaAPlaca(string digitada, string esperada)
    {
        var resultado = _controller.Salvar(NovoCarro(digitada));

        Assert.True(resultado.Sucesso, resultado.Mensagem);
        Assert.Equal(esperada, _veiculos.Adicionados[0].Placa);
    }

    [Theory]
    [InlineData("AB12345")]
    [InlineData("ABCD123")]
    [InlineData("ABC123")]
    [InlineData("")]
    public void Salvar_PlacaForaDoPadrao_Recusa(string placa)
    {
        var resultado = _controller.Salvar(NovoCarro(placa));

        Assert.False(resultado.Sucesso);
        Assert.Equal("Placa inválida. Use o formato ABC1234 ou ABC1D23.", resultado.Mensagem);
        Assert.Empty(_veiculos.Adicionados);
    }

    [Fact]
    public void Salvar_PlacaRepetida_Recusa()
    {
        _veiculos.Veiculos.Add(Dados.Carro(5, "ABC1234"));

        var resultado = _controller.Salvar(NovoCarro("abc1234"));

        Assert.False(resultado.Sucesso);
        Assert.Equal("Já existe um veículo com esta placa.", resultado.Mensagem);
    }

    [Fact]
    public void Salvar_SemMarcaOuModelo_Recusa()
    {
        var carro = NovoCarro();
        carro.Modelo = " ";

        var resultado = _controller.Salvar(carro);

        Assert.False(resultado.Sucesso);
        Assert.Equal("Informe marca e modelo.", resultado.Mensagem);
    }

    [Fact]
    public void Salvar_AnoForaDoIntervalo_Recusa()
    {
        var antigo = NovoCarro();
        antigo.Ano = 1989;
        var futuro = NovoCarro("XYZ9876");
        futuro.Ano = DateTime.Today.Year + 2;

        Assert.False(_controller.Salvar(antigo).Sucesso);
        Assert.False(_controller.Salvar(futuro).Sucesso);
    }

    [Fact]
    public void Salvar_AnoQueVem_Aceita()
    {
        var carro = NovoCarro();
        carro.Ano = DateTime.Today.Year + 1;

        Assert.True(_controller.Salvar(carro).Sucesso);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(99)]   // categoria que não existe
    public void Salvar_CategoriaInvalida_Recusa(int categoriaId)
    {
        var carro = NovoCarro();
        carro.CategoriaId = categoriaId;

        var resultado = _controller.Salvar(carro);

        Assert.False(resultado.Sucesso);
        Assert.Equal("Selecione uma categoria.", resultado.Mensagem);
    }

    [Fact]
    public void Salvar_CarroComMenosDe2Portas_Recusa()
    {
        var carro = NovoCarro();
        carro.QuantidadePortas = 1;

        Assert.Equal("Carro precisa ter pelo menos 2 portas.", _controller.Salvar(carro).Mensagem);
    }

    [Fact]
    public void Salvar_MotoSemCilindradas_Recusa()
    {
        var moto = Dados.Moto(0, "MOT1A23", cilindradas: 0);

        Assert.Equal("Informe as cilindradas da moto.", _controller.Salvar(moto).Mensagem);
    }

    // INCONSISTÊNCIA (falha esperada): a quilometragem não é validada,
    // então o controller aceita um veículo com km negativo.
    [Fact]
    public void Salvar_ComQuilometragemNegativa_DeveriaRecusar()
    {
        var carro = NovoCarro();
        carro.Quilometragem = -500;

        Assert.False(_controller.Salvar(carro).Sucesso);
    }

    // ---------- Edição ----------

    [Fact]
    public void Salvar_Edicao_MantemOStatusAtualDoVeiculo()
    {
        var alugado = Dados.Carro(7, "ABC1234");
        alugado.Status = StatusVeiculo.Alugado;
        _veiculos.Veiculos.Add(alugado);

        var editado = Dados.Carro(7, "ABC1234");
        editado.Categoria = null;
        editado.Modelo = "Cronos";
        editado.Status = StatusVeiculo.Disponivel;   // tentativa de "liberar" pela tela

        var resultado = _controller.Salvar(editado);

        Assert.True(resultado.Sucesso, resultado.Mensagem);
        Assert.Equal(StatusVeiculo.Alugado, Assert.Single(_veiculos.Atualizados).Status);
    }

    [Fact]
    public void Salvar_EdicaoDeVeiculoInexistente_Recusa()
    {
        var carro = Dados.Carro(42, "ABC1234");
        carro.Categoria = null;

        Assert.Equal("Veículo não encontrado.", _controller.Salvar(carro).Mensagem);
    }

    // ---------- Exclusão ----------

    [Fact]
    public void Excluir_VeiculoDisponivelSemHistorico_Exclui()
    {
        _veiculos.Veiculos.Add(Dados.Carro(1, "ABC1234"));

        var resultado = _controller.Excluir(1);

        Assert.True(resultado.Sucesso);
        Assert.Contains(1, _veiculos.Removidos);
    }

    [Fact]
    public void Excluir_VeiculoAlugado_Recusa()
    {
        var carro = Dados.Carro(1, "ABC1234");
        carro.Status = StatusVeiculo.Alugado;
        _veiculos.Veiculos.Add(carro);

        var resultado = _controller.Excluir(1);

        Assert.Equal("Veículo alugado não pode ser excluído.", resultado.Mensagem);
        Assert.Empty(_veiculos.Removidos);
    }

    [Fact]
    public void Excluir_VeiculoComHistorico_Recusa()
    {
        _veiculos.Veiculos.Add(Dados.Carro(1, "ABC1234"));
        _veiculos.VeiculosComHistorico.Add(1);

        var resultado = _controller.Excluir(1);

        Assert.Equal("Veículo tem histórico de locações e não pode ser excluído.", resultado.Mensagem);
        Assert.Empty(_veiculos.Removidos);
    }

    [Fact]
    public void Excluir_VeiculoInexistente_Recusa()
    {
        Assert.Equal("Veículo não encontrado.", _controller.Excluir(99).Mensagem);
    }
}
