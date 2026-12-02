using System.Globalization;
using System.Text.Json.Serialization;
using DonPaleteros.Api.Autenticacao;
using DonPaleteros.Api.Comum;
using DonPaleteros.Api.MateriaPrima;
using DonPaleteros.Api.Producao;
using DonPaleteros.Api.Receitas;
using DonPaleteros.Api.Relatorios;
using DonPaleteros.Api.Saude;
using DonPaleteros.Api.Usuarios;
using DonPaleteros.Domain.Comum;
using DonPaleteros.Infrastructure;
using Microsoft.AspNetCore.Localization;

PdfDoDia.Configurar();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfraestrutura(builder.Configuration);
builder.Services.AddAutenticacao(builder.Configuration, builder.Environment);
builder.Services.AddHospedagem(builder.Configuration, builder.Environment);
builder.Services.AddHealthChecks().AddCheck<BancoDeDadosHealthCheck>("banco");
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<TratadorDeErros>();
builder.Services.AddOpenApi();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<Relogio>();
builder.Services.Configure<ConfiguracaoProducao>(builder.Configuration.GetSection(ConfiguracaoProducao.Secao));

// Sem isto, uma requisição malformada vira 400 sem corpo fora de Development e 500 em Development
// (o ASP.NET lança a exceção só lá). Lançando sempre, o TratadorDeErros responde igual em todo ambiente.
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);

// Enums como texto no JSON ("Grama", e não 0), igual ao banco.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

app.UseHospedagem(app.Configuration);

// O idioma das mensagens vem do Accept-Language que o app manda (es ou pt-BR); sem ele, espanhol. Só o idioma da
// interface muda: formatação de número e data do servidor continua invariante (o relatório usa o espanhol fixo).
// Antes do UseExceptionHandler, para o tratador de erros já escrever no idioma pedido.
var espanhol = CultureInfo.GetCultureInfo("es");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(CultureInfo.InvariantCulture, espanhol),
    SupportedCultures = [CultureInfo.InvariantCulture],
    SupportedUICultures = [espanhol, CultureInfo.GetCultureInfo("pt-BR")],
    ApplyCurrentCultureToResponseHeaders = true,
});
app.UseExceptionHandler();

// O Angular, compilado em wwwroot, sai antes do login: a tela de login precisa carregar sem sessão.
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.MapHealthChecks("/health").AllowAnonymous();

// A API inteira em /api: sem o prefixo, atualizar a página numa rota do Angular (como /receitas)
// devolveria o JSON da API no lugar da tela.
var api = app.MapGroup("/api");
api.MapAutenticacao();
api.MapMateriaPrima();
api.MapReceitas();
api.MapProducao();
api.MapRelatorios();
api.MapUsuarios();

// Uma rota da API que não existe é 404, e não a tela do Angular.
api.MapFallback(() => Respostas.NaoEncontrado(Chaves.RotaDaApiNaoExiste)).AllowAnonymous();

// Qualquer outra rota sem extensão é do Angular, que resolve no navegador.
app.MapFallbackToFile("index.html").AllowAnonymous();

await PrimeiroAdmin.GarantirAsync(app.Services);

await app.RunAsync();

// Para o WebApplicationFactory dos testes enxergar o ponto de entrada.
public partial class Program;
