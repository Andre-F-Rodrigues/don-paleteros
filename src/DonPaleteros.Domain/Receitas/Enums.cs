namespace DonPaleteros.Domain.Receitas;

/// <summary>As categorias da Carta de Sabores da fábrica.</summary>
public enum CategoriaReceita
{
    Frutas,
    Recheadas,
    Especiais,
    SemAcucar,
    Outros,
}

/// <summary>Onde o ingrediente entra: na massa, no recheio ou só na decoração da forma.</summary>
public enum EtapaReceita
{
    Massa,
    Recheio,
    Decoracao,
}
