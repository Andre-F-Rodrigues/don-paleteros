using System.Text.Json;
using DonPaleteros.Domain.MateriaPrima;
using DonPaleteros.Domain.Receitas;

namespace DonPaleteros.Carga;

/// <summary>
/// Lê e confere o arquivo inteiro antes de qualquer chamada à API, e junta todos os erros de uma vez:
/// é melhor corrigir o arquivo numa passada do que descobrir os erros um a um, com metade já cadastrada.
/// </summary>
public static class LeitorDaCarga
{
    private static readonly JsonSerializerOptions Opcoes = new(JsonSerializerDefaults.Web)
    {
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    public static CargaValidada Ler(string json)
    {
        ArquivoDeCarga? arquivo;
        try
        {
            arquivo = JsonSerializer.Deserialize<ArquivoDeCarga>(json, Opcoes);
        }
        catch (JsonException e)
        {
            throw new CargaInvalidaException([$"JSON inválido: {e.Message}"]);
        }

        if (arquivo is null)
        {
            throw new CargaInvalidaException(["O arquivo está vazio."]);
        }

        var erros = new List<string>();
        var ingredientes = LerIngredientes(arquivo.Ingredientes ?? [], erros);
        var receitas = LerReceitas(arquivo.Receitas ?? [], ingredientes, erros);

        if (ingredientes.Count == 0 && receitas.Count == 0 && erros.Count == 0)
        {
            erros.Add("O arquivo não tem ingredientes nem receitas.");
        }

        return erros.Count > 0 ? throw new CargaInvalidaException(erros) : new CargaValidada(ingredientes, receitas);
    }

    private static List<NovoIngrediente> LerIngredientes(IReadOnlyList<IngredienteDaCarga?> lidos, List<string> erros)
    {
        var ingredientes = new List<NovoIngrediente>();
        var nomes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var n = 0; n < lidos.Count; n++)
        {
            var onde = $"Ingrediente {n + 1}";
            if (lidos[n] is not { } lido)
            {
                erros.Add($"{onde}: vazio.");
                continue;
            }

            var nome = lido.Nome?.Trim();
            if (string.IsNullOrEmpty(nome))
            {
                erros.Add($"{onde}: falta o nome.");
                continue;
            }

            onde = $"Ingrediente \"{nome}\"";
            if (!nomes.Add(nome))
            {
                erros.Add($"{onde}: aparece mais de uma vez.");
            }

            if (LerEnum<UnidadeMedida>(lido.Unidade, $"{onde}: unidade", erros) is { } unidade)
            {
                ingredientes.Add(new NovoIngrediente(nome, unidade, lido.ExigeLote));
            }
        }

        return ingredientes;
    }

    private static List<NovaReceita> LerReceitas(
        IReadOnlyList<ReceitaDaCarga?> lidas, IReadOnlyList<NovoIngrediente> ingredientes, List<string> erros)
    {
        var receitas = new List<NovaReceita>();
        var nomes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var declarados = ingredientes.Select(i => i.Nome).ToHashSet(StringComparer.OrdinalIgnoreCase);

        for (var n = 0; n < lidas.Count; n++)
        {
            var onde = $"Receita {n + 1}";
            if (lidas[n] is not { } lida)
            {
                erros.Add($"{onde}: vazia.");
                continue;
            }

            var nome = lida.Nome?.Trim();
            if (string.IsNullOrEmpty(nome))
            {
                erros.Add($"{onde}: falta o nome.");
                continue;
            }

            onde = $"Receita \"{nome}\"";
            var errosAntes = erros.Count;
            if (!nomes.Add(nome))
            {
                erros.Add($"{onde}: aparece mais de uma vez.");
            }

            var categoria = LerEnum<CategoriaReceita>(lida.Categoria, $"{onde}: categoria", erros);

            if (lida.RendimentoPorReceita is not > 0)
            {
                erros.Add($"{onde}: o rendimento por receita tem que ser maior que zero.");
            }

            if (lida.Pasteuriza is null)
            {
                erros.Add($"{onde}: falta dizer se pasteuriza (true ou false).");
            }

            var itens = LerItens(lida.Itens ?? [], onde, declarados, erros);
            if (itens.Count == 0 && erros.Count == errosAntes)
            {
                erros.Add($"{onde}: não tem ingredientes.");
            }

            if (erros.Count == errosAntes)
            {
                receitas.Add(new NovaReceita(nome, categoria!.Value, lida.RendimentoPorReceita!.Value, lida.Pasteuriza!.Value, itens));
            }
        }

        return receitas;
    }

    private static List<NovoItem> LerItens(
        IReadOnlyList<ItemDaCarga?> lidos, string receita, HashSet<string> declarados, List<string> erros)
    {
        var itens = new List<NovoItem>();
        for (var n = 0; n < lidos.Count; n++)
        {
            var onde = $"{receita}, item {n + 1}";
            if (lidos[n] is not { } lido)
            {
                erros.Add($"{onde}: vazio.");
                continue;
            }

            var ingrediente = lido.Ingrediente?.Trim();
            if (string.IsNullOrEmpty(ingrediente))
            {
                erros.Add($"{onde}: falta o ingrediente.");
                continue;
            }

            onde = $"{receita}, \"{ingrediente}\"";
            var valido = true;
            if (!declarados.Contains(ingrediente))
            {
                erros.Add($"{onde}: o ingrediente não está na lista de ingredientes do arquivo.");
                valido = false;
            }

            if (lido.Quantidade is not > 0)
            {
                erros.Add($"{onde}: a quantidade tem que ser maior que zero.");
                valido = false;
            }

            var etapa = lido.Etapa is null ? EtapaReceita.Massa : LerEnum<EtapaReceita>(lido.Etapa, $"{onde}: etapa", erros);
            if (valido && etapa is { } etapaLida)
            {
                itens.Add(new NovoItem(ingrediente, lido.Quantidade!.Value, etapaLida));
            }
        }

        return itens;
    }

    /// <summary>
    /// Só o nome exato do enum. O <c>Enum.TryParse</c> aceitaria "1" ou "grama", e um número no lugar da
    /// unidade passaria calado.
    /// </summary>
    private static T? LerEnum<T>(string? texto, string onde, List<string> erros) where T : struct, Enum
    {
        var nomes = Enum.GetNames<T>();
        var nome = Array.Find(nomes, n => n == texto?.Trim());
        if (nome is not null)
        {
            return Enum.Parse<T>(nome);
        }

        erros.Add(texto is null
            ? $"{onde} faltando (use {string.Join(", ", nomes)})."
            : $"{onde} \"{texto}\" não existe (use {string.Join(", ", nomes)}).");
        return null;
    }
}
