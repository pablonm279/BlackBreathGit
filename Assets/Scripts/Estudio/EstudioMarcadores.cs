#if UNITY_EDITOR || ESTUDIO_BATALLA
using System;
using System.Collections.Generic;
using UnityEngine;

namespace EstudioBatalla
{
  [Serializable]
  public class Marcador
  {
    public float t;            // segundos desde el inicio de la grabación
    public string tipo;        // turno, habilidad, impacto, critico, muerte, ronda, victoria, derrota, spawn, manual, dado_forzado
    public string actor = "";
    public string objetivo = "";
    public string detalle = "";
    public bool actorEsHeroe;
    public float x = 0.5f;     // posición en pantalla del objetivo/actor (0..1, origen abajo a la izquierda)
    public float y = 0.5f;
    public int peso;           // relevancia para el editor automático
  }

  [Serializable]
  public class MuestraFoco
  {
    public float t;
    public float x;
    public float y;
  }

  [Serializable]
  public class RegistroMarcadores
  {
    public string escena = "";
    public string video = "";
    public int ancho;
    public int alto;
    public int fps;
    public float duracion;
    public bool volteadoVertical;
    public List<Marcador> marcadores = new List<Marcador>();
    public List<MuestraFoco> foco = new List<MuestraFoco>();
  }

  /// <summary>Anota lo que pasa en la batalla con su segundo exacto, para cortar los videos sin mirarlos enteros.</summary>
  public static class EstudioMarcadores
  {
    static readonly List<Marcador> marcadores = new List<Marcador>();
    static readonly List<MuestraFoco> foco = new List<MuestraFoco>();
    static Unidad ultimoObjetivoImportante;
    static float tiempoUltimoImportante = -10f;

    /// <summary>En las situaciones de campaña el foco del video es la caravana.</summary>
    public static Transform FocoCampania;

    public static IReadOnlyList<Marcador> Lista => marcadores;
    public static IReadOnlyList<MuestraFoco> Foco => foco;
    public static event Action<Marcador> AlRegistrar;

    public static float Tiempo => EstudioGrabador.Instancia != null && EstudioGrabador.Instancia.Grabando
      ? EstudioGrabador.Instancia.SegundosGrabados
      : Time.realtimeSinceStartup;

    public static void Reiniciar()
    {
      marcadores.Clear();
      foco.Clear();
      ultimoObjetivoImportante = null;
      tiempoUltimoImportante = -10f;
    }

    public static Marcador Registrar(string tipo, Unidad actor, Unidad objetivo, string detalle = "", int peso = 0)
    {
      Unidad referencia = objetivo != null ? objetivo : actor;
      Vector2 p = PosicionPantalla(referencia);
      Marcador m = new Marcador
      {
        t = Tiempo,
        tipo = tipo,
        actor = Nombre(actor),
        objetivo = Nombre(objetivo),
        detalle = detalle ?? "",
        actorEsHeroe = actor != null && EstudioDados.EsHeroe(actor),
        x = p.x,
        y = p.y,
        peso = peso
      };
      marcadores.Add(m);
      AlRegistrar?.Invoke(m);
      return m;
    }

    /// <summary>Marcador sin unidades (campaña): la posición es la de un punto del mundo.</summary>
    public static Marcador RegistrarEnMundo(string tipo, Vector3? punto, string detalle = "", int peso = 0)
    {
      Vector2 p = punto.HasValue ? PosicionPantalla(punto.Value) : new Vector2(0.5f, 0.5f);
      Marcador m = new Marcador { t = Tiempo, tipo = tipo, detalle = detalle ?? "", x = p.x, y = p.y, peso = peso };
      marcadores.Add(m);
      AlRegistrar?.Invoke(m);
      return m;
    }

    public static void RegistrarImpacto(Unidad causante, Unidad objetivo, bool critico, bool muerte)
    {
      if (!critico && !muerte)
      {
        return;
      }

      ultimoObjetivoImportante = objetivo;
      tiempoUltimoImportante = Time.realtimeSinceStartup;
      if (critico)
      {
        Registrar("critico", causante, objetivo, "", 2);
      }

      if (muerte)
      {
        Registrar("muerte", causante, objetivo, "", 3);
      }
    }

    public static void RegistrarHabilidad(Habilidad habilidad)
    {
      if (habilidad == null)
      {
        return;
      }

      BattleManager bm = BattleManager.Instance;
      Unidad objetivo = bm != null && bm.casillaClickHabilidad != null && bm.casillaClickHabilidad.Presente != null
        ? bm.casillaClickHabilidad.Presente.GetComponent<Unidad>()
        : null;
      Registrar("habilidad", habilidad.scEstaUnidad, objetivo, habilidad.nombre, 1);
    }

    /// <summary>Se llama desde el grabador unas diez veces por segundo.</summary>
    public static void MuestrearFoco()
    {
      Unidad interes = null;
      if (ultimoObjetivoImportante != null && Time.realtimeSinceStartup - tiempoUltimoImportante < 1.6f)
      {
        interes = ultimoObjetivoImportante;
      }
      else if (BattleManager.Instance != null)
      {
        interes = BattleManager.Instance.unidadActiva;
      }

      Vector2 p;
      if (interes == null && FocoCampania != null && !EstudioCampania.EnBatalla)
      {
        // En campaña se sigue a la caravana; con un evento abierto, el centro (ahí está el panel).
        p = EstudioCampania.EventoAbierto(CampaignManager.Instance) ? new Vector2(0.5f, 0.5f) : PosicionPantalla(FocoCampania.position);
      }
      else
      {
        p = PosicionPantalla(interes);
      }

      foco.Add(new MuestraFoco { t = Tiempo, x = p.x, y = p.y });
    }

    public static Vector2 PosicionPantalla(Unidad unidad)
    {
      Camera cam = CamaraBatalla();
      if (unidad == null || cam == null)
      {
        return new Vector2(0.5f, 0.5f);
      }

      Vector3 vp = cam.WorldToViewportPoint(unidad.transform.position + Vector3.up * 1.2f);
      if (vp.z < 0f)
      {
        return new Vector2(0.5f, 0.5f);
      }

      return new Vector2(Mathf.Clamp01(vp.x), Mathf.Clamp01(vp.y));
    }

    public static Vector2 PosicionPantalla(Vector3 mundo)
    {
      Camera cam = CamaraBatalla();
      if (cam == null)
      {
        return new Vector2(0.5f, 0.5f);
      }

      Vector3 vp = cam.WorldToViewportPoint(mundo);
      return vp.z < 0f ? new Vector2(0.5f, 0.5f) : new Vector2(Mathf.Clamp01(vp.x), Mathf.Clamp01(vp.y));
    }

    public static Camera CamaraBatalla()
    {
      Camera cam = Camera.main;
      if (cam != null && cam.isActiveAndEnabled)
      {
        return cam;
      }

      foreach (Camera c in Camera.allCameras)
      {
        if (c != null && c.isActiveAndEnabled && c.targetTexture == null)
        {
          return c;
        }
      }

      return null;
    }

    public static string Nombre(Unidad u)
    {
      if (u == null)
      {
        return "";
      }

      string n = string.IsNullOrEmpty(u.uNombre) ? u.gameObject.name : u.uNombre;
      return TRADU.i != null ? TRADU.i.Traducir(n) : n;
    }

    public static RegistroMarcadores Exportar()
    {
      RegistroMarcadores r = new RegistroMarcadores();
      r.marcadores.AddRange(marcadores);
      r.foco.AddRange(foco);
      return r;
    }
  }
}
#endif
