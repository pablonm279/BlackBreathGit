// Simulador de balance - El Aliento Negro
// Ventana Tools > Simulador de balance: exportar datos del juego, ver cobertura, simular escenarios y barridos.
namespace SimBalance
{
  using System;
  using System.Collections.Generic;
  using System.IO;
  using System.Linq;
  using System.Text;
  using UnityEditor;
  using UnityEngine;

  public class SimVentana : EditorWindow
  {
    const string P = "SimBalance.";
    string rutaDatos;
    DatosJuego datos;
    string estadoDatos = "";

    string nivelesHeroe = "1, 3, 5";
    int nivelHab = 1;
    int muestras = 5;

    string heroes = "Clase1_N1 x3";
    string enemigos = "";
    string refuerzos = "";
    int n = 1000;
    int clima = 1;
    int esperanza = 30;
    int tierAliento = 1;
    bool noche;
    int emboscada;
    int semilla = 12345;
    bool registro;

    int cantidadBarrido = 3;
    int nBarrido = 300;

    string reporte = "";
    string ultimoCsv = "";
    Vector2 scroll, scrollReporte;

    [MenuItem("Tools/Simulador de balance")]
    static void Abrir()
    {
      GetWindow<SimVentana>("Simulador de balance").Show();
    }

    void OnEnable()
    {
      rutaDatos = EditorPrefs.GetString(P + "datos", SimExportador.RutaDatos);
      nivelesHeroe = EditorPrefs.GetString(P + "niveles", nivelesHeroe);
      nivelHab = EditorPrefs.GetInt(P + "nivelHab", nivelHab);
      muestras = EditorPrefs.GetInt(P + "muestras", muestras);
      heroes = EditorPrefs.GetString(P + "heroes", heroes);
      enemigos = EditorPrefs.GetString(P + "enemigos", enemigos);
      refuerzos = EditorPrefs.GetString(P + "refuerzos", refuerzos);
      n = EditorPrefs.GetInt(P + "n", n);
      clima = EditorPrefs.GetInt(P + "clima", clima);
      esperanza = EditorPrefs.GetInt(P + "esperanza", esperanza);
      tierAliento = EditorPrefs.GetInt(P + "tierAliento", tierAliento);
      noche = EditorPrefs.GetBool(P + "noche", noche);
      emboscada = EditorPrefs.GetInt(P + "emboscada", emboscada);
      cantidadBarrido = EditorPrefs.GetInt(P + "cantBarrido", cantidadBarrido);
      nBarrido = EditorPrefs.GetInt(P + "nBarrido", nBarrido);
      CargarDatos(false);
    }

    void OnDisable()
    {
      EditorPrefs.SetString(P + "datos", rutaDatos ?? "");
      EditorPrefs.SetString(P + "niveles", nivelesHeroe);
      EditorPrefs.SetInt(P + "nivelHab", nivelHab);
      EditorPrefs.SetInt(P + "muestras", muestras);
      EditorPrefs.SetString(P + "heroes", heroes);
      EditorPrefs.SetString(P + "enemigos", enemigos);
      EditorPrefs.SetString(P + "refuerzos", refuerzos);
      EditorPrefs.SetInt(P + "n", n);
      EditorPrefs.SetInt(P + "clima", clima);
      EditorPrefs.SetInt(P + "esperanza", esperanza);
      EditorPrefs.SetInt(P + "tierAliento", tierAliento);
      EditorPrefs.SetBool(P + "noche", noche);
      EditorPrefs.SetInt(P + "emboscada", emboscada);
      EditorPrefs.SetInt(P + "cantBarrido", cantidadBarrido);
      EditorPrefs.SetInt(P + "nBarrido", nBarrido);
    }

    void CargarDatos(bool avisar)
    {
      datos = null;
      if (string.IsNullOrEmpty(rutaDatos) || !File.Exists(rutaDatos))
      {
        estadoDatos = "Todavía no hay datos exportados.";
        return;
      }

      try
      {
        datos = DatosJuego.CargarArchivo(rutaDatos);
        int h = datos.Unidades.Count(u => u.Tipo == "heroe"), e = datos.Unidades.Count(u => u.Tipo == "enemigo");
        int a = datos.Unidades.Count(u => u.Tipo == "aliado");
        estadoDatos = h + " fichas de héroe, " + a + " aliados y " + e + " enemigos · " + datos.Fecha;
        if (datos.VersionExportador != SimExportador.Version)
          estadoDatos += " · Catálogo anterior: volvé a exportar.";
      }
      catch (Exception ex)
      {
        estadoDatos = "Error al leer: " + ex.Message;
        if (avisar) Debug.LogException(ex);
      }
    }

    void OnGUI()
    {
      scroll = EditorGUILayout.BeginScrollView(scroll);
      Titulo("1. Datos del juego");
      EditorGUILayout.BeginHorizontal();
      rutaDatos = EditorGUILayout.TextField("Archivo", rutaDatos);
      if (GUILayout.Button("Cargar", GUILayout.Width(70))) CargarDatos(true);
      EditorGUILayout.EndHorizontal();
      EditorGUILayout.LabelField(estadoDatos, EditorStyles.miniLabel);
      nivelesHeroe = EditorGUILayout.TextField(new GUIContent("Niveles de héroe", "Separados por coma. Se exporta cada clase en cada nivel."), nivelesHeroe);
      nivelHab = EditorGUILayout.IntSlider(new GUIContent("Nivel de habilidades", "1-3; 4 = 4a, 5 = 4b. Se exportan todas las habilidades de la clase a ese nivel."), nivelHab, 1, 5);
      muestras = EditorGUILayout.IntSlider(new GUIContent("Muestras por héroe", "La creación de personajes tira atributos al azar: se exportan varias y el simulador elige una por batalla."), muestras, 1, 10);
      using (new EditorGUI.DisabledScope(!Application.isPlaying))
      {
        if (GUILayout.Button("Exportar desde el juego", GUILayout.Height(26))) Exportar();
      }

      if (!Application.isPlaying) EditorGUILayout.HelpBox("Para exportar: Play en ES-Campaña (en el mapa, sin batalla abierta). Hacelo de nuevo cuando cambies números de unidades o habilidades.", MessageType.Info);

      Titulo("2. Cobertura");
      EditorGUILayout.LabelField("Qué habilidades del juego tiene modeladas el simulador y cuáles cambiaron desde que se modelaron.", EditorStyles.wordWrappedMiniLabel);
      EditorGUILayout.BeginHorizontal();
      using (new EditorGUI.DisabledScope(datos == null))
      {
        if (GUILayout.Button("Ver cobertura")) reporte = SimLote.ReporteCobertura(datos);
        if (GUILayout.Button("Ver ids de unidades")) reporte = ListaIds();
      }

      EditorGUILayout.EndHorizontal();

      Titulo("3. Simular un escenario");
      EditorGUILayout.LabelField("Ids o nombres separados por coma; \"x3\" repite. Héroes: Clase1_N3 = Caballero nivel 3 (elige una muestra al azar por batalla).", EditorStyles.wordWrappedMiniLabel);
      heroes = EditorGUILayout.TextField("Equipo (héroes y aliados)", heroes);
      enemigos = EditorGUILayout.TextField("Enemigos", enemigos);
      refuerzos = EditorGUILayout.TextField("Refuerzos (ronda 2)", refuerzos);
      EditorGUILayout.BeginHorizontal();
      n = EditorGUILayout.IntField("Batallas", Mathf.Clamp(n, 1, 200000));
      semilla = EditorGUILayout.IntField("Semilla", semilla);
      EditorGUILayout.EndHorizontal();
      EditorGUILayout.BeginHorizontal();
      clima = EditorGUILayout.IntField(new GUIContent("Clima", "1 normal, 5 niebla (-1 a distancia)."), clima);
      emboscada = EditorGUILayout.Popup("Inicio", emboscada, new[] { "Normal", "Emboscada enemiga", "Emboscada nuestra" });
      EditorGUILayout.EndHorizontal();
      noche = EditorGUILayout.Toggle(new GUIContent("Noche / subterráneo", "Aplica Oscuridad inicial a unidades no inmunes."), noche);
      EditorGUILayout.BeginHorizontal();
      esperanza = Mathf.Clamp(EditorGUILayout.IntField("Esperanza", esperanza), 0, 100);
      tierAliento = Mathf.Max(0, EditorGUILayout.IntField("Tier del Aliento Negro", tierAliento));
      EditorGUILayout.EndHorizontal();
      registro = EditorGUILayout.Toggle(new GUIContent("Registro de la 1ª batalla", "Agrega al reporte el paso a paso de la primera batalla."), registro);
      using (new EditorGUI.DisabledScope(datos == null))
      {
        if (GUILayout.Button("Simular", GUILayout.Height(26))) Simular();
      }

      Titulo("4. Barrido de enemigos");
      EditorGUILayout.LabelField("El equipo de arriba contra N copias de cada enemigo exportado. Compara cada enemigo con la media de su tier.", EditorStyles.wordWrappedMiniLabel);
      EditorGUILayout.BeginHorizontal();
      cantidadBarrido = EditorGUILayout.IntSlider("Copias", cantidadBarrido, 1, 8);
      nBarrido = EditorGUILayout.IntField("Batallas c/u", Mathf.Clamp(nBarrido, 10, 20000));
      EditorGUILayout.EndHorizontal();
      using (new EditorGUI.DisabledScope(datos == null))
      {
        if (GUILayout.Button("Correr barrido")) Barrido();
      }

      Titulo("Reporte");
      EditorGUILayout.BeginHorizontal();
      using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(reporte)))
      {
        if (GUILayout.Button("Guardar reporte (.md)")) GuardarReporte();
        if (GUILayout.Button("Copiar")) EditorGUIUtility.systemCopyBuffer = reporte;
      }

      if (GUILayout.Button("Abrir carpeta")) { Directory.CreateDirectory(SimExportador.Carpeta); EditorUtility.RevealInFinder(SimExportador.Carpeta); }
      EditorGUILayout.EndHorizontal();
      scrollReporte = EditorGUILayout.BeginScrollView(scrollReporte, GUILayout.MinHeight(260));
      EditorGUILayout.TextArea(reporte ?? "", GUILayout.ExpandHeight(true));
      EditorGUILayout.EndScrollView();
      EditorGUILayout.EndScrollView();
    }

    static void Titulo(string t)
    {
      EditorGUILayout.Space(6);
      EditorGUILayout.LabelField(t, EditorStyles.boldLabel);
    }

    void Exportar()
    {
      var op = new SimExportador.Opciones { NivelHabilidades = nivelHab, Muestras = muestras };
      var niveles = new List<int>();
      foreach (string s in nivelesHeroe.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
      {
        if (int.TryParse(s, out int x)) niveles.Add(Mathf.Clamp(x, 1, 11));
      }

      if (niveles.Count > 0) op.NivelesHeroe = niveles.Distinct().ToArray();
      try
      {
        EditorUtility.DisplayProgressBar("Simulador de balance", "Exportando unidades y habilidades...", 0.5f);
        string res = SimExportador.Exportar(op);
        rutaDatos = SimExportador.RutaDatos;
        CargarDatos(true);
        reporte = res + "\n\n" + (datos != null ? SimLote.ReporteCobertura(datos) : "");
      }
      catch (Exception e)
      {
        reporte = "No se pudo exportar: " + e.Message;
        Debug.LogException(e);
      }
      finally
      {
        EditorUtility.ClearProgressBar();
      }
    }

    void Simular()
    {
      var esc = new Escenario();
      esc.Heroes.AddRange(Escenario.Expandir(heroes));
      esc.Enemigos.AddRange(Escenario.Expandir(enemigos));
      esc.Refuerzos.AddRange(Escenario.Expandir(refuerzos));
      esc.Opciones.Clima = clima;
      esc.Opciones.Noche = noche;
      esc.Opciones.Esperanza = esperanza;
      esc.Opciones.TierAlientoNegro = tierAliento;
      esc.Opciones.TipoEmboscada = emboscada;
      var sw = System.Diagnostics.Stopwatch.StartNew();
      try
      {
        EditorUtility.DisplayProgressBar("Simulador de balance", "Simulando " + n + " batallas...", 0.5f);
        ResultadoLote r = SimLote.Correr(datos, esc, n, (ulong)Math.Max(0, semilla), registro);
        sw.Stop();
        reporte = SimLote.Reporte(r) + "\n(" + n + " batallas en " + sw.ElapsedMilliseconds + " ms)";
        if (registro && r.LogEjemplo != null) reporte += "\n\n### Registro de la primera batalla\n" + r.LogEjemplo;
        ultimoCsv = SimLote.CsvLinea(r);
        AgregarCsv(ultimoCsv);
      }
      catch (Exception e)
      {
        reporte = "Error en la simulación: " + e;
        Debug.LogException(e);
      }
      finally
      {
        EditorUtility.ClearProgressBar();
      }
    }

    void Barrido()
    {
      try
      {
        var hs = Escenario.Expandir(heroes);
        reporte = SimLote.BarridoEnemigos(datos, hs, cantidadBarrido, nBarrido, (ulong)Math.Max(0, semilla),
          p => EditorUtility.DisplayProgressBar("Simulador de balance", "Barrido de enemigos...", p));
      }
      catch (Exception e)
      {
        reporte = "Error en el barrido: " + e;
        Debug.LogException(e);
      }
      finally
      {
        EditorUtility.ClearProgressBar();
      }
    }

    string ListaIds()
    {
      var sb = new StringBuilder();
      sb.AppendLine("Héroes (pedir sin el _sN para que elija muestras al azar):");
      foreach (var g in datos.Unidades.Where(u => u.Tipo == "heroe").GroupBy(u => System.Text.RegularExpressions.Regex.Replace(u.Id, "_s\\d+$", "")))
        sb.AppendLine("  " + g.Key + "  (" + g.Count() + " muestras)");
      sb.AppendLine();
      sb.AppendLine("Aliados (usá el ID en el campo Equipo):");
      foreach (var u in datos.Unidades.Where(u => u.Tipo == "aliado").OrderBy(u => u.Id))
        sb.AppendLine("  " + u.Id + " | " + u.Nombre);
      sb.AppendLine();
      sb.AppendLine("Enemigos (id | nombre | tier | origen):");
      foreach (var u in datos.Unidades.Where(u => u.Tipo == "enemigo").OrderBy(u => u.Origen).ThenBy(u => u.Tier))
        sb.AppendLine("  " + u.Id + " | " + u.Nombre + " | " + u.Tier + " | " + u.Origen);
      return sb.ToString();
    }

    void GuardarReporte()
    {
      string dir = Path.Combine(SimExportador.Carpeta, "reportes");
      Directory.CreateDirectory(dir);
      string ruta = Path.Combine(dir, DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".md");
      File.WriteAllText(ruta, reporte, new UTF8Encoding(false));
      Debug.Log("[Simulador] Reporte guardado en " + ruta);
    }

    static void AgregarCsv(string linea)
    {
      Directory.CreateDirectory(SimExportador.Carpeta);
      string ruta = Path.Combine(SimExportador.Carpeta, "resultados.csv");
      bool nuevo = !File.Exists(ruta);
      File.AppendAllText(ruta, (nuevo ? SimLote.CsvCabecera + "\n" : "") + linea + "\n", new UTF8Encoding(false));
    }
  }
}
