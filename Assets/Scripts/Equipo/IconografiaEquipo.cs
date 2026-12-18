using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Presentación únicamente. El catálogo sigue comparando y guardando imItem, nunca un Sprite temporal.</summary>
public static class IconografiaEquipo
{
    private const int Niveles = 6;
    private const int BasesPorHoja = 16;
    private const int Hojas = 5;
    private static readonly Texture2D[] texturas = new Texture2D[Hojas];
    private static readonly Sprite[,] cache = new Sprite[Hojas * BasesPorHoja, Niveles];

    // Identidad persistente o, para prefabs antiguos aún sin ID, nombre del GameObject original.
    // No depende de nombres traducidos, afijos, posición en ItemDatabase ni precio.
    private static readonly Dictionary<string, int> piezas = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
    {
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ACC02_ACC02_AMULETODEHUESOLISO", 15 },
        { "ACC02_AmuletoDeHuesoLiso", 15 },
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ACC09_ACC09_AMULETODESEGUNDAPIEL", 68 },
        { "ACC09_AmuletoDeSegundaPiel", 68 },
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ACC45_ACC45_ANCLADELAULTIMALINEA", 20 },
        { "ACC45_AnclaDeLaUltimaLinea", 20 },
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ANILLODEDESTRUCCION", 7 },
        { "Anillodedestruccion", 7 },
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ACC06_ACC06_ANILLODEFILOINTERNO", 69 },
        { "ACC06_AnilloDeFiloInterno", 69 },
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ANILLODEINTELIGENCIA", 16 },
        { "AnillodeInteligencia", 16 },
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ANILLODERESISTENCIAACIDA", 17 },
        { "AnillodeResistenciaAcida", 17 },
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ACC11_ACC11_ANILLODETORMENTAQUIETA", 70 },
        { "ACC11_AnilloDeTormentaQuieta", 70 },
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ACC01_ACC01_ANILLODELVIGIA", 19 },
        { "ACC01_AnilloDelVigia", 19 },
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ACC03_ACC03_BROCHERUNICODEBRONCE", 21 },
        { "ACC03_BrocheRunicoDeBronce", 21 },
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ACC05_ACC05_CINTADEENFOQUE", 22 },
        { "ACC05_CintaDeEnfoque", 22 },
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ACC15_ACC15_COLLARDEMENTECLARA", 23 },
        { "ACC15_CollarDeMenteClara", 23 },
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ACC17_ACC17_CORAZONDEBASTION", 71 },
        { "ACC17_CorazonDeBastion", 71 },
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ACC47_ACC47_CORAZONDETORMENTAPRIMIGENIA", 25 },
        { "ACC47_CorazonDeTormentaPrimigenia", 25 },
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ACC20_ACC20_CORONADELECLIPSE", 26 },
        { "ACC20_CoronaDelEclipse", 26 },
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ACC41_ACC41_ESTANDARTEDELBALUARTEINMORTAL", 27 },
        { "ACC41_EstandarteDelBaluarteInmortal", 27 },
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ACC13_ACC13_INSIGNIADELDUELISTA", 72 },
        { "ACC13_InsigniaDelDuelista", 72 },
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ACC19_ACC19_JURAMENTODELINQUEBRANTABLE", 73 },
        { "ACC19_JuramentoDelInquebrantable", 73 },
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ACC08_ACC08_MEDALLADEGUARDIA", 74 },
        { "ACC08_MedallaDeGuardia", 74 },
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ACC46_ACC46_NUCLEODELECLIPSEARCANO", 75 },
        { "ACC46_NucleoDelEclipseArcano", 75 },
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ACC18_ACC18_OJODELACECHO", 28 },
        { "ACC18_OjoDelAcecho", 28 },
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ACC42_ACC42_OJODELVEREDICTO", 78 },
        { "ACC42_OjoDelVeredicto", 78 },
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ACC43_ACC43_PIEDRADESANGRECALMA", 76 },
        { "ACC43_PiedraDeSangreCalma", 76 },
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ACC48_ACC48_RELIQUIADELTRONOVACIO", 77 },
        { "ACC48_ReliquiaDelTronoVacio", 77 },
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ACC16_ACC16_RELIQUIADELUMBRALARCANO", 18 },
        { "ACC16_ReliquiaDelUmbralArcano", 18 },
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ACC10_ACC10_ROSARIODELALBA", 30 },
        { "ACC10_RosarioDelAlba", 30 },
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ACC12_ACC12_SELLODESANGREFRIA", 29 },
        { "ACC12_SelloDeSangreFria", 29 },
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ACC04_ACC04_SELLODELCAMINANTE", 24 },
        { "ACC04_SelloDelCaminante", 24 },
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ACC44_ACC44_SELLODELRASTREADORNOCTURNO", 28 },
        { "ACC44_SelloDelRastreadorNocturno", 28 },
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ACC07_ACC07_TALISMANDEESCARCHAVIVA", 31 },
        { "ACC07_TalismanDeEscarchaViva", 31 },
        { "ITEM_SCRIPTS_EQUIPO_ACCESORIOS_ACC14_ACC14_TALISMANDELMUROESPINADO", 79 },
        { "ACC14_TalismanDelMuroEspinado", 79 },
        { "ITEM_SCRIPTS_EQUIPO_ARMADURAS_ARMADURAPESADACABALLERO_ARMADURAPESADACABALLERO", 8 },
        { "armaduraPesadaCaballero", 8 },
        { "ITEM_SCRIPTS_CONSUMIBLES_GENERADOS_CONS20_ACEITETORMENTA", 61 },
        { "CONS20_AceiteTormenta", 61 },
        { "ITEM_SCRIPTS_CONSUMIBLES_GENERADOS_CONS12_AMPOLLAAISLANTE", 54 },
        { "CONS12_AmpollaAislante", 54 },
        { "ITEM_SCRIPTS_CONSUMIBLES_BALSAMOCLARIDAD_BALSAMODECLARIDAD", 42 },
        { "BalsamodeClaridad", 42 },
        { "ITEM_SCRIPTS_CONSUMIBLES_BALSAMOFORT_BALSAMOFORT", 41 },
        { "BalsamoFort", 41 },
        { "ITEM_SCRIPTS_CONSUMIBLES_BALSAMOENERGIZANTE_BALSAMOENERGIZANTE", 40 },
        { "BalsamoEnergizante", 40 },
        { "ITEM_SCRIPTS_CONSUMIBLES_GENERADOS_CONS23_BREBAJEVAMPIRICO", 64 },
        { "CONS23_BrebajeVampirico", 64 },
        { "ITEM_SCRIPTS_CONSUMIBLES_GENERADOS_CONS19_CRISTALESCARCHAFRACTA", 60 },
        { "CONS19_CristalEscarchaFracta", 60 },
        { "ITEM_SCRIPTS_CONSUMIBLES_GENERADOS_CONS06_ELIXIRREFLEJOS", 51 },
        { "CONS06_ElixirReflejos", 51 },
        { "ITEM_SCRIPTS_CONSUMIBLES_ELIXIR_DE_RESISTENCIA_AL_CIDO_ELIXIR_RESISTENCIAACIDO", 39 },
        { "Elixir_ResistenciaAcido", 39 },
        { "ITEM_SCRIPTS_CONSUMIBLES_ELIXIR_DE_RESISTENCIA_AL_FR_O_ELIXIR_RESISTENCIAFRIO", 37 },
        { "Elixir_ResistenciaFrio", 37 },
        { "ITEM_SCRIPTS_CONSUMIBLES_ELIXIR_DE_RESISTENCIA_AL_FUEGO_ELIXIR_RESISTENCIAFUEGO", 36 },
        { "Elixir_ResistenciaFuego", 36 },
        { "ITEM_SCRIPTS_CONSUMIBLES_ELIXIR_DE_RESISTENCIA_AL_RAYO_ELIXIR_RESISTENCIARAYO", 38 },
        { "Elixir_ResistenciaRayo", 38 },
        { "ITEM_SCRIPTS_CONSUMIBLES_GENERADOS_CONS25_ESENCIABASTIONANTIGUO", 66 },
        { "CONS25_EsenciaBastionAntiguo", 66 },
        { "ITEM_SCRIPTS_CONSUMIBLES_GENERADOS_CONS21_EXTRACTOCORROSIVO", 62 },
        { "CONS21_ExtractoCorrosivo", 62 },
        { "ITEM_SCRIPTS_CONSUMIBLES_GENERADOS_CONS09_FILTROANTIDOTO", 46 },
        { "CONS09_FiltroAntidoto", 46 },
        { "ITEM_SCRIPTS_CONSUMIBLES_GENERADOS_CONS04_FRASCOCORTEZA", 49 },
        { "CONS04_FrascoCorteza", 49 },
        { "ITEM_SCRIPTS_CONSUMIBLES_GENERADOS_CONS08_INFUSIONCLARIDAD", 53 },
        { "CONS08_InfusionClaridad", 53 },
        { "ITEM_SCRIPTS_CONSUMIBLES_GENERADOS_CONS16_JARABEACECHADOR", 57 },
        { "CONS16_JarabeAcechador", 57 },
        { "ITEM_SCRIPTS_CONSUMIBLES_GENERADOS_CONS07_LICORFORTALEZA", 52 },
        { "CONS07_LicorFortaleza", 52 },
        { "ITEM_SCRIPTS_CONSUMIBLES_PANACEA_PANACEA", 35 },
        { "Panacea", 35 },
        { "ITEM_SCRIPTS_CONSUMIBLES_POCI_N_DE_CURACI_N_MAYOR_POCION_CURACIONMAYOR", 34 },
        { "Pocion_CuracionMayor", 34 },
        { "ITEM_SCRIPTS_CONSUMIBLES_POCI_N_DE_CURACI_N_MEDIA_POCION_CURACIONMEDIA", 33 },
        { "Pocion_CuracionMedia", 33 },
        { "ITEM_SCRIPTS_CONSUMIBLES_POCI_N_CURACI_N_MENOR_POCION_CURACIONMENOR", 32 },
        { "Pocion_CuracionMenor", 32 },
        { "ITEM_SCRIPTS_CONSUMIBLES_GENERADOS_CONS18_POLVORACATALITICA", 59 },
        { "CONS18_PolvoraCatalitica", 59 },
        { "ITEM_SCRIPTS_CONSUMIBLES_GENERADOS_CONS24_RELIQUIASEGUNDOALIENTO", 65 },
        { "CONS24_ReliquiaSegundoAliento", 65 },
        { "ITEM_SCRIPTS_CONSUMIBLES_GENERADOS_CONS17_RESINAARMERO", 58 },
        { "CONS17_ResinaArmero", 58 },
        { "ITEM_SCRIPTS_CONSUMIBLES_GENERADOS_CONS15_SELLOCENIZANEGRA", 56 },
        { "CONS15_SelloCenizaNegra", 56 },
        { "ITEM_SCRIPTS_CONSUMIBLES_S_MBOLO_ARCANO_PROT_SIMBOLO_ARCANO_DE_PROTECCION", 43 },
        { "Simbolo Arcano de Proteccion", 43 },
        { "ITEM_SCRIPTS_CONSUMIBLES_GENERADOS_CONS13_SOLUCIONNEUTRALIZANTE", 55 },
        { "CONS13_SolucionNeutralizante", 55 },
        { "ITEM_SCRIPTS_CONSUMIBLES_GENERADOS_CONS22_TINTACONDENA", 63 },
        { "CONS22_TintaCondena", 63 },
        { "ITEM_SCRIPTS_CONSUMIBLES_GENERADOS_CONS03_TONICOVITALCAMPAMENTO", 48 },
        { "CONS03_TonicoVitalCampamento", 48 },
        { "ITEM_SCRIPTS_CONSUMIBLES_GENERADOS_CONS05_UNGUENTOGUARDIA", 50 },
        { "CONS05_UnguentoGuardia", 50 },
        { "ITEM_SCRIPTS_CONSUMIBLES_GENERADOS_CONS14_VELAARCANABENDITA", 47 },
        { "CONS14_VelaArcanaBendita", 47 },
        { "ITEM_SCRIPTS_CONSUMIBLES_UNGUENTO_CICATRICES_UNGUENTO_CICATRICES", 67 },
        { "Unguento_Cicatrices", 67 },
        { "ITEM_SCRIPTS_CONSUMIBLES_GENERADOS_CONS26_VENDASDECAMPANIA", 44 },
        { "CONS26_VendasDeCampania", 44 },
        { "ITEM_SCRIPTS_CONSUMIBLES_GENERADOS_CONS27_CAFEDEMARCHA", 45 },
        { "CONS27_CafeDeMarcha", 45 },
    };

    internal static int IndiceBase(Item item)
    {
        if (item is Arma || item is Armadura)
        {
            var clases = item.IDClasesQuePuedenUsarEsteItem;
            int clase = clases != null && clases.Count > 0 ? clases[0] : 0;
            if (clase >= 1 && clase <= 7)
                return (item is Arma ? 0 : 8) + clase - 1;
        }

        string id = item.GetPersistentItemId();
        if (item is Accesorio acc && !string.IsNullOrEmpty(acc.procedural?.baseItemId))
            id = acc.procedural.baseItemId;
        if (!string.IsNullOrEmpty(id) && piezas.TryGetValue(id, out int indice)) return indice;

        string nombre = item.name;
        if (nombre.EndsWith("(Clone)", StringComparison.Ordinal))
            nombre = nombre.Substring(0, nombre.Length - 7).TrimEnd();
        return piezas.TryGetValue(nombre, out indice) ? indice : -1;
    }

    public static Sprite Resolver(Item item)
    {
        if (item == null) return null;
        int indice = IndiceBase(item);
        if (indice < 0) return item.imItem;
        int nivel = Mathf.Clamp(item.iRareza, 0, Niveles - 1);
        Sprite resultado = cache[indice, nivel];
        if (resultado != null) return resultado;

        int hoja = indice / BasesPorHoja;
        Texture2D textura = texturas[hoja];
        if (textura == null)
        {
            textura = Resources.Load<Texture2D>("EquipoIlustrado/Plancha" + (hoja + 1));
            if (textura == null) return item.imItem;
            texturas[hoja] = textura;
        }
        // Las seis variantes de la misma silueta ocupan filas consecutivas.
        // Sprite.Create usa origen inferior; dejar fuera de la región los 2 px de guarda.
        int fila = indice % BasesPorHoja / 8 * Niveles + nivel;
        float pasoX = textura.width / 8f, pasoY = textura.height / (Niveles * 2f);
        float mx = pasoX / 64f, my = pasoY / 64f;
        var rect = new Rect(indice % 8 * pasoX + mx, textura.height - (fila + 1) * pasoY + my,
                            pasoX - 2f * mx, pasoY - 2f * my);
        resultado = Sprite.Create(textura, rect, new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect);
        resultado.name = "Equipo_" + indice + "_R" + nivel;
        resultado.hideFlags = HideFlags.DontSave;
        cache[indice, nivel] = resultado;
        return resultado;
    }
}
