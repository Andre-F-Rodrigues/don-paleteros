namespace DonPaleteros.Carga;

internal static class Programa
{
    private const string VariavelDoEmail = "DONPALETEROS_EMAIL";
    private const string VariavelDaSenha = "DONPALETEROS_SENHA";

    private static readonly string Uso = $"""
        Uso: dotnet run --project tools/DonPaleteros.Carga -- --arquivo <receitas.json> [--api <url>] [--simular]

          --arquivo   O JSON com ingredientes e receitas (fica fora do Git, em dados-reais/).
          --api       Onde a API está. Padrão: http://localhost:5080
          --simular   Só mostra o que seria cadastrado, sem gravar nada.

        O login é de um usuário Admin, pelas variáveis de ambiente {VariavelDoEmail} e {VariavelDaSenha}.
        """;

    public static async Task<int> Main(string[] args)
    {
        string? arquivo = null;
        var enderecoDaApi = "http://localhost:5080";
        var simular = false;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--arquivo" when i + 1 < args.Length:
                    arquivo = args[++i];
                    break;
                case "--api" when i + 1 < args.Length:
                    enderecoDaApi = args[++i];
                    break;
                case "--simular":
                    simular = true;
                    break;
                default:
                    await Console.Error.WriteLineAsync(Uso);
                    return 2;
            }
        }

        var email = Environment.GetEnvironmentVariable(VariavelDoEmail);
        var senha = Environment.GetEnvironmentVariable(VariavelDaSenha);
        if (arquivo is null || string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(senha))
        {
            await Console.Error.WriteLineAsync(Uso);
            return 2;
        }

        if (!Uri.TryCreate(enderecoDaApi.EndsWith('/') ? enderecoDaApi : enderecoDaApi + "/", UriKind.Absolute, out var api)
            || (api.Scheme != Uri.UriSchemeHttps && !(api.Scheme == Uri.UriSchemeHttp && api.IsLoopback)))
        {
            // A senha vai no corpo do login: em http, só para a API da própria máquina.
            await Console.Error.WriteLineAsync($"Endereço da API inválido: \"{enderecoDaApi}\". Use https, ou http só para localhost.");
            return 2;
        }

        try
        {
            var carga = LeitorDaCarga.Ler(await File.ReadAllTextAsync(arquivo));
            using var http = new HttpClient { BaseAddress = api };
            var cliente = new ClienteDaApi(http);
            await cliente.EntrarAsync(email.Trim(), senha, CancellationToken.None);

            var resultado = await new Carga(cliente).ExecutarAsync(carga, simular, CancellationToken.None);
            Imprimir(resultado, simular);
            return 0;
        }
        catch (CargaInvalidaException e)
        {
            await Console.Error.WriteLineAsync("Nada foi cadastrado. Corrija o arquivo:");
            foreach (var erro in e.Erros)
            {
                await Console.Error.WriteLineAsync($"  - {erro}");
            }

            return 1;
        }
        catch (ErroDaApiException e)
        {
            await Console.Error.WriteLineAsync(e.Message);
            await Console.Error.WriteLineAsync("Rodar de novo é seguro: o que já foi cadastrado é pulado.");
            return 1;
        }
        catch (Exception e) when (e is HttpRequestException or IOException or UnauthorizedAccessException)
        {
            await Console.Error.WriteLineAsync(e.Message);
            return 1;
        }
    }

    private static void Imprimir(ResultadoDaCarga resultado, bool simular)
    {
        var verbo = simular ? "seriam criados" : "criados";
        Console.WriteLine(simular ? "SIMULAÇÃO: nada foi gravado." : "Carga concluída.");
        Console.WriteLine();
        Listar($"Ingredientes {verbo}", resultado.IngredientesNovos);
        Listar("Ingredientes que já existiam (pulados)", resultado.IngredientesExistentes);
        Listar($"Receitas {(simular ? "que seriam criadas" : "criadas")}", resultado.ReceitasNovas);
        Listar("Receitas que já existiam (puladas, sem alteração)", resultado.ReceitasExistentes);
    }

    private static void Listar(string titulo, IReadOnlyList<string> nomes)
    {
        Console.WriteLine($"{titulo}: {nomes.Count}");
        foreach (var nome in nomes)
        {
            Console.WriteLine($"  - {nome}");
        }
    }
}
