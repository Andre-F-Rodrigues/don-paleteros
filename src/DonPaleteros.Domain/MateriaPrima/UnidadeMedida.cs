namespace DonPaleteros.Domain.MateriaPrima;

/// <summary>
/// As receitas misturam litros e gramas de água. Cada ingrediente fica numa unidade só,
/// e a conversão acontece ao cadastrar a receita, não na hora de pesar.
/// </summary>
public enum UnidadeMedida
{
    Grama,
    Mililitro,
    Unidade,
}
