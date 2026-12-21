using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using SimBalance;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Contrasta componentes de combate del juego y del simulador con un tablero efímero.
/// No carga escenas, no toca datos de campaña y nunca ejecuta durante Play Mode.
/// CLI: -batchmode -nographics -quit -executeMethod SimParidadUnity.EjecutarBatch -paridadSalida RUTA
/// </summary>
public static class SimParidadUnity
{
  [Serializable]
  public sealed class Resultado
  {
    public int comprobaciones;
    public int coinciden;
    public List<string> fallas = new List<string>();
    public List<string> diferencias = new List<string>();
  }

  [MenuItem("Herramientas/Simulador de balance/Contrastar reglas con Unity")]
  public static void EjecutarMenu()
  {
    Resultado resultado = Ejecutar();
    Debug.Log(JsonUtility.ToJson(resultado, true));
  }

  public static void EjecutarBatch()
  {
    Resultado resultado = Ejecutar();
    string json = JsonUtility.ToJson(resultado, true);
    string[] args = Environment.GetCommandLineArgs();
    int i = Array.IndexOf(args, "-paridadSalida");
    if (i >= 0 && i + 1 < args.Length) File.WriteAllText(args[i + 1], json);
    Debug.Log(json);
    if (resultado.fallas.Count > 0) EditorApplication.Exit(2);
  }

  public static Resultado Ejecutar()
  {
    if (EditorApplication.isPlayingOrWillChangePlaymode || BattleManager.Instance != null)
      throw new InvalidOperationException("La paridad debe ejecutarse fuera de Play Mode, sin una batalla activa.");

    var r = new Resultado();
    Scene contenedor = EditorSceneManager.NewPreviewScene();
    GameObject raiz = null;
    try
    {
      raiz = new GameObject("Paridad de combate efímera") { hideFlags = HideFlags.HideAndDontSave };
      raiz.SetActive(false);
      SceneManager.MoveGameObjectToScene(raiz, contenedor);
      VerificarResistenciaElemental(r);
      var tablero = CrearTablero(raiz.transform);
      VerificarDistancia(r, tablero);
      var unidad = Crear<Unidad>(raiz.transform, "Unidad");
      var d = new DatosUnidad { Id = "paridad", Nombre = "Paridad" };
      d.Stats["mod_Defensa"] = unidad.mod_Defensa = 14;
      d.Stats["mod_Armadura"] = unidad.mod_Armadura = 4;
      VerificarDefensaYArmadura(r, unidad, new SimUnidad(d, 1, 1));
      VerificarSilencio(r, raiz.transform, unidad, d);
      VerificarGeometria(r, raiz.transform, tablero);
      return r;
    }
    finally
    {
      if (raiz != null) UnityEngine.Object.DestroyImmediate(raiz);
      EditorSceneManager.ClosePreviewScene(contenedor);
    }
  }

  static T Crear<T>(Transform padre, string nombre) where T : Component
  {
    var go = new GameObject(nombre) { hideFlags = HideFlags.HideAndDontSave };
    go.transform.SetParent(padre, false);
    return go.AddComponent<T>();
  }

  static Casilla[,,] CrearTablero(Transform padre)
  {
    var tablero = new Casilla[3, 4, 6];
    for (int lado = 1; lado <= 2; lado++)
    {
      var lm = Crear<LadoManager>(padre, "Lado " + lado);
      lm.esLado = lado;
      for (int x = 1; x <= 3; x++)
      for (int y = 1; y <= 5; y++)
      {
        var c = Crear<Casilla>(lm.transform, x + "x" + y);
        c.lado = lado;
        c.posX = x;
        c.posY = y;
        c.ladoGO = lm.gameObject;
        lm.casillasLado.Add(c);
        tablero[lado, x, y] = c;
      }
    }
    return tablero;
  }

  static void VerificarResistenciaElemental(Resultado r)
  {
    float[] danios = { -2, 0, 0.1f, 1, 2, 7, 10, 11, 18, 35, 100 };
    float[] resistencias = { -30, -15, -5, -2, -1, 0, 1, 2, 5, 15, 30 };
    foreach (float danio in danios)
    foreach (float pts in resistencias)
      Comparar(r, "Resistencia elemental " + danio + "/" + pts,
        Unidad.AplicarResistenciaElementalDirecta(danio, pts), SimBatalla.ResDirecta(danio, pts));
  }

  static void VerificarDistancia(Resultado r, Casilla[,,] t)
  {
    var u = new SimUnidad(new DatosUnidad(), 1, 1);
    for (int a = 1; a <= 2; a++)
    for (int ax = 1; ax <= 3; ax++)
    for (int ay = 1; ay <= 5; ay++)
    {
      u.Lado = a;
      u.PosX = ax;
      u.PosY = ay;
      for (int b = 1; b <= 2; b++)
      for (int bx = 1; bx <= 3; bx++)
      for (int by = 1; by <= 5; by++)
      {
        Casilla c = t[a, ax, ay];
        c.CalcularDistanciaACasilla(t[b, bx, by], out int vy, out int hx, out bool mismoLado);
        SimBatalla.Distancia(u, b, bx, by, out int sv, out int sh);
        Comparar(r, "Distancia " + a + "/" + ax + "/" + ay + " a " + b + "/" + bx + "/" + by,
          vy == sv && hx == sh && mismoLado == (u.Lado == b), true);
      }
    }
  }

  static void VerificarDefensaYArmadura(Resultado r, Unidad u, SimUnidad s)
  {
    for (int evasion = 0; evasion <= 2; evasion++)
    for (int desgaste = 0; desgaste <= 4; desgaste++)
    for (int hielo = 0; hielo <= 1; hielo++)
    for (int aturdido = 0; aturdido <= 1; aturdido++)
    {
      u.estado_evasion = s.Evasion = evasion;
      u.Defensa_AtaquesRepetidosRonda = s.DefensaAtaquesRepetidos = Math.Min(3, desgaste);
      u.estado_armaduraModificador = s.ArmaduraRota = desgaste;
      u.estado_acido = s.Acido = desgaste % 2;
      u.estado_congelado = s.Congelado = hielo;
      u.estado_aturdido = s.Aturdido = aturdido;
      Comparar(r, "Defensa evasión/repetición/frío/aturdimiento", u.ObtenerdefensaActual(), s.DefensaActual());
      Comparar(r, "Armadura desgaste/ácido/frío", u.ObtenerArmaduraActual(), s.ArmaduraActual());
    }
  }

  static void VerificarSilencio(Resultado r, Transform raiz, Unidad u, DatosUnidad d)
  {
    var b = new SimBatalla(1);
    var s = new SimUnidad(d, 1, 1);
    u.HP_actual = 10;
    foreach (int turnos in new[] { 0, 2, 1, 2, 3, -1 })
    {
      Estados.AplicarSilenciado(u, turnos);
      b.AplicarEstado(s, EstadoSim.Silenciado, turnos, null);
      Comparar(r, "Aplicación/renovación de silencio " + turnos, u.estado_silenciado, s.Silenciado);
    }

    Type[] tipos = { typeof(AtaqueBasico), typeof(Escapar), typeof(ImprovisarFlechas), typeof(CorteDaga),
      typeof(TiroBallestaDeMano), typeof(AcumularEnergia), typeof(CargaDeEstoque) };
    var ficha = new DatosUnidad { Id = "silencio", Nombre = "Silencio", Tipo = "heroe" };
    foreach (Type tipo in tipos)
      ficha.Habilidades.Add(new DatosHabilidad { Tipo = tipo.Name, Base = "Habilidad", Nivel = 1 });
    var silenciado = new SimUnidad(ficha, 2, 2) { AP = 10, Valentia = 99, Silenciado = 3 };
    SimFabrica.CrearHabilidades(b, silenciado);
    foreach (Type tipo in tipos)
    {
      var real = (Habilidad)u.gameObject.AddComponent(tipo);
      SimHabilidad sim = silenciado.Habilidades.Find(h => h.Tipo == tipo.Name);
      bool disponible = real.EsIntrinsecaDuranteSilencio(u);
      if (!SimFabrica.EstaModelado(tipo.Name) || sim == null)
      {
        Registrar(r, "Habilidad bajo silencio: " + tipo.Name, false, disponible ? "intrínseca" : "no intrínseca",
          "sin modelo", true);
        continue;
      }
      Comparar(r, "Habilidad bajo silencio: " + tipo.Name, disponible, sim.Disponible(b), true);
    }
  }

  static void VerificarGeometria(Resultado r, Transform raiz, Casilla[,,] t)
  {
    var u = Crear<Unidad>(raiz, "Unidad 2x2");
    u.bGrande = true;
    var ob = Crear<Obstaculo>(raiz, "Obstáculo de prueba");
    // Aísla ocupación: el obstáculo está en la segunda casilla de la huella, no en el ancla.
    t[1, 1, 1].Presente = ob.gameObject;
    Casilla anclaValida = t[1, 3, 3];
    Comparar(r, "Unity reserva exactamente cuatro casillas para un 2x2", u.ObtenerCasillasHuella(anclaValida).Count, 4);
    Comparar(r, "Unity permite una huella libre", u.PuedeOcuparCasilla(anclaValida), true);

    var b = new SimBatalla(1);
    var simOb = new SimObstaculo { Lado = 1, X = 1, Y = 1, Vida = 10 };
    b.Obstaculos.Add(simOb);
    var s = b.Agregar(new DatosUnidad { Id = "grande", Nombre = "Grande", Grande = true }, 1, 3, 3);
    if (s == null) throw new InvalidOperationException("La unidad grande no apareció en una posición libre.");
    Comparar(r, "Movimiento grande al borde lateral", u.PuedeOcuparCasilla(t[1, 1, 3]), b.Mover(s, 1, 3), true);
    Comparar(r, "Movimiento grande al borde vertical", u.PuedeOcuparCasilla(t[1, 2, 5]), b.Mover(s, 2, 5), true);
    Comparar(r, "Movimiento grande a huella con obstáculo", u.PuedeOcuparCasilla(t[1, 2, 1]), b.Mover(s, 2, 1), true);
    t[1, 1, 1].Presente = null;
    b.Obstaculos.Remove(simOb);
    var yaPresente = Crear<Unidad>(raiz, "Unidad vecina");
    t[1, 1, 1].Presente = yaPresente.gameObject;
    b.Agregar(new DatosUnidad { Id = "vecina", Nombre = "Vecina" }, 1, 1, 1);
    b.Mover(s, 3, 3);
    Comparar(r, "Movimiento grande a huella ocupada por otra unidad", u.PuedeOcuparCasilla(t[1, 2, 1]), b.Mover(s, 2, 1), true);
  }

  static void Comparar(Resultado r, string caso, bool unity, bool sim, bool diagnostico = false)
  {
    Registrar(r, caso, unity == sim, unity.ToString(), sim.ToString(), diagnostico);
  }

  static void Comparar(Resultado r, string caso, double unity, double sim)
  {
    Registrar(r, caso, Math.Abs(unity - sim) < 0.001,
      unity.ToString(CultureInfo.InvariantCulture), sim.ToString(CultureInfo.InvariantCulture), false);
  }

  static void Registrar(Resultado r, string caso, bool igual, string unity, string sim, bool diagnostico)
  {
    r.comprobaciones++;
    if (igual) { r.coinciden++; return; }
    (diagnostico ? r.diferencias : r.fallas).Add(caso + " | Unity=" + unity + ", simulador=" + sim);
  }
}
