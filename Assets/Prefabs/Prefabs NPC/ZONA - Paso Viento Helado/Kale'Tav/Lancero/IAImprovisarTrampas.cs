using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;
using System.Threading.Tasks;

public class IAImprovisarTrampas : IAHabilidad
{
    [SerializeField] public int pPrioridad;

    [SerializeField] private int bonusAtaque;
    [SerializeField] private int XdDanio;
    [SerializeField] private int daniodX;
    [SerializeField] private int tipoDanio; //1: Cortante - 2: Perforante - 3: Contundente - 4: Fuego - 5: Hielo - 6: Rayo - 7: Acido - 8: Arcano

    void Awake()
    {
      nombre = "Improvisar Trampas";
      Usuario = this.gameObject;
      scEstaUnidad = Usuario.GetComponent<Unidad>();
      hAncho = 5;
      esMelee = false;
      hAlcance = 5;
      hCooldownMax = 4;
      esHostil = true;
      prioridad = 7;
      costoAP = 1;
      afectaObstaculos = false;

      hActualCooldown = UnityEngine.Random.Range(0, hCooldownMax);
    }

    void Start()
    {
      prioridad = 7;
    }

    object Objetivo;
    public async override Task ActivarHabilidad()
    {
      gameObject.GetComponent<Unidad>().CambiarAPActual(-costoAP);

      UnidadPoseController poseController = scEstaUnidad != null ? scEstaUnidad.GetComponent<UnidadPoseController>() : null;
      if (poseController != null)
      {
        poseController.EnterAttackPoseHold();
      }

      try
      {
        hActualCooldown = hCooldownMax;
        AudioNPC.Accion(this);
        var secuencia = SecuenciaNPC.De(scEstaUnidad);
        int marca = secuencia?.PrepararContacto("Trampas", 2.3f) ?? 0;
        VfxKit.AnilloSuelo(scEstaUnidad.transform.position,new Color(.63f,.49f,.36f),.52f,.11f,.75f,.4f);
        await BattleManager.DelayCombateAsync(2300);
        bool continuar = PuedeResolverAccionIA();
        secuencia?.ResolverContacto(marca, continuar);
        if (!continuar) return;
        // Esto es cuando el objetivo es uno solo.
        AplicarEfectosHabilidad(scEstaUnidad);
        await BattleManager.DelayCombateAsync(1500); // la pose de dejar trampas dura 1.5s mas
      }
      finally
      {
        if (poseController != null)
        {
          poseController.ExitAttackPoseHold();
        }
      }
    }

    public GameObject VFXEstadoPrefab;
    public override void EjecutarEfectosHabilidad(object obj)
    {
      LadoManager ladoPC = scEstaUnidad.CasillaPosicion.ladoOpuesto.GetComponent<LadoManager>();

      List<Casilla> casillasDisponibles = ladoPC.casillasLado
        .Where(c => c.Presente == null && c.GetComponent<Trampa>() == null)
        .OrderBy(c => Guid.NewGuid())
        .Take(2)
        .ToList();

      if (casillasDisponibles.Count >= 2)
      {
        EnemigoVfx.TrampaImprovisada(casillasDisponibles[0], 0f);
        TrampaImprovisadaTribal tr1 = casillasDisponibles[0].gameObject.AddComponent<TrampaImprovisadaTribal>();
        tr1.Inicializar();
        tr1.AsignarCreador(scEstaUnidad);

        EnemigoVfx.TrampaImprovisada(casillasDisponibles[1], 0.12f);
        TrampaImprovisadaTribal tr2 = casillasDisponibles[1].gameObject.AddComponent<TrampaImprovisadaTribal>();
        tr2.Inicializar();
        tr2.AsignarCreador(scEstaUnidad);
      }
    }

    public override object EstablecerObjetivoPrioritario() // Cuando hay 1 solo objetivo posible para la habilidad, determinar a cual prioriza segun logica.
    {
      return null;
    }
}
