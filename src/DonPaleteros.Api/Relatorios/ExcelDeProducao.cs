using ClosedXML.Excel;

namespace DonPaleteros.Api.Relatorios;

/// <summary>
/// Os mesmos dados do PDF, em abas para filtrar. Larguras fixas de propósito: o AdjustToContents
/// do ClosedXML mede o texto com fontes do sistema e falha num container Linux sem fontes.
/// </summary>
public static class ExcelDeProducao
{
    /// <summary>Um dia: produção, MMPP, temperaturas, limpeza e observações.</summary>
    public static byte[] DoDia(RelatorioDoDia r)
    {
        ArgumentNullException.ThrowIfNull(r);
        using var livro = new XLWorkbook();

        var producao = Aba(livro, "Producción", [("Fecha", 12), ("Lote", 8), ("Caducidad", 11), ("Estado", 10), ("Paleta", 28), ("Versión", 8),
            ("Recetas", 8), ("Previsto", 9), ("Cantidad", 9), ("Pasteurización", 26), ("pH", 26)]);
        var linha = 2;
        foreach (var p in r.Paletas)
        {
            Preencher(producao, linha++, r.Fecha, r.Lote, p.Caducidad, r.Estado, p.Paleta, p.Version, p.Recetas, p.Previsto,
                int.TryParse(p.Cantidad, out var cantidad) ? cantidad : p.Cantidad, p.Pasteurizacion, p.Ph);
        }

        var mmpp = Aba(livro, "MMPP", [("Paleta", 28), ("MMPP", 30), ("Lote", 22), ("Caducidad", 11)]);
        linha = 2;
        foreach (var l in r.Materiales.Select(m => m with { Paleta = "(palo y envoltorio)" }).Concat(r.MateriasPrimas))
        {
            Preencher(mmpp, linha++, l.Paleta, l.Ingrediente, l.Lote, l.Caducidad);
        }

        var temperaturas = Aba(livro, "Temperaturas", [("Equipo", 16), ("Tª", 10)]);
        linha = 2;
        foreach (var (equipo, temperatura) in r.Temperaturas)
        {
            Preencher(temperaturas, linha++, equipo, temperatura);
        }

        var limpeza = Aba(livro, "Limpieza", [("Realizada", 30)]);
        linha = 2;
        foreach (var item in r.Limpieza.Count > 0 ? r.Limpieza : ["Pendiente: el día aún no se ha cerrado."])
        {
            Preencher(limpeza, linha++, item);
        }

        var observacoes = Aba(livro, "Observaciones", [("Observación", 110)]);
        linha = 2;
        foreach (var item in r.Observaciones.Count > 0 ? r.Observaciones : ["Sin observaciones."])
        {
            Preencher(observacoes, linha++, item);
        }

        return Salvar(livro);
    }

    /// <summary>Um período: uma linha por paleta por dia, para mostrar o histórico de uma vez.</summary>
    public static byte[] DoPeriodo(IReadOnlyList<RelatorioDoDia> dias, DateOnly desde, DateOnly hasta)
    {
        ArgumentNullException.ThrowIfNull(dias);
        using var livro = new XLWorkbook();

        var producao = Aba(livro, "Producción", [("Fecha", 12), ("Lote", 8), ("Caducidad", 11), ("Estado", 10), ("Paleta", 28), ("Versión", 8),
            ("Recetas", 8), ("Previsto", 9), ("Cantidad", 9), ("Pasteurización", 26), ("pH", 26)]);
        var mmpp = Aba(livro, "MMPP", [("Fecha", 12), ("Lote", 8), ("Paleta", 28), ("MMPP", 30), ("Lote MMPP", 22), ("Caducidad MMPP", 14)]);
        var observacoes = Aba(livro, "Observaciones", [("Fecha", 12), ("Lote", 8), ("Observación", 100)]);

        int linhaProducao = 2, linhaMmpp = 2, linhaObservacao = 2;
        foreach (var r in dias)
        {
            foreach (var p in r.Paletas)
            {
                Preencher(producao, linhaProducao++, r.Fecha, r.Lote, p.Caducidad, r.Estado, p.Paleta, p.Version, p.Recetas, p.Previsto,
                    int.TryParse(p.Cantidad, out var cantidad) ? cantidad : p.Cantidad, p.Pasteurizacion, p.Ph);
            }

            foreach (var l in r.Materiales.Select(m => m with { Paleta = "(palo y envoltorio)" }).Concat(r.MateriasPrimas))
            {
                Preencher(mmpp, linhaMmpp++, r.Fecha, r.Lote, l.Paleta, l.Ingrediente, l.Lote, l.Caducidad);
            }

            foreach (var o in r.Observaciones)
            {
                Preencher(observacoes, linhaObservacao++, r.Fecha, r.Lote, o);
            }
        }

        var resumo = livro.Worksheets.Add("Período", 1);
        resumo.Cell(1, 1).Value = "Don Paleteros · Registro de producción";
        resumo.Cell(1, 1).Style.Font.Bold = true;
        resumo.Cell(2, 1).Value = $"Desde {desde.ToString("dd/MM/yyyy", MontagemDoRelatorio.Espanhol)} hasta {hasta.ToString("dd/MM/yyyy", MontagemDoRelatorio.Espanhol)}";
        resumo.Cell(3, 1).Value = $"Días de producción: {dias.Count}";
        resumo.Column(1).Width = 50;

        return Salvar(livro);
    }

    private static IXLWorksheet Aba(XLWorkbook livro, string nome, (string Titulo, double Largura)[] colunas)
    {
        var aba = livro.Worksheets.Add(nome);
        for (var i = 0; i < colunas.Length; i++)
        {
            aba.Cell(1, i + 1).Value = colunas[i].Titulo;
            aba.Column(i + 1).Width = colunas[i].Largura;
        }

        var cabecalho = aba.Range(1, 1, 1, colunas.Length);
        cabecalho.Style.Font.Bold = true;
        cabecalho.Style.Fill.BackgroundColor = XLColor.FromHtml("#F2F2F2");
        aba.SheetView.FreezeRows(1);
        aba.Range(1, 1, 1, colunas.Length).SetAutoFilter();
        return aba;
    }

    private static void Preencher(IXLWorksheet aba, int linha, params object[] valores)
    {
        for (var i = 0; i < valores.Length; i++)
        {
            aba.Cell(linha, i + 1).Value = valores[i] switch
            {
                int numero => numero,
                string texto => texto,
                _ => valores[i].ToString(),
            };
        }
    }

    private static byte[] Salvar(XLWorkbook livro)
    {
        using var memoria = new MemoryStream();
        livro.SaveAs(memoria);
        return memoria.ToArray();
    }
}
