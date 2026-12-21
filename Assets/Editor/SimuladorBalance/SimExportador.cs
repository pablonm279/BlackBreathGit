// Simulador de balance - El Aliento Negro
// Exporta los números reales del juego (héroes armados como en una batalla y prefabs de enemigos) a JSON.
// Corre en Play Mode con la escena de campaña cargada. No modifica la partida: lo que crea lo destruye.
namespace SimBalance
{
  using System;
  using System.Collections;
  using System.Collections.Generic;
  using System.IO;
  using System.Linq;
  using System.Reflection;
  using System.Security.Cryptography;
  using System.Text;
  using UnityEditor;
  using UnityEngine;
  using Object = UnityEngine.Object;

  public static class SimExportador
  {
    public const string Version = "2";
    const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
    const BindingFlags Todo = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    static readonly string[] MetodoCrear = { "", "CrearCaballero", "CrearExplorador", "CrearPurificadora", "CrearAcechador", "CrearCanalizador", "CrearDuelista", "CrearAlabardero" };
    static readonly Dictionary<Type, string> hashPorTipo = new Dictionary<Type, string>();

    public static string RaizProyecto => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
    public static string Carpeta => Path.Combine(RaizProyecto, "SimuladorBalance");
    public static string RutaDatos => Path.Combine(Carpeta, "datos_simulador.json");

    public class Opciones
    {
      public int[] NivelesHeroe = { 1, 3, 5 };
      public int NivelHabilidades = 1;
      public int Muestras = 5;           // héroes por clase y nivel (la creación tiene atributos al azar)
      public bool Heroes = true;
      public bool Enemigos = true;
      public bool Aliados = true;
      public int Semilla = 1234;
    }

    /// <summary>Exporta y devuelve un resumen legible. Lanza si no está en Play Mode con la campaña.</summary>
    public static string Exportar(Opciones op)
    {
      if (!Application.isPlaying) throw new InvalidOperationException("Entrá en Play Mode con la escena de campaña (ES-Campaña) y volvé a exportar.");
      if (op == null) throw new ArgumentNullException(nameof(op));
      CampaignManager cm = CampaignManager.Instance;
      if (cm == null || cm.scAdministradorEscenas == null)
        throw new InvalidOperationException("No encuentro CampaignManager: abrí ES-Campaña en Play Mode.");
      if (cm.scAdministradorEscenas.escenaActual != 0)
        throw new InvalidOperationException("Volvé al mapa antes de exportar; no se exporta sobre una batalla en curso.");

      BattleManager previo = BattleManager.Instance;
      if (previo != null) return ExportarCatalogo(op, cm);
      var batalla = cm.scAdministradorEscenas.EscenaBatalla;
      var inactivo = batalla != null ? batalla.GetComponentInChildren<BattleManager>(true) : null;
      if (inactivo == null)
        throw new InvalidOperationException("No se encontró el controlador de batalla de la campaña.");
      // La campaña desactiva el controlador de batalla en el mapa. Sus prefabs y la
      // lista temporal de refuerzos pueden leerse sin activar el combate.
      var enlace = typeof(BattleManager).GetProperty(nameof(BattleManager.Instance), Todo);
      if (enlace == null) throw new InvalidOperationException("No se pudo enlazar el controlador para el export.");
      enlace.SetValue(null, inactivo);
      try { return ExportarCatalogo(op, cm); }
      finally { enlace.SetValue(null, previo); }
    }

    static string ExportarCatalogo(Opciones op, CampaignManager cm)
    {
      var avisos = new List<string>();
      var unidades = new List<object>();
      UnityEngine.Random.State estado = UnityEngine.Random.state;
      UnityEngine.Random.InitState(op.Semilla);
      int nh = 0, ne = 0, na = 0;
      hashPorTipo.Clear();
      // Las fábricas de campaña consumen nombres sin reposición. Las fichas del
      // simulador tienen su propio ID, así que no deben gastar el plantel de nombres
      // de la partida ni quedarse sin nombres antes de llegar a las últimas clases.
      const string CampoHombres = "nombresHombreDisponibles";
      const string CampoMujeres = "nombresMujerDisponibles";
      object hombres = Leer(cm, CampoHombres);
      object mujeres = Leer(cm, CampoMujeres);
      try
      {
        if (op.Heroes)
        {
          if (!(hombres is List<string>) || !(mujeres is List<string>))
            throw new InvalidOperationException("No se pudieron aislar los nombres de la campaña.");
          int cantidad = MetodoCrear.Length * op.NivelesHeroe.Length * Math.Max(1, op.Muestras) + 1;
          Escribir(cm, CampoHombres, Enumerable.Range(1, cantidad).Select(n => "Sim H " + n).ToList());
          Escribir(cm, CampoMujeres, Enumerable.Range(1, cantidad).Select(n => "Sim M " + n).ToList());
          for (int clase = 1; clase <= 7; clase++)
          {
            foreach (int nivel in op.NivelesHeroe)
            {
              for (int m = 1; m <= Math.Max(1, op.Muestras); m++)
              {
                try
                {
                  var u = ExportarHeroe(cm, clase, nivel, op.NivelHabilidades, m, avisos);
                  if (u != null) { unidades.Add(u); nh++; }
                }
                catch (Exception e)
                {
                  avisos.Add("Héroe clase " + clase + " nivel " + nivel + " muestra " + m + ": " + e.GetBaseException());
                  Debug.LogException(e);
                }
              }
            }
          }
        }

        if (op.Enemigos || op.Aliados)
        {
          var holder = new GameObject("SimBalance_export_tmp");
          holder.SetActive(false); // No arranca IA ni altera el tablero de la partida.
          try
          {
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var entrada in CatalogarPrefabs(op.Enemigos, op.Aliados))
            {
              try
              {
                var e = entrada.prefab;
                string id = e.nombre;
                if (!ids.Add(id))
                {
                  id += "@" + AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(e.prefab));
                  if (!ids.Add(id)) throw new InvalidOperationException("ID de prefab repetido: " + id);
                }
                var u = ExportarPrefab(e, entrada.aliado, id, holder.transform, avisos);
                if (u == null) throw new InvalidOperationException("El prefab no tiene una Unidad exportable.");
                unidades.Add(u);
                if (entrada.aliado) na++; else ne++;
              }
              catch (Exception ex)
              {
                avisos.Add("Prefab " + entrada.prefab.nombre + ": " + ex.GetBaseException());
              }
            }
          }
          finally
          {
            Object.Destroy(holder);
          }
        }
      }
      finally
      {
        if (op.Heroes && hombres != null && mujeres != null)
        {
          Escribir(cm, CampoHombres, hombres);
          Escribir(cm, CampoMujeres, mujeres);
        }
        UnityEngine.Random.state = estado;
      }

      var scripts = new Dictionary<string, object>();
      foreach (var a in SimReglas.Archivos) scripts[a.Ruta] = HashArchivo(a.Ruta);
      var raiz = new Dictionary<string, object>
      {
        ["fecha"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
        ["version"] = Version,
        ["nivelHabilidades"] = (double)op.NivelHabilidades,
        ["scripts"] = scripts,
        ["unidades"] = unidades,
        ["avisos"] = avisos.Cast<object>().ToList()
      };
      Directory.CreateDirectory(Carpeta);
      File.WriteAllText(RutaDatos, SimJson.Escribir(raiz), new UTF8Encoding(false));
      string res = "Exportados " + nh + " héroes, " + na + " aliados no héroes y " + ne + " enemigos a " + RutaDatos;
      if (avisos.Count > 0) res += "\n" + avisos.Count + " avisos (ver consola).";
      foreach (string a in avisos) Debug.LogWarning("[Simulador] " + a);
      return res;
    }

    // ---------- Héroes ----------
    static Dictionary<string, object> ExportarHeroe(CampaignManager cm, int clase, int nivel, int nivelHab, int muestra, List<string> avisos)
    {
      Personaje p = CrearPersonaje(cm, clase, nivel, avisos);
      if (p == null)
      {
        avisos.Add("No se pudo crear un héroe de clase " + clase);
        return null;
      }

      GameObject go = null;
      try
      {
        // Todas las habilidades de la clase al nivel pedido (como "todas las habilidades" del Estudio).
        List<Type> tipos = EstudioBatalla.EstudioCatalogo.HabilidadesDeClase(clase);
        for (int slot = 1; slot <= tipos.Count; slot++)
        {
          if (tipos[slot - 1] == null) continue;
          if (!Llamar(cm, "AgregarHabilidadDebug", out _, p, slot, tipos[slot - 1], nivelHab))
            avisos.Add("CampaignManager.AgregarHabilidadDebug no encontrado: el héroe sale con sus habilidades al azar.");
        }

        Escribir(p, "Camp_Muerto", false);
        Escribir(p, "fVidaActual", Leer(p, "fVidaMaxima"));
        BattleManager bm = BattleManager.Instance;
        int antes = bm.aliadosRefuerzos.Count;
        cm.scAdministradorEscenas.ColocarPersonajecomoUnidad(p, 1);
        if (bm.aliadosRefuerzos.Count <= antes) throw new Exception("ColocarPersonajecomoUnidad no creó la unidad");
        go = bm.aliadosRefuerzos[bm.aliadosRefuerzos.Count - 1];
        bm.aliadosRefuerzos.RemoveAt(bm.aliadosRefuerzos.Count - 1);
        Llamar(bm, "ActualizarAliadosRefUI", out _);
        Unidad u = go.GetComponent<Unidad>();
        // ColocarPersonajecomoUnidad anota rasgos de suerte pendientes: se quita la entrada para no dejar basura.
        if (Leer(cm.scAdministradorEscenas, "rasgosSuertePendientes") is IDictionary pend && pend.Contains(u)) pend.Remove(u);

        var d = LeerUnidad(u, avisos);
        d["id"] = "Clase" + clase + "_N" + nivel + (nivelHab > 1 ? "_H" + nivelHab : "") + "_s" + muestra;
        d["nombre"] = NombreClase(clase) + " N" + nivel + (nivelHab > 1 ? " H" + nivelHab : "") + " #" + muestra;
        d["tipo"] = "heroe";
        d["clase"] = (double)clase;
        d["nivel"] = (double)nivel;
        if (Numero(Leer(p, "iPuestoDeseado"), out double puesto)) ((Dictionary<string, object>)d["stats"])["iPuestoDeseado"] = puesto;
        return d;
      }
      finally
      {
        if (go != null) Object.Destroy(go);
        if (p != null) Object.Destroy(p.gameObject);
      }
    }

    /// <summary>Como CampaignManager.CrearPersonajeCandidato pero sin el equipo mágico al azar (para comparar clases parejo).</summary>
    static Personaje CrearPersonaje(CampaignManager cm, int clase, int nivel, List<string> avisos)
    {
      IList lista = cm.scMenuPersonajes != null ? Leer(cm.scMenuPersonajes, "listaPersonajes") as IList : null;
      if (lista == null) return null;
      int antes = lista.Count;
      object flagPrevio = Leer(cm, "creandoCandidatoCampamento");
      Escribir(cm, "creandoCandidatoCampamento", true);
      EscribirEstatico(typeof(Personaje), "SuprimirLogSubidaDeNivel", true);
      try
      {
        if (!Llamar(cm, MetodoCrear[clase], out _) || lista.Count <= antes)
        {
          avisos.Add("No encontré CampaignManager." + MetodoCrear[clase] + ": uso CrearPersonajeCandidato (trae un ítem mágico al azar).");
          return cm.CrearPersonajeCandidato(clase, nivel);
        }

        Personaje p = lista[lista.Count - 1] as Personaje;
        lista.RemoveAt(lista.Count - 1);
        if (!Llamar(cm, "ElevarPersonajeANivel", out _, p, nivel)) avisos.Add("No encontré CampaignManager.ElevarPersonajeANivel: el héroe queda en nivel 1.");
        return p;
      }
      finally
      {
        Escribir(cm, "creandoCandidatoCampamento", flagPrevio is bool b && b);
        EscribirEstatico(typeof(Personaje), "SuprimirLogSubidaDeNivel", false);
      }
    }

    static string NombreClase(int c)
    {
      try { return EstudioBatalla.EstudioCatalogo.NombreClase(c); }
      catch { return "Clase " + c; }
    }

    // Conserva las claves del Estudio (las usa el generador). Completa con los
    // prefabs de combate reales que no están en sus pools, por ejemplo un aliado
    // de séquito, una invocación o un jefe fuera del generador regional.
    static IEnumerable<(EstudioBatalla.EntradaEnemigo prefab, bool aliado)> CatalogarPrefabs(bool enemigos, bool aliados)
    {
      const string raiz = "Assets/Prefabs/Prefabs NPC";
      const string raizAliados = raiz + "/ALIADOS/";
      var vistos = new HashSet<GameObject>();
      if (enemigos)
      {
        EstudioBatalla.EstudioCatalogo.Invalidar();
        foreach (var e in EstudioBatalla.EstudioCatalogo.Enemigos)
        {
          if (e == null || e.prefab == null) continue;
          string ruta = AssetDatabase.GetAssetPath(e.prefab);
          if (ruta.StartsWith(raizAliados, StringComparison.OrdinalIgnoreCase)) continue;
          if (vistos.Add(e.prefab)) yield return (e, false);
        }
      }

      foreach (string ruta in AssetDatabase.FindAssets("t:Prefab", new[] { raiz })
        .Select(AssetDatabase.GUIDToAssetPath).OrderBy(x => x, StringComparer.Ordinal))
      {
        if (!ruta.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)) continue;
        bool aliado = ruta.StartsWith(raizAliados, StringComparison.OrdinalIgnoreCase);
        if (aliado ? !aliados : !enemigos) continue;
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (prefab == null || vistos.Contains(prefab)) continue;
        var u = prefab.GetComponent<Unidad>();
        var ia = prefab.GetComponent<IAUnidad>();
        if (u == null || (!aliado && ia == null)) continue;
        vistos.Add(prefab);
        string nombre = string.IsNullOrEmpty(u.uNombre) ? prefab.name : u.uNombre;
        yield return (new EstudioBatalla.EntradaEnemigo {
          prefab = prefab, nombre = prefab.name, visible = nombre,
          origen = aliado ? "Aliado / Prefab" : "Extra / Fuera del catálogo del Estudio",
          tier = aliado || ia == null ? 0 : ia.tierEnemigo, grande = u.bGrande
        }, aliado);
      }
    }

    static Dictionary<string, object> ExportarPrefab(EstudioBatalla.EntradaEnemigo e, bool aliado, string id, Transform holder, List<string> avisos)
    {
      if (e == null || e.prefab == null) return null;
      GameObject go = Object.Instantiate(e.prefab, holder);
      try
      {
        var fallaron = new HashSet<Component>();
        foreach (MonoBehaviour mb in go.GetComponents<MonoBehaviour>())
        {
          if (mb is IAHabilidad || mb is Habilidad)
          {
            if (!LlamarAwake(mb, out string error))
            {
              fallaron.Add(mb);
              avisos.Add(e.nombre + ": Awake de " + mb.GetType().Name + " falló (" + error + "); se usan los valores del modelo.");
            }
          }
        }

        Unidad u = go.GetComponent<Unidad>();
        if (u == null) return null;
        var d = LeerUnidad(u, avisos, fallaron);
        d["id"] = id;
        d["nombre"] = string.IsNullOrEmpty(e.visible) ? e.nombre : e.visible;
        d["tipo"] = aliado ? "aliado" : "enemigo";
        d["rutaPrefab"] = AssetDatabase.GetAssetPath(e.prefab);
        d["origen"] = e.origen ?? "";
        d["tier"] = (double)e.tier;
        d["grande"] = e.grande;
        return d;
      }
      finally
      {
        Object.Destroy(go);
      }
    }

    // ---------- Lectura genérica ----------
    static Dictionary<string, object> LeerUnidad(Unidad u, List<string> avisos, HashSet<Component> sinCampos = null)
    {
      var stats = new Dictionary<string, object>();
      LeerCampos(u, typeof(MonoBehaviour), stats, false);
      IAUnidad ia = u.GetComponent<IAUnidad>();
      if (ia != null) LeerCampos(ia, typeof(MonoBehaviour), stats, false);
      if (Llamar(u, "ObtenerModificadorAtaqueIA", out object mod) && Numero(mod, out double m)) stats["modAtaqueIA"] = m;

      var habs = new List<object>();
      foreach (MonoBehaviour mb in u.GetComponents<MonoBehaviour>())
      {
        if (!(mb is Habilidad) && !(mb is IAHabilidad)) continue;
        // AdministradorEscenas pone NIVEL después de AddComponent y vuelve a llamar Awake con ActualizarNivel (Invoke 0.5 s).
        // Acá no se espera ese Invoke: se llama Awake a mano para leer los valores que dependen del nivel.
        if (mb is Habilidad && !LlamarAwake(mb, out string errAwake)) avisos.Add(mb.GetType().Name + ": no se pudo repetir Awake con el nivel (" + errAwake + ").");
        var campos = new Dictionary<string, object>();
        if (sinCampos == null || !sinCampos.Contains(mb)) LeerCampos(mb, typeof(MonoBehaviour), campos, true);
        var h = new Dictionary<string, object>
        {
          ["tipo"] = mb.GetType().Name,
          ["base"] = mb is IAHabilidad ? "IAHabilidad" : "Habilidad",
          ["hash"] = HashScript(mb),
          ["campos"] = campos
        };
        if (campos.TryGetValue("NIVEL", out object nv)) h["nivel"] = nv;
        habs.Add(h);
      }

      var tags = new List<object>();
      if (u.tags != null)
        tags.AddRange(u.tags.Where(t => !string.IsNullOrWhiteSpace(t)).Distinct(StringComparer.Ordinal).Cast<object>());
      if (ia != null && !tags.Contains(ia.GetType().Name)) tags.Add(ia.GetType().Name);
      return new Dictionary<string, object>
      {
        ["script"] = u.GetType().Name,
        ["hash"] = HashScript(u),
        ["stats"] = stats,
        ["tags"] = tags,
        ["habilidades"] = habs
      };
    }

    /// <summary>Campos numéricos y bool (públicos y privados) desde el tipo concreto hasta "hasta" (excluido). Con constantes y propiedades si se pide.</summary>
    static void LeerCampos(object obj, Type hasta, Dictionary<string, object> destino, bool conConstantesYPropiedades)
    {
      for (Type t = obj.GetType(); t != null && t != hasta && t != typeof(object); t = t.BaseType)
      {
        foreach (FieldInfo f in t.GetFields(Inst))
        {
          if (destino.ContainsKey(f.Name)) continue;
          object v;
          try { v = f.GetValue(obj); } catch { continue; }
          Guardar(destino, f.Name, v);
        }

        if (!conConstantesYPropiedades) continue;
        foreach (FieldInfo f in t.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
        {
          if (!f.IsLiteral || destino.ContainsKey(f.Name)) continue;
          Guardar(destino, f.Name, f.GetRawConstantValue());
        }

        foreach (PropertyInfo p in t.GetProperties(Inst))
        {
          if (!p.CanRead || p.GetIndexParameters().Length > 0 || destino.ContainsKey(p.Name)) continue;
          Type pt = p.PropertyType;
          if (pt != typeof(int) && pt != typeof(float) && pt != typeof(double) && pt != typeof(bool)) continue;
          object v;
          try { v = p.GetValue(obj); } catch { continue; }
          Guardar(destino, p.Name, v);
        }
      }
    }

    static void Guardar(Dictionary<string, object> d, string nombre, object v)
    {
      if (v is bool b) d[nombre] = b;
      else if (v is string s && nombre == "nombre") d[nombre] = s;
      else if (Numero(v, out double x)) d[nombre] = x;
    }

    static bool Numero(object v, out double x)
    {
      x = 0;
      switch (v)
      {
        case int i: x = i; return true;
        case float f: if (float.IsNaN(f) || float.IsInfinity(f)) return false; x = f; return true;
        case double d: if (double.IsNaN(d) || double.IsInfinity(d)) return false; x = d; return true;
        case long l: x = l; return true;
        case short sh: x = sh; return true;
        case byte by: x = by; return true;
        case Enum en: x = Convert.ToInt32(en); return true;
        default: return false;
      }
    }

    // ---------- Huellas ----------
    static string HashScript(MonoBehaviour mb)
    {
      Type t = mb.GetType();
      if (hashPorTipo.TryGetValue(t, out string h)) return h;
      h = "";
      try
      {
        MonoScript ms = MonoScript.FromMonoBehaviour(mb);
        string ruta = ms != null ? AssetDatabase.GetAssetPath(ms) : null;
        if (!string.IsNullOrEmpty(ruta)) h = HashArchivo(ruta);
      }
      catch { }

      hashPorTipo[t] = h;
      return h;
    }

    /// <summary>MD5 de los bytes del archivo, 12 primeros hex (mismo cálculo que los [ModeloDe(Hash=...)]).</summary>
    public static string HashArchivo(string rutaRelativa)
    {
      string ruta = Path.Combine(RaizProyecto, rutaRelativa);
      if (!File.Exists(ruta)) return "";
      using (MD5 md5 = MD5.Create())
      {
        byte[] h = md5.ComputeHash(File.ReadAllBytes(ruta));
        var sb = new StringBuilder();
        foreach (byte b in h) sb.Append(b.ToString("x2"));
        return sb.ToString().Substring(0, 12);
      }
    }

    // ---------- Reflexión (para no depender de miembros privados al compilar) ----------
    static bool Llamar(object obj, string metodo, out object resultado, params object[] args)
    {
      resultado = null;
      if (obj == null) return false;
      for (Type t = obj.GetType(); t != null; t = t.BaseType)
      {
        foreach (MethodInfo m in t.GetMethods(Todo | BindingFlags.DeclaredOnly))
        {
          if (m.Name != metodo) continue;
          ParameterInfo[] ps = m.GetParameters();
          if (ps.Length < args.Length) continue;
          var fin = new object[ps.Length];
          bool ok = true;
          for (int i = 0; i < ps.Length && ok; i++)
          {
            if (i < args.Length) { ok = args[i] == null || ps[i].ParameterType.IsInstanceOfType(args[i]); fin[i] = args[i]; }
            else if (ps[i].HasDefaultValue) fin[i] = ps[i].DefaultValue;
            else ok = false;
          }

          if (!ok) continue;
          resultado = m.Invoke(m.IsStatic ? null : obj, fin);
          return true;
        }
      }

      return false;
    }

    static bool LlamarAwake(MonoBehaviour mb, out string error)
    {
      error = null;
      for (Type t = mb.GetType(); t != null && t != typeof(MonoBehaviour); t = t.BaseType)
      {
        MethodInfo m = t.GetMethod("Awake", Inst, null, Type.EmptyTypes, null);
        if (m == null) continue;
        try
        {
          m.Invoke(mb, null);
          return true;
        }
        catch (TargetInvocationException e)
        {
          error = e.InnerException != null ? e.InnerException.GetType().Name + ": " + e.InnerException.Message : e.Message;
          return false;
        }
      }

      return true; // sin Awake propio: los campos serializados ya son los valores
    }

    static object Leer(object obj, string campo)
    {
      for (Type t = obj?.GetType(); t != null; t = t.BaseType)
      {
        FieldInfo f = t.GetField(campo, Todo | BindingFlags.DeclaredOnly);
        if (f != null) return f.GetValue(obj);
      }

      return null;
    }

    static void Escribir(object obj, string campo, object valor)
    {
      for (Type t = obj?.GetType(); t != null; t = t.BaseType)
      {
        FieldInfo f = t.GetField(campo, Todo | BindingFlags.DeclaredOnly);
        if (f != null) { f.SetValue(obj, valor); return; }
      }
    }

    static void EscribirEstatico(Type tipo, string nombre, object valor)
    {
      FieldInfo f = tipo.GetField(nombre, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
      if (f != null) { f.SetValue(null, valor); return; }
      PropertyInfo p = tipo.GetProperty(nombre, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
      if (p != null && p.CanWrite) p.SetValue(null, valor);
    }
  }
}
