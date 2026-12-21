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

    bool hayMando = EntradaMando.HayMando && !OpcionesCargarPlayerPrefsUI.HayAbierta && !EntradaTextoUI.BloquearAtajos;
    int anterior = hayMando ? Vecina(pestanas, actual, -1) : -1;
    int siguiente = hayMando ? Vecina(pestanas, actual, 1) : -1;

    bool ver = hayMando && EntradaMando.MostrarGlifos;
    bool verAnterior = ver && anterior >= 0 && AtajoBotonMando.RecibiriaClic(pestanas[anterior].transform);
    bool verSiguiente = ver && siguiente >= 0 && (siguiente == anterior ? verAnterior : AtajoBotonMando.RecibiriaClic(pestanas[siguiente].transform));
    for (int i = 0; i < pestanas.Length; i++)
    {
      if (pestanas[i] == null) { continue; }
      GameObject tab = pestanas[i].gameObject;
      MostrarFlecha(tab, verAnterior && i == anterior, GlifoMando.CrucetaIzquierda, Vector2.zero);
      MostrarFlecha(tab, verSiguiente && i == siguiente, GlifoMando.CrucetaDerecha, Vector2.right);
    }

    if (!hayMando || EntradaMando.ClicProgramado) { return; }
    AtajosOpcionesMando.ReservarCrucetaHorizontal();
    int destino = EntradaMando.GlifoPresionado(GlifoMando.CrucetaIzquierda) ? anterior
      : EntradaMando.GlifoPresionado(GlifoMando.CrucetaDerecha) ? siguiente : -1;
    if (destino >= 0 && AtajoBotonMando.RecibiriaClic(pestanas[destino].transform))
    {
      elegir(destino);
      if (pestanas[destino]) { AtajoBotonMando.Enfocar(pestanas[destino].transform); }
    }
  }

  private static void MostrarFlecha(GameObject tab, bool mostrar, GlifoMando glifo, Vector2 esquina)
  {
    var pista = InsigniaGlifoMando.Buscar(tab, esquina);
    if (pista != null) { pista.Glifo = mostrar ? glifo : GlifoMando.Ninguno; }
    else if (mostrar) { InsigniaGlifoMando.Asegurar(tab, glifo, esquina); }
  }

  private static int Vecina<T>(T[] pestanas, int actual, int paso) where T : Component
  {
    int n = pestanas.Length;
    for (int k = 1; k < n; k++)
    {
      int i = ((actual + paso * k) % n + n) % n;
      if (pestanas[i] == null || !pestanas[i].gameObject.activeInHierarchy) { continue; }
      if (pestanas[i].TryGetComponent<UnityEngine.UI.Selectable>(out var boton) && !boton.IsInteractable()) { continue; }
      return i;
    }

    return -1;
  }
}
