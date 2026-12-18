using System.Threading.Tasks;
using UnityEngine;

/// <summary>Ataque físico del Hada de Ceniza.</summary>
public sealed class GolpeFeerico : IAHabilidad
{
   public const int CostoAP = 2;
   public const int Dados = 1;
   public const int Caras = 6;
   public const int BonoDanio = 2;
   public const int DificultadMental = 11;
   [SerializeField] int dificultadMental = DificultadMental;

   void Awake()
   {
      nombre = HadaCenizaTextos.Golpe;
      Usuario = gameObject;
      scEstaUnidad = GetComponent<Unidad>();
      hAncho = 1;
      hAlcance = 1;
      hCooldownMax = 0;
      esMelee = true;
      esHostil = true;
      origenMagico = false;
      prioridad = 10;
      costoAP = CostoAP;
      afectaObstaculos = false;
   }

   public override System.Collections.Generic.List<object> ListaHayObjetivosAlAlcance()
   {
      if (scEstaUnidad == null || scEstaUnidad.CasillaPosicion == null)
      {
         objPosibles.Clear();
         return objPosibles;
      }

      // La consulta base tambien orienta el movimiento alternativo; conservarlo si solo queda 1 PA.
      var objetivos = base.ListaHayObjetivosAlAlcance();
      if (scEstaUnidad.ObtenerAPActual() < costoAP)
         objetivos.Clear();
      else
         objetivos.RemoveAll(o => !EsBlancoVivo(o));
      return objetivos;
   }

   static bool EsBlancoVivo(object candidato) => candidato is Unidad unidad && unidad != null && unidad.HP_actual > 0f;

   public override object EstablecerObjetivoPrioritario() => objPosibles.Find(EsBlancoVivo);

   public override async Task ActivarHabilidad()
   {
      if (EstablecerObjetivoPrioritario() is not Unidad objetivo || objetivo.HP_actual <= 0 || scEstaUnidad.ObtenerAPActual() < costoAP) return;
      scEstaUnidad.CambiarAPActual(-costoAP);
      await GolpearAlLlegarAsync(objetivo, "Golpe",
         () => SecuenciaNPC.De(scEstaUnidad)?.AcercarCuerpoParaGolpeHada(objetivo));
   }

   public override void EjecutarEfectosHabilidad(object blanco)
   {
      if (blanco is not Unidad objetivo || objetivo.HP_actual < 1) return;
      int resultado = TiradaAtaque(objetivo.ObtenerdefensaActual(), scEstaUnidad.mod_CarFuerza,
         0, scEstaUnidad.mod_CriticoRangoDado, objetivo);

      Unidad blancoReal = Unidad.ObtenerObjetivoRedirigidoSiCorresponde(scEstaUnidad, objetivo) ?? objetivo;
      HadaCenizaVfx.Golpe(scEstaUnidad, blancoReal, resultado);
      if (resultado <= 0)
      {
         objetivo.FalloAtaqueRecibido(scEstaUnidad, esMelee);
         if (resultado == -1) scEstaUnidad.EstablecerAPActualA(0);
      }
      else
      {
         float danio = TiradaDeDados.TirarDanio(scEstaUnidad, Dados, Caras) + BonoDanio;
         danio *= 1f + scEstaUnidad.mod_DanioPorcentaje / 100f;
         if (resultado == 1) danio *= 0.5f;

         if (resultado >= 2 && blancoReal.HP_actual > 0
            && blancoReal.TiradaSalvacion(Unidad.TipoSalvacionMental, dificultadMental))
         {
            SuerteCombate.Aplicar(blancoReal, scEstaUnidad, false);
            HadaCenizaVfx.MalaSuerte(scEstaUnidad, blancoReal);
         }

         objetivo.RecibirDanio(danio, 3, resultado == 3, scEstaUnidad); // Impacto contundente
      }
      objetivo.AplicarDebuffPorAtaquesreiterados(1);
   }
}
