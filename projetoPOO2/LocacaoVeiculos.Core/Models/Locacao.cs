namespace LocacaoVeiculos.Core.Models;

public enum StatusLocacao
{
    Ativa = 1,
    Finalizada = 2,
    Cancelada = 3
}

/// <summary>Locação de um ou mais veículos por um cliente.</summary>
public class Locacao
{
    public int Id { get; set; }

    public int ClienteId { get; set; }
    public Cliente? Cliente { get; set; }

    public int FuncionarioId { get; set; }
    public Funcionario? Funcionario { get; set; }

    public DateTime DataRetirada { get; set; }
    public DateTime DataPrevistaDevolucao { get; set; }
    public DateTime? DataDevolucao { get; set; }
    public decimal ValorTotal { get; set; }
    public StatusLocacao Status { get; set; } = StatusLocacao.Ativa;

    // Composição: os itens não existem sem a locação
    public ICollection<LocacaoVeiculo> Itens { get; set; } = new List<LocacaoVeiculo>();

    public static int CalcularDiarias(DateTime retirada, DateTime devolucao) =>
        Math.Max(1, (devolucao.Date - retirada.Date).Days);

    // ---------- Spec 001 · Devolução com cobrança de atraso ----------

    /// <summary>RN03: multa sobre o valor dos dias de atraso.</summary>
    public const decimal PercentualMultaAtraso = 0.10m;

    /// <summary>RN01 + RN05: dias corridos após a data prevista; no prazo ou antecipado = 0.</summary>
    public int CalcularDiasAtraso(DateTime dataDevolucao) =>
        Math.Max(0, (dataDevolucao.Date - DataPrevistaDevolucao.Date).Days);

    /// <summary>RN02: soma das diárias praticadas (gravadas no dia da locação).</summary>
    public decimal SomaDiarias() => Itens.Sum(i => i.ValorDiaria);

    /// <summary>RN01–RN06: calcula o valor final da devolução sem alterar a locação.</summary>
    public Devolucao CalcularDevolucao(DateTime dataDevolucao)
    {
        var diasAtraso = CalcularDiasAtraso(dataDevolucao);
        var valorAtraso = Arredondar(diasAtraso * SomaDiarias());
        var multa = Arredondar(valorAtraso * PercentualMultaAtraso);

        return new Devolucao(diasAtraso, ValorTotal, valorAtraso, multa, ValorTotal + valorAtraso + multa);
    }

    /// <summary>RN06: arredondamento comercial (0,005 sobe), não o do banqueiro.</summary>
    public static decimal Arredondar(decimal valor) =>
        Math.Round(valor, 2, MidpointRounding.AwayFromZero);
}

/// <summary>Classe associativa do NxN Locacao ↔ Veiculo. Guarda a diária praticada.</summary>
public class LocacaoVeiculo
{
    public int Id { get; set; }

    public int LocacaoId { get; set; }
    public Locacao? Locacao { get; set; }

    public int VeiculoId { get; set; }
    public Veiculo? Veiculo { get; set; }

    public decimal ValorDiaria { get; set; }
}
