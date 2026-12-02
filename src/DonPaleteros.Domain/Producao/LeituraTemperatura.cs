using DonPaleteros.Domain.Comum;

namespace DonPaleteros.Domain.Producao;

/// <summary>A temperatura de um equipamento medida ao abrir o dia (câmara, arcón, geladeira).</summary>
public sealed class LeituraTemperatura
{
    public string Equipamento { get; private set; } = null!;

    public decimal Celsius { get; private set; }

    private LeituraTemperatura()
    {
    }

    public static LeituraTemperatura Criar(string equipamento, decimal celsius)
    {
        return new LeituraTemperatura { Equipamento = Exigir.Texto(equipamento, Chaves.FaltaNomeEquipamento), Celsius = celsius };
    }
}
