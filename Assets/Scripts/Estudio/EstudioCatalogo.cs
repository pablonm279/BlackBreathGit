#if UNITY_EDITOR || ESTUDIO_BATALLA
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace EstudioBatalla
{
  public class EntradaEnemigo
  {
    public GameObject prefab;
    public string nombre;      // nombre del prefab (clave del JSON)
    public string visible;     // nombre traducido
    public string origen;      // zona / facción / tier
    public int tier;
    public bool grande;
  }

  public class EntradaEvento
  {
    public int id;
    public string nombre;
    public string grupo;       // Nodo bueno, Descanso malo, Especial...
    public bool descanso;
  }

  /// <summary>Listas de todo lo que se puede elegir: enemigos, clases, habilidades, climas, nodos y eventos.</summary>
  public static class EstudioCatalogo
  {
    public static readonly string[] Clases = { "", "Caballero", "Explorador", "Purificadora", "Acechador", "Canalizador", "Duelista", "Alabardero" };
    public static readonly string[] Zonas = { "Genérica", "Bosque Angustiante", "Paso Vientohelado", "Nedukazal" };
    public static readonly string[] Emboscadas = { "Normal", "Emboscada enemiga", "Despliegue manual", "Defensa de caravana" };
    public static readonly string[] Suertes = { "normal", "maxima", "minima" };
    public const int ClimaMaximo = 12;

    static List<EntradaEnemigo> enemigos;
    static readonly Dictionary<int, List<Type>> habilidadesPorClase = new Dictionary<int, List<Type>>();

    public static List<EntradaEnemigo> Enemigos
    {
      get
      {
        if (enemigos == null || enemigos.Count == 0)
        {
          Construir();
        }

        return enemigos;
      }
    }

    public static void Invalidar()
    {
      enemigos = null;
      habilidadesPorClase.Clear();
    }

    public static EntradaEnemigo BuscarEnemigo(string nombre)
    {
      if (string.IsNullOrEmpty(nombre))
      {
        return null;
      }

      foreach (EntradaEnemigo e in Enemigos)
      {
        if (string.Equals(e.nombre, nombre, StringComparison.OrdinalIgnoreCase))
        {
          return e;
        }
      }

      foreach (EntradaEnemigo e in Enemigos)
      {
        if (e.visible.IndexOf(nombre, StringComparison.OrdinalIgnoreCase) >= 0
          || e.nombre.IndexOf(nombre, StringComparison.OrdinalIgnoreCase) >= 0)
        {
          return e;
        }
      }

      return null;
    }

    static void Construir()
    {
      enemigos = new List<EntradaEnemigo>();
      HashSet<GameObject> vistos = new HashSet<GameObject>();
      CampaignManager cm = CampaignManager.Instance;
      AtributosZona atributos = cm != null ? cm.scAtributosZona : null;
      if (atributos != null)
      {
        AgregarZona(atributos.bosqueAngustianteEncuentros, "Bosque", vistos);
        AgregarZona(atributos.pasoVientoHeladoEncuentros, "Paso", vistos);
        AgregarZona(atributos.NedukazalEncuentros, "Nedukazal", vistos);
        AgregarZona(atributos.subterraneosEncuentros, "Subterráneo", vistos);
        AgregarZona(atributos.genericosEncuentros, "Genérico", vistos);
      }

      ContenedorPrefabs contenedor = cm != null && cm.scAdministradorEscenas != null
        ? cm.scAdministradorEscenas.ContenedorPrefabsBatalla
        : null;
      if (contenedor == null && BattleManager.Instance != null)
      {
        contenedor = BattleManager.Instance.contenedorPrefabs;
      }

      if (contenedor != null)
      {
        foreach (FieldInfo f in contenedor.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
        {
          if (f.FieldType != typeof(GameObject))
          {
            continue;
          }

          GameObject go = f.GetValue(contenedor) as GameObject;
          if (go != null && go.GetComponent<IAUnidad>() != null)
          {
            Agregar(go, "Otros", 0, vistos);
          }
        }
      }

      // Variante exclusiva del jefe: queda disponible en Estudio sin sumarla a los pools de campaña.
      GameObject raizLamentos = Resources.Load<GameObject>(RaizLamentosVisual.RutaPrefab);
      bool ingles = TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaIngles;
      Agregar(raizLamentos, "Bosque / Jefe", 0, vistos, RaizLamentosVisual.IdAtlas,
        ingles ? "Tree of Laments Root" : "Raíz del Árbol de los Lamentos");

      enemigos.Sort((a, b) =>
      {
        int c = string.Compare(a.origen, b.origen, StringComparison.Ordinal);
        return c != 0 ? c : string.Compare(a.visible, b.visible, StringComparison.Ordinal);
      });
    }

    static void AgregarZona(EncounterZoneConfig config, string zona, HashSet<GameObject> vistos)
    {
      if (config == null || config.battlePools == null)
      {
        return;
      }

      foreach (BattleFactionPool pool in config.battlePools)
      {
        if (pool == null || pool.factions == null)
        {
          continue;
        }

        foreach (EnemyFactionConfig faccion in pool.factions)
        {
          if (faccion == null || faccion.tiers == null)
          {
            continue;
          }

          string origen = zona + " / " + (string.IsNullOrEmpty(faccion.displayName) ? faccion.factionId : faccion.displayName);
          AgregarLista(faccion.tiers.tier1, origen, 1, vistos);
          AgregarLista(faccion.tiers.tier2, origen, 2, vistos);
          AgregarLista(faccion.tiers.tier3, origen, 3, vistos);
          AgregarLista(faccion.tiers.tier4, origen, 4, vistos);
          AgregarLista(faccion.tiers.tier5, origen, 5, vistos);
        }
      }
    }

    static void AgregarLista(List<GameObject> lista, string origen, int tier, HashSet<GameObject> vistos)
    {
      if (lista == null)
      {
        return;
      }

      foreach (GameObject go in lista)
      {
        Agregar(go, origen, tier, vistos);
      }
    }

    static void Agregar(GameObject go, string origen, int tier, HashSet<GameObject> vistos,
      string clave = null, string nombreVisible = null)
    {
      if (go == null || !vistos.Add(go))
      {
        return;
      }

      Unidad u = go.GetComponent<Unidad>();
      if (u == null)
      {
        return;
      }

      string visible = !string.IsNullOrEmpty(u.uNombre) ? u.uNombre : go.name;
      if (!string.IsNullOrEmpty(nombreVisible))
      {
        visible = nombreVisible;
      }
      else if (TRADU.i != null)
      {
        visible = TRADU.i.Traducir(visible);
      }

      IAUnidad ia = go.GetComponent<IAUnidad>();
      enemigos.Add(new EntradaEnemigo
      {
        prefab = go,
        nombre = clave ?? go.name,
        visible = visible,
        origen = origen,
        tier = tier > 0 ? tier : (ia != null ? ia.tierEnemigo : 0),
        grande = u.bGrande
      });
    }

    public static List<Type> HabilidadesDeClase(int clase)
    {
      if (habilidadesPorClase.TryGetValue(clase, out List<Type> lista))
      {
        return lista;
      }

      lista = new List<Type>();
      CampaignManager cm = CampaignManager.Instance;
      for (int slot = 1; slot <= 10; slot++)
      {
        Type t = cm != null ? EstudioReflexion.Llamar(cm, "ResolverTipoHabilidadDeClase", clase, slot) as Type : null;
        lista.Add(t);
      }

      habilidadesPorClase[clase] = lista;
      return lista;
    }

    public static string NombreLegible(Type tipo)
    {
      if (tipo == null)
      {
        return "-";
      }

      string n = tipo.Name;
      bool pasiva = n.StartsWith("REPRESENTACION", StringComparison.Ordinal);
      if (pasiva)
      {
        n = n.Substring("REPRESENTACION".Length);
      }

      StringBuilder sb = new StringBuilder();
      for (int i = 0; i < n.Length; i++)
      {
        if (i > 0 && char.IsUpper(n[i]) && !char.IsUpper(n[i - 1]))
        {
          sb.Append(' ');
        }

        sb.Append(n[i]);
      }

      return pasiva ? sb + " (pasiva)" : sb.ToString();
    }

    // ---------- Campaña ----------

    /// <summary>Tipos de nodo que el Estudio puede poner en el mapa (Nodo.tipoNodo).</summary>
    public static readonly int[] TiposNodo = { 1, 8, 2, 3, 4, 5, 6, 7, 11, 14, 16 };

    public static string NombreTipoNodo(int tipo)
    {
      switch (tipo)
      {
        case 0: return "El suyo";
        case 1: return "Batalla";
        case 2: return "Evento";
        case 3: return "Claro";
        case 4: return "Asentamiento";
        case 5: return "Recursos";
        case 6: return "Puesto comercial";
        case 7: return "Campamento en el camino";
        case 8: return "Batalla élite";
        case 10: return "Batalla final";
        case 11: return "Ataque a la caravana";
        case 12: return "Ataque subterráneo";
        case 14: return "Santuario";
        case 15: return "Batalla ritual";
        case 16: return "Misión de salvamento";
        default: return "Tipo " + tipo;
      }
    }

    static List<EntradaEvento> eventos;

    /// <summary>Todos los eventos del juego: los del catálogo aleatorio y los especiales de nodo.</summary>
    public static List<EntradaEvento> Eventos
    {
      get
      {
        if (eventos == null)
        {
          ConstruirEventos();
        }

        return eventos;
      }
    }

    public static EntradaEvento BuscarEvento(int id)
    {
      foreach (EntradaEvento e in Eventos)
      {
        if (e.id == id)
        {
          return e;
        }
      }

      return null;
    }

    static void ConstruirEventos()
    {
      eventos = new List<EntradaEvento>();
      HashSet<int> vistos = new HashSet<int>();
      try
      {
        FieldInfo campo = typeof(CatalogoEventosCampania).GetField("definiciones", BindingFlags.NonPublic | BindingFlags.Static);
        if (campo != null && campo.GetValue(null) is List<DefinicionEventoAleatorioCampania> definiciones)
        {
          foreach (DefinicionEventoAleatorioCampania d in definiciones)
          {
            if (d == null || !vistos.Add(d.Id))
            {
              continue;
            }

            string grupo = (d.Origen == TipoOrigenEventoCampania.Nodo ? "Nodo" : "Descanso")
              + (d.Resultado == TipoResultadoEventoCampania.Bueno ? " bueno" : " malo")
              + (d.EsZonal ? " · " + Zonas[Mathf.Clamp(d.ZonaEspecifica, 0, 3)] : "");
            eventos.Add(new EntradaEvento { id = d.Id, nombre = d.NombreDebug, grupo = grupo, descanso = d.Origen == TipoOrigenEventoCampania.Descanso });
          }
        }
      }
      catch (Exception ex)
      {
        Debug.LogWarning("[Estudio] No se pudo leer el catálogo de eventos: " + ex.Message);
      }

      // Los que no salen al azar (eventos propios de un tipo de nodo o manuales) se toman de las constantes.
      foreach (FieldInfo f in typeof(IdsEventoCampania).GetFields(BindingFlags.Public | BindingFlags.Static))
      {
        if (!f.IsLiteral || f.FieldType != typeof(int))
        {
          continue;
        }

        int id = (int)f.GetRawConstantValue();
        if (vistos.Add(id))
        {
          eventos.Add(new EntradaEvento { id = id, nombre = SepararPalabras(f.Name), grupo = "Especial" });
        }
      }

      eventos.Sort((a, b) => a.id.CompareTo(b.id));
    }

    static string SepararPalabras(string n)
    {
      StringBuilder sb = new StringBuilder();
      for (int i = 0; i < n.Length; i++)
      {
        if (i > 0 && char.IsUpper(n[i]) && !char.IsUpper(n[i - 1]))
        {
          sb.Append(' ');
        }

        sb.Append(n[i]);
      }

      return sb.ToString();
    }

    public static string NombreClima(int clima)
    {
      try
      {
        return ClimaPreparacionBatalla.NombreClima(clima, false);
      }
      catch
      {
        return "Clima " + clima;
      }
    }

    public static string NombreClase(int clase)
    {
      return clase > 0 && clase < Clases.Length ? Clases[clase] : "?";
    }

    public static int IndiceSuerte(string s)
    {
      int i = Array.IndexOf(Suertes, (s ?? "normal").ToLowerInvariant());
      return i < 0 ? 0 : i;
    }
  }
}
#endif
