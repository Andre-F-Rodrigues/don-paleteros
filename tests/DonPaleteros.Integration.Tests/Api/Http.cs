using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DonPaleteros.Integration.Tests.Api;

internal static class Http
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public static Task<HttpResponseMessage> PostarAsync<T>(this HttpClient cliente, string url, T corpo) =>
        cliente.PostAsJsonAsync(url, corpo, Json);

    public static async Task<T> LerAsync<T>(this HttpResponseMessage resposta) =>
        await resposta.Content.ReadFromJsonAsync<T>(Json)
            ?? throw new InvalidOperationException($"Resposta vazia de {resposta.RequestMessage?.RequestUri}.");

    public static async Task<T> ObterAsync<T>(this HttpClient cliente, string url)
    {
        var resposta = await cliente.GetAsync(new Uri(url, UriKind.Relative));
        resposta.EnsureSuccessStatusCode();
        return await resposta.LerAsync<T>();
    }
}

internal sealed record Problema(int Status, string Title, string Detail);
