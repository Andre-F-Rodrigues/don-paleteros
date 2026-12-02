using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DonPaleteros.Domain.MateriaPrima;
using DonPaleteros.Domain.Receitas;

namespace DonPaleteros.Carga;

/// <summary>
/// As poucas chamadas da API que a carga usa. O login fica no cookie do <see cref="HttpClient"/>, como no navegador.
/// </summary>
public sealed class ClienteDaApi(HttpClient http)
{
    private static readonly JsonSerializerOptions Opcoes = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public async Task EntrarAsync(string email, string senha, CancellationToken ct)
    {
        using var resposta = await http.PostAsJsonAsync(Rota("api/auth/login"), new { email, senha }, Opcoes, ct);
        await GarantirSucessoAsync(resposta, "Entrar na API", ct);
    }

    public Task<List<IngredienteExistente>> ListarIngredientesAsync(CancellationToken ct) =>
        ObterAsync<List<IngredienteExistente>>("api/ingredientes", "Listar os ingredientes", ct);

    /// <summary>As inativas também: uma receita desativada já existe e não pode nascer de novo.</summary>
    public Task<List<ReceitaExistente>> ListarReceitasAsync(CancellationToken ct) =>
        ObterAsync<List<ReceitaExistente>>("api/receitas?incluirInativas=true", "Listar as receitas", ct);

    public async Task<long> CriarIngredienteAsync(NovoIngrediente ingrediente, CancellationToken ct)
    {
        var corpo = new { ingrediente.Nome, ingrediente.Unidade, ingrediente.ExigeLote };
        using var resposta = await http.PostAsJsonAsync(Rota("api/ingredientes"), corpo, Opcoes, ct);
        return (await LerAsync<IngredienteExistente>(resposta, $"Criar o ingrediente \"{ingrediente.Nome}\"", ct)).Id;
    }

    public async Task<long> CriarReceitaAsync(NovaReceita receita, IReadOnlyDictionary<string, long> idsDosIngredientes, CancellationToken ct)
    {
        var corpo = new
        {
            receita.Nome,
            receita.Categoria,
            receita.RendimentoPorReceita,
            receita.Pasteuriza,
            Itens = receita.Itens.Select(i => new { IngredienteId = idsDosIngredientes[i.Ingrediente], i.Quantidade, i.Etapa }).ToList(),
        };
        using var resposta = await http.PostAsJsonAsync(Rota("api/receitas"), corpo, Opcoes, ct);
        return (await LerAsync<ReceitaExistente>(resposta, $"Criar a receita \"{receita.Nome}\"", ct)).Id;
    }

    private static Uri Rota(string rota) => new(rota, UriKind.Relative);

    private async Task<T> ObterAsync<T>(string rota, string acao, CancellationToken ct)
    {
        using var resposta = await http.GetAsync(Rota(rota), ct);
        return await LerAsync<T>(resposta, acao, ct);
    }

    private static async Task<T> LerAsync<T>(HttpResponseMessage resposta, string acao, CancellationToken ct)
    {
        await GarantirSucessoAsync(resposta, acao, ct);
        return await resposta.Content.ReadFromJsonAsync<T>(Opcoes, ct)
            ?? throw new ErroDaApiException($"{acao}: a API respondeu vazio.");
    }

    /// <summary>Repassa o <c>detail</c> do ProblemDetails, que é a mensagem que a tela mostraria.</summary>
    private static async Task GarantirSucessoAsync(HttpResponseMessage resposta, string acao, CancellationToken ct)
    {
        if (resposta.IsSuccessStatusCode)
        {
            return;
        }

        var detalhe = string.Empty;
        try
        {
            var problema = await resposta.Content.ReadFromJsonAsync<Problema>(Opcoes, ct);
            detalhe = problema?.Detail ?? problema?.Title ?? string.Empty;
        }
        catch (JsonException)
        {
            // Sem ProblemDetails no corpo (um 403 do ASP.NET, por exemplo): fica só o código.
        }

        throw new ErroDaApiException($"{acao}: {(int)resposta.StatusCode} {resposta.ReasonPhrase}. {detalhe}".TrimEnd());
    }

    private sealed record Problema(string? Title, string? Detail);
}

public sealed record IngredienteExistente(long Id, string Nome, UnidadeMedida Unidade);

public sealed record ReceitaExistente(long Id, string Nome, CategoriaReceita Categoria);

/// <summary>A API recusou uma chamada; a mensagem traz o motivo que ela deu.</summary>
public sealed class ErroDaApiException(string mensagem) : Exception(mensagem);
