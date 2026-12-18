using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Elegir sin mover el cursor en ventanas de decision cuyos botones se crean en ejecucion (los eventos de campania,
// sus variantes de nodo de recursos y claro, y el campamento en el camino): la cruceta elige la opcion 1-4 (↑ → ↓ ←) y cada boton muestra a su izquierda el glifo que lo activa. La eleccion es un clic
// real del cursor sobre el boton (mismo sonido, mismo tutorial, mismas reglas que con el mouse); solo cuentan los
// botones visibles e interactuables. Mientras la ventana esta abierta, la cruceta no dispara sus atajos normales
// (no abre Mejoras, Sequitos, Descanso ni el Manual por detras del evento).
[DefaultExecutionOrder(-9000)]
public sealed class AtajosOpcionesMando : MonoBehaviour
{
  private static readonly GlifoMando[] GlifosCruceta =
  {
    GlifoMando.CrucetaArriba, GlifoMando.CrucetaDerecha, GlifoMando.CrucetaAbajo, GlifoMando.CrucetaIzquierda
  };

  private readonly List<Button> botones = new List<Button>();
  private readonly List<Button> encontrados = new List<Button>();
  private System.Type tipoDinamico;
  private readonly List<Button> visibles = new List<Button>(4);
  private readonly Dictionary<Button, InsigniaGlifoMando> insignias = new Dictionary<Button, InsigniaGlifoMando>();

  // Para otras pantallas que usan la cruceta por su cuenta (objetivos en combate): reserva las cuatro direcciones,
  // solas y con RB (ver EntradaMando.ReservarGlifo).
  public static void ReservarCruceta()
  {
    EntradaMando.ReservarGlifo(GlifoMando.CrucetaArriba);
    EntradaMando.ReservarGlifo(GlifoMando.CrucetaDerecha);
    EntradaMando.ReservarGlifo(GlifoMando.CrucetaAbajo);
    EntradaMando.ReservarGlifo(GlifoMando.CrucetaIzquierda);
    EntradaMando.ReservarGlifo(GlifoMando.HombroDerCrucetaArriba);
    EntradaMando.ReservarGlifo(GlifoMando.HombroDerCrucetaDerecha);
    EntradaMando.ReservarGlifo(GlifoMando.HombroDerCrucetaAbajo);
    EntradaMando.ReservarGlifo(GlifoMando.HombroDerCrucetaIzquierda);
  }

  // Solo ← y → (menu de Personajes, pestañas de la Bitacora: cambian de personaje o de pestaña; ↑ y ↓ siguen
  // abriendo Mejoras y Descanso).
  public static void ReservarCrucetaHorizontal()
  {
    EntradaMando.ReservarGlifo(GlifoMando.CrucetaIzquierda);
    EntradaMando.ReservarGlifo(GlifoMando.CrucetaDerecha);
  }

  // anfitrion: un objeto que solo esta activo mientras la ventana esta abierta (el panel que contiene los botones).
  public static AtajosOpcionesMando Configurar(GameObject anfitrion, IList<Button> botones)
  {
    if (anfitrion == null || botones == null || botones.Count == 0) { return null; }

    AtajosOpcionesMando atajos = anfitrion.GetComponent<AtajosOpcionesMando>();
    if (atajos == null) { atajos = anfitrion.AddComponent<AtajosOpcionesMando>(); }

    atajos.tipoDinamico = null;
    atajos.botones.Clear();
    for (int i = 0; i < botones.Count; i++)
    {
      if (botones[i] != null && !atajos.botones.Contains(botones[i])) { atajos.botones.Add(botones[i]); }
    }

    return atajos;
  }

  // Ventanas que crean sus botones en ejecucion: cada frame se toman los botones activos de ese tipo bajo el anfitrion.
  public static AtajosOpcionesMando ConfigurarDinamico(GameObject anfitrion, System.Type tipoBoton)
  {
    if (anfitrion == null || tipoBoton == null || !typeof(Button).IsAssignableFrom(tipoBoton)) { return null; }

    // Si una ventana que la contiene ya busca esos botones, no hace falta otra (los elegiria dos veces).
    Transform padre = anfitrion.transform.parent;
    foreach (AtajosOpcionesMando contenedor in padre != null ? padre.GetComponentsInParent<AtajosOpcionesMando>(true) : new AtajosOpcionesMando[0])
    {
      if (contenedor.tipoDinamico == tipoBoton) { return contenedor; }
    }

    AtajosOpcionesMando atajos = anfitrion.GetComponent<AtajosOpcionesMando>();
    if (atajos == null) { atajos = anfitrion.AddComponent<AtajosOpcionesMando>(); }
    atajos.botones.Clear();
    atajos.tipoDinamico = tipoBoton;
    return atajos;
  }

  private void Update()
  {
    if (!EntradaMando.HayMando) { return; }

    ObtenerVisibles();
    if (visibles.Count == 0) { return; }

    ReservarCruceta();
    ActualizarInsignias();

    // Con otra ventana encima (Opciones, escribir texto) no se elige nada aca.
    if (OpcionesCargarPlayerPrefsUI.HayAbierta || EntradaTextoUI.BloquearAtajos || EntradaMando.ClicProgramado) { return; }

    for (int i = 0; i < visibles.Count && i < GlifosCruceta.Length; i++)
    {
      if (!EntradaMando.CrucetaDown(i)) { continue; }

      EntradaMando.ProgramarClic(CentroEnPantalla(visibles[i]));
      break;
    }
  }

  // Botones visibles y usables, en el orden en que se leen (de arriba hacia abajo, de izquierda a derecha).
  private void ObtenerVisibles()
  {
    visibles.Clear();
    if (tipoDinamico != null)
    {
      GetComponentsInChildren(false, encontrados);
      for (int i = 0; i < encontrados.Count; i++)
      {
        Button boton = encontrados[i];
        if (tipoDinamico.IsInstanceOfType(boton) && !botones.Contains(boton)) { botones.Add(boton); }
      }

      encontrados.Clear();
      botones.RemoveAll(b => b == null);
    }

    for (int i = 0; i < botones.Count; i++)
    {
      Button boton = botones[i];
      if (boton != null && boton.gameObject.activeInHierarchy && boton.IsInteractable())
      {
        visibles.Add(boton);
      }
    }

    if (visibles.Count > 1)
    {
      visibles.Sort((a, b) =>
      {
        Vector2 pa = CentroEnPantalla(a);
        Vector2 pb = CentroEnPantalla(b);
        if (Mathf.Abs(pa.y - pb.y) > 4f) { return pb.y.CompareTo(pa.y); }
        return pa.x.CompareTo(pb.x);
      });
    }
  }

  private void ActualizarInsignias()
  {
    for (int i = 0; i < botones.Count; i++)
    {
      Button boton = botones[i];
      if (boton == null) { continue; }

      int orden = visibles.IndexOf(boton);
      GlifoMando glifo = orden >= 0 && orden < GlifosCruceta.Length ? GlifosCruceta[orden] : GlifoMando.Ninguno;

      if (!insignias.TryGetValue(boton, out InsigniaGlifoMando insignia) || insignia == null)
      {
        if (glifo == GlifoMando.Ninguno) { continue; }
        // A la izquierda del boton, centrada en alto, sin tapar el texto.
        insignia = InsigniaGlifoMando.Asegurar(boton.gameObject, glifo, new Vector2(0f, 0.5f));
        insignias[boton] = insignia;
      }

      if (insignia != null) { insignia.Glifo = glifo; }
    }
  }

  private static Vector2 CentroEnPantalla(Button boton)
  {
    RectTransform rect = (RectTransform)boton.transform;
    Canvas canvas = boton.GetComponentInParent<Canvas>();
    Camera camara = null;
    if (canvas != null)
    {
      Canvas raiz = canvas.rootCanvas;
      if (raiz.renderMode != RenderMode.ScreenSpaceOverlay)
      {
        camara = raiz.worldCamera != null ? raiz.worldCamera : Camera.main;
      }
    }

    return RectTransformUtility.WorldToScreenPoint(camara, rect.TransformPoint(rect.rect.center));
  }
}
