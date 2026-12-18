using System;
using System.Collections.Generic;
using UnityEngine;

// Utilidades compartidas por la clase Alabardero (IDClase 7): textos en 4 idiomas, buffs y alcance de alabarda.
// Los textos nuevos van inline (como BitacoraTextos.T) para no tocar Assets/TRADU.cs.
public static class AlabarderoComun
{
  public const int IdClase = 7;

  public static string L(string es, string en, string pt, string zh)
  {
    int idioma = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
    if (idioma == TRADU.IdiomaIngles) { return en; }
    if (idioma == TRADU.IdiomaPortugues) { return pt; }
    if (idioma == TRADU.IdiomaChinoSimplificado) { return zh; }
    return es;
  }

  // ---------------------------------------------------------------- Buffs
  // El nombre visible se localiza; para encontrarlo despues se revisan las cuatro variantes.
  public static bool TieneBuff(Unidad unidad, string[] nombres)
  {
    if (unidad == null || nombres == null) { return false; }
    for (int i = 0; i < nombres.Length; i++)
    {
      if (!string.IsNullOrEmpty(nombres[i]) && unidad.TieneBuffNombre(nombres[i])) { return true; }
    }
    return false;
  }

  public static void RemoverBuff(Unidad unidad, string[] nombres)
  {
    if (unidad == null || nombres == null) { return; }
    for (int i = 0; i < nombres.Length; i++)
    {
      if (!string.IsNullOrEmpty(nombres[i])) { unidad.RemoverBuffNombre(nombres[i]); }
    }
  }

  public static int ContarBuff(Unidad unidad, string[] nombres)
  {
    if (unidad == null || nombres == null) { return 0; }
    int total = 0;
    foreach (Buff buff in unidad.GetComponents<Buff>())
    {
      if (buff == null || buff.RemocionAplicada) { continue; }
      for (int i = 0; i < nombres.Length; i++)
      {
        if (buff.buffNombre == nombres[i]) { total++; break; }
      }
    }
    return total;
  }

  // Aplica un buff siguiendo el patron del juego (AplicarBuff + ComponentCopier). Si no es acumulable y ya
  // existe, no hace nada: AplicarBuff ya lo ignora, pero ComponentCopier igual agregaria un componente vacio.
  public static Buff AplicarBuff(Unidad unidad, string[] nombres, bool esBuff, int duracion, bool acumulable, Action<Buff> configurar, Unidad origen = null, bool ocultarEnBarraVida = false)
  {
    if (unidad == null || nombres == null || nombres.Length == 0) { return null; }
    if (!acumulable && TieneBuff(unidad, nombres)) { return null; }

    Buff buff = new Buff();
    buff.buffNombre = NombreActual(nombres);
    buff.boolfDebufftBuff = esBuff;
    buff.DuracionBuffRondas = duracion;
    buff.esStackeable = acumulable;
    buff.ocultarEnBarraVida = ocultarEnBarraVida;
    configurar?.Invoke(buff);
    if (origen != null) { buff.AplicarBuff(unidad, origen); }
    else { buff.AplicarBuff(unidad); }
    return ComponentCopier.CopyComponent(buff, unidad.gameObject);
  }

  public static string NombreActual(string[] nombres)
  {
    if (nombres == null || nombres.Length < 4) { return nombres != null && nombres.Length > 0 ? nombres[0] : string.Empty; }
    return L(nombres[0], nombres[1], nombres[2], nombres[3]);
  }

  // Nombres de buffs/estados propios del Alabardero (es, en, pt, zh).
  public static readonly string[] BuffPosicionFirme = { "Posición Firme", "Firm Stance", "Posição Firme", "稳固架势" };
  public static readonly string[] BuffArmaPesada = { "Arma Pesada", "Heavy Weapon", "Arma Pesada", "沉重武器" };
  public static readonly string[] BuffZonaControl = { "Zona de Control", "Zone of Control", "Zona de Controle", "控制区域" };
  public static readonly string[] BuffDesestabilizado = { "Desestabilizado", "Unbalanced", "Desestabilizado", "失衡" };
  public static readonly string[] BuffDesafiado = { "Desafiado", "Challenged", "Desafiado", "受激" };
  public static readonly string[] BuffMolesto = { "Molesto", "Annoyed", "Irritado", "恼怒" };
  public static readonly string[] BuffDesafiando = { "Desafiando", "Challenging", "Desafiando", "挑衅中" };
  public static readonly string[] BuffDescolocado = { "Descolocado", "Out of Position", "Fora de Posição", "失位" };
  public static readonly string[] BuffCoordinado = { "Coordinado", "Coordinated", "Coordenado", "协同行动" };
  public static readonly string[] BuffPasoAlCostado = { "Paso al Costado", "Side Step", "Passo ao Lado", "侧步" };
  public static readonly string[] BuffPresuncion = { "Presunción", "Swagger", "Presunção", "自负" };

  // ---------------------------------------------------------------- Alcance de alabarda
  // Replica el alcance melee de Estocada (AumentarRangoMelee + aliado/obstaculo adelante) y le suma la columna
  // inmediatamente posterior del mismo frente. Columnas enemigas: posX 3 = primera, 2 = segunda, 1 = tercera.
  public struct AlcanceMelee
  {
    public int alcanceNormal;      // alcance que usa ObtenerCasillasRango sin alabarda
    public int columnaNormalPosX;  // posX (lado enemigo) de la columna normal; 0 si no alcanza ninguna
    public int columnaExtraPosX;   // posX de la columna extra de la alabarda; 0 si no hay
    public List<Casilla> casillas; // casillas resaltadas/objetivo

    public bool EsCasillaDeColumnaExtra(Casilla casilla)
    {
      return casilla != null && columnaExtraPosX > 0
        && casilla.posX == columnaExtraPosX && casillas?.Contains(casilla) == true;
    }
  }

  public static AlcanceMelee CalcularAlcance(Unidad usuario, bool usarAlcanceAlabarda)
  {
    AlcanceMelee resultado = new AlcanceMelee { casillas = new List<Casilla>() };
    Casilla origen = usuario != null ? usuario.CasillaPosicion : null;
    if (origen == null || origen.ladoOpuesto == null)
    {
      return resultado;
    }

    int rangoPlus = 0;
    if (origen.posX == 3)
    {
      rangoPlus = AumentarRangoMelee(usuario, origen);
    }
    if (TieneObstaculoOUnidadAdelante(origen) != 0)
    {
      rangoPlus++;
    }

    int alcance = 1 + rangoPlus;
    resultado.alcanceNormal = alcance;
    // ObtenerCasillasRango incluye posX > 6 - alcance - posXorigen. La mas profunda es la columna normal.
    int posXMinimo = 7 - alcance - origen.posX;
    if (posXMinimo > 3)
    {
      return resultado; // no alcanza ninguna columna (p. ej. retaguardia sin aliado adelante)
    }

    posXMinimo = Mathf.Max(1, posXMinimo);
    resultado.columnaNormalPosX = posXMinimo;
    int alcanceFinal = alcance;
    if (usarAlcanceAlabarda && posXMinimo > 1)
    {
      resultado.columnaExtraPosX = posXMinimo - 1;
      alcanceFinal = alcance + 1;
    }

    resultado.casillas = origen.ObtenerCasillasRango(alcanceFinal, 1);
    return resultado;
  }

  // Misma logica que Estocada.AumentarRangoMelee (incluye oscurecer las columnas salteadas).
  static int AumentarRangoMelee(Unidad usuario, Casilla origen)
  {
    int posYorigen = origen.posY;
    List<Casilla> columna1 = new List<Casilla>();
    List<Casilla> columna2 = new List<Casilla>();

    foreach (Transform child in origen.ladoOpuesto.transform)
    {
      Casilla cas = child.GetComponent<Casilla>();
      if (cas == null) { continue; }
      if (cas.posX == 3 && Math.Abs(cas.posY - posYorigen) < 2) { columna1.Add(cas); }
      if (cas.posX == 2 && Math.Abs(cas.posY - posYorigen) < 2) { columna2.Add(cas); }
    }

    foreach (Casilla cas in columna1)
    {
      if (cas.BloqueaAvanceMeleeDesdeFila(posYorigen, usuario)) { return 0; }
    }
    foreach (Casilla cas in columna1) { cas.ActivarCapaColorNegro(); }

    foreach (Casilla cas in columna2)
    {
      if (cas.BloqueaAvanceMeleeDesdeFila(posYorigen, usuario)) { return 1; }
    }
    foreach (Casilla cas in columna2) { cas.ActivarCapaColorNegro(); }

    return 2;
  }

  // Misma logica que Estocada.TieneObstaculooUnidadAdelanteDeSuLado.
  static int TieneObstaculoOUnidadAdelante(Casilla origen)
  {
    if (origen.posX != 2 || origen.ladoGO == null) { return 0; }

    Casilla casillaRevisar = null;
    foreach (Transform child in origen.ladoGO.transform)
    {
      Casilla cas = child.GetComponent<Casilla>();
      if (cas != null && cas.posY == origen.posY && cas.posX == origen.posX + 1) { casillaRevisar = cas; }
    }

    if (casillaRevisar == null || casillaRevisar.Presente == null) { return 0; }
    if (casillaRevisar.Presente.GetComponent<Unidad>() != null) { return 1; }
    Obstaculo obstaculo = casillaRevisar.Presente.GetComponent<Obstaculo>();
    if (obstaculo != null && obstaculo.bPermiteAtacarDetras) { return 2; }
    return 0;
  }

  // Resalta las casillas y carga las listas de objetivos posibles del BattleManager (patron de Estocada).
  public static void PrepararObjetivosMelee(Habilidad habilidad, AlcanceMelee alcance)
  {
    List<Unidad> unidades = new List<Unidad>();
    List<Obstaculo> obstaculos = new List<Obstaculo>();
    habilidad.lCasillasafectadas = new List<Casilla>(alcance.casillas);

    foreach (Casilla c in alcance.casillas)
    {
      c.ActivarCapaColorRojo();
      if (c.transform.GetChild(2).gameObject.activeInHierarchy)
      {
        c.DesactivarCapaColorRojo();
      }

      if (c.Presente == null) { continue; }
      Unidad u = c.Presente.GetComponent<Unidad>();
      if (u != null && !unidades.Contains(u)) { unidades.Add(u); }
      Obstaculo o = c.Presente.GetComponent<Obstaculo>();
      if (o != null && habilidad.bAfectaObstaculos && !obstaculos.Contains(o)) { obstaculos.Add(o); }
    }

    BattleManager.Instance.lUnidadesPosiblesHabilidadActiva.Clear();
    BattleManager.Instance.lUnidadesPosiblesHabilidadActiva = unidades;
    BattleManager.Instance.lObstaculosPosiblesHabilidadActiva.Clear();
    BattleManager.Instance.lObstaculosPosiblesHabilidadActiva = obstaculos;
  }

  // Ataques en linea: enemigo en la misma fila, en la otra columna del par alcanzable (normal + extra).
  public static Unidad ObtenerObjetivoEnLinea(Unidad usuario, Unidad objetivoPrincipal, AlcanceMelee alcance)
  {
    if (usuario == null || objetivoPrincipal == null || objetivoPrincipal.CasillaPosicion == null) { return null; }
    if (alcance.columnaNormalPosX <= 0 || alcance.columnaExtraPosX <= 0) { return null; }

    Casilla casPrincipal = objetivoPrincipal.CasillaPosicion;
    int otraColumna;
    if (casPrincipal.posX == alcance.columnaNormalPosX) { otraColumna = alcance.columnaExtraPosX; }
    else if (casPrincipal.posX == alcance.columnaExtraPosX) { otraColumna = alcance.columnaNormalPosX; }
    else { return null; }

    if (casPrincipal.ladoGO == null) { return null; }
    LadoManager lado = casPrincipal.ladoGO.GetComponent<LadoManager>();
    Casilla otra = lado != null ? lado.ObtenerCasillaPorIndex(otraColumna, casPrincipal.posY) : null;
    if (otra == null || otra.Presente == null || !alcance.casillas.Contains(otra)) { return null; }

    Unidad secundaria = otra.Presente.GetComponent<Unidad>();
    if (secundaria == null || secundaria == objetivoPrincipal || secundaria.HP_actual <= 0f) { return null; }
    if (secundaria.CasillaPosicion == null || secundaria.CasillaPosicion.lado == usuario.CasillaPosicion.lado) { return null; }
    if (secundaria.estado_Volando || secundaria.ObtenerEstaEscondido() > 0) { return null; }
    return secundaria;
  }

  public static int NivelPasiva<T>(Unidad unidad) where T : Habilidad
  {
    T hab = unidad != null ? unidad.GetComponent<T>() : null;
    return hab != null ? hab.NIVEL : 0;
  }

  public static void AplicarVFX(string recurso, GameObject objetivo)
  {
    if (objetivo == null) { return; }
    GameObject prefab = Resources.Load<GameObject>(recurso);
    if (prefab == null) { return; }
    GameObject vfx = UnityEngine.Object.Instantiate(prefab, objetivo.transform.position, Quaternion.identity);
    vfx.transform.parent = objetivo.transform;
    Canvas canvasObjeto = vfx.GetComponentInChildren<Canvas>();
    RenderOrderHelper.OrdenarCanvasEncima(canvasObjeto, vfx.transform.parent, 5);
  }

  public static Sprite CargarIcono(string nombre)
  {
    Sprite icono = Resources.Load<Sprite>("imHab/" + nombre);
    if (icono == null) { icono = Resources.Load<Sprite>("imHab/Alabardero_habilidad"); }
    if (icono == null) { icono = Resources.Load<Sprite>("imHab/Duelista_habilidad"); } // PROVISORIO hasta el arte del Alabardero
    return icono;
  }
}
