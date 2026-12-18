using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

// No renumerar: se guarda con cada nueva entrada de Viaje.
public enum TipoEntradaViaje
{
    Legada = 0, Dia = 1, Recursos = 2, Camino = 3, Batalla = 4, Descanso = 5, Evento = 6
}

[DisallowMultipleComponent]
public abstract class Bitacora : MonoBehaviour
{
    private const int RegistrosPorPaginaCampania = 20;

    private readonly List<BitacoraEntradaSaveData> entradasCampania = new List<BitacoraEntradaSaveData>();
    private readonly List<EntradaCombate> entradasBatalla = new List<EntradaCombate>();
    private readonly List<string> bufferNombresCaidos = new List<string>();

    private ContextoBatalla contextoBatallaPendiente;
    private BitacoraDecisionBatallaSaveData decisionEventoEnBatalla;

    internal void RegistrarDecisionEnEsperaDeBatalla(string texto, int batalla, int emboscada)
    {
        var cm = CampaignManager.Instance;
        var nodo = cm?.scMapaManager?.nodoActual;
        if (nodo == null || string.IsNullOrWhiteSpace(texto)) return;
        decisionEventoEnBatalla = new BitacoraDecisionBatallaSaveData
        {
            texto = Sanitizar(texto), region = cm.scAtributosZona?.ID ?? 0, x = nodo.posXNodo, y = nodo.posYNodo,
            batalla = batalla, emboscada = emboscada
        };
    }
    // Para las heridas: quien hirio al personaje (Obituario si muere despues, fuera de la batalla).
    public string FaccionIdBatallaPendiente => contextoBatallaPendiente != null ? contextoBatallaPendiente.FactionId : string.Empty;
    public string FaccionNombreBatallaPendiente => contextoBatallaPendiente != null ? contextoBatallaPendiente.FactionName : string.Empty;
    private FiltroBitacora filtroActual = FiltroBitacora.Todo;
    private readonly List<int> indicesVista = new List<int>();
    private int conteoVistaCalculado = -1;
    private bool vistaSucia = true;
    private bool debugTextoFlotanteRecursosEmitido;
    private bool ancladoALaUltimaPagina = true;
    private bool mostrandoCombate;
    private int diaActual = 1;
    private int paginaVisible = 1;
    private int rondaActual = 1;
    private int ultimoDiaRegistrado = 0;

    private static readonly Regex RegexTagsNoPermitidos =
        new Regex(@"</?(?!\s*(?:b|i|color|size|mark|sprite)\b)[^>]+>",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex RegexGuionInicial =
        new Regex(@"^((?:\s*<[^>]+>\s*)*)-\s*", RegexOptions.Compiled);

    private static readonly Regex RegexEncabezadoDiaEntrada =
        new Regex(@"^[\s-]*(?:D\u00EDa|Dia|Day|\u5929)\s*\d+\s*$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex RegexPrefijoHoraEntrada =
        new Regex(@"^[\s-]*(?:\[[^\]]*\]\s*)?", RegexOptions.Compiled);

    private static readonly Regex RegexSelloHoraViaje =
        new Regex(@"^\s*\[(?:(?<h>[01]\d|2[0-3]):(?<m>[0-5]\d)|--:--)\]\s*", RegexOptions.Compiled);

    private static readonly Regex RegexColorTags =
        new Regex(@"</?color(?:=[^>]+)?>", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private struct EntradaCombate
    {
        public int Ronda;
        public string Texto;
    }

    private sealed class ContextoBatalla
    {
        public string FactionId;
        public string FactionName;
        public int BattleId;
        public int EmboscadaId;
        public readonly List<string> ParticipantIds = new List<string>();
    }

    protected abstract TextMeshProUGUI LogText { get; }
    public abstract TMP_SpriteAsset SpriteAssetRecursos { get; }
    public abstract TMP_SpriteAsset SpriteAssetCombate { get; }
    protected abstract int MaxEntradasCombate { get; }
    protected abstract string ColorDia { get; }
    protected abstract string ColorActual { get; }
    protected abstract string ColorPasado { get; }
    protected abstract int SizeActualPct { get; }
    protected abstract int SizePasadoPct { get; }
    protected abstract bool DebugTextoFlotanteRecursos { get; set; }
    protected abstract string DebugMensajeTextoFlotanteRecursos { get; }
    protected int CantidadEntradasCampania => ObtenerVistaCampania().Count;
    public FiltroBitacora FiltroActual => filtroActual;
    public int VersionRegistroCampania { get; private set; }

    // Lectura del registro de la batalla actual (pestana "Batalla" de la Bitacora en combate).
    public int VersionRegistroBatalla { get; private set; }
    public int CantidadEntradasBatalla => entradasBatalla.Count;
    public bool TryObtenerEntradaBatalla(int indice, out int ronda, out string texto)
    {
        ronda = 0;
        texto = null;
        if (indice < 0 || indice >= entradasBatalla.Count)
            return false;
        ronda = entradasBatalla[indice].Ronda;
        texto = entradasBatalla[indice].Texto;
        return true;
    }

    protected static bool TryLeerNumeroDiaCampania(string texto, out int dia)
    {
        dia = 0;
        if (!RegexEncabezadoDiaEntrada.IsMatch(texto))
            return false;
        int inicio = texto.TrimEnd().Length - 1;
        while (inicio >= 0 && char.IsDigit(texto[inicio]))
            inicio--;
        return int.TryParse(texto.Substring(inicio + 1).Trim(), out dia);
    }

    private void Awake()
    {
        AplicarSpriteAssetLog(false);
    }

    private void OnValidate()
    {
        AplicarSpriteAssetLog(false);
    }

    private void Update()
    {
        ProcesarDebugTextoFlotanteRecursos();
    }

    public void SetDiaActual(int numeroTurno, bool esCombate = false)
    {
        int valorNormalizado = Mathf.Max(1, numeroTurno);
        if (esCombate)
        {
            rondaActual = valorNormalizado;
            if (mostrandoCombate)
            {
                ReconstruirTexto(false);
            }

            return;
        }

        diaActual = valorNormalizado;
        if (ancladoALaUltimaPagina || paginaVisible <= 0)
        {
            paginaVisible = GetUltimaPagina();
        }

        if (!mostrandoCombate)
        {
            ReconstruirTexto(false);
        }
    }

    public int GetDiaActual()
    {
        return diaActual;
    }

    public int GetPaginaVisible()
    {
        return paginaVisible > 0 ? paginaVisible : 1;
    }

    public int GetCantidadPaginas()
    {
        return GetUltimaPagina();
    }

    public bool MostrarPagina(int pagina)
    {
        int paginaNormalizada = Mathf.Clamp(pagina, 1, GetUltimaPagina());
        if (paginaNormalizada != pagina)
        {
            return false;
        }

        mostrandoCombate = false;
        paginaVisible = paginaNormalizada;
        ancladoALaUltimaPagina = paginaVisible >= GetUltimaPagina();
        ReconstruirTexto(false);
        return true;
    }

    public void MostrarPaginaActual()
    {
        mostrandoCombate = false;
        paginaVisible = GetUltimaPagina();
        ancladoALaUltimaPagina = true;
        ReconstruirTexto(false);
    }

    public bool MostrarPaginaAnterior()
    {
        int paginaActualNormalizada = Mathf.Clamp(GetPaginaVisible(), 1, GetUltimaPagina());
        return paginaActualNormalizada > 1 && MostrarPagina(paginaActualNormalizada - 1);
    }

    public bool MostrarPaginaSiguiente()
    {
        int ultimaPagina = GetUltimaPagina();
        int paginaActualNormalizada = Mathf.Clamp(GetPaginaVisible(), 1, ultimaPagina);
        return paginaActualNormalizada < ultimaPagina && MostrarPagina(paginaActualNormalizada + 1);
    }

    public int GetDiaVisible()
    {
        return GetPaginaVisible();
    }

    public int GetCantidadDias()
    {
        return GetCantidadPaginas();
    }

    public bool MostrarDia(int dia)
    {
        return MostrarPagina(dia);
    }

    public void MostrarDiaActual()
    {
        MostrarPaginaActual();
    }

    public bool MostrarDiaAnterior()
    {
        return MostrarPaginaAnterior();
    }

    public bool MostrarDiaSiguiente()
    {
        return MostrarPaginaSiguiente();
    }

    public void RegistrarInicioDia(int dia, int esperanza, int oro, int materiales, int suministros, int tipoClima = 0)
    {
        diaActual = Mathf.Max(1, dia);
        RegistrarCabeceraDeDiaSiHaceFalta(diaActual, esperanza, oro, materiales, suministros);
    }

    public void AsegurarDiaActualConSnapshotSiFalta(int dia, int esperanza, int oro, int materiales, int suministros, int tipoClima = 0)
    {
        diaActual = Mathf.Max(1, dia);
        if (diaActual > ultimoDiaRegistrado)
        {
            RegistrarCabeceraDeDiaSiHaceFalta(diaActual, esperanza, oro, materiales, suministros);
            return;
        }

        if (paginaVisible <= 0 || ancladoALaUltimaPagina)
        {
            paginaVisible = GetUltimaPagina();
        }

        if (!mostrandoCombate)
        {
            ReconstruirTexto(false);
        }
    }

    private static int HoraActualParaViaje() => CampaignManager.Instance?.ObtenerMinutoDeBitacora() ?? -1;

    internal static int CalcularMinutoDeViaje(double horas)
    {
        if (double.IsNaN(horas) || double.IsInfinity(horas) || horas < 0d) return -1;
        return Math.Min(1439, (int)Math.Floor((horas % 24d) * 60d));
    }

    private static string FormatearMinutoDeViaje(int minuto) => $"{minuto / 60:00}:{minuto % 60:00}";

    public void RegistrarLlegadaNodo(int tipoNodo)
    {
        AgregarEntradaCampania(ConstruirTextoLlegadaNodo(tipoNodo), TipoEntradaViaje.Camino, HoraActualParaViaje());
    }

    // Nodo de Evento: linea propia del evento (BitacoraLlegadaEventos); si no tiene, la generica.
    public void RegistrarLlegadaEvento(int idEvento)
    {
        if (idEvento > 0 && BitacoraLlegadaEventos.TryObtener(idEvento, out string linea))
        {
            AgregarEntradaCampania(linea, TipoEntradaViaje.Camino, HoraActualParaViaje());
            return;
        }

        RegistrarLlegadaNodo(2);
    }

    public void RegistrarDescanso()
    {
        AgregarEntradaCampania(TraducirTextoBitacora(TextoBitacoraId.CaravanaDescanso), TipoEntradaViaje.Descanso, HoraActualParaViaje());
    }

    public void PrepararContextoBatalla(string factionId, string factionName, int battleId, int emboscadaId, IEnumerable<Personaje> participantes)
    {
        contextoBatallaPendiente = new ContextoBatalla
        {
            FactionId = factionId ?? string.Empty,
            FactionName = factionName ?? string.Empty,
            BattleId = battleId,
            EmboscadaId = emboscadaId
        };

        if (participantes == null)
        {
            return;
        }

        foreach (Personaje participante in participantes)
        {
            if (participante == null)
            {
                continue;
            }

            string persistentId = participante.EnsurePersistentId();
            if (string.IsNullOrWhiteSpace(persistentId) || contextoBatallaPendiente.ParticipantIds.Contains(persistentId))
            {
                continue;
            }

            contextoBatallaPendiente.ParticipantIds.Add(persistentId);
        }
    }

    public void RegistrarResumenBatalla(int resultado, IList<Personaje> personajes)
    {
        if (contextoBatallaPendiente == null)
        {
            return;
        }

        string nombreFaccion = string.IsNullOrWhiteSpace(contextoBatallaPendiente.FactionName)
            ? TraducirTextoBitacora(TextoBitacoraId.FaccionEnemigaGenerica)
            : contextoBatallaPendiente.FactionName.Trim();

        bufferNombresCaidos.Clear();
        var caidosNuevos = new List<ObituarioRegistroSaveData>();
        if (personajes != null)
        {
            foreach (string persistentId in contextoBatallaPendiente.ParticipantIds)
            {
                if (string.IsNullOrWhiteSpace(persistentId))
                {
                    continue;
                }

                Personaje personajeEncontrado = BuscarPersonajePorId(personajes, persistentId);
                if (personajeEncontrado == null || !personajeEncontrado.Camp_Muerto)
                {
                    continue;
                }

                bufferNombresCaidos.Add(personajeEncontrado.sNombre);
                ObituarioRegistroSaveData registro = BitacoraArchivo.RegistrarCaida(personajeEncontrado, nombreFaccion, diaActual,
                    contextoBatallaPendiente.FactionId);
                if (registro != null)
                {
                    caidosNuevos.Add(registro);
                    AvisoMuerteUI.Encolar(personajeEncontrado, registro); // se muestra al cerrar la pantalla de resultados
                }
            }
        }

        string resumen = ConstruirResumenBatalla(resultado, nombreFaccion, bufferNombresCaidos);
        var decision = decisionEventoEnBatalla;
        decisionEventoEnBatalla = null;
        var cm = CampaignManager.Instance;
        var nodo = cm?.scMapaManager?.nodoActual;
        if (decision != null && nodo != null && decision.region == (cm.scAtributosZona?.ID ?? 0)
            && decision.x == nodo.posXNodo && decision.y == nodo.posYNodo
            && decision.batalla == contextoBatallaPendiente.BattleId && decision.emboscada == contextoBatallaPendiente.EmboscadaId
            && !string.IsNullOrWhiteSpace(decision.texto))
            resumen += " · " + decision.texto;
        contextoBatallaPendiente = null;
        if (!string.IsNullOrWhiteSpace(resumen))
        {
            AgregarEntradaCampania(resumen, TipoEntradaViaje.Batalla, HoraActualParaViaje());
        }

        foreach (ObituarioRegistroSaveData caido in caidosNuevos)
        {
            string palabras = UltimasPalabras.LineaBitacora(caido);
            if (!string.IsNullOrEmpty(palabras))
            {
                AgregarEntradaCampania(palabras, TipoEntradaViaje.Batalla, HoraActualParaViaje());
            }
        }

        // Duelo: el resto de la caravana tira TS Mental por cada caido nuevo.
        ObituarioHomenajes.ResolverDuelo(caidosNuevos, personajes);
    }

    public void Escribir(string mensaje, bool esCombate = false)
    {
        if (esCombate && BattleManager.Instance != null && BattleManager.Instance.silenciarLogCombate)
        {
            return;
        }

        string limpia = Sanitizar(mensaje);
        if (string.IsNullOrWhiteSpace(limpia))
        {
            return;
        }

        if (esCombate)
        {
            entradasBatalla.Add(new EntradaCombate { Ronda = rondaActual, Texto = limpia });
            VersionRegistroBatalla++;
            mostrandoCombate = true;
            RecortarEntradasCombateSiExcede();
            ReconstruirTexto(false);
            return;
        }

        AgregarEntradaCampania(limpia);
    }

    internal void EscribirViaje(string texto, TipoEntradaViaje tipo, int minuto) =>
        AgregarEntradaCampania(texto, tipo, minuto);

    public void Limpiar()
    {
        BitacoraArchivo.Limpiar();
        vistaSucia = true;
        VersionRegistroCampania++;
        entradasCampania.Clear();
        entradasBatalla.Clear();
        bufferNombresCaidos.Clear();
        contextoBatallaPendiente = null;
        decisionEventoEnBatalla = null;
        mostrandoCombate = false;
        ancladoALaUltimaPagina = true;
        diaActual = 1;
        paginaVisible = 1;
        rondaActual = 1;
        ultimoDiaRegistrado = 0;

        if (LogText != null)
        {
            LogText.text = string.Empty;
        }

        LimpiarRenderCampaniaPersonalizado();
    }

    public void LimpiarDesdeCampania()
    {
        entradasBatalla.Clear();
        mostrandoCombate = true;
        if (LogText != null)
        {
            LogText.text = string.Empty;
        }

        LimpiarRenderCampaniaPersonalizado();
    }

    public void LimpiarDesdeBatalla()
    {
        entradasBatalla.Clear();
        mostrandoCombate = false;
        if (ancladoALaUltimaPagina || paginaVisible <= 0)
        {
            paginaVisible = GetUltimaPagina();
        }

        ReconstruirTexto(false);
    }

    public BitacoraSaveData ExportarSaveData()
    {
        BitacoraSaveData data = new BitacoraSaveData();
        data.ultimoDiaRegistrado = ultimoDiaRegistrado;
        data.decisionEventoEnBatalla = decisionEventoEnBatalla;
        BitacoraArchivo.Exportar(data);

        for (int i = 0; i < entradasCampania.Count; i++)
        {
            var entrada = entradasCampania[i];
            data.entradasCampania.Add(new BitacoraEntradaSaveData
            {
                texto = entrada.texto, tipo = entrada.tipo, dia = entrada.dia, minutoCodificado = entrada.minutoCodificado
            });
        }

        return data;
    }

    public void ImportarSaveData(BitacoraSaveData data, int diaFallback, int esperanza, int oro, int materiales, int suministros, int tipoClimaActual = 0)
    {
        BitacoraArchivo.Importar(data);
        decisionEventoEnBatalla = data?.decisionEventoEnBatalla;
        vistaSucia = true;
        VersionRegistroCampania++;
        filtroActual = FiltroBitacora.Todo;
        entradasCampania.Clear();
        entradasBatalla.Clear();
        bufferNombresCaidos.Clear();
        contextoBatallaPendiente = null;
        mostrandoCombate = false;
        ancladoALaUltimaPagina = true;
        diaActual = Mathf.Max(1, diaFallback);
        paginaVisible = 1;
        rondaActual = 1;
        ultimoDiaRegistrado = 0;

        bool importoFormatoPlano = false;
        if (data != null && data.entradasCampania != null && data.entradasCampania.Count > 0)
        {
            for (int i = 0; i < data.entradasCampania.Count; i++)
            {
                BitacoraEntradaSaveData entrada = data.entradasCampania[i];
                if (entrada == null || string.IsNullOrWhiteSpace(entrada.texto))
                {
                    continue;
                }

                ImportarEntradaViaje(entrada);
            }

            ultimoDiaRegistrado = Mathf.Max(ultimoDiaRegistrado, data.ultimoDiaRegistrado);
            importoFormatoPlano = entradasCampania.Count > 0;
        }

        if (!importoFormatoPlano && data != null && data.dias != null && data.dias.Count > 0)
        {
            List<BitacoraDiaSaveData> diasLegados = new List<BitacoraDiaSaveData>(data.dias);
            diasLegados.Sort((a, b) =>
            {
                int diaA = a != null ? a.dia : 0;
                int diaB = b != null ? b.dia : 0;
                return diaA.CompareTo(diaB);
            });

            for (int i = 0; i < diasLegados.Count; i++)
            {
                BitacoraDiaSaveData diaData = diasLegados[i];
                if (diaData == null)
                {
                    continue;
                }

                int dia = Mathf.Max(1, diaData.dia);
                AgregarEntradaCampaniaInterna(ConstruirEncabezadoDia(dia), TipoEntradaViaje.Dia, dia);
                if (diaData.tieneSnapshotRecursos)
                {
                    AgregarEntradaCampaniaInterna(ConstruirEntradaRecursos(
                        diaData.esperanzaInicial,
                        diaData.oroInicial,
                        diaData.materialesIniciales,
                        diaData.suministrosIniciales), TipoEntradaViaje.Recursos, dia);
                }

                if (diaData.entradas != null)
                {
                    for (int j = 0; j < diaData.entradas.Count; j++)
                    {
                        BitacoraEntradaSaveData entrada = diaData.entradas[j];
                        if (entrada == null || string.IsNullOrWhiteSpace(entrada.texto))
                        {
                            continue;
                        }

                        ImportarEntradaViaje(entrada);
                    }
                }

                ultimoDiaRegistrado = Mathf.Max(ultimoDiaRegistrado, dia);
            }
        }

        AsegurarDiaActualConSnapshotSiFalta(diaActual, esperanza, oro, materiales, suministros);
    }

    public static string ConstruirTextoSubidaDeNivelNarrativo(string nombrePersonaje)
    {
        string nombreSeguro = string.IsNullOrWhiteSpace(nombrePersonaje) ? "Alguien" : nombrePersonaje.Trim();
        switch (ObtenerIdiomaBitacoraEstatico())
        {
            case TRADU.IdiomaIngles:
                return nombreSeguro + " has shown improvement in their skills.";
            case TRADU.IdiomaPortugues:
                return nombreSeguro + " demonstrou melhora em suas habilidades.";
            case TRADU.IdiomaChinoSimplificado:
                return (nombreSeguro == "Alguien" ? "\u67D0\u4EBA" : nombreSeguro) + " \u7684\u80FD\u529B\u6709\u6240\u63D0\u5347\u3002";
            default:
                return nombreSeguro + " ha mostrado mejor\u00EDa en sus habilidades.";
        }
    }

    public static string ObtenerNombreAmenazaSubterraneaBitacora()
    {
        switch (ObtenerIdiomaBitacoraEstatico())
        {
            case TRADU.IdiomaIngles:
                return "Underground threats";
            case TRADU.IdiomaPortugues:
                return "Amea\u00E7as subterr\u00E2neas";
            case TRADU.IdiomaChinoSimplificado:
                return "\u5730\u4E0B\u5A01\u80C1";
            default:
                return "Amenazas del subsuelo";
        }
    }

    private void RegistrarCabeceraDeDiaSiHaceFalta(int dia, int esperanza, int oro, int materiales, int suministros)
    {
        if (dia <= ultimoDiaRegistrado)
        {
            if (paginaVisible <= 0 || ancladoALaUltimaPagina)
            {
                paginaVisible = GetUltimaPagina();
            }

            if (!mostrandoCombate)
            {
                ReconstruirTexto(false);
            }

            return;
        }

        bool estabaAnclado = ancladoALaUltimaPagina || paginaVisible <= 0;
        ultimoDiaRegistrado = dia;
        AgregarEntradaCampaniaInterna(ConstruirEncabezadoDia(dia), TipoEntradaViaje.Dia, dia);
        AgregarEntradaCampaniaInterna(ConstruirEntradaRecursos(esperanza, oro, materiales, suministros), TipoEntradaViaje.Recursos, dia);

        if (estabaAnclado)
        {
            paginaVisible = GetUltimaPagina();
            ancladoALaUltimaPagina = true;
        }

        if (!mostrandoCombate)
        {
            ReconstruirTexto(false);
        }
    }

    private string ConstruirEncabezadoDia(int dia)
    {
        return "---------------- " + TraducirTextoBitacora(TextoBitacoraId.EtiquetaDia) + " " + dia;
    }

    private string ConstruirEntradaRecursos(int esperanza, int oro, int materiales, int suministros)
    {
        StringBuilder sb = new StringBuilder(96);
        sb.Append(TraducirTextoBitacora(TextoBitacoraId.RecursoEsperanza)).Append(": ").Append(esperanza);
        sb.Append(" | ").Append(TraducirTextoBitacora(TextoBitacoraId.RecursoOro)).Append(": ").Append(oro);
        sb.Append(" | ").Append(TraducirTextoBitacora(TextoBitacoraId.RecursoMateriales)).Append(": ").Append(materiales);
        sb.Append(" | ").Append(TraducirTextoBitacora(TextoBitacoraId.RecursoSuministros)).Append(": ").Append(suministros);
        return sb.ToString();
    }

    private void AgregarEntradaCampania(string mensaje, TipoEntradaViaje tipo = TipoEntradaViaje.Legada, int minuto = -1)
    {
        string limpia = Sanitizar(mensaje);
        if (string.IsNullOrWhiteSpace(limpia))
        {
            return;
        }

        bool tieneHora = minuto >= 0 && minuto < 1440;
        if (tieneHora && !RegexSelloHoraViaje.IsMatch(limpia))
            limpia = "[" + FormatearMinutoDeViaje(minuto) + "] " + limpia;
        AgregarEntradaCampaniaInterna(limpia, tipo, diaActual, tieneHora ? minuto + 1 : 0);
        if (ancladoALaUltimaPagina || paginaVisible <= 0)
        {
            paginaVisible = GetUltimaPagina();
            ancladoALaUltimaPagina = true;
        }

        if (!mostrandoCombate)
        {
            ReconstruirTexto(false);
        }
    }

    public void EstablecerFiltro(FiltroBitacora filtro)
    {
        if (filtroActual == filtro)
        {
            return;
        }

        filtroActual = filtro;
        vistaSucia = true;
        VersionRegistroCampania++;
        AlCambiarVistaCampania();
        mostrandoCombate = false;
        ancladoALaUltimaPagina = true;
        paginaVisible = GetUltimaPagina();
        ReconstruirTexto(false);
    }

    // Cantidad de entradas "reales" (sin cabeceras ni recursos) que coinciden con un filtro. Para los contadores de las fichas.
    public int ContarEntradasDeFiltro(FiltroBitacora filtro)
    {
        int total = 0;
        for (int i = 0; i < entradasCampania.Count; i++)
        {
            TipoEntradaViaje categoria = ClasificarEntradaViaje(entradasCampania[i]);
            if (categoria == TipoEntradaViaje.Dia || categoria == TipoEntradaViaje.Recursos)
            {
                continue;
            }

            if (filtro == FiltroBitacora.Todo || CoincideConFiltro(categoria, filtro))
            {
                total++;
            }
        }

        return total;
    }

    private List<int> ObtenerVistaCampania()
    {
        if (!vistaSucia && conteoVistaCalculado == entradasCampania.Count)
        {
            return indicesVista;
        }

        indicesVista.Clear();
        int cantidad = entradasCampania.Count;
        if (filtroActual == FiltroBitacora.Todo)
        {
            for (int i = 0; i < cantidad; i++)
            {
                indicesVista.Add(i);
            }
        }
        else
        {
            int indiceCabecera = -1;
            int indiceSaldo = -1;
            bool cabeceraAgregada = false;
            for (int i = 0; i < cantidad; i++)
            {
                TipoEntradaViaje categoria = ClasificarEntradaViaje(entradasCampania[i]);
                if (categoria == TipoEntradaViaje.Dia)
                {
                    indiceCabecera = i;
                    indiceSaldo = -1;
                    cabeceraAgregada = false;
                    continue;
                }

                if (categoria == TipoEntradaViaje.Recursos)
                {
                    if (indiceCabecera >= 0 && !cabeceraAgregada) indiceSaldo = i;
                    continue;
                }

                if (!CoincideConFiltro(categoria, filtroActual))
                {
                    continue;
                }

                if (indiceCabecera >= 0 && !cabeceraAgregada)
                {
                    indicesVista.Add(indiceCabecera);
                    if (indiceSaldo >= 0) indicesVista.Add(indiceSaldo);
                    cabeceraAgregada = true;
                }

                indicesVista.Add(i);
            }
        }

        conteoVistaCalculado = cantidad;
        vistaSucia = false;
        return indicesVista;
    }

    private static bool CoincideConFiltro(TipoEntradaViaje categoria, FiltroBitacora filtro)
    {
        switch (filtro)
        {
            case FiltroBitacora.Camino: return categoria == TipoEntradaViaje.Camino || categoria == TipoEntradaViaje.Descanso;
            case FiltroBitacora.Batallas: return categoria == TipoEntradaViaje.Batalla;
            case FiltroBitacora.Eventos: return categoria == TipoEntradaViaje.Evento;
            default: return true;
        }
    }

    // Deduce el tipo de entrada desde su texto (funciona con guardados viejos y en los 4 idiomas).
    protected static TipoEntradaViaje ClasificarEntrada(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return TipoEntradaViaje.Evento;
        }

        if (RegexEncabezadoDiaEntrada.IsMatch(texto))
        {
            return TipoEntradaViaje.Dia;
        }

        string t = RegexPrefijoHoraEntrada.Replace(texto, string.Empty);
        if (t.Contains(" | ")
            && (t.StartsWith("Esperanza:", StringComparison.Ordinal)
                || t.StartsWith("Hope:", StringComparison.Ordinal)
                || t.StartsWith("Esperan\u00E7a:", StringComparison.Ordinal)
                || t.StartsWith("\u5E0C\u671B:", StringComparison.Ordinal)))
        {
            return TipoEntradaViaje.Recursos;
        }

        if (t.StartsWith("Victoria frente", StringComparison.Ordinal)
            || t.StartsWith("Derrota frente", StringComparison.Ordinal)
            || t.StartsWith("Victory against", StringComparison.Ordinal)
            || t.StartsWith("Defeat against", StringComparison.Ordinal)
            || t.StartsWith("Vit\u00F3ria contra", StringComparison.Ordinal)
            || t.StartsWith("Derrota contra", StringComparison.Ordinal)
            || t.StartsWith("\u6218\u80DC\u4E86", StringComparison.Ordinal)
            || t.StartsWith("\u8D25\u4E8E", StringComparison.Ordinal))
        {
            return TipoEntradaViaje.Batalla;
        }

        if (t.StartsWith("La caravana descans", StringComparison.Ordinal)
            || t.StartsWith("The caravan rested", StringComparison.Ordinal)
            || t.StartsWith("A caravana descansou", StringComparison.Ordinal)
            || t.StartsWith("\u8F66\u961F\u4F11\u6574", StringComparison.Ordinal))
        {
            return TipoEntradaViaje.Descanso;
        }

        if (t.StartsWith("La caravana ha ", StringComparison.Ordinal)
            || t.StartsWith("La tierra se ha abierto", StringComparison.Ordinal)
            || t.StartsWith("The caravan ", StringComparison.Ordinal)
            || t.StartsWith("The ground opened", StringComparison.Ordinal)
            || t.StartsWith("A caravana ", StringComparison.Ordinal)
            || t.StartsWith("A terra se abriu", StringComparison.Ordinal)
            || t.StartsWith("\u8F66\u961F", StringComparison.Ordinal)
            || t.StartsWith("\u5927\u5730", StringComparison.Ordinal)
            || BitacoraLlegadaEventos.EsLineaDeLlegada(t))
        {
            return TipoEntradaViaje.Camino;
        }

        return TipoEntradaViaje.Evento;
    }

    private TipoEntradaViaje ClasificarEntradaViaje(BitacoraEntradaSaveData entrada) =>
        entrada.tipo >= TipoEntradaViaje.Dia && entrada.tipo <= TipoEntradaViaje.Evento
            ? entrada.tipo : ClasificarEntrada(entrada.texto);

    private void AgregarEntradaCampaniaInterna(string mensaje, TipoEntradaViaje tipo = TipoEntradaViaje.Legada,
        int dia = 0, int minutoCodificado = 0)
    {
        if (string.IsNullOrWhiteSpace(mensaje)) return;
        entradasCampania.Add(new BitacoraEntradaSaveData
        {
            texto = mensaje, tipo = tipo, dia = dia, minutoCodificado = minutoCodificado
        });
        VersionRegistroCampania++;
    }

    private void ImportarEntradaViaje(BitacoraEntradaSaveData entrada)
    {
        string texto = Sanitizar(entrada.texto);
        AgregarEntradaCampaniaInterna(texto, entrada.tipo, entrada.dia, entrada.minutoCodificado);
        if (TryLeerDiaDeEntrada(entrada, out int dia))
            ultimoDiaRegistrado = Math.Max(ultimoDiaRegistrado, dia);
    }

    protected int NormalizarPaginaVisible(int totalPaginas)
    {
        int totalNormalizado = Mathf.Max(1, totalPaginas);
        paginaVisible = ancladoALaUltimaPagina
            ? totalNormalizado
            : Mathf.Clamp(GetPaginaVisible(), 1, totalNormalizado);
        ancladoALaUltimaPagina = paginaVisible >= totalNormalizado;
        return paginaVisible;
    }

    private int GetUltimaPagina()
    {
        if (TryGetCantidadPaginasCampania(out int cantidadPaginasPersonalizada))
        {
            return Mathf.Max(1, cantidadPaginasPersonalizada);
        }

        if (CantidadEntradasCampania <= 0)
        {
            return 1;
        }

        return Mathf.CeilToInt(CantidadEntradasCampania / (float)RegistrosPorPaginaCampania);
    }

    private void RecortarEntradasCombateSiExcede()
    {
        int maximo = Mathf.Max(1, MaxEntradasCombate);
        if (entradasBatalla.Count <= maximo)
        {
            return;
        }

        entradasBatalla.RemoveRange(0, entradasBatalla.Count - maximo);
    }

    private void ReconstruirTexto(bool forzarCombate)
    {
        bool renderizarCombate = forzarCombate || mostrandoCombate;
        if (renderizarCombate)
        {
            LimpiarRenderCampaniaPersonalizado();
        }
        else if (TryRenderizarCampaniaPersonalizada())
        {
            if (LogText != null)
            {
                LogText.text = string.Empty;
            }

            return;
        }
        else
        {
            LimpiarRenderCampaniaPersonalizado();
        }

        if (LogText == null)
        {
            return;
        }

        LogText.textWrappingMode = TextWrappingModes.Normal;
        LogText.richText = true;
        LogText.enableAutoSizing = false;
        LogText.overflowMode = TextOverflowModes.Truncate;
        AplicarSpriteAssetLog(renderizarCombate);
        LogText.text = renderizarCombate ? ConstruirTextoCombate() : ConstruirTextoCampania();
    }

    private string ConstruirTextoCombate()
    {
        if (entradasBatalla.Count == 0)
        {
            return string.Empty;
        }

        StringBuilder sb = new StringBuilder(entradasBatalla.Count * 64);
        for (int i = 0; i < entradasBatalla.Count; i++)
        {
            EntradaCombate entrada = entradasBatalla[i];
            string mensajeRender = TextoIconosCombate.FormatearIconos(NormalizarMensajeRender(entrada.Texto), SpriteAssetCombate != null);
            string etiquetaRonda = TraducirTextoBitacora(TextoBitacoraId.EtiquetaRonda);
            string prefijo = $"<color={ColorDia}>- {etiquetaRonda} {entrada.Ronda}</color>";
            bool esRondaActual = entrada.Ronda == rondaActual;

            if (esRondaActual)
            {
                sb.Append("<size=").Append(SizeActualPct).Append("%><color=").Append(ColorActual).Append(">")
                  .Append(prefijo).Append(" - ").Append(mensajeRender)
                  .Append("</color></size>");
            }
            else
            {
                sb.Append("<i><size=").Append(SizePasadoPct).Append("%><color=").Append(ColorPasado).Append(">")
                  .Append(prefijo).Append(" - ").Append(mensajeRender)
                  .Append("</color></size></i>");
            }

            if (i < entradasBatalla.Count - 1)
            {
                sb.Append('\n');
            }
        }

        return sb.ToString();
    }

    private string ConstruirTextoCampania()
    {
        if (CantidadEntradasCampania == 0)
        {
            return AplicarFiltroTextoNegroBitacora(TraducirTextoBitacora(TextoBitacoraId.SinRegistros));
        }

        int pagina = Mathf.Clamp(GetPaginaVisible(), 1, GetUltimaPagina());
        if (pagina != paginaVisible)
        {
            paginaVisible = pagina;
            ancladoALaUltimaPagina = paginaVisible >= GetUltimaPagina();
        }

        ObtenerRangoPaginaCampania(pagina, out int indiceInicial, out int indiceFinal);
        StringBuilder sb = new StringBuilder((indiceFinal - indiceInicial) * 64);

        for (int i = indiceInicial; i < indiceFinal; i++)
        {
            string mensajeRender = ObtenerEntradaCampaniaFormateada(i, false);
            sb.Append(mensajeRender);

            if (i < indiceFinal - 1)
            {
                sb.Append('\n');
            }
        }

        return AplicarFiltroTextoNegroBitacora(sb.ToString());
    }

    protected static string AplicarFiltroTextoNegroBitacora(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return string.Empty;
        }

        string sinColores = RegexColorTags.Replace(texto, string.Empty);
        return "<color=#000000>" + sinColores + "</color>";
    }

    private void AplicarSpriteAssetLog(bool esCombate)
    {
        if (LogText == null)
        {
            return;
        }

        TMP_SpriteAsset spriteAsset = esCombate ? SpriteAssetCombate : SpriteAssetRecursos;
        if (spriteAsset != null)
        {
            TextoIconosCombate.NormalizarSpriteAsset(spriteAsset);
            LogText.spriteAsset = spriteAsset;
        }
    }

    private void ProcesarDebugTextoFlotanteRecursos()
    {
        if (!DebugTextoFlotanteRecursos)
        {
            debugTextoFlotanteRecursosEmitido = false;
            return;
        }

        if (debugTextoFlotanteRecursosEmitido)
        {
            return;
        }

        debugTextoFlotanteRecursosEmitido = true;
        if (CampaignManager.Instance == null)
        {
            Debug.LogWarning("No se pudo imprimir el texto flotante debug de recursos: CampaignManager.Instance es null.");
            return;
        }

        CampaignManager.Instance.GenerarTextoFlotanteCampa\u00F1a(DebugMensajeTextoFlotanteRecursos, Color.cyan);
    }

    private static string Sanitizar(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return string.Empty;
        }

        string limpio = RegexTagsNoPermitidos.Replace(texto, string.Empty);
        return limpio.Replace("\r\n", " ").Replace('\n', ' ').Trim();
    }

    protected string ObtenerEntradaCampania(int indice)
    {
        List<int> vista = ObtenerVistaCampania();
        if (indice < 0 || indice >= vista.Count)
        {
            return string.Empty;
        }

        return entradasCampania[vista[indice]].texto;
    }

    private BitacoraEntradaSaveData EntradaViajeVisible(int indice)
    {
        List<int> vista = ObtenerVistaCampania();
        return indice >= 0 && indice < vista.Count ? entradasCampania[vista[indice]] : null;
    }

    protected TipoEntradaViaje TipoEntradaCampaniaVisible(int indice)
    {
        var entrada = EntradaViajeVisible(indice);
        return entrada == null ? TipoEntradaViaje.Evento : ClasificarEntradaViaje(entrada);
    }

    protected bool TryLeerDiaViajeVisible(int indice, out int dia) =>
        TryLeerDiaDeEntrada(EntradaViajeVisible(indice), out dia);

    private static bool TryLeerDiaDeEntrada(BitacoraEntradaSaveData entrada, out int dia)
    {
        dia = 0;
        if (entrada == null) return false;
        if (entrada.tipo == TipoEntradaViaje.Dia && entrada.dia > 0)
        {
            dia = entrada.dia;
            return true;
        }
        // Solo se deduce desde el texto cuando no hay un tipo válido que lo desmienta.
        return (entrada.tipo <= TipoEntradaViaje.Dia || entrada.tipo > TipoEntradaViaje.Evento)
            && TryLeerNumeroDiaCampania(entrada.texto ?? string.Empty, out dia);
    }

    protected string ObtenerEntradaViajeSinHora(int indice, bool iconos, out string hora)
    {
        var entrada = EntradaViajeVisible(indice);
        string texto = RetirarSelloHoraDeViaje(entrada?.texto ?? string.Empty, entrada?.minutoCodificado ?? 0, out hora);
        return TextoRecursosCampania.FormatearRecursos(NormalizarMensajeRender(texto), iconos);
    }

    internal static string RetirarSelloHoraDeViaje(string texto, int minutoCodificado, out string hora)
    {
        var sello = RegexSelloHoraViaje.Match(texto);
        hora = minutoCodificado > 0 && minutoCodificado <= 1440
            ? FormatearMinutoDeViaje(minutoCodificado - 1)
            : sello.Success && sello.Groups["h"].Success
                ? sello.Groups["h"].Value + ":" + sello.Groups["m"].Value : string.Empty;
        return sello.Success ? texto.Substring(sello.Length) : texto;
    }

    protected string ObtenerEntradaCampaniaFormateada(int indice, bool incluirIconos)
    {
        return TextoRecursosCampania.FormatearRecursos(
            NormalizarMensajeRender(ObtenerEntradaCampania(indice)),
            incluirIconos);
    }

    // Se llama cuando cambia el filtro de la bitacora de viaje (las subclases invalidan su paginado).
    protected virtual void AlCambiarVistaCampania()
    {
    }

    protected virtual bool TryGetCantidadPaginasCampania(out int cantidadPaginas)
    {
        cantidadPaginas = 0;
        return false;
    }

    protected virtual bool TryGetRangoPaginaCampania(int pagina, out int indiceInicial, out int indiceFinal)
    {
        indiceInicial = 0;
        indiceFinal = 0;
        return false;
    }

    protected virtual bool TryRenderizarCampaniaPersonalizada()
    {
        return false;
    }

    protected virtual void LimpiarRenderCampaniaPersonalizado()
    {
    }

    private void ObtenerRangoPaginaCampania(int pagina, out int indiceInicial, out int indiceFinal)
    {
        if (TryGetRangoPaginaCampania(pagina, out indiceInicial, out indiceFinal))
        {
            indiceInicial = Mathf.Clamp(indiceInicial, 0, CantidadEntradasCampania);
            indiceFinal = Mathf.Clamp(indiceFinal, indiceInicial, CantidadEntradasCampania);
            return;
        }

        indiceInicial = (pagina - 1) * RegistrosPorPaginaCampania;
        indiceFinal = Mathf.Min(indiceInicial + RegistrosPorPaginaCampania, CantidadEntradasCampania);
    }

    protected static string NormalizarMensajeRender(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return string.Empty;
        }

        return RegexGuionInicial.Replace(texto, "$1");
    }

    private static Personaje BuscarPersonajePorId(IList<Personaje> personajes, string persistentId)
    {
        if (personajes == null || string.IsNullOrWhiteSpace(persistentId))
        {
            return null;
        }

        for (int i = 0; i < personajes.Count; i++)
        {
            Personaje personaje = personajes[i];
            if (personaje == null)
            {
                continue;
            }

            string personajeId = personaje.EnsurePersistentId();
            if (string.Equals(personajeId, persistentId, StringComparison.Ordinal))
            {
                return personaje;
            }
        }

        return null;
    }

    private string ConstruirTextoLlegadaNodo(int tipoNodo)
    {
        switch (tipoNodo)
        {
            case 1: return TraducirTextoBitacora(TextoBitacoraId.NodoBatalla);
            case 2: return TraducirTextoBitacora(TextoBitacoraId.NodoEvento);
            case 3: return TraducirTextoBitacora(TextoBitacoraId.NodoClaro);
            case 4: return TraducirTextoBitacora(TextoBitacoraId.NodoAsentamiento);
            case 5: return TraducirTextoBitacora(TextoBitacoraId.NodoRecursos);
            case 6: return TraducirTextoBitacora(TextoBitacoraId.NodoPuestoComercial);
            case 7: return TraducirTextoBitacora(TextoBitacoraId.NodoViajeros);
            case 8: return TraducirTextoBitacora(TextoBitacoraId.NodoBatallaElite);
            case 10: return TraducirTextoBitacora(TextoBitacoraId.NodoBatallaFinal);
            case 11: return TraducirTextoBitacora(TextoBitacoraId.NodoAtaqueCaravana);
            case 12: return TraducirTextoBitacora(TextoBitacoraId.NodoSubterraneo);
            case 14: return TraducirTextoBitacora(TextoBitacoraId.NodoSantuario);
            case 15: return TraducirTextoBitacora(TextoBitacoraId.NodoRitual);
            case 16: return TraducirTextoBitacora(TextoBitacoraId.NodoSalvamento);
            default: return TraducirTextoBitacora(TextoBitacoraId.NodoGenerico);
        }
    }

    private string ConstruirResumenBatalla(int resultado, string faccion, List<string> nombresCaidos)
    {
        string resumenBase = resultado == 1
            ? string.Format(TraducirTextoBitacora(TextoBitacoraId.ResumenVictoria), faccion)
            : string.Format(TraducirTextoBitacora(TextoBitacoraId.ResumenDerrota), faccion);

        if (nombresCaidos == null || nombresCaidos.Count == 0)
        {
            return resumenBase;
        }

        string listaNombres = FormatearListaNombres(nombresCaidos);
        if (nombresCaidos.Count == 1)
        {
            return resumenBase + " " + string.Format(TraducirTextoBitacora(TextoBitacoraId.CayoCompaneroSingular), listaNombres);
        }

        return resumenBase + " " + string.Format(TraducirTextoBitacora(TextoBitacoraId.CayoCompaneroPlural), listaNombres);
    }

    private string FormatearListaNombres(List<string> nombres)
    {
        if (nombres == null || nombres.Count == 0)
        {
            return string.Empty;
        }

        if (nombres.Count == 1)
        {
            return nombres[0];
        }

        string conector = TraducirTextoBitacora(TextoBitacoraId.ConectorLista);
        if (nombres.Count == 2)
        {
            return nombres[0] + " " + conector + " " + nombres[1];
        }

        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < nombres.Count; i++)
        {
            if (i > 0)
            {
                sb.Append(i == nombres.Count - 1 ? " " + conector + " " : ", ");
            }

            sb.Append(nombres[i]);
        }

        return sb.ToString();
    }

    private int ObtenerIdiomaBitacora()
    {
        if (TRADU.i == null)
        {
            return TRADU.IdiomaEspanol;
        }

        return TRADU.i.nIdioma;
    }

    private static int ObtenerIdiomaBitacoraEstatico()
    {
        if (TRADU.i == null)
        {
            return TRADU.IdiomaEspanol;
        }

        return TRADU.i.nIdioma;
    }

    private string TraducirTextoBitacora(TextoBitacoraId id)
    {
        switch (ObtenerIdiomaBitacora())
        {
            case TRADU.IdiomaIngles:
                return ObtenerTextoIngles(id);
            case TRADU.IdiomaPortugues:
                return ObtenerTextoPortugues(id);
            case TRADU.IdiomaChinoSimplificado:
                return ObtenerTextoChino(id);
            default:
                return ObtenerTextoEspanol(id);
        }
    }

    private static string ObtenerTextoEspanol(TextoBitacoraId id)
    {
        switch (id)
        {
            case TextoBitacoraId.EtiquetaDia: return "D\u00EDa";
            case TextoBitacoraId.EtiquetaRonda: return "Ronda";
            case TextoBitacoraId.SinRegistros: return "Sin registros.";
            case TextoBitacoraId.RecursoEsperanza: return "Esperanza";
            case TextoBitacoraId.RecursoOro: return "Oro";
            case TextoBitacoraId.RecursoMateriales: return "Materiales";
            case TextoBitacoraId.RecursoSuministros: return "Suministros";
            case TextoBitacoraId.CaravanaDescanso: return "La caravana descans\u00F3.";
            case TextoBitacoraId.ResumenVictoria: return "Victoria frente a {0}.";
            case TextoBitacoraId.ResumenDerrota: return "Derrota frente a {0}.";
            case TextoBitacoraId.CayoCompaneroSingular: return "Ha ca\u00EDdo {0}.";
            case TextoBitacoraId.CayoCompaneroPlural: return "Han ca\u00EDdo {0}.";
            case TextoBitacoraId.ConectorLista: return "y";
            case TextoBitacoraId.FaccionEnemigaGenerica: return "el enemigo";
            case TextoBitacoraId.NodoBatalla: return "La caravana ha llegado a un campo de batalla.";
            case TextoBitacoraId.NodoEvento: return "La caravana ha llegado a un punto de inter\u00E9s.";
            case TextoBitacoraId.NodoClaro: return "La caravana ha llegado a un claro.";
            case TextoBitacoraId.NodoAsentamiento: return "La caravana ha llegado a un asentamiento.";
            case TextoBitacoraId.NodoRecursos: return "La caravana ha llegado a una zona de recursos.";
            case TextoBitacoraId.NodoPuestoComercial: return "La caravana ha llegado a un puesto comercial.";
            case TextoBitacoraId.NodoViajeros: return "La caravana ha encontrado viajeros en el camino.";
            case TextoBitacoraId.NodoBatallaElite: return "La caravana ha llegado a un frente peligroso.";
            case TextoBitacoraId.NodoBatallaFinal: return "La caravana ha llegado al enfrentamiento decisivo.";
            case TextoBitacoraId.NodoAtaqueCaravana: return "La caravana ha entrado en una zona expuesta.";
            case TextoBitacoraId.NodoSubterraneo: return "La tierra se ha abierto bajo la caravana.";
            case TextoBitacoraId.NodoSantuario: return "La caravana ha llegado a un santuario.";
            case TextoBitacoraId.NodoRitual: return "La caravana ha llegado a un sitio ritual.";
            case TextoBitacoraId.NodoSalvamento: return "La caravana ha llegado a un punto de rescate.";
            default: return "La caravana ha llegado a un nuevo tramo del camino.";
        }
    }

    private static string ObtenerTextoIngles(TextoBitacoraId id)
    {
        switch (id)
        {
            case TextoBitacoraId.EtiquetaDia: return "Day";
            case TextoBitacoraId.EtiquetaRonda: return "Round";
            case TextoBitacoraId.SinRegistros: return "No records.";
            case TextoBitacoraId.RecursoEsperanza: return "Hope";
            case TextoBitacoraId.RecursoOro: return "Gold";
            case TextoBitacoraId.RecursoMateriales: return "Materials";
            case TextoBitacoraId.RecursoSuministros: return "Supplies";
            case TextoBitacoraId.CaravanaDescanso: return "The caravan rested.";
            case TextoBitacoraId.ResumenVictoria: return "Victory against {0}.";
            case TextoBitacoraId.ResumenDerrota: return "Defeat against {0}.";
            case TextoBitacoraId.CayoCompaneroSingular: return "{0} fell.";
            case TextoBitacoraId.CayoCompaneroPlural: return "{0} fell.";
            case TextoBitacoraId.ConectorLista: return "and";
            case TextoBitacoraId.FaccionEnemigaGenerica: return "the enemy";
            case TextoBitacoraId.NodoBatalla: return "The caravan reached a battlefield.";
            case TextoBitacoraId.NodoEvento: return "The caravan reached a point of interest.";
            case TextoBitacoraId.NodoClaro: return "The caravan reached a clearing.";
            case TextoBitacoraId.NodoAsentamiento: return "The caravan reached a settlement.";
            case TextoBitacoraId.NodoRecursos: return "The caravan reached a resource area.";
            case TextoBitacoraId.NodoPuestoComercial: return "The caravan reached a trading post.";
            case TextoBitacoraId.NodoViajeros: return "The caravan met travelers on the road.";
            case TextoBitacoraId.NodoBatallaElite: return "The caravan reached a dangerous front.";
            case TextoBitacoraId.NodoBatallaFinal: return "The caravan reached the decisive confrontation.";
            case TextoBitacoraId.NodoAtaqueCaravana: return "The caravan entered an exposed area.";
            case TextoBitacoraId.NodoSubterraneo: return "The ground opened beneath the caravan.";
            case TextoBitacoraId.NodoSantuario: return "The caravan reached a sanctuary.";
            case TextoBitacoraId.NodoRitual: return "The caravan reached a ritual site.";
            case TextoBitacoraId.NodoSalvamento: return "The caravan reached a rescue point.";
            default: return "The caravan reached another stretch of road.";
        }
    }

    private static string ObtenerTextoPortugues(TextoBitacoraId id)
    {
        switch (id)
        {
            case TextoBitacoraId.EtiquetaDia: return "Dia";
            case TextoBitacoraId.EtiquetaRonda: return "Rodada";
            case TextoBitacoraId.SinRegistros: return "Sem registros.";
            case TextoBitacoraId.RecursoEsperanza: return "Esperan\u00E7a";
            case TextoBitacoraId.RecursoOro: return "Ouro";
            case TextoBitacoraId.RecursoMateriales: return "Materiais";
            case TextoBitacoraId.RecursoSuministros: return "Suprimentos";
            case TextoBitacoraId.CaravanaDescanso: return "A caravana descansou.";
            case TextoBitacoraId.ResumenVictoria: return "Vit\u00F3ria contra {0}.";
            case TextoBitacoraId.ResumenDerrota: return "Derrota contra {0}.";
            case TextoBitacoraId.CayoCompaneroSingular: return "{0} caiu.";
            case TextoBitacoraId.CayoCompaneroPlural: return "{0} ca\u00EDram.";
            case TextoBitacoraId.ConectorLista: return "e";
            case TextoBitacoraId.FaccionEnemigaGenerica: return "o inimigo";
            case TextoBitacoraId.NodoBatalla: return "A caravana chegou a um campo de batalha.";
            case TextoBitacoraId.NodoEvento: return "A caravana chegou a um ponto de interesse.";
            case TextoBitacoraId.NodoClaro: return "A caravana chegou a uma clareira.";
            case TextoBitacoraId.NodoAsentamiento: return "A caravana chegou a um assentamento.";
            case TextoBitacoraId.NodoRecursos: return "A caravana chegou a uma \u00E1rea de recursos.";
            case TextoBitacoraId.NodoPuestoComercial: return "A caravana chegou a um posto comercial.";
            case TextoBitacoraId.NodoViajeros: return "A caravana encontrou viajantes na estrada.";
            case TextoBitacoraId.NodoBatallaElite: return "A caravana chegou a uma frente perigosa.";
            case TextoBitacoraId.NodoBatallaFinal: return "A caravana chegou ao confronto decisivo.";
            case TextoBitacoraId.NodoAtaqueCaravana: return "A caravana entrou em uma \u00E1rea exposta.";
            case TextoBitacoraId.NodoSubterraneo: return "A terra se abriu sob a caravana.";
            case TextoBitacoraId.NodoSantuario: return "A caravana chegou a um santu\u00E1rio.";
            case TextoBitacoraId.NodoRitual: return "A caravana chegou a um local ritual.";
            case TextoBitacoraId.NodoSalvamento: return "A caravana chegou a um ponto de resgate.";
            default: return "A caravana chegou a outro trecho da estrada.";
        }
    }

    private static string ObtenerTextoChino(TextoBitacoraId id)
    {
        switch (id)
        {
            case TextoBitacoraId.EtiquetaDia: return "天";
            case TextoBitacoraId.EtiquetaRonda: return "轮次";
            case TextoBitacoraId.SinRegistros: return "暂无记录。";
            case TextoBitacoraId.RecursoEsperanza: return "希望";
            case TextoBitacoraId.RecursoOro: return "金币";
            case TextoBitacoraId.RecursoMateriales: return "材料";
            case TextoBitacoraId.RecursoSuministros: return "补给";
            case TextoBitacoraId.CaravanaDescanso: return "车队休整了一番。";
            case TextoBitacoraId.ResumenVictoria: return "战胜了{0}。";
            case TextoBitacoraId.ResumenDerrota: return "败于{0}。";
            case TextoBitacoraId.CayoCompaneroSingular: return "{0}倒下了。";
            case TextoBitacoraId.CayoCompaneroPlural: return "{0}倒下了。";
            case TextoBitacoraId.ConectorLista: return "和";
            case TextoBitacoraId.FaccionEnemigaGenerica: return "敌人";
            case TextoBitacoraId.NodoBatalla: return "车队抵达了一处战场。";
            case TextoBitacoraId.NodoEvento: return "车队抵达了一处兴趣点。";
            case TextoBitacoraId.NodoClaro: return "车队抵达了一片林间空地。";
            case TextoBitacoraId.NodoAsentamiento: return "车队抵达了一处定居点。";
            case TextoBitacoraId.NodoRecursos: return "车队抵达了一处资源区域。";
            case TextoBitacoraId.NodoPuestoComercial: return "车队抵达了一处贸易站。";
            case TextoBitacoraId.NodoViajeros: return "车队在路上遇到了旅人。";
            case TextoBitacoraId.NodoBatallaElite: return "车队抵达了一处危险的前线。";
            case TextoBitacoraId.NodoBatallaFinal: return "车队抵达了决战之地。";
            case TextoBitacoraId.NodoAtaqueCaravana: return "车队进入了一片暴露的区域。";
            case TextoBitacoraId.NodoSubterraneo: return "大地在车队脚下裂开了。";
            case TextoBitacoraId.NodoSantuario: return "车队抵达了一处圣所。";
            case TextoBitacoraId.NodoRitual: return "车队抵达了一处仪式场地。";
            case TextoBitacoraId.NodoSalvamento: return "车队抵达了一处救援点。";
            default: return "车队抵达了道路的新路段。";
        }
    }

    private enum TextoBitacoraId
    {
        EtiquetaDia,
        EtiquetaRonda,
        SinRegistros,
        RecursoEsperanza,
        RecursoOro,
        RecursoMateriales,
        RecursoSuministros,
        CaravanaDescanso,
        ResumenVictoria,
        ResumenDerrota,
        CayoCompaneroSingular,
        CayoCompaneroPlural,
        ConectorLista,
        FaccionEnemigaGenerica,
        NodoBatalla,
        NodoEvento,
        NodoClaro,
        NodoAsentamiento,
        NodoRecursos,
        NodoPuestoComercial,
        NodoViajeros,
        NodoBatallaElite,
        NodoBatallaFinal,
        NodoAtaqueCaravana,
        NodoSubterraneo,
        NodoSantuario,
        NodoRitual,
        NodoSalvamento,
        NodoGenerico
    }
}
