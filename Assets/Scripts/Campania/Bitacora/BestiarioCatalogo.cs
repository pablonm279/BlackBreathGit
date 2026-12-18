using System.Globalization;
using System.Text;
using System;
using System.Collections.Generic;
using UnityEngine;

// Catalogo de enemigos conocidos por el juego (uno por prefab). Lo genera el menu
// Tools/Bestiario/Generar catalogo desde los prefabs de Assets/Prefabs/Prefabs NPC.
// El progreso del jugador NO vive aca: eso es BitacoraArchivo.
public class BestiarioCatalogo : ScriptableObject
{
    public const string RutaResources = "Bestiario/BestiarioCatalogo";

    [Serializable]
    public class Entrada
    {
        public string id;            // nombre del prefab
        public string nombre;        // uNombre original (espanol)
        public string categoria;     // clave de categoria (ver BestiarioCategorias)
        public Sprite retrato;
        public Sprite ilustracion;
        public float vida;
        public List<string> tags = new List<string>();

        // Estadisticas base (las lee el generador del prefab). Se revelan por nivel de conocimiento.
        public float iniciativa;      // nivel 1
        public float puntosAccion;    // nivel 2
        public float defensa;         // nivel 2
        public float tsFortaleza;     // nivel 2
        public float tsReflejos;      // nivel 2
        public float tsMental;        // nivel 2
        public float armadura;        // nivel 3
        public float resFuego, resHielo, resRayo, resAcido, resArcano, resNecro, resDivino; // nivel 3
        public int resMagicaPct;      // nivel 3
        public int resEstadosPct;     // nivel 3
        public bool volador, etereo, inmuneCeguera, inmuneOscuridad, inmuneTrampas; // nivel 3 (rasgos)
        public float fuerza, agilidad, poder; // atributos de ataque: base del valor de ataque de las habilidades (nivel 4)
    }

    public List<Entrada> entradas = new List<Entrada>();

    private static BestiarioCatalogo cache;
    private Dictionary<string, Entrada> indice;

    public static BestiarioCatalogo Cargar()
    {
        if (cache == null)
        {
            cache = Resources.Load<BestiarioCatalogo>(RutaResources);
        }

        return cache;
    }

    public Entrada Buscar(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return null;
        }

        if (indice == null)
        {
            indice = new Dictionary<string, Entrada>();
            for (int i = 0; i < entradas.Count; i++)
            {
                if (entradas[i] != null && !string.IsNullOrEmpty(entradas[i].id))
                {
                    indice[entradas[i].id] = entradas[i];
                }
            }
        }

        indice.TryGetValue(id, out Entrada entrada);
        return entrada;
    }

    // Enemigos48 comparte los atlas con SecuenciaNPC. Cada fila Idle delimita
    // un dibujo completo, incluso cuando el enemigo tiene accesorios o varias capas.
    // No se instancia el prefab ni se cambian la población o los datos del catálogo.
    private static readonly Dictionary<string, Sprite> dibujosVigentes = new();
    internal static Sprite IlustracionVigente(Entrada ficha)
    {
        if (ficha == null) return null;
        if (string.IsNullOrEmpty(ficha.id)) return ficha.ilustracion;
        if (!dibujosVigentes.TryGetValue(ficha.id, out Sprite dibujo))
        {
            dibujo = LeerReposo(ClaveArte(ficha.id));
            dibujosVigentes.Add(ficha.id, dibujo);
        }
        // Si no existe arte actualizado, conservar sólo la ilustración original de cuerpo entero.
        return dibujo != null ? dibujo : ficha.ilustracion;
    }

    internal static string ClaveArte(string id)
    {
        var normal = new StringBuilder(id.Length);
        foreach (char c in id.Normalize(NormalizationForm.FormD))
            if (char.IsLetterOrDigit(c)) normal.Append(c);
        // Estos prefabs y la secuencia de combate tienen nombres históricos distintos.
        return normal.ToString() switch
        {
            "EspectrodelBosque" => "EspectroBosque",
            "PredicadordelAlientoNegro" => "PredicadorKadryn",
            "DracodeHielo" => "DracoHielo",
            "GritodeEscarcha" => "GritoEscarcha",
            "SuspirodeEscarcha" => "SuspiroEscarcha",
            _ => normal.ToString()
        };
    }

    private static Sprite LeerReposo(string clave)
    {
        string ruta = "Enemigos48/" + clave + "/A/";
        TextAsset guion = Resources.Load<TextAsset>(ruta + "clips");
        if (guion == null) return null;
        foreach (string linea in guion.text.Split('\n'))
        {
            if (!linea.StartsWith("Idle,", StringComparison.Ordinal)) continue;
            var columnas = linea.Split(',');
            if (columnas.Length != 9 ||
                !int.TryParse(columnas[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int pagina) ||
                !int.TryParse(columnas[2], out int x) || !int.TryParse(columnas[3], out int y) ||
                !int.TryParse(columnas[4], out int w) || !int.TryParse(columnas[5], out int h)) continue;
            var tex = Resources.Load<Texture2D>(ruta + "p" + pagina);
            if (!tex || x < 0 || y < 0 || w <= 0 || h <= 0) return null;
            float escala = tex.width / 2048f; // Misma convención que SecuenciaNPC.
            if ((x + w) * escala > tex.width || (y + h) * escala > tex.height) return null;
            var sprite = Sprite.Create(tex, new Rect(x*escala, y*escala, w*escala, h*escala), Vector2.one*.5f,
              100f*escala, 0, SpriteMeshType.FullRect);
            if (sprite) sprite.name = "Bestiario · " + clave;
            return sprite;
        }
        return null;
    }

    private void OnValidate()
    {
        indice = null;
    }
}

// Categorias del bestiario (orden de aparicion en la UI).
public static class BestiarioCategorias
{
    public const string Bandidos = "Bandidos";
    public const string Corrompidos = "Corrompidos";
    public const string Subterraneos = "Subterraneos";
    public const string Vengadores = "Vengadores";
    public const string BosqueLamentos = "BosqueLamentos";
    public const string KaleTav = "KaleTav";
    public const string Salvajes = "Salvajes";
    public const string Zarkil = "Zarkil";
    public const string Escarcha = "Escarcha";
    public const string Otros = "Otros";

    public static readonly string[] Orden =
    {
        Bandidos, Corrompidos, Vengadores, BosqueLamentos, KaleTav, Salvajes, Escarcha, Zarkil, Subterraneos, Otros
    };

    public static string Nombre(string clave)
    {
        switch (clave)
        {
            case Bandidos: return BitacoraTextos.T("Bandidos", "Bandits", "Bandidos", "强盗");
            case Corrompidos: return BitacoraTextos.T("Corrompidos", "The Corrupted", "Corrompidos", "堕落者");
            case Subterraneos: return BitacoraTextos.T("Subterráneos", "Subterranean", "Subterrâneos", "地下生物");
            case Vengadores: return BitacoraTextos.T("Vengadores de Kadryn", "Avengers of Kadryn", "Vingadores de Kadryn", "卡德林复仇者");
            case BosqueLamentos: return BitacoraTextos.T("Bosque Ardiente", "The Burning Forest", "A Floresta Ardente", "燃烧之森");
            case KaleTav: return BitacoraTextos.T("Kale'Tav", "Kale'Tav", "Kale'Tav", "凯尔塔夫");
            case Salvajes: return BitacoraTextos.T("Salvajes del Paso", "Wilds of the Pass", "Selvagens do Passo", "山口野兽");
            case Zarkil: return BitacoraTextos.T("Zarkil", "Zarkil", "Zarkil", "扎基尔");
            case Escarcha: return BitacoraTextos.T("Espectros de Escarcha", "Frost Specters", "Espectros de Geada", "霜之幽灵");
            default: return BitacoraTextos.T("Otros", "Others", "Outros", "其他");
        }
    }
}
