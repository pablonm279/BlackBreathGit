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
