using System;
using UnityEngine;

// Pestañas con la cruceta: en una ventana con pestañas, ← y → pasan a la anterior / siguiente (dando la vuelta).
// La pestaña vecina de cada lado muestra su flecha. Mientras la ventana esta abierta, ← y → no disparan sus atajos
// normales (Manual y Sequitos en la campania; habilidades 4 y 2 en batalla).
public static class CicloPestanasMando
{
  // Llamar cada frame mientras la ventana esta abierta. pestanas: en orden visual; actual: indice de la activa;
  // elegir: lo mismo que hace el clic en una pestaña. Las pestañas inactivas se saltean.
  public static void Procesar<T>(T[] pestanas, int actual, Action<int> elegir) where T : Component
  {
    if (pestanas == null || pestanas.Length < 2 || elegir == null) { return; }

    bool hayMando = EntradaMando.HayMando;
    int anterior = hayMando ? Vecina(pestanas, actual, -1) : -1;
    int siguiente = hayMando ? Vecina(pestanas, actual, 1) : -1;

    for (int i = 0; i < pestanas.Length; i++)
    {
      if (pestanas[i] == null) { continue; }
      GlifoMando glifo = i == siguiente ? GlifoMando.CrucetaDerecha : (i == anterior ? GlifoMando.CrucetaIzquierda : GlifoMando.Ninguno);
      InsigniaGlifoMando insignia = pestanas[i].GetComponent<InsigniaGlifoMando>();
      if (insignia == null)
      {
        if (glifo == GlifoMando.Ninguno) { continue; }
        insignia = InsigniaGlifoMando.Asegurar(pestanas[i].gameObject, glifo, new Vector2(1f, 1f));
      }

      if (insignia != null) { insignia.Glifo = glifo; }
    }

    if (!hayMando || EntradaTextoUI.EscribiendoTexto || OpcionesCargarPlayerPrefsUI.HayAbierta) { return; }

    AtajosOpcionesMando.ReservarCrucetaHorizontal();
    if (EntradaMando.GlifoPresionado(GlifoMando.CrucetaIzquierda) && anterior >= 0) { elegir(anterior); }
    else if (EntradaMando.GlifoPresionado(GlifoMando.CrucetaDerecha) && siguiente >= 0) { elegir(siguiente); }
  }

  private static int Vecina<T>(T[] pestanas, int actual, int paso) where T : Component
  {
    int n = pestanas.Length;
    for (int k = 1; k < n; k++)
    {
      int i = ((actual + paso * k) % n + n) % n;
      if (pestanas[i] != null && pestanas[i].gameObject.activeInHierarchy) { return i; }
    }

    return -1;
  }
}
