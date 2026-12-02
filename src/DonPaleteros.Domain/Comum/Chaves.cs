namespace DonPaleteros.Domain.Comum;

/// <summary>
/// As chaves do catálogo de mensagens (Mensagens.resx, em espanhol, e Mensagens.pt-BR.resx). Cada uma tem de
/// existir nos dois arquivos, com os mesmos {0}: o teste do catálogo confere. São do tipo <see cref="Chave"/>, e não
/// string: um texto solto no lugar de uma chave não compila.
/// </summary>
public static class Chaves
{
    /// <summary>Datos inválidos</summary>
    public static readonly Chave TituloDadosInvalidos = new(nameof(TituloDadosInvalidos));

    /// <summary>Regla de negocio</summary>
    public static readonly Chave TituloRegraDeNegocio = new(nameof(TituloRegraDeNegocio));

    /// <summary>Registro repetido</summary>
    public static readonly Chave TituloRepetido = new(nameof(TituloRepetido));

    /// <summary>No encontrado</summary>
    public static readonly Chave TituloNaoEncontrado = new(nameof(TituloNaoEncontrado));

    /// <summary>No autorizado</summary>
    public static readonly Chave TituloNaoAutorizado = new(nameof(TituloNaoAutorizado));

    /// <summary>Cuenta bloqueada</summary>
    public static readonly Chave TituloContaBloqueada = new(nameof(TituloContaBloqueada));

    /// <summary>No se pudieron leer los datos enviados.</summary>
    public static readonly Chave DadosIlegiveis = new(nameof(DadosIlegiveis));

    /// <summary>Datos inválidos.</summary>
    public static readonly Chave DadosInvalidos = new(nameof(DadosInvalidos));

    /// <summary>Ya existe un registro con ese nombre.</summary>
    public static readonly Chave RegistroRepetido = new(nameof(RegistroRepetido));

    /// <summary>Esta ruta de la API no existe.</summary>
    public static readonly Chave RotaDaApiNaoExiste = new(nameof(RotaDaApiNaoExiste));

    /// <summary>Correo o contraseña incorrectos.</summary>
    public static readonly Chave LoginIncorreto = new(nameof(LoginIncorreto));

    /// <summary>Demasiados intentos fallidos. Inténtelo de nuevo dentro de 15 minutos.</summary>
    public static readonly Chave ContaBloqueada = new(nameof(ContaBloqueada));

    /// <summary>Falta la contraseña actual.</summary>
    public static readonly Chave FaltaSenhaAtual = new(nameof(FaltaSenhaAtual));

    /// <summary>Falta la contraseña nueva.</summary>
    public static readonly Chave FaltaSenhaNova = new(nameof(FaltaSenhaNova));

    /// <summary>Falta la contraseña.</summary>
    public static readonly Chave FaltaSenha = new(nameof(FaltaSenha));

    /// <summary>Falta el nombre.</summary>
    public static readonly Chave FaltaNome = new(nameof(FaltaNome));

    /// <summary>Falta el correo.</summary>
    public static readonly Chave FaltaEmail = new(nameof(FaltaEmail));

    /// <summary>Ya existe un usuario con ese correo.</summary>
    public static readonly Chave UsuarioEmailRepetido = new(nameof(UsuarioEmailRepetido));

    /// <summary>El correo no es válido.</summary>
    public static readonly Chave EmailInvalido = new(nameof(EmailInvalido));

    /// <summary>La contraseña debe tener al menos {0} caracteres.</summary>
    public static readonly Chave SenhaCurta = new(nameof(SenhaCurta));

    /// <summary>La contraseña actual no es correcta.</summary>
    public static readonly Chave SenhaAtualErrada = new(nameof(SenhaAtualErrada));

    /// <summary>El nombre puede tener como máximo {0} caracteres.</summary>
    public static readonly Chave NomeLongo = new(nameof(NomeLongo));

    /// <summary>No se puede quitar el perfil de administrador al último administrador activo.</summary>
    public static readonly Chave UltimoAdminPerfil = new(nameof(UltimoAdminPerfil));

    /// <summary>No se puede desactivar al último administrador activo.</summary>
    public static readonly Chave UltimoAdminDesativar = new(nameof(UltimoAdminDesativar));

    /// <summary>El perfil debe ser uno de estos: {0}.</summary>
    public static readonly Chave PerfilInvalido = new(nameof(PerfilInvalido));

    /// <summary>El usuario {0} no existe.</summary>
    public static readonly Chave UsuarioNaoExiste = new(nameof(UsuarioNaoExiste));

    /// <summary>El proveedor {0} no existe.</summary>
    public static readonly Chave FornecedorNaoExiste = new(nameof(FornecedorNaoExiste));

    /// <summary>El ingrediente {0} no existe.</summary>
    public static readonly Chave IngredienteNaoExiste = new(nameof(IngredienteNaoExiste));

    /// <summary>El producto {0} no existe.</summary>
    public static readonly Chave ProdutoNaoExiste = new(nameof(ProdutoNaoExiste));

    /// <summary>El lote {0} no existe.</summary>
    public static readonly Chave LoteNaoExiste = new(nameof(LoteNaoExiste));

    /// <summary>La receta {0} no existe.</summary>
    public static readonly Chave ReceitaNaoExiste = new(nameof(ReceitaNaoExiste));

    /// <summary>Ingredientes que no existen: {0}.</summary>
    public static readonly Chave IngredientesInexistentes = new(nameof(IngredientesInexistentes));

    /// <summary>Lotes que no existen: {0}.</summary>
    public static readonly Chave LotesInexistentes = new(nameof(LotesInexistentes));

    /// <summary>Falta el nombre del proveedor.</summary>
    public static readonly Chave FaltaNomeFornecedor = new(nameof(FaltaNomeFornecedor));

    /// <summary>Falta el nombre del ingrediente.</summary>
    public static readonly Chave FaltaNomeIngrediente = new(nameof(FaltaNomeIngrediente));

    /// <summary>Falta el código del lote.</summary>
    public static readonly Chave FaltaCodigoLote = new(nameof(FaltaCodigoLote));

    /// <summary>Falta la descripción del producto.</summary>
    public static readonly Chave FaltaDescricaoProduto = new(nameof(FaltaDescricaoProduto));

    /// <summary>Falta el nombre del equipo.</summary>
    public static readonly Chave FaltaNomeEquipamento = new(nameof(FaltaNomeEquipamento));

    /// <summary>Falta el nombre de la receta.</summary>
    public static readonly Chave FaltaNomeReceita = new(nameof(FaltaNomeReceita));

    /// <summary>Falta la fecha de caducidad del lote.</summary>
    public static readonly Chave FaltaValidadeLote = new(nameof(FaltaValidadeLote));

    /// <summary>El año de caducidad {0} no es válido.</summary>
    public static readonly Chave AnoValidadeInvalido = new(nameof(AnoValidadeInvalido));

    /// <summary>El mes de caducidad {0} no es válido.</summary>
    public static readonly Chave MesValidadeInvalido = new(nameof(MesValidadeInvalido));

    /// <summary>La fecha de caducidad {0:00}/{1:00}/{2} no existe.</summary>
    public static readonly Chave DataValidadeInexistente = new(nameof(DataValidadeInexistente));

    /// <summary>El lote {0} ya se marcó como terminado el {1:dd/MM/yyyy}.</summary>
    public static readonly Chave LoteJaEsgotadoEm = new(nameof(LoteJaEsgotadoEm));

    /// <summary>El lote {0} no puede terminarse antes de su entrada ({1:dd/MM/yyyy}).</summary>
    public static readonly Chave LoteEsgotadoAntesDaEntrada = new(nameof(LoteEsgotadoAntesDaEntrada));

    /// <summary>El lote {0} no es de este ingrediente.</summary>
    public static readonly Chave LoteDeOutroIngrediente = new(nameof(LoteDeOutroIngrediente));

    /// <summary>El lote {0} ya se marcó como terminado.</summary>
    public static readonly Chave LoteJaEsgotado = new(nameof(LoteJaEsgotado));

    /// <summary>El lote {0} caducó el {1}.</summary>
    public static readonly Chave LoteVencido = new(nameof(LoteVencido));

    /// <summary>La producción solo empieza con las temperaturas de los equipos anotadas.</summary>
    public static readonly Chave DiaSemTemperaturas = new(nameof(DiaSemTemperaturas));

    /// <summary>El mismo equipo tiene dos temperaturas.</summary>
    public static readonly Chave TemperaturaRepetida = new(nameof(TemperaturaRepetida));

    /// <summary>El mismo material tiene dos lotes.</summary>
    public static readonly Chave MaterialRepetido = new(nameof(MaterialRepetido));

    /// <summary>Ya hay un día de producción el {0:dd/MM/yyyy}.</summary>
    public static readonly Chave DiaJaExiste = new(nameof(DiaJaExiste));

    /// <summary>No hay día de producción el {0:dd/MM/yyyy}.</summary>
    public static readonly Chave SemDiaNaData = new(nameof(SemDiaNaData));

    /// <summary>Falta la temperatura de: {0}.</summary>
    public static readonly Chave FaltaTemperaturaDe = new(nameof(FaltaTemperaturaDe));

    /// <summary>{0} sin lote registrado: el día se abrió sin él.</summary>
    public static readonly Chave AlertaMaterialSemLote = new(nameof(AlertaMaterialSemLote));

    /// <summary>Todavía hay sabores sin terminar: {0}.</summary>
    public static readonly Chave SaboresSemTerminar = new(nameof(SaboresSemTerminar));

    /// <summary>Falta marcar la limpieza de: {0}.</summary>
    public static readonly Chave FaltaLimpeza = new(nameof(FaltaLimpeza));

    /// <summary>El día {0:dd/MM/yyyy} no tiene la tanda {1}.</summary>
    public static readonly Chave DiaSemTanda = new(nameof(DiaSemTanda));

    /// <summary>El día {0:dd/MM/yyyy} ya está cerrado.</summary>
    public static readonly Chave DiaJaFechado = new(nameof(DiaJaFechado));

    /// <summary>La receta {0} está desactivada.</summary>
    public static readonly Chave ReceitaDesativada = new(nameof(ReceitaDesativada));

    /// <summary>El mismo ingrediente tiene dos lotes.</summary>
    public static readonly Chave IngredienteComDoisLotes = new(nameof(IngredienteComDoisLotes));

    /// <summary>Ingredientes que no están en la receta: {0}.</summary>
    public static readonly Chave IngredientesForaDaReceita = new(nameof(IngredientesForaDaReceita));

    /// <summary>Falta elegir el lote de los ingredientes: {0}.</summary>
    public static readonly Chave FaltaEscolherLotes = new(nameof(FaltaEscolherLotes));

    /// <summary>La receta {0} no se pasteuriza.</summary>
    public static readonly Chave ReceitaNaoPasteuriza = new(nameof(ReceitaNaoPasteuriza));

    /// <summary>La receta {0} se pasteuriza: el pH no se aplica.</summary>
    public static readonly Chave ReceitaPasteurizaSemPh = new(nameof(ReceitaPasteurizaSemPh));

    /// <summary>El pH {0} no es válido: debe estar entre 0 y 14.</summary>
    public static readonly Chave PhInvalido = new(nameof(PhInvalido));

    /// <summary>El pH {0} supera {1}: escriba la justificación, con al menos {2} caracteres.</summary>
    public static readonly Chave PhAcimaSemJustificativa = new(nameof(PhAcimaSemJustificativa));

    /// <summary>Sin pasteurizar, escriba el motivo, con al menos {0} caracteres.</summary>
    public static readonly Chave SemPasteurizarSemMotivo = new(nameof(SemPasteurizarSemMotivo));

    /// <summary>Sin medir el pH, escriba el motivo, con al menos {0} caracteres.</summary>
    public static readonly Chave PhNaoMedidoSemMotivo = new(nameof(PhNaoMedidoSemMotivo));

    /// <summary>La cantidad de paletas producidas debe ser mayor que cero.</summary>
    public static readonly Chave QuantidadeProduzidaInvalida = new(nameof(QuantidadeProduzidaInvalida));

    /// <summary>Antes de terminar {0}, falta registrar la pasteurización.</summary>
    public static readonly Chave FaltaPasteurizacaoParaTerminar = new(nameof(FaltaPasteurizacaoParaTerminar));

    /// <summary>Antes de terminar {0}, falta registrar el pH.</summary>
    public static readonly Chave FaltaPhParaTerminar = new(nameof(FaltaPhParaTerminar));

    /// <summary>El sabor {0} (tanda {1}) ya está terminado.</summary>
    public static readonly Chave SaborJaTerminado = new(nameof(SaborJaTerminado));

    /// <summary>La cantidad de cada ingrediente debe ser mayor que cero.</summary>
    public static readonly Chave QuantidadeIngredienteInvalida = new(nameof(QuantidadeIngredienteInvalida));

    /// <summary>La receta {0} no tiene la versión {1}.</summary>
    public static readonly Chave ReceitaSemVersao = new(nameof(ReceitaSemVersao));

    /// <summary>La receta {0} ya está desactivada.</summary>
    public static readonly Chave ReceitaJaDesativada = new(nameof(ReceitaJaDesativada));

    /// <summary>La receta {0} ya está activa.</summary>
    public static readonly Chave ReceitaJaAtiva = new(nameof(ReceitaJaAtiva));

    /// <summary>El rendimiento por receta debe ser mayor que cero.</summary>
    public static readonly Chave RendimentoInvalido = new(nameof(RendimentoInvalido));

    /// <summary>La receta necesita al menos un ingrediente.</summary>
    public static readonly Chave ReceitaSemIngredientes = new(nameof(ReceitaSemIngredientes));

    /// <summary>El mismo ingrediente aparece dos veces en la misma etapa.</summary>
    public static readonly Chave IngredienteRepetidoNaEtapa = new(nameof(IngredienteRepetidoNaEtapa));

    /// <summary>El número de recetas debe ser mayor que cero.</summary>
    public static readonly Chave NumeroDeReceitasInvalido = new(nameof(NumeroDeReceitasInvalido));

    /// <summary>La fecha final es anterior a la inicial.</summary>
    public static readonly Chave PeriodoInvertido = new(nameof(PeriodoInvertido));

    /// <summary>El período puede tener como máximo {0} días.</summary>
    public static readonly Chave PeriodoLongo = new(nameof(PeriodoLongo));
}
