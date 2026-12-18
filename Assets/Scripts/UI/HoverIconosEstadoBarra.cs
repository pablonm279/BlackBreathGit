using System.Collections.Generic;
using UnityEngine;

// Hover de los iconos de estado que van sobre la barra de vida de las unidades.
// Una sola vez por cuadro, y despues de todo lo demas (BattleManager, UnidadCanvas, refresco de
// iconos), mira la posicion en pantalla de cada icono y decide cual esta bajo el puntero:
// si el puntero esta sobre un icono se muestra su tooltip; si sale, se oculta.
// Antes cada icono se postulaba en su Update y se resolvia en su LateUpdate, mezclado en un orden
// indefinido con otros sistemas que activan, mueven o recrean los iconos en ese mismo cuadro.
[DefaultExecutionOrder(32000)]
internal sealed class HoverIconosEstadoBarra : MonoBehaviour
{
  // Si el puntero ya no esta dentro de ningun icono, el icono activo conserva el hover mientras el
  // puntero siga a estos pixeles de su zona: evita que el tooltip parpadee justo en el borde.
  private const float HisteresisPixeles = 4f;

  private static readonly List<UIEstadoCuadro> iconos = new List<UIEstadoCuadro>();
  private static HoverIconosEstadoBarra instancia;
  private UIEstadoCuadro actual;

  internal static void Registrar(UIEstadoCuadro icono)
  {
    if (icono == null || iconos.Contains(icono)) { return; }

    iconos.Add(icono);
    if (instancia == null && Application.isPlaying)
    {
      var objeto = new GameObject("Hover iconos de estado");
      DontDestroyOnLoad(objeto);
      instancia = objeto.AddComponent<HoverIconosEstadoBarra>();
    }
  }

  internal static void Quitar(UIEstadoCuadro icono)
  {
    iconos.Remove(icono);
  }

  private void OnDestroy()
  {
    if (instancia == this) { instancia = null; }
  }

  private void LateUpdate()
  {
    Vector2 puntero = EntradaPuntero.Posicion;
    UIEstadoCuadro elegido = null;
    float distanciaElegido = float.MaxValue;
    bool actualCerca = false;

    for (int i = iconos.Count - 1; i >= 0; i--)
    {
      UIEstadoCuadro icono = iconos[i];
      if (icono == null)
      {
        iconos.RemoveAt(i);
        continue;
      }

      if (!icono.ParticipaEnHoverBarra) { continue; }
      if (!icono.RectHoverPantalla(icono.CamaraHoverPropia, out Rect zona, out Vector2 centro)) { continue; }

      if (icono == actual)
      {
        Rect ampliada = Rect.MinMaxRect(zona.xMin - HisteresisPixeles, zona.yMin - HisteresisPixeles,
          zona.xMax + HisteresisPixeles, zona.yMax + HisteresisPixeles);
        actualCerca = ampliada.Contains(puntero);
      }

      if (!zona.Contains(puntero)) { continue; }

      float distancia = (puntero - centro).sqrMagnitude;
      if (distancia < distanciaElegido)
      {
        distanciaElegido = distancia;
        elegido = icono;
      }
    }

    if (elegido == null && actualCerca)
    {
      elegido = actual;
    }

    if (elegido != actual)
    {
      UIEstadoCuadro anterior = actual;
      actual = elegido;
      if (anterior != null) { anterior.SalirHoverBarra(); }
      if (elegido != null) { elegido.EntrarHoverBarra(); }
      return;
    }

    if (actual != null)
    {
      actual.MantenerHoverBarra();
    }
  }
}
