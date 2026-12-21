using System.Threading.Tasks;
using UnityEngine;

/// <summary>Garrote del Fanático de Kadryn.</summary>
public sealed class GolpeGarroteFanatico : IAHabilidad
{
   public const int AtaqueBase = 2;
   public const int CostoAP = 2;
   public const int Dados = 1;
   public const int Caras = 5;
   public const int Plano = 3;
   public const int Contundente = 3;
   public const float FactorContraCorrompidos = 1.2f;

   void Awake()
   {
      nombre = FanaticoKadrynTextos.Golpe;
      Usuario = gameObject;
      scEstaUnidad = GetComponent<Unidad>();
      hAlcance = hAncho = 1;
      hCooldownMax = 0;
      esMelee = esHostil = afectaObstaculos = true;
      costoAP = CostoAP;
      prioridad = 10;
   }

   void Start()
   {
      if (scEstaUnidad == null || scEstaUnidad.TieneBuffNombre(FanaticoKadrynTextos.Fervor)) return;
      // Componente informativo permanente; no altera los stats de daño general.
      var pasiva = gameObject.AddComponent<Buff>();
      pasiva.buffNombre = FanaticoKadrynTextos.Fervor;
      pasiva.buffDescr = FanaticoKadrynTextos.DescripcionFervor;
      pasiva.boolfDebufftBuff = true;
      pasiva.DuracionBuffRondas = -1;
      pasiva.esRemovible = false;
      pasiva.esStackeable = false;
      pasiva.suprimeTextoFlotante = true;
      pasiva.suprimeLogCombate = true;
   }

   public override object EstablecerObjetivoPrioritario()
   {
      object obstaculo = null;
      foreach (object candidato in objPosibles)
      {
         if (candidato is Unidad enemigo && enemigo && enemigo.HP_actual > 0 && enemigo.CasillaPosicion != null)
            return enemigo;
         if (obstaculo == null && candidato is Obstaculo objeto && objeto) obstaculo = objeto;
      }
      return obstaculo;
   }

   public override async Task ActivarHabilidad()
   {
      object blanco = EstablecerObjetivoPrioritario();
      if (blanco == null || !scEstaUnidad || scEstaUnidad.ObtenerAPActual() < CostoAP) return;
      scEstaUnidad.CambiarAPActual(-CostoAP);
      await PrepararInicioAnimacionConImpactoAsync(blanco);
   }

   internal static float CalcularDanio(int dados, float ajusteDanio, bool roce, bool corrompido)
   {
      float danio = (dados + Plano) * (1f + ajusteDanio / 100f);
      if (roce) danio *= .5f;
      return corrompido ? danio * FactorContraCorrompidos : danio;
   }

   public override void EjecutarEfectosHabilidad(object blanco)
   {
      if (!scEstaUnidad) return;
      if (blanco is Obstaculo obstaculo && obstaculo)
      {
         int dados = TiradaDeDados.TirarDanio(scEstaUnidad, Dados, Caras);
         obstaculo.RecibirDanio(CalcularDanio(dados, scEstaUnidad.mod_DanioPorcentaje, false, false),
            Contundente, false, scEstaUnidad);
         return;
      }
      if (blanco is not Unidad objetivo || !objetivo || objetivo.HP_actual <= 0) return;

      // Con sumarAtaqueBaseEnIA, el +2 de ficha ya entra aquí. No sumar Fuerza dos veces.
      int resultado = TiradaAtaque(objetivo.ObtenerdefensaActual(), 0, 0, scEstaUnidad.mod_CriticoRangoDado, objetivo);
      Unidad blancoReal = Unidad.ObtenerObjetivoRedirigidoSiCorresponde(scEstaUnidad, objetivo) ?? objetivo;
      EnemigoVfx.Golpe(EnemigoVfx.Estilo.Mazo, scEstaUnidad, blancoReal, resultado);
      if (resultado <= 0)
      {
         objetivo.FalloAtaqueRecibido(scEstaUnidad, esMelee);
         if (resultado < 0) scEstaUnidad.EstablecerAPActualA(0);
      }
      else
      {
         int dados = TiradaDeDados.TirarDanio(scEstaUnidad, Dados, Caras);
         float danio = CalcularDanio(dados, scEstaUnidad.mod_DanioPorcentaje, resultado == 1, blancoReal.estado_Corrupto);
         objetivo.RecibirDanio(danio, Contundente, resultado == 3, scEstaUnidad);
      }
      objetivo.AplicarDebuffPorAtaquesreiterados(1);
   }
}
