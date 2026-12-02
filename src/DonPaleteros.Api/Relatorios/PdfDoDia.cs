using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace DonPaleteros.Api.Relatorios;

/// <summary>
/// O registro do dia numa folha A4 deitada, com as seções na ordem do formulário RIT-12-05-19,
/// para quem já conhece o papel achar cada coisa no mesmo lugar.
/// </summary>
public static class PdfDoDia
{
    private const string Cinza = "#F2F2F2";
    private const string Linha = "#BFBFBF";

    /// <summary>Uma vez, na subida da API.</summary>
    public static void Configurar()
    {
        QuestPDF.Settings.License = LicenseType.Community;

        // Só a fonte embutida (Lato): o PDF sai igual no Windows e no container Linux.
        QuestPDF.Settings.UseSystemFonts = false;
        QuestPDF.Settings.ThrowOnMissingTextGlyphs = true;
    }

    public static byte[] Gerar(RelatorioDoDia r)
    {
        ArgumentNullException.ThrowIfNull(r);

        return Document.Create(documento => documento.Page(pagina =>
        {
            pagina.Size(PageSizes.A4.Landscape());
            pagina.Margin(24);
            pagina.DefaultTextStyle(t => t.FontSize(9));

            pagina.Header().Element(c => Cabecalho(c, r));
            pagina.Content().PaddingTop(10).Column(coluna =>
            {
                coluna.Spacing(12);
                coluna.Item().Row(linha =>
                {
                    linha.Spacing(12);
                    linha.RelativeItem(1).Element(c => Secao(c, "REGISTRO DE TEMPERATURAS", s => Temperaturas(s, r)));
                    linha.RelativeItem(2).Element(c => Secao(c, "LOTE DE PALO Y ENVOLTORIO", s => Lotes(s, r.Materiales, comPaleta: false)));
                });
                coluna.Item().Element(c => Secao(c, "PRODUCCIÓN", s => Paletas(s, r)));
                coluna.Item().Element(c => Secao(c, "MMPP UTILIZADAS EN FABRICACIÓN", s => Lotes(s, r.MateriasPrimas, comPaleta: true)));
                coluna.Item().Element(c => Secao(c, "LIMPIEZA Y DESINFECCIÓN DE INSTALACIONES", s => s.Text(
                    r.Limpieza.Count > 0 ? "Realizada: " + string.Join(", ", r.Limpieza) + "." : "Pendiente: el día aún no se ha cerrado.")));
                coluna.Item().Element(c => Secao(c, "OBSERVACIONES", s => Observacoes(s, r)));
            });
            pagina.Footer().AlignRight().Text(t =>
            {
                t.DefaultTextStyle(x => x.FontSize(7).FontColor(Colors.Grey.Darken1));
                t.Span($"Don Paleteros · Registro de producción del lote {r.Lote} · Página ");
                t.CurrentPageNumber();
                t.Span(" de ");
                t.TotalPages();
            });
        })).GeneratePdf();
    }

    private static void Cabecalho(IContainer container, RelatorioDoDia r) =>
        container.BorderBottom(1).BorderColor(Linha).PaddingBottom(6).Row(linha =>
        {
            linha.RelativeItem().Column(c =>
            {
                c.Item().Text("DON PALETEROS").FontSize(16).Bold();
                c.Item().Text("REGISTRO PRODUCCIÓN · RIT-12-05-19").FontSize(10).SemiBold();
            });
            linha.AutoItem().AlignRight().Column(c =>
            {
                c.Item().AlignRight().Text(t => { t.Span("Fecha: ").SemiBold(); t.Span(r.Fecha); });
                c.Item().AlignRight().Text(t => { t.Span("Lote: ").SemiBold(); t.Span(r.Lote).FontSize(12).Bold(); });
                c.Item().AlignRight().Text(t => { t.Span("Caducidad: ").SemiBold(); t.Span(r.Caducidad); });
                c.Item().AlignRight().Text(t =>
                {
                    t.Span("Estado: ").SemiBold();
                    var estado = t.Span(r.Estado);
                    if (!r.Cerrado)
                    {
                        estado.FontColor(Colors.Red.Darken2).Bold();
                    }
                });
            });
        });

    private static void Secao(IContainer container, string titulo, Action<IContainer> conteudo) =>
        container.Column(c =>
        {
            c.Item().Background(Cinza).Padding(3).Text(titulo).Bold();
            c.Item().PaddingTop(3).Element(conteudo);
        });

    private static void Temperaturas(IContainer container, RelatorioDoDia r) =>
        container.Table(t =>
        {
            t.ColumnsDefinition(c => { c.RelativeColumn(2); c.RelativeColumn(); });
            t.Header(h => { Titulo(h.Cell(), "Equipo"); Titulo(h.Cell(), "Tª"); });
            foreach (var (equipo, temperatura) in r.Temperaturas)
            {
                Celula(t.Cell(), equipo);
                Celula(t.Cell(), temperatura);
            }
        });

    private static void Paletas(IContainer container, RelatorioDoDia r) =>
        container.Table(t =>
        {
            t.ColumnsDefinition(c =>
            {
                c.RelativeColumn(3);
                c.RelativeColumn(1);
                c.RelativeColumn(1);
                c.RelativeColumn(1);
                c.RelativeColumn(1.2f);
                c.RelativeColumn(1.2f);
                c.RelativeColumn(2.4f);
                c.RelativeColumn(2.2f);
            });
            t.Header(h =>
            {
                foreach (var titulo in new[] { "Paleta", "Versión", "Recetas", "Previsto", "Cantidad", "Caducidad", "Pasteurización (tiempo y Tª)", "pH" })
                {
                    Titulo(h.Cell(), titulo);
                }
            });

            if (r.Paletas.Count == 0)
            {
                t.Cell().ColumnSpan(8).Element(c => Celula(c, "Sin paletas registradas."));
            }

            foreach (var p in r.Paletas)
            {
                Celula(t.Cell(), p.Paleta);
                Celula(t.Cell(), p.Version.ToString(MontagemDoRelatorio.Espanhol));
                Celula(t.Cell(), p.Recetas.ToString(MontagemDoRelatorio.Espanhol));
                Celula(t.Cell(), p.Previsto.ToString(MontagemDoRelatorio.Espanhol));
                Celula(t.Cell(), p.Cantidad, negrito: true);
                Celula(t.Cell(), p.Caducidad);
                Celula(t.Cell(), p.Pasteurizacion);
                Celula(t.Cell(), p.Ph);
            }
        });

    private static void Lotes(IContainer container, IReadOnlyList<LinhaDeLote> lotes, bool comPaleta) =>
        container.Table(t =>
        {
            t.ColumnsDefinition(c =>
            {
                if (comPaleta)
                {
                    c.RelativeColumn(2);
                }

                c.RelativeColumn(2.5f);
                c.RelativeColumn(2);
                c.RelativeColumn(1.2f);
            });
            t.Header(h =>
            {
                if (comPaleta)
                {
                    Titulo(h.Cell(), "Paleta");
                }

                Titulo(h.Cell(), comPaleta ? "MMPP" : "Material");
                Titulo(h.Cell(), "Lote");
                Titulo(h.Cell(), "Caducidad");
            });

            if (lotes.Count == 0)
            {
                t.Cell().ColumnSpan(comPaleta ? 4u : 3u).Element(c => Celula(c, "Sin registros."));
            }

            foreach (var l in lotes)
            {
                if (comPaleta)
                {
                    Celula(t.Cell(), l.Paleta);
                }

                Celula(t.Cell(), l.Ingrediente);
                Celula(t.Cell(), l.Lote);
                Celula(t.Cell(), l.Caducidad);
            }
        });

    private static void Observacoes(IContainer container, RelatorioDoDia r) =>
        container.Column(c =>
        {
            if (r.Observaciones.Count == 0)
            {
                c.Item().Text("Sin observaciones.");
            }

            foreach (var linha in r.Observaciones)
            {
                c.Item().Text("• " + linha);
            }
        });

    private static void Titulo(IContainer celula, string texto) =>
        celula.BorderBottom(1).BorderColor(Linha).Padding(3).Text(texto).SemiBold();

    private static void Celula(IContainer celula, string texto, bool negrito = false)
    {
        var t = celula.BorderBottom(0.5f).BorderColor(Linha).Padding(3).Text(texto);
        if (negrito)
        {
            t.Bold();
        }
    }
}
