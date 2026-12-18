using System.Collections.Generic;
using UnityEngine;

// Formacion de combate con milicianos: cada posicion (0-3) puede tener un Personaje, un miliciano o quedar vacia.
// Los personajes siguen en AdministradorEscenas.Personaje1..4; los milicianos en CampaignManager.milicia.
// API pensada para la futura interfaz (ver SISTEMA_MILICIA.md). No crea elementos visuales.
public partial class MenuBatallas
{
  static MiliciaCaravana Milicia => CampaignManager.Instance != null ? CampaignManager.Instance.milicia : null;

  // Encuentros que exigen personajes concretos (hoy: el tutorial) no admiten milicianos en la formacion.
  // Agregar aca cualquier encuentro especial futuro con la misma restriccion.
  public bool PermiteMilicianosEnFormacion()
  {
    CampaignManager cm = CampaignManager.Instance;
    if (cm == null || Milicia == null)
    {
      return false;
    }

    if (cm.DebeUsarConfiguracionTutorial() || (cm.scTutorialManager != null && cm.scTutorialManager.tutorialActivo))
    {
      return false;
    }

    return true;
  }

  // Posiciones utilizables en el combate actual (normalmente 4; algunos encuentros permiten menos).
  public int ObtenerCantidadPosicionesFormacion() => ObtenerLimiteAliadosVisual();

  public Personaje ObtenerPersonajeEnPosicion(int posicion) => ObtenerPersonajeEnSlot(posicion);

  public Miliciano ObtenerMilicianoEnPosicion(int posicion) => Milicia != null ? Milicia.ObtenerEnPosicion(posicion) : null;

  public bool EsPosicionVacia(int posicion) => PosicionLibre(posicion);

  bool PosicionLibre(int posicion)
  {
    return ObtenerPersonajeEnSlot(posicion) == null
      && (Milicia == null || string.IsNullOrEmpty(Milicia.ObtenerIdEnPosicion(posicion)));
  }

  int ContarMilicianosEnFormacion()
  {
    return Milicia != null ? Milicia.ContarSeleccionados() : 0;
  }

  // Milicianos que pueden elegirse ahora (todos los vivos; los ya colocados figuran con su posicion).
  public List<Miliciano> ObtenerMilicianosSeleccionables()
  {
    return PermiteMilicianosEnFormacion() ? Milicia.ObtenerDisponibles() : new List<Miliciano>();
  }

  // Coloca un miliciano en la posicion indicada, liberandola si la ocupaba un personaje u otro miliciano.
  // Un miliciano nunca ocupa dos posiciones: si ya estaba en otra, se mueve.
  public bool AsignarMilicianoEnPosicion(int posicion, string idMiliciano)
  {
    if (!PermiteMilicianosEnFormacion() || posicion < 0 || posicion >= ObtenerCantidadPosicionesFormacion()
      || !Milicia.Existe(idMiliciano) || scAdministradorEscenas == null)
    {
      return false;
    }

    AsignarPersonajeEnSlot(posicion, null);
    bool asignado = Milicia.AsignarPosicion(posicion, idMiliciano);
    ActualizarLista();
    return asignado;
  }

  // Alterna: si el miliciano esta en la formacion lo quita; si no, lo pone en la primera posicion libre.
  // Nunca rellena posiciones automaticamente ni reemplaza a nadie si no hay lugar.
  public bool SeleccionarMiliciano(string idMiliciano)
  {
    if (Milicia == null)
    {
      return false;
    }

    if (Milicia.EstaSeleccionado(idMiliciano))
    {
      return DeseleccionarMiliciano(idMiliciano);
    }

    int libre = ObtenerIndicePrimerSlotLibre(ObtenerCantidadPosicionesFormacion());
    return libre >= 0 && AsignarMilicianoEnPosicion(libre, idMiliciano);
  }

  public bool DeseleccionarMiliciano(string idMiliciano)
  {
    if (Milicia == null || !Milicia.Deseleccionar(idMiliciano))
    {
      return false;
    }

    ActualizarLista();
    return true;
  }

  public void VaciarPosicionFormacion(int posicion)
  {
    if (posicion < 0 || posicion >= MiliciaCaravana.PosicionesFormacion || scAdministradorEscenas == null)
    {
      return;
    }

    AsignarPersonajeEnSlot(posicion, null);
    Milicia?.VaciarPosicion(posicion);
    ActualizarLista();
  }

  // Intercambia el contenido completo (personaje o miliciano) de dos posiciones.
  public void IntercambiarPosicionesFormacion(int a, int b)
  {
    if (a == b || a < 0 || b < 0 || a >= MiliciaCaravana.PosicionesFormacion || b >= MiliciaCaravana.PosicionesFormacion
      || scAdministradorEscenas == null)
    {
      return;
    }

    Personaje personajeA = ObtenerPersonajeEnSlot(a), personajeB = ObtenerPersonajeEnSlot(b);
    string[] ids = LeerFormacionMilicia();
    (ids[a], ids[b]) = (ids[b], ids[a]);
    // Primero se vacian ambas para que asignar un personaje no borre al miliciano que se esta moviendo.
    AsignarPersonajeEnSlot(a, null);
    AsignarPersonajeEnSlot(b, null);
    Milicia?.EstablecerFormacion(ids);
    if (personajeB != null) AsignarPersonajeEnSlot(a, personajeB);
    if (personajeA != null) AsignarPersonajeEnSlot(b, personajeA);
    ActualizarLista();
  }

  // Hay al menos un participante (personaje o miliciano). Una formacion toda vacia no puede comenzar.
  public bool PuedeComenzarBatalla()
  {
    if (scAdministradorEscenas == null)
    {
      return false;
    }

    if (DebeExigirTresParticipantesBatallaFinalTutorial())
    {
      return ContarAliadosSeleccionados() >= 3;
    }

    return ContarAliadosSeleccionados() > 0;
  }

  string[] LeerFormacionMilicia()
  {
    var ids = new string[MiliciaCaravana.PosicionesFormacion];
    for (int i = 0; i < ids.Length; i++)
    {
      ids[i] = Milicia != null ? Milicia.ObtenerIdEnPosicion(i) : null;
    }
    return ids;
  }

  // Ocupantes en orden de posicion, para compactar la formacion al cambiar el limite de participantes.
  readonly struct OcupantePosicion
  {
    public readonly Personaje personaje;
    public readonly string idMiliciano;
    public OcupantePosicion(Personaje personaje, string idMiliciano) { this.personaje = personaje; this.idMiliciano = idMiliciano; }
  }

  void CompactarFormacion(int max)
  {
    var ocupantes = new List<OcupantePosicion>(MiliciaCaravana.PosicionesFormacion);
    var personajesVistos = new HashSet<Personaje>();
    bool admiteMilicia = PermiteMilicianosEnFormacion();
    string[] ids = LeerFormacionMilicia();
    for (int i = 0; i < MiliciaCaravana.PosicionesFormacion; i++)
    {
      Personaje p = ObtenerPersonajeEnSlot(i);
      if (p != null && personajesVistos.Add(p))
      {
        ocupantes.Add(new OcupantePosicion(p, null));
      }
      else if (p == null && admiteMilicia && !string.IsNullOrEmpty(ids[i]))
      {
        ocupantes.Add(new OcupantePosicion(null, ids[i]));
      }
    }

    if (ocupantes.Count > max)
    {
      ocupantes.RemoveRange(max, ocupantes.Count - max);
    }

    var nuevosIds = new string[MiliciaCaravana.PosicionesFormacion];
    for (int i = 0; i < MiliciaCaravana.PosicionesFormacion; i++)
    {
      Personaje p = i < ocupantes.Count ? ocupantes[i].personaje : null;
      nuevosIds[i] = i < ocupantes.Count ? ocupantes[i].idMiliciano : null;
      switch (i)
      {
        case 0: scAdministradorEscenas.Personaje1 = p; break;
        case 1: scAdministradorEscenas.Personaje2 = p; break;
        case 2: scAdministradorEscenas.Personaje3 = p; break;
        case 3: scAdministradorEscenas.Personaje4 = p; break;
      }
    }

    Milicia?.EstablecerFormacion(nuevosIds);
  }

  // Refuerzos de milicia: cada miliciano propio que no esta en la formacion es exactamente un refuerzo.
  List<RefuerzoAliadoCaravanaOrdenItem> ObtenerRefuerzosMilicia()
  {
    var refuerzos = new List<RefuerzoAliadoCaravanaOrdenItem>();
    if (Milicia == null || scAdministradorEscenas == null || scAdministradorEscenas.ContenedorPrefabsBatalla == null)
    {
      return refuerzos;
    }

    foreach (Miliciano m in Milicia.ObtenerReservasParaRefuerzos())
    {
      var item = CrearReservaMiliciano(m);
      if (item != null) refuerzos.Add(item);
    }
    return refuerzos;
  }

  RefuerzoAliadoCaravanaOrdenItem CrearReservaMiliciano(Miliciano m)
  {
    var prefab = MiliciaCaravana.ObtenerPrefab(m.Tipo, scAdministradorEscenas.ContenedorPrefabsBatalla);
    var item = CrearRefuerzoCaravanaDesdePrefab(prefab, 0);
    if (item == null) return null;
    item.id = "miliciano:" + m.Id;
    item.idMiliciano = m.Id;
    item.nombreVisible = MiliciaCaravana.NombreTipo(m.Tipo);
    return item;
  }

  // Lista de reservas/refuerzos en el orden actual (personajes y milicianos intercalables), para la interfaz.
  public List<RefuerzoAliadoCaravanaOrdenItem> ObtenerReservasYRefuerzos()
  {
    SincronizarOrdenRefuerzosCaravana();
    return new List<RefuerzoAliadoCaravanaOrdenItem>(ordenRefuerzosCaravana);
  }
}
