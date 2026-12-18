using System;
using System.Collections.Generic;
using UnityEngine;

// Datos persistentes del Bestiario y el Obituario. Viajan dentro de BitacoraSaveData, asi que
// los guardados viejos (sin estas listas) siguen cargando: JsonUtility deja las listas vacias.

// Filtros de la bitacora de viaje.
public enum FiltroBitacora
{
    Todo = 0,
    Camino = 1,
    Batallas = 2,
    Eventos = 3
}

[Serializable]
public class BestiarioRegistroSaveData
{
    public string id;          // nombre del prefab enemigo, sin "(Clone)"
    public string nombre;      // uNombre original (espanol), por si el catalogo no lo conoce
    public int encuentros;     // batallas en las que aparecio
    public int muertes;        // veces que el jugador lo derroto
    public int primerDia;      // dia de campana del primer encuentro
}

[Serializable]
public class ObituarioRegistroSaveData
{
    public string personajeId;
    public string origenPersonal;
    public List<string> diarioPersonal;
    public string nombre;
    public int idClase;
    public int idRetrato;
    public int indiceApariencia;
    public bool tieneRetratoRegistrado;
    public int nivel;
    public int dia;
    public string causa;       // nombre de la faccion enemiga de la ultima batalla
    public int enemigosEliminados;
    public int danioHecho;
    public int danioRecibido;
    public int diasViajados;
    public int vecesDerribado;

    // Duelo y homenaje (ver ObituarioHomenajes).
    public string factionId;                                    // id estable de la faccion que lo mato ("" si se desconoce)
    public List<string> angustiados = new List<string>();       // personajes (persistentId) angustiados por esta muerte
    public bool homenajeRealizado;
    public int diaHomenaje;
    public List<string> consolados = new List<string>();        // nombres de quienes encontraron consuelo en el homenaje

    // Ultimas palabras y muerte por heridas (ver UltimasPalabras y SistemaHeridasCampania).
    public int ultimasPalabrasVariante;                         // 1..N = sorteada de las frases de su clase; 0 = sin ultimas palabras (partidas viejas)
    public bool muerteDiferida;                                 // murio despues de la batalla, por sus heridas
    public bool muerteEnCamilla;
    public string epitafio;                                     // escrito por el jugador en el aviso de muerte (AvisoMuerteUI)
}

// Reglas del Bestiario en un solo lugar para poder ajustarlas sin tocar la UI.
public static class BestiarioReglas
{
    // Niveles de conocimiento 1..4 (nivel 1 = ya lo viste). Indice = nivel; valor = derrotas TOTALES para alcanzarlo.
    // Subir de 1 a 2 cuesta 1 derrota, de 2 a 3 cuesta 2 mas (3 en total) y de 3 a 4 cuesta 3 mas (6 en total).
    public static readonly int[] UmbralesMuertes = { 0, 0, 1, 3, 6 };
    public const int NivelMaximo = 4;

    // Que revela cada nivel: 1 = vida e iniciativa; 2 = defensa, salvaciones y PA; 3 = armadura y resistencias;
    // 4 = habilidades y bonus de dano de tus personajes.
    public const int NivelDefensas = 2;
    public const int NivelResistencias = 3;
    public const int NivelHabilidades = 4;

    // Con el estudio completo (nivel 4) todos tus personajes hacen este % extra de dano a esa criatura.
    public const int BonusDanioConocidoPct = 10;

    // DEBUG: muestra a TODAS las unidades del catalogo como conocidas al 100% (no toca el guardado).
    // Tambien aplica el bonus de dano, para que lo mostrado coincida con lo que pasa en combate.
    public const bool DebugTodosAl100 = false;

    public static int ObtenerNivel(int muertes)
    {
        int nivel = 1;
        for (int i = 2; i <= NivelMaximo; i++)
        {
            if (muertes >= UmbralesMuertes[i])
            {
                nivel = i;
            }
        }

        return nivel;
    }

    public static bool EsConocidoAl100(int muertes)
    {
        return ObtenerNivel(muertes) >= NivelMaximo;
    }

    // Derrotas que faltan para el proximo nivel (0 si ya esta al maximo).
    public static int MuertesParaSiguienteNivel(int muertes)
    {
        int nivel = ObtenerNivel(muertes);
        return nivel >= NivelMaximo ? 0 : UmbralesMuertes[nivel + 1] - muertes;
    }

    // % de dano extra de `atacante` (lado del jugador) contra `objetivo` (enemigo) segun el conocimiento del Bestiario.
    public static float ObtenerBonusDanioContra(Unidad atacante, Unidad objetivo)
    {
        if (atacante == null || objetivo == null || atacante.CasillaPosicion == null || objetivo.CasillaPosicion == null)
        {
            return 0f;
        }

        if (atacante.EsEnemigoParaJugador() || !objetivo.EsEnemigoParaJugador())
        {
            return 0f;
        }

        return BitacoraArchivo.EsConocidoAl100(BitacoraArchivo.ObtenerId(objetivo)) ? BonusDanioConocidoPct : 0f;
    }
}

// Almacen en memoria del Bestiario/Obituario de la campana actual.
public static class BitacoraArchivo
{
    private static readonly Dictionary<string, BestiarioRegistroSaveData> bestiario = new Dictionary<string, BestiarioRegistroSaveData>();
    private static readonly List<ObituarioRegistroSaveData> obituario = new List<ObituarioRegistroSaveData>();
    private static readonly HashSet<string> vistosEnBatalla = new HashSet<string>();

    // Sube con cada cambio; la UI la compara para saber si debe refrescarse.
    public static int Version { get; private set; }

    public static IReadOnlyDictionary<string, BestiarioRegistroSaveData> Bestiario => bestiario;
    public static IReadOnlyList<ObituarioRegistroSaveData> Obituario => obituario;

    public static void Limpiar()
    {
        bestiario.Clear();
        obituario.Clear();
        vistosEnBatalla.Clear();
        AvisoMuerteUI.Limpiar(); // pantallas de muerte pendientes de otra partida
        ObituarioHomenajes.HomenajeInterrumpido = false; // por si se recargo en plena emboscada
        Version++;
    }

    // true si el jugador tiene el estudio completo (nivel 4) de ese enemigo.
    public static bool EsConocidoAl100(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return false;
        }

        if (BestiarioReglas.DebugTodosAl100)
        {
            BestiarioCatalogo.Entrada ficha = BestiarioCatalogo.Cargar()?.Buscar(id);
            if (ficha != null)
            {
                return true;
            }
        }

        return bestiario.TryGetValue(id, out BestiarioRegistroSaveData registro) && BestiarioReglas.EsConocidoAl100(registro.muertes);
    }

    public static string ObtenerId(Unidad unidad)
    {
        if (unidad == null)
        {
            return string.Empty;
        }

        string nombre = unidad.gameObject.name ?? string.Empty;
        int clon = nombre.IndexOf("(Clone)", StringComparison.Ordinal);
        if (clon >= 0)
        {
            nombre = nombre.Substring(0, clon);
        }

        nombre = nombre.Trim();
        // "Soldado Vengador (1)" -> "Soldado Vengador"
        int parentesis = nombre.LastIndexOf(" (", StringComparison.Ordinal);
        if (parentesis > 0 && nombre.EndsWith(")", StringComparison.Ordinal)
            && int.TryParse(nombre.Substring(parentesis + 2, nombre.Length - parentesis - 3), out _))
        {
            nombre = nombre.Substring(0, parentesis).Trim();
        }

        return nombre;
    }

    public static void IniciarBatalla()
    {
        vistosEnBatalla.Clear();
    }

    public static void RegistrarEncuentros(LadoManager ladoEnemigo, int diaActual)
    {
        if (ladoEnemigo == null || ladoEnemigo.unidadesLado == null)
        {
            return;
        }

        for (int i = 0; i < ladoEnemigo.unidadesLado.Count; i++)
        {
            Unidad unidad = ladoEnemigo.unidadesLado[i];
            if (!EsCandidatoBestiario(unidad))
            {
                continue;
            }

            string id = ObtenerId(unidad);
            if (!vistosEnBatalla.Add(id))
            {
                continue;
            }

            BestiarioRegistroSaveData registro = ObtenerOCrear(unidad, id, diaActual);
            registro.encuentros++;
            Version++;
        }
    }

    public static void RegistrarMuerteEnemigo(Unidad unidad)
    {
        if (!EsCandidatoBestiario(unidad) || !unidad.EsEnemigoParaJugador())
        {
            return;
        }

        string id = ObtenerId(unidad);
        int dia = CampaignManager.Instance != null ? CampaignManager.Instance.numeroTurno : 1;
        BestiarioRegistroSaveData registro = ObtenerOCrear(unidad, id, dia);
        if (vistosEnBatalla.Add(id))
        {
            registro.encuentros++;
        }

        registro.muertes++;
        Version++;
    }

    // Devuelve el registro nuevo, o null si el personaje ya estaba en el obituario.
    public static ObituarioRegistroSaveData RegistrarCaida(Personaje personaje, string causa, int dia, string factionId = null)
    {
        if (personaje == null)
        {
            return null;
        }

        string id = personaje.EnsurePersistentId();
        for (int i = 0; i < obituario.Count; i++)
        {
            if (string.Equals(obituario[i].personajeId, id, StringComparison.Ordinal))
            {
                return null;
            }
        }

        var nuevo = new ObituarioRegistroSaveData
        {
            personajeId = id,
            origenPersonal = DiarioPersonal.Origen(personaje),
            diarioPersonal = DiarioPersonal.Guardar(personaje),
            nombre = personaje.sNombre,
            idClase = personaje.IDClase,
            idRetrato = personaje.idRetrato,
            indiceApariencia = personaje.indiceAparienciaAlternativa,
            tieneRetratoRegistrado = personaje.spRetrato != null,
            nivel = Mathf.Max(1, Mathf.RoundToInt(personaje.fNivelActual)),
            dia = Mathf.Max(1, dia),
            causa = causa ?? string.Empty,
            enemigosEliminados = personaje.EnemigosEliminados,
            danioHecho = personaje.DanioHecho,
            danioRecibido = personaje.DanioRecibido,
            diasViajados = personaje.DiasViajado,
            vecesDerribado = personaje.VecesDerribado,
            factionId = ObituarioHomenajes.NormalizarFaccion(factionId)
        };
        UltimasPalabras.AsignarAlRegistro(nuevo, personaje);
        obituario.Add(nuevo);
        Version++;
        return nuevo;
    }

    // Para que la UI se refresque cuando cambia el estado de duelo/homenaje.
    public static void MarcarCambio()
    {
        Version++;
    }

    public static void Exportar(BitacoraSaveData data)
    {
        if (data == null)
        {
            return;
        }

        data.bestiario = new List<BestiarioRegistroSaveData>(bestiario.Values);
        data.obituario = new List<ObituarioRegistroSaveData>(obituario);
    }

    public static void Importar(BitacoraSaveData data)
    {
        bestiario.Clear();
        obituario.Clear();
        vistosEnBatalla.Clear();

        if (data != null && data.bestiario != null)
        {
            for (int i = 0; i < data.bestiario.Count; i++)
            {
                BestiarioRegistroSaveData registro = data.bestiario[i];
                if (registro == null || string.IsNullOrWhiteSpace(registro.id))
                {
                    continue;
                }

                bestiario[registro.id] = registro;
            }
        }

        if (data != null && data.obituario != null)
        {
            for (int i = 0; i < data.obituario.Count; i++)
            {
                if (data.obituario[i] != null)
                {
                    data.obituario[i].angustiados ??= new List<string>();
                    data.obituario[i].consolados ??= new List<string>();
                    obituario.Add(data.obituario[i]);
                }
            }
        }

        Version++;
    }

    private static bool EsCandidatoBestiario(Unidad unidad)
    {
        if (unidad == null)
        {
            return false;
        }

        string id = ObtenerId(unidad);
        if (string.IsNullOrEmpty(id))
        {
            return false;
        }

        // Invocaciones y objetos de escenario no entran al bestiario.
        return !id.StartsWith("GO", StringComparison.Ordinal)
            && !id.StartsWith("Proyectil", StringComparison.Ordinal)
            && !id.StartsWith("vfx", StringComparison.OrdinalIgnoreCase)
            && !id.StartsWith("Obstaculo", StringComparison.OrdinalIgnoreCase)
            && !id.Contains("Tutorial");
    }

    private static BestiarioRegistroSaveData ObtenerOCrear(Unidad unidad, string id, int dia)
    {
        if (!bestiario.TryGetValue(id, out BestiarioRegistroSaveData registro))
        {
            registro = new BestiarioRegistroSaveData
            {
                id = id,
                nombre = unidad != null ? unidad.uNombre : id,
                primerDia = Mathf.Max(1, dia)
            };
            bestiario[id] = registro;
        }

        return registro;
    }
}
