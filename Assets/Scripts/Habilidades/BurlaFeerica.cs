using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>Una burla al alcance para el hada T1, no usa ataque a distancia ni aplica daño.</summary>
public sealed class BurlaFeerica : IAHabilidad
{
   public const int DificultadMental = 13;
   public const int CostoAP = 2;
   public const int Alcance = 3;
   public const int Recarga = 2;
   [SerializeField] int dificultadMental = DificultadMental;
   [SerializeField] int duracion = ProvocacionObjetivo.DuracionPorDefecto;

   void Awake()
   {
      nombre = HadaCenizaTextos.Burla;
      Usuario = gameObject;
      scEstaUnidad = GetComponent<Unidad>();
      hAncho = Alcance;
      hAlcance = Alcance;
      esHostil = true;
      esMelee = false;
      origenMagico = false;
      hCooldownMax = Recarga;
      hActualCooldown = 0;
      costoAP = CostoAP;
      prioridad = 12;
      afectaObstaculos = false;
   }

   static bool PuedeBurlarse(object o) => o is Unidad u && u.HP_actual > 0 && u.CasillaPosicion != null
      && u.GetComponent<IAUnidad>() == null && u.ObtenerFuenteProvocacionEnCurso() == null;

   public override List<object> ListaHayObjetivosAlAlcance()
   {
      if (!scEstaUnidad || scEstaUnidad.CasillaPosicion == null || hActualCooldown > 0
         || scEstaUnidad.ObtenerAPActual() < costoAP)
      {
         objPosibles.Clear();
         return objPosibles;
      }
      var objetivos = base.ListaHayObjetivosAlAlcance();
      objetivos.RemoveAll(o => !PuedeBurlarse(o));
      return objetivos;
   }

   public override object EstablecerObjetivoPrioritario() => objPosibles.Find(PuedeBurlarse);

   public override async Task ActivarHabilidad()
   {
      if (hActualCooldown > 0 || scEstaUnidad.ObtenerAPActual() < costoAP || EstablecerObjetivoPrioritario() is not Unidad objetivo) return;
      scEstaUnidad.CambiarAPActual(-costoAP);
      hActualCooldown = hCooldownMax;
      await GolpearAlLlegarAsync(objetivo, "Burla");
   }

   public override void EjecutarEfectosHabilidad(object blanco)
   {
      if (!PuedeBurlarse(blanco) || blanco is not Unidad objetivo) return;
      bool provoco = objetivo.TiradaSalvacion(Unidad.TipoSalvacionMental, dificultadMental)
         && ProvocacionObjetivo.Aplicar(objetivo, scEstaUnidad, duracion);
      HadaCenizaVfx.Burla(scEstaUnidad, objetivo, provoco);
   }
}
