#if UNITY_EDITOR || ESTUDIO_BATALLA
using System;
using System.Collections.Generic;
using UnityEngine;

namespace EstudioBatalla
{
  /// <summary>Pausa y cámara lenta encima de la velocidad que pide el juego (modo rápido incluido).</summary>
  public class EstudioTiempo : MonoBehaviour
  {
    public static EstudioTiempo Instancia { get; private set; }

    public float Factor { get; private set; } = 1f;
    public bool Pausado { get; private set; }

    float escalaJuego = 1f;
    float ultimaAplicada = -1f;

    void Awake()
    {
      Instancia = this;
    }

    public void Fijar(float factor)
    {
      Factor = Mathf.Clamp(factor <= 0f ? 1f : factor, 0.05f, 4f);
    }

    public void AlternarPausa()
    {
      Pausado = !Pausado;
    }

    public void Restablecer()
    {
      Factor = 1f;
      Pausado = false;
      ultimaAplicada = -1f;
      escalaJuego = 1f;
      Time.timeScale = 1f;
    }

    void LateUpdate()
    {
      if (!Mathf.Approximately(Time.timeScale, ultimaAplicada))
      {
        // El juego cambió la escala por su cuenta: esa pasa a ser la base.
        escalaJuego = Time.timeScale <= 0f ? 1f : Time.timeScale;
      }

      if (Mathf.Approximately(Factor, 1f) && !Pausado)
      {
        ultimaAplicada = Time.timeScale;
        return;
      }

      ultimaAplicada = Pausado ? 0f : escalaJuego * Factor;
      Time.timeScale = ultimaAplicada;
    }
  }

  /// <summary>Oculta la interfaz para grabar: 0 todo, 1 sin paneles (deja barras y números), 2 nada.</summary>
  public class EstudioHud : MonoBehaviour
  {
    public static EstudioHud Instancia { get; private set; }

    public int Modo { get; private set; }

    /// <summary>
    /// En "sin paneles", si devuelve una rama de la UI (p. ej. el panel de eventos de campaña), su lienzo no se apaga:
    /// se vuelve transparente todo lo demás de ese lienzo y la rama queda visible.
    /// </summary>
    public static Func<Transform> RamaConservadaEnModo1;

    struct GrupoOculto
    {
      public CanvasGroup grupo;
      public float alfa;
      public bool rayos;
      public bool agregado;
    }

    readonly List<GrupoOculto> gruposOcultos = new List<GrupoOculto>();
    readonly HashSet<GameObject> ocultosPorGrupo = new HashSet<GameObject>();
    readonly List<KeyValuePair<Transform, Transform>> ramasConservadas = new List<KeyValuePair<Transform, Transform>>();

    readonly List<Canvas> canvasOcultos = new List<Canvas>();
    readonly List<GameObject> barrasOcultas = new List<GameObject>();

    void Awake()
    {
      Instancia = this;
    }

    public void Aplicar(int modo)
    {
      Restaurar();
      Modo = Mathf.Clamp(modo, 0, 2);
      if (Modo == 0)
      {
        return;
      }

      foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
      {
        if (c == null || !c.isRootCanvas || !c.enabled || c.renderMode == RenderMode.WorldSpace)
        {
          continue;
        }

        if (c.GetComponentInChildren<Unidad>(true) != null || c.GetComponentInChildren<Casilla>(true) != null)
        {
          continue; // ahí viven las unidades y el tablero
        }

        Transform rama = Modo == 1 && RamaConservadaEnModo1 != null ? RamaConservadaEnModo1() : null;
        if (rama != null && rama.IsChildOf(c.transform))
        {
          ramasConservadas.Add(new KeyValuePair<Transform, Transform>(rama, c.transform));
          OcultarAlrededor(rama, c.transform);
          continue;
        }

        string n = c.gameObject.name;
        if (n.Contains("Flot") || n.Contains("Fader") || n.Contains("[Estudio"))
        {
          continue;
        }

        c.enabled = false;
        canvasOcultos.Add(c);
      }

      if (Modo == 2)
      {
        foreach (UnidadCanvas uc in FindObjectsByType<UnidadCanvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
          if (uc != null && uc.barraVida != null && uc.barraVida.gameObject.activeSelf)
          {
            uc.barraVida.gameObject.SetActive(false);
            barrasOcultas.Add(uc.barraVida.gameObject);
          }
        }
      }
    }

    void OcultarAlrededor(Transform rama, Transform raiz)
    {
      for (Transform t = rama; t != null && t != raiz; t = t.parent)
      {
        Transform padre = t.parent;
        if (padre == null)
        {
          break;
        }

        foreach (Transform hermano in padre)
        {
          if (hermano == t || !hermano.gameObject.activeSelf || ocultosPorGrupo.Contains(hermano.gameObject)
            || hermano.GetComponentInChildren<Unidad>(true) != null)
          {
            continue;
          }

          ocultosPorGrupo.Add(hermano.gameObject);

          CanvasGroup g = hermano.GetComponent<CanvasGroup>();
          bool agregado = g == null;
          if (agregado)
          {
            g = hermano.gameObject.AddComponent<CanvasGroup>();
          }

          gruposOcultos.Add(new GrupoOculto { grupo = g, alfa = g.alpha, rayos = g.blocksRaycasts, agregado = agregado });
          g.alpha = 0f;
          g.blocksRaycasts = false;
        }
      }
    }

    public void Restaurar()
    {
      foreach (GrupoOculto o in gruposOcultos)
      {
        if (o.grupo == null)
        {
          continue;
        }

        if (o.agregado)
        {
          Destroy(o.grupo);
        }
        else
        {
          o.grupo.alpha = o.alfa;
          o.grupo.blocksRaycasts = o.rayos;
        }
      }

      gruposOcultos.Clear();
      ocultosPorGrupo.Clear();
      ramasConservadas.Clear();
      foreach (Canvas c in canvasOcultos)
      {
        if (c != null)
        {
          c.enabled = true;
        }
      }

      foreach (GameObject g in barrasOcultas)
      {
        if (g != null)
        {
          g.SetActive(true);
        }
      }

      canvasOcultos.Clear();
      barrasOcultas.Clear();
      Modo = 0;
    }

    void LateUpdate()
    {
      if (Modo == 0)
      {
        return;
      }

      // Hay paneles que el juego vuelve a prender: se insiste mientras dure el modo.
      foreach (Canvas c in canvasOcultos)
      {
        if (c != null && c.enabled)
        {
          c.enabled = false;
        }
      }

      foreach (GrupoOculto o in gruposOcultos)
      {
        if (o.grupo != null && o.grupo.alpha > 0f)
        {
          o.grupo.alpha = 0f;
        }
      }

      // Lo que el juego crea después (textos flotantes del viaje, avisos) también se oculta.
      if (ramasConservadas.Count > 0)
      {
        foreach (KeyValuePair<Transform, Transform> par in ramasConservadas)
        {
          if (par.Key != null && par.Value != null)
          {
            OcultarAlrededor(par.Key, par.Value);
          }
        }
      }
    }
  }

  /// <summary>
  /// Zoom, desplazamiento y seguimiento de la acción. Se aplica solo mientras la cámara dibuja,
  /// así la lógica de cámara del juego nunca ve el cambio.
  /// </summary>
  public class EstudioCamara : MonoBehaviour
  {
    public static EstudioCamara Instancia { get; private set; }

    public float Zoom = 1f;          // >1 acerca
    public Vector2 Desplazamiento;   // en unidades de mundo, ejes de la cámara
    public bool SeguirAccion;
    public float FuerzaSeguimiento = 0.35f;

    Camera camaraAplicada;
    Vector3 posicionOriginal;
    float fovOriginal;
    bool aplicado;
    Vector3 seguimientoSuave;

    public bool EnUso => !Mathf.Approximately(Zoom, 1f) || Desplazamiento.sqrMagnitude > 0.0001f || SeguirAccion;

    void Awake()
    {
      Instancia = this;
      Camera.onPreCull += AntesDeDibujar;
      Camera.onPostRender += DespuesDeDibujar;
    }

    void OnDestroy()
    {
      Camera.onPreCull -= AntesDeDibujar;
      Camera.onPostRender -= DespuesDeDibujar;
    }

    public void Restablecer()
    {
      Zoom = 1f;
      Desplazamiento = Vector2.zero;
      SeguirAccion = false;
      seguimientoSuave = Vector3.zero;
    }

    void Update()
    {
      if (!SeguirAccion)
      {
        seguimientoSuave = Vector3.Lerp(seguimientoSuave, Vector3.zero, Time.unscaledDeltaTime * 3f);
        return;
      }

      Camera cam = EstudioMarcadores.CamaraBatalla();
      BattleManager bm = BattleManager.Instance;
      Vector3 objetivo;
      if (bm != null && bm.isActiveAndEnabled && bm.unidadActiva != null)
      {
        objetivo = bm.unidadActiva.transform.position;
      }
      else if (EstudioMarcadores.FocoCampania != null)
      {
        objetivo = EstudioMarcadores.FocoCampania.position; // en campaña se sigue a la caravana
      }
      else
      {
        return;
      }

      if (cam == null)
      {
        return;
      }

      Vector3 centro = cam.transform.position + cam.transform.forward * Vector3.Distance(cam.transform.position, objetivo);
      Vector3 delta = (objetivo - centro) * FuerzaSeguimiento;
      Vector3 local = cam.transform.InverseTransformVector(delta);
      local.z = 0f;
      seguimientoSuave = Vector3.Lerp(seguimientoSuave, local, Time.unscaledDeltaTime * 2.5f);
    }

    void AntesDeDibujar(Camera cam)
    {
      if (aplicado || !EnUso && seguimientoSuave.sqrMagnitude < 0.0001f)
      {
        return;
      }

      if (cam != EstudioMarcadores.CamaraBatalla())
      {
        return;
      }

      camaraAplicada = cam;
      posicionOriginal = cam.transform.position;
      fovOriginal = cam.fieldOfView;
      Vector3 local = new Vector3(Desplazamiento.x, Desplazamiento.y, 0f) + seguimientoSuave;
      cam.transform.position = posicionOriginal + cam.transform.TransformVector(local);
      cam.fieldOfView = Mathf.Clamp(fovOriginal / Mathf.Max(0.2f, Zoom), 5f, 120f);
      aplicado = true;
    }

    void DespuesDeDibujar(Camera cam)
    {
      if (!aplicado || cam != camaraAplicada)
      {
        return;
      }

      cam.transform.position = posicionOriginal;
      cam.fieldOfView = fovOriginal;
      aplicado = false;
    }
  }

  /// <summary>
  /// Mientras el puntero está sobre un panel del Estudio, el campo de batalla no recibe clics.
  /// Usa el mismo bloqueo que la ventana de Opciones del juego.
  /// </summary>
  public static class EstudioBloqueoEntrada
  {
    static bool bloqueado;

    public static bool Bloqueado => bloqueado;

    public static void Fijar(bool bloquear)
    {
      if (bloquear == bloqueado)
      {
        return;
      }

      int actual = LeerContador();
      EscribirContador(Mathf.Max(0, actual + (bloquear ? 1 : -1)));
      bloqueado = bloquear;
    }

    static int LeerContador()
    {
      var f = typeof(OpcionesCargarPlayerPrefsUI).GetField("opcionesAbiertas", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
      return f != null ? (int)f.GetValue(null) : 0;
    }

    static void EscribirContador(int v)
    {
      var f = typeof(OpcionesCargarPlayerPrefsUI).GetField("opcionesAbiertas", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
      f?.SetValue(null, v);
    }
  }
}
#endif
