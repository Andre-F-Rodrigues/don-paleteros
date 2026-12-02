namespace DonPaleteros.Carga;

public sealed record ResultadoDaCarga(
    IReadOnlyList<string> IngredientesNovos,
    IReadOnlyList<string> IngredientesExistentes,
    IReadOnlyList<string> ReceitasNovas,
    IReadOnlyList<string> ReceitasExistentes);

/// <summary>
/// Cadastra o que ainda não existe, comparando pelo nome sem diferenciar maiúsculas. Rodar de novo não duplica nada.
/// Uma receita que já existe não é tocada: mudar receita é versão nova, e isso é com o editor da tela.
/// </summary>
public sealed class Carga(ClienteDaApi api)
{
    public async Task<ResultadoDaCarga> ExecutarAsync(CargaValidada carga, bool simular, CancellationToken ct)
    {
        var cadastrados = new Dictionary<string, IngredienteExistente>(StringComparer.OrdinalIgnoreCase);
        foreach (var existente in await api.ListarIngredientesAsync(ct))
        {
            cadastrados.TryAdd(existente.Nome.Trim(), existente);
        }

        // Antes de gravar qualquer coisa: um ingrediente já cadastrado em outra unidade deixaria a receita errada
        // (2.000 g de água no lugar de 2.000 ml), e a carga não muda o cadastro de ninguém.
        var conflitos = carga.Ingredientes
            .Where(i => cadastrados.TryGetValue(i.Nome, out var existente) && existente.Unidade != i.Unidade)
            .Select(i => $"Ingrediente \"{i.Nome}\": já cadastrado em {cadastrados[i.Nome].Unidade}, e o arquivo diz {i.Unidade}.")
            .ToList();
        if (conflitos.Count > 0)
        {
            throw new CargaInvalidaException(conflitos);
        }

        var receitasCadastradas = (await api.ListarReceitasAsync(ct))
            .Select(r => r.Nome.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var ids = cadastrados.ToDictionary(c => c.Key, c => c.Value.Id, StringComparer.OrdinalIgnoreCase);
        var ingredientesNovos = new List<string>();
        var ingredientesExistentes = new List<string>();
        foreach (var ingrediente in carga.Ingredientes)
        {
            if (ids.ContainsKey(ingrediente.Nome))
            {
                ingredientesExistentes.Add(ingrediente.Nome);
                continue;
            }

            if (!simular)
            {
                ids[ingrediente.Nome] = await api.CriarIngredienteAsync(ingrediente, ct);
            }

            ingredientesNovos.Add(ingrediente.Nome);
        }

        var receitasNovas = new List<string>();
        var receitasExistentes = new List<string>();
        foreach (var receita in carga.Receitas)
        {
            if (receitasCadastradas.Contains(receita.Nome))
            {
                receitasExistentes.Add(receita.Nome);
                continue;
            }

            if (!simular)
            {
                await api.CriarReceitaAsync(receita, ids, ct);
            }

            receitasNovas.Add(receita.Nome);
        }

        return new ResultadoDaCarga(ingredientesNovos, ingredientesExistentes, receitasNovas, receitasExistentes);
    }
}
