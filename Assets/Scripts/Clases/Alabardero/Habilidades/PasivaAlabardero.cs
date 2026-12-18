using UnityEngine;

// Base de pasivas e intrinsecas del Alabardero. Son "REPRESENTACION": se muestran en la UI de pasivas y la
// clase lee su NIVEL directamente desde el componente copiado a la unidad de batalla.
public abstract class PasivaAlabardero : Habilidad
{
  protected void ConfigurarPasiva(string nombrePasiva, int idEnClase, string icono)
  {
    nombre = nombrePasiva;
    IDenClase = idEnClase;
    costoAP = 0;
    costoPM = 0;
    cooldownMax = 0;
    cooldownActual = 0;
    requiereRecurso = 0;
    Usuario = gameObject;
    scEstaUnidad = Usuario.GetComponent<Unidad>();
    esZonal = false;
    enArea = 0;
    esforzable = 0;
    esCargable = false;
    esMelee = false;
    bAfectaObstaculos = false;
    poneTrampas = false;
    poneObstaculo = false;
    esHostil = false;
    esDiscreta = true;
    imHab = AlabarderoComun.CargarIcono(icono);
  }

  protected string TituloNivel(string titulo)
  {
    switch (NIVEL)
    {
      case 2: return titulo + " II";
      case 3: return titulo + " III";
      case 4: return titulo + " IV a";
      case 5: return titulo + " IV b";
      case 1: return titulo + " I";
      default: return titulo;
    }
  }

  protected string ProximaMejoraPasiva(string n1, string n2, string n4a, string n4b)
  {
    if (!DebeMostrarProximaMejoraDescripcion()) { return null; }
    if (NIVEL == 1) { return n1; }
    if (NIVEL == 2) { return n2; }
    if (NIVEL == 3) { return "IV a: " + n4a + "\nIV b: " + n4b; }
    return null;
  }

  public override void AplicarEfectosHabilidad(object obj, int tirada, Casilla nada) { }
  public override void Activar() { }
}
