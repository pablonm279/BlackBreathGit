using UnityEngine;

// Punto unico de lectura del puntero para el juego: reemplaza a Input.mousePosition / GetMouseButton* /
// mouseScrollDelta. Con mouse devuelve exactamente lo mismo que Input; en modo mando devuelve el cursor
// virtual y los botones A (izquierdo) y X (derecho). Los botones reales del mouse siempre cuentan.
public static class EntradaPuntero
{
#if UNITY_EDITOR
  private static Vector3? puntoEnsayo;
  private static int botonEnsayo = -1;
  public static void PulsarEnEnsayo(Vector3 punto, int boton, System.Action accion)
  {
    if (!Application.isPlaying || string.IsNullOrEmpty(SaveGameService.DirectorioEnsayo))
      throw new System.InvalidOperationException("Se requiere Play aislado");
    puntoEnsayo = punto;
    botonEnsayo = boton;
    try { accion(); }
    finally { puntoEnsayo = null; botonEnsayo = -1; }
  }
#endif

  public static Vector3 Posicion
  {
    get
    {
#if UNITY_EDITOR
      if (puntoEnsayo.HasValue) return puntoEnsayo.Value;
#endif
      if (EntradaMando.ModoMandoActivo)
      {
        Vector2 cursor = EntradaMando.PosicionCursor;
        return new Vector3(cursor.x, cursor.y, 0f);
      }

      return Input.mousePosition;
    }
  }

  public static bool GetMouseButton(int boton)
  {
    return Input.GetMouseButton(boton) || EntradaMando.BotonVirtualHeld(boton);
  }

  public static bool GetMouseButtonDown(int boton)
  {
#if UNITY_EDITOR
    if (puntoEnsayo.HasValue) return boton == botonEnsayo;
#endif
    return Input.GetMouseButtonDown(boton) || EntradaMando.BotonVirtualDown(boton);
  }

  public static bool GetMouseButtonUp(int boton)
  {
    return Input.GetMouseButtonUp(boton) || EntradaMando.BotonVirtualUp(boton);
  }

  public static Vector2 Scroll
  {
    get
    {
      Vector2 rueda = Input.mouseScrollDelta;
      float virtualY = EntradaMando.ScrollVirtual;
      if (virtualY != 0f)
      {
        rueda.y += virtualY;
      }

      return rueda;
    }
  }
}
