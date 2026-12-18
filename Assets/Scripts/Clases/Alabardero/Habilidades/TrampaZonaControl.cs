using System.Collections.Generic;
using UnityEngine;

// Marca de Zona de control sobre una casilla enemiga (patron de VigilanciaTrampa).
// No es persistente: solo reacciona cuando un enemigo ENTRA a la casilla durante su propio turno.
public class TrampaZonaControl : Trampa
{
  ClaseAlabardero alabardero;
  float retardoAparicionVisual;

  static readonly List<TrampaZonaControl> activas = new List<TrampaZonaControl>();

  public void InicializarCreador(ClaseAlabardero creador, float retardoVisual = 0f)
  {
    alabardero = creador;
    retardoAparicionVisual = retardoVisual;
    AsignarCreador(creador);
    nombre = "Zona de control";
    intDificultadVer = 0;
    intUsos = 999;          // la limita la regla "una reaccion por enemigo", no los usos
    intDuracionTurnos = 1;  // BattleManager.ReducirDuracionTrampasDeUnidad la retira al inicio del turno del creador
    esPersistente = false;
    esTrampaFavorable = false;
    if (!activas.Contains(this)) { activas.Add(this); }
    CrearMarcaVisual();
  }

  void OnDestroy()
  {
    activas.Remove(this);
    if (GOvfx != null) { Destroy(GOvfx); }
  }

  public static void DestruirTrampasDe(Unidad creador)
  {
    for (int i = activas.Count - 1; i >= 0; i--)
    {
      TrampaZonaControl t = activas[i];
      if (t == null) { activas.RemoveAt(i); continue; }
      if (t.unidadCreadora == creador)
      {
        activas.RemoveAt(i);
        t.DestruirTrampa();
      }
    }
  }

  public override string ObtenerTextoHover()
  {
    return AlabarderoComun.L("Zona de control del Alabardero", "Halberdier's Zone of Control", "Zona de controle do Alabardeiro", "戟兵的控制区域");
  }

  public override void AplicarEfectosTrampa(Unidad unidad)
  {
    if (alabardero == null || alabardero.HP_actual <= 0f || !alabardero.ZonaControlActiva)
    {
      if (alabardero == null || alabardero.HP_actual <= 0f) { DestruirTrampasDe(unidadCreadora); }
      return;
    }

    BattleManager bm = BattleManager.Instance;
    if (unidad == null || bm == null || bm.unidadActiva != unidad) { return; } // solo al entrar durante su propio turno
    if (unidad.CasillaPosicion == null || alabardero.CasillaPosicion == null) { return; }
    if (unidad.CasillaPosicion.lado == alabardero.CasillaPosicion.lado) { return; } // solo enemigos
    if (!alabardero.PuedeReaccionarZonaContra(unidad)) { return; }

    HabilidadAtaqueAlabarda ataqueBasico = alabardero.GetComponent<AtaqueAlabarda>();
    if (ataqueBasico == null) { return; } // sin alabarda equipada no hay ataque basico de alabarda

    ZonaDeControl zona = alabardero.GetComponent<ZonaDeControl>();
    int penAtaque = zona != null ? zona.PenalizadorAtaqueReaccion : 1;
    int penDanio = zona != null ? zona.PenalizadorDanioReaccion : 20;
    bool persisteAlFallar = zona != null && zona.PersisteAlFallar;

    alabardero.RegistrarReaccionZona(unidad, true);
    int resultado;
    try
    {
      alabardero.ReproducirAnimacionAtaque(true);
      SecuenciaAlabardero.Motor(alabardero)?.AccionAlabardero(SecuenciaAlabardero.Clip.Interceptar);
      AlabarderoVfx.ReaccionZona(alabardero, unidad);
      resultado = ataqueBasico.EjecutarReaccionOportunidad(unidad, penAtaque, penDanio);
    }
    finally
    {
      alabardero.RegistrarReaccionZona(unidad, false);
    }

    string nombreUnidad = TRADU.i != null ? TRADU.i.Traducir(alabardero.uNombre) : alabardero.uNombre;
    bm.EscribirLog(nombreUnidad + " " + AlabarderoComun.L("reacciona con Zona de control.", "reacts with Zone of Control.", "reage com Zona de controle.", "以控制区域作出反应。"));

    if (resultado >= 1)
    {
      // Impacto: el enemigo termina su turno (la IA corta su turno con 0 AP).
      unidad.EstablecerAPActualA(0);
      return;
    }

    if (!persisteAlFallar)
    {
      alabardero.CancelarZonaControl(true);
    }
  }

  // ------------------------------------------------------------------ Visual (PROVISORIO)
  // Busca primero una marca propia en Resources/Alabardero/MarcaZonaControl. Si no existe, reutiliza la marca de
  // Vigilancia del Explorador teñida de dorado, solo como referencia tecnica hasta tener el arte propio.
  void CrearMarcaVisual()
  {
    Casilla casilla = GetComponent<Casilla>();
    GameObject prefabPropio = Resources.Load<GameObject>("Alabardero/MarcaZonaControl");
    bool esProvisoria = prefabPropio == null;
    prefabModelo = prefabPropio != null ? prefabPropio : (scBattleManager != null && scBattleManager.contenedorPrefabs != null ? scBattleManager.contenedorPrefabs.TrampaVigilancia : null);
    if (prefabModelo == null) { return; }

    GOvfx = Instantiate(prefabModelo, transform.position, transform.rotation);
    Vector3 pos = GOvfx.transform.position;
    pos.y += 0.015f;
    GOvfx.transform.position = pos;

    Canvas canvas = GOvfx.GetComponentInChildren<Canvas>();
    if (canvas != null && casilla != null)
    {
      canvas.overrideSorting = true;
      canvas.sortingOrder = 60 - Mathf.RoundToInt(10 * casilla.posY) - 2;
    }

    if (esProvisoria)
    {
      VigilanciaVFX.AplicarMarca(GOvfx, casilla, retardoAparicionVisual);
      Color dorado = new Color(1f, 0.78f, 0.32f, 1f);
      foreach (UnityEngine.UI.Graphic g in GOvfx.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
      {
        g.color = new Color(dorado.r, dorado.g, dorado.b, g.color.a);
      }
      foreach (SpriteRenderer sr in GOvfx.GetComponentsInChildren<SpriteRenderer>(true))
      {
        sr.color = new Color(dorado.r, dorado.g, dorado.b, sr.color.a);
      }
    }
  }
}
