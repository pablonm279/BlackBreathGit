using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

public class btnActividad : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
   public Image actImage;
   public Actividad actividadRepresentada;
   public Actividades scActividades;
   public Personaje personajeSeleccionado;
   public GameObject Recuadro;
   [SerializeField] private bool usarComoIndicadorRetrato;
   private bool usarComoOpcionRapidaRetrato;
   private btnPersonaje propietarioRetrato;

   void Awake()
   {
      if (scActividades == null)
      {
        scActividades = GetComponentInParent<Actividades>();
      }
   }


   public void OnHover(int n)
   {
      if (n == 1)
      {
        MostrarDescripcionHover();
      }
      else
      {
        RestaurarDescripcionSeleccionada();
      }
   }

   public void OnPointerEnter(PointerEventData eventData)
   {
      if (usarComoIndicadorRetrato)
      {
        SonidoInterfaz.Pedir("Roce");
      }

      MostrarDescripcionHover();
      propietarioRetrato?.NotificarEntradaActividadRetrato(this);
   }

   public void OnPointerExit(PointerEventData eventData)
   {
      RestaurarDescripcionSeleccionada();
      propietarioRetrato?.NotificarSalidaActividadRetrato();
   }

   public void OnClick()
   {
      if (usarComoIndicadorRetrato)
      {
        SonidoInterfaz.Pedir("Pulso");
      }

      if (usarComoOpcionRapidaRetrato)
      {
        SeleccionarOpcionRapidaRetrato();
        return;
      }

      if (usarComoIndicadorRetrato)
      {
        btnPersonaje btnRetrato = GetComponentInParent<btnPersonaje>();
        if (btnRetrato != null)
        {
          btnRetrato.SeleccionarPJ();
        }
        return;
      }

      if (HayBatallaPendiente())
      {
        MostrarLogActividadBloqueadaPorBatallaPendiente();
        return;
      }

      if (!PuedeSeleccionarActividadConClima())
      {
        MostrarLogActividadBloqueadaPorNieve();
        return;
      }

      if (!PermitidaPorAngustia(personajeSeleccionado))
      {
        MostrarLogActividadBloqueadaPorAngustia(personajeSeleccionado);
        return;
      }

      CambiarActividadPersonaje(personajeSeleccionado);

      scActividades.ActualizarRecuadros();
      if (scActividades.scMenuPersonajes != null)
      {
        scActividades.scMenuPersonajes.RefrescarActividadLibro(personajeSeleccionado);
      }
      RuntimeAnalytics.TrackDesign(
        "campaign",
        "activity_selected",
        RuntimeAnalytics.ActivityToken(actividadRepresentada) + "_" + RuntimeAnalytics.ClassToken(personajeSeleccionado));

      
   }

   public void OnPointerClick(PointerEventData eventData)
   {
      if (usarComoIndicadorRetrato)
      {
        if (eventData != null && eventData.button == PointerEventData.InputButton.Right)
        {
          SonidoInterfaz.Pedir("Pulso");
          ToggleActividadFijadaDesdeRetrato();
        }
        return;
      }

      if (eventData == null || eventData.button != PointerEventData.InputButton.Right)
      {
        return;
      }

      OnClickCambiarATodos();
   }

   public void OnClickCambiarATodos()
   {
      if (usarComoIndicadorRetrato)
      {
        return;
      }

      if (!EsActividadBaseCompartida())
      {
        return;
      }

      if (HayBatallaPendiente())
      {
        MostrarLogActividadBloqueadaPorBatallaPendiente();
        return;
      }

      if (!PuedeSeleccionarActividadConClima())
      {
        MostrarLogActividadBloqueadaPorNieve();
        return;
      }

      if (scActividades == null || scActividades.scMenuPersonajes == null || scActividades.scMenuPersonajes.listaPersonajes == null)
      {
        return;
      }

      foreach (Personaje personaje in scActividades.scMenuPersonajes.listaPersonajes)
      {
        if (personaje == null || personaje.Camp_Muerto || !personaje.PuedeRealizarActividades() || personaje.ActividadFijada)
        {
          continue;
        }

        CambiarActividadPersonaje(personaje);
      }

      scActividades.ActualizarRecuadros();
      if (scActividades.scMenuPersonajes != null)
      {
        scActividades.scMenuPersonajes.RefrescarListaVisual();
      }

      if (CampaignManager.Instance != null)
      {
        CampaignManager.Instance.EscribirLog(TRADU.i != null
          ? TRADU.i.Traducir("-Se ha cambiado la actividad de todos los personajes.")
          : "-Se ha cambiado la actividad de todos los personajes.");
      }
   }

   private void CambiarActividadPersonaje(Personaje personaje)
   {
      if (personaje == null)
      {
        return;
      }

      int actividadAnterior = personaje.ActividadSeleccionada;
      if (!PuedeSeleccionarActividadConClima() || !PermitidaPorAngustia(personaje))
      {
        return;
      }

      personaje.ActividadSeleccionada = actividadRepresentada.IDActividad;

      if (actividadAnterior != actividadRepresentada.IDActividad
        && personaje.TieneRasgo(PersonajeTraitCatalog.TraitDesganado))
      {
        personaje.AplicarMoralBajaHoras(48f, DiarioPersonal.Cambio);
      }

      AlabarderoCampania.AlSeleccionarActividad(personaje, actividadAnterior); //Alabardero: Presuncion actua al elegirla

      CampaignManager.Instance?.EvaluarTooltipPersonajeDescansando();
   }

   private bool EsActividadBaseCompartida()
   {
      return actividadRepresentada != null
        && (actividadRepresentada.IDActividad == 1
        || actividadRepresentada.IDActividad == 2
        || actividadRepresentada.IDActividad == 3);
   }

   private bool PuedeSeleccionarActividadConClima()
   {
      if (CampaignManager.Instance == null || actividadRepresentada == null)
      {
        return true;
      }

      return CampaignManager.Instance.EsActividadPermitidaPorClimaCampania(actividadRepresentada.IDActividad);
   }

   // Angustiado por un caido: solo Descansar o Guardia hasta el homenaje.
   private bool PermitidaPorAngustia(Personaje personaje)
   {
      return actividadRepresentada == null
        || ObituarioHomenajes.ActividadPermitida(personaje, actividadRepresentada.IDActividad);
   }

   private void MostrarLogActividadBloqueadaPorAngustia(Personaje personaje)
   {
      if (CampaignManager.Instance != null)
      {
        CampaignManager.Instance.EscribirAdvertenciaLog(ObituarioHomenajes.MensajeActividadBloqueada(personaje), true);
      }
   }

   private bool HayBatallaPendiente()
   {
      return CampaignManager.Instance != null && CampaignManager.Instance.HayBatallaPendiente();
   }

   private void MostrarLogActividadBloqueadaPorBatallaPendiente()
   {
      if (CampaignManager.Instance == null)
      {
        return;
      }

      string mensaje = TRADU.i != null
        ? TRADU.i.Traducir("-No puedes cambiar de actividad si hay una batalla pendiente.")
        : "-No puedes cambiar de actividad si hay una batalla pendiente.";
      CampaignManager.Instance.EscribirAdvertenciaLog(mensaje, true);
   }

   private void MostrarLogActividadBloqueadaPorNieve()
   {
      if (CampaignManager.Instance == null)
      {
        return;
      }

      int idioma = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
      string texto = idioma == TRADU.IdiomaIngles ? "The snowstorm only allows Rest, Guard or Weather Ward."
        : idioma == TRADU.IdiomaPortugues ? "A tempestade de neve só permite Descansar, Vigiar ou a Barreira contra as Intempéries."
        : idioma == TRADU.IdiomaChinoSimplificado ? "暴风雪中只能休息、警戒或维持风雨屏障。"
        : "La tormenta de nieve impide realizar actividades que no sean Descansar, Guardia o la Barrera contra la Intemperie.";
      string mensaje = "<color=#FF6666>" + texto + "</color>";
      CampaignManager.Instance.EscribirAdvertenciaLog(mensaje, true);
   }

   private void MostrarDescripcionHover()
   {
      if (actividadRepresentada == null)
      {
        return;
      }

      if (usarComoIndicadorRetrato || usarComoOpcionRapidaRetrato)
      {
        string descripcionHoraria = actividadRepresentada.ObtenerDescripcion(personajeSeleccionado);
        if (!LibroUI.TutorialClasico && GetComponentInParent<btnPersonaje>() != null)
        {
          LibroUI.Toque(gameObject, descripcionHoraria).MostrarActividad();
        }
        else if (TooltipStats.Instance != null)
        {
          TooltipStats.Instance.Mostrar(this, descripcionHoraria, EntradaPuntero.Posicion);
        }
        else if (TooltipItems.Instance != null)
        {
          TooltipItems.Instance.ShowTooltip(descripcionHoraria, EntradaPuntero.Posicion);
        }
      }

      if (scActividades == null || scActividades.textdesc == null)
      {
        return;
      }

      scActividades.textdesc.text = scActividades.FormatearDescripcionPanel(
         actividadRepresentada.ObtenerDescripcion(personajeSeleccionado));
   }

   private void RestaurarDescripcionSeleccionada()
   {
      if (usarComoIndicadorRetrato || usarComoOpcionRapidaRetrato)
      {
        TooltipStats.Instance?.OcultarDe(this);
        TooltipItems.Instance?.HideTooltip();
      }

      if (scActividades == null)
      {
        return;
      }

      scActividades.ActualizarRecuadros();
   }

   public void ConfigurarIndicadorRetrato(Actividad actividad, Actividades actividades, Personaje personaje)
   {
      actividadRepresentada = actividad;
      scActividades = actividades;
      personajeSeleccionado = personaje;
      usarComoIndicadorRetrato = true;
      usarComoOpcionRapidaRetrato = false;
      propietarioRetrato = GetComponentInParent<btnPersonaje>();
   }

   public void ConfigurarOpcionRapidaRetrato(Actividad actividad, Actividades actividades, Personaje personaje, btnPersonaje propietario)
   {
      actividadRepresentada = actividad;
      scActividades = actividades;
      personajeSeleccionado = personaje;
      usarComoIndicadorRetrato = true;
      usarComoOpcionRapidaRetrato = true;
      propietarioRetrato = propietario;
   }

   private void SeleccionarOpcionRapidaRetrato()
   {
      propietarioRetrato?.CerrarOpcionesActividadRetrato();

      if (personajeSeleccionado == null
        || actividadRepresentada == null
        || personajeSeleccionado.Camp_Muerto
        || !personajeSeleccionado.PuedeRealizarActividades())
      {
        return;
      }

      if (HayBatallaPendiente())
      {
        MostrarLogActividadBloqueadaPorBatallaPendiente();
        return;
      }

      if (!PuedeSeleccionarActividadConClima())
      {
        MostrarLogActividadBloqueadaPorNieve();
        return;
      }

      if (!PermitidaPorAngustia(personajeSeleccionado))
      {
        MostrarLogActividadBloqueadaPorAngustia(personajeSeleccionado);
        return;
      }

      CambiarActividadPersonaje(personajeSeleccionado);

      if (CampaignManager.Instance != null)
      {
        CampaignManager.Instance.GetCapacidadDeCargaActual();
        CampaignManager.Instance.CambiarBueyesActuales(0);
      }

      propietarioRetrato?.RepresentarTodo();
      if (scActividades != null && scActividades.scMenuPersonajes != null)
      {
        scActividades.scMenuPersonajes.RefrescarListaVisual();
      }

      RuntimeAnalytics.TrackDesign(
        "campaign",
        "activity_selected",
        RuntimeAnalytics.ActivityToken(actividadRepresentada) + "_" + RuntimeAnalytics.ClassToken(personajeSeleccionado));
   }

   private void ToggleActividadFijadaDesdeRetrato()
   {
      if (!usarComoIndicadorRetrato || personajeSeleccionado == null)
      {
        return;
      }

      personajeSeleccionado.ActividadFijada = !personajeSeleccionado.ActividadFijada;

      btnPersonaje btnRetrato = GetComponentInParent<btnPersonaje>();
      if (btnRetrato != null)
      {
        btnRetrato.RepresentarTodo();
      }

      if (personajeSeleccionado.ActividadFijada && CampaignManager.Instance != null)
      {
        CampaignManager.Instance.EscribirLog(TRADU.i != null
          ? TRADU.i.Traducir("-Actividad fijada.")
          : "-Actividad fijada.", true);
      }
   }



}
