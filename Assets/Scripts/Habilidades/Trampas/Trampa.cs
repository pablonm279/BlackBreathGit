using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Threading.Tasks;

public abstract class Trampa : MonoBehaviour
{
    public BattleManager scBattleManager;
    public String nombre;
    public GameObject prefabModelo;
    public int intDificultadVer;
    public bool esTrampaFavorable = false; //true si es una trampa favorable, false si es desfavorable
    public int intUsos;
    public int intDuracionTurnos;   //duracion de la trampa en turnos, si es persistente se aplica cada turno
    public bool esPersistente; //persistente significa que aplica sus efectos cada turno a quien está arriba o solo cuando lo pisan
   

    public Unidad unidadCreadora { get; private set; }

    public GameObject GOvfx; //Aca se guarda el GO del vfx que se crea, para poder eliminarlo junto a la trampa
    private void Awake()
    {   
     scBattleManager = BattleManager.Instance;
    }

    public void AsignarCreador(Unidad creador)
    {
        unidadCreadora = creador;
    }

    public void ReducirUsos()
    { 
        intUsos--;
        if (intUsos < 1)
        {
            DestruirTrampa(); 
        }
    }
    
    public abstract void AplicarEfectosTrampa(Unidad unidad);

    // Texto breve al pasar el mouse por la casilla (null = sin tooltip). Lo muestra Casilla.OnMouseOver.
    public virtual string ObtenerTextoHover() { return null; }
    
    void Start()
    {
        Casilla casilla = GetComponent<Casilla>();
        if (casilla != null && casilla.Presente != null && casilla.Presente.GetComponent<Obstaculo>() != null)
        {
            DestruirTrampa();
            return;
        }

        // El icono de mundo y la casilla comparten una sola ficha, incluso con varios efectos.
        if (GOvfx != null && casilla != null)
            foreach (var icono in GOvfx.GetComponentsInChildren<TooltipTrampa>(true))
                icono.Vincular(casilla);

        if (AplicarAlCrear) Invoke(nameof(AplicarEfectosUnidadEnCasilla), 0.3f);
    }

    protected virtual bool AplicarAlCrear => true;

    private void AplicarEfectosUnidadEnCasilla()
    {
        if (gameObject.GetComponent<Casilla>() != null)
        {
            if (gameObject.GetComponent<Casilla>().Presente != null)
            { 
                if (gameObject.GetComponent<Casilla>().Presente.GetComponent<Unidad>() != null)
                {
                    Unidad unidad = gameObject.GetComponent<Casilla>().Presente.GetComponent<Unidad>();
                    if (!(unidad.inmunidad_Trampas && !esTrampaFavorable))
                    {

                        //Si la casilla tiene una unidad, se aplica la trampa
                        AplicarEfectosTrampa(unidad);
                    }
                }

            }
        }
    }
    public void ReducirDuracion(int cant)
    {
        intDuracionTurnos -= cant;

        if (intDuracionTurnos < 1)
        {
            DestruirTrampa();
        }
    }

    public void DestruirTrampa()
    {
     Destroy(GOvfx);
     Destroy(this); //Destruye el componente Trampa
    }



    private async void StartCanvasSorting()
    {
        await BattleManager.DelayCombateAsync(100); // Delay mínimo de 100ms

        // Start descarta las trampas que nacen sobre un obstáculo durante la espera.
        if (!this || !isActiveAndEnabled) return;

        var canvas = GetComponentInChildren<Canvas>();
        var casilla = GetComponent<Casilla>();
        if (canvas != null && casilla != null)
        {
            canvas.overrideSorting = true;
            int posY = Mathf.RoundToInt(casilla.transform.position.y);
            canvas.sortingOrder = 60 - 10 * posY + 2;
        }
    }

    private void OnEnable()
    {
        StartCanvasSorting();
    }



    
}
