using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Reservar la columna antes de que se construyan marcadores y caminos de la escena.
[DefaultExecutionOrder(-100)]
public class ContenedorDeNodos : MonoBehaviour
{
    internal const int ViajeCentral = 6;
    internal const int FinalOriginal = 11;
    internal bool Ampliado { get; private set; }
    internal int ColumnaFinal => FinalOriginal + (Ampliado ? 1 : 0);
    internal Vector3 Retroceso { get; private set; }
    Transform columnaExtra;
    Nodo[] originales;
    public List<Nodo> listTodosNodos = new List<Nodo>();

    void Awake()
    {
        originales = GetComponentsInChildren<Nodo>(true);
        Nodo antes = null, despues = null;
        foreach (Nodo n in originales)
        {
            n.ColumnaOriginal = n.posXNodo;
            if (n.posYNodo != 3) continue;
            if (n.posXNodo == ViajeCentral - 1) antes = n;
            if (n.posXNodo == ViajeCentral) despues = n;
        }
        if (!antes || !despues || despues.transform.parent.parent != transform ||
            despues.transform.parent.GetComponentsInChildren<Nodo>(true).Length != 5)
        {
            Debug.LogError("No se pudo preparar el viaje central. Se conserva la ruta original.", this);
            return;
        }

        // Usar el paso real del tablero. El origen y las cinco primeras columnas
        // retroceden un paso. La copia ocupa el hueco y la salida no se mueve.
        Retroceso = Vector3.Project(antes.transform.position - despues.transform.position, transform.forward);
        columnaExtra = Instantiate(despues.transform.parent, transform, false);
        columnaExtra.name = "ViajeCentral";
        columnaExtra.gameObject.SetActive(false);
        foreach (Nodo n in columnaExtra.GetComponentsInChildren<Nodo>(true))
        {
            n.name = "ViajeCentral_" + n.posYNodo;
            n.EsViajeCentral = true;
            n.ObligatorioEnZona.Clear();
            n.ProhibidoEnZona.Clear();
        }
        // Fuera del contenedor para que ni el tutorial ni los saves antiguos
        // enumeren dos veces las coordenadas (6, y).
        columnaExtra.SetParent(transform.parent, true);
    }

    void Start() => RecolectarNodos();

    internal void ConfigurarTrayecto(bool ampliar)
    {
        if (!columnaExtra || ampliar == Ampliado) return;
        Ampliado = ampliar;
        if (!ampliar) columnaExtra.gameObject.SetActive(false);
        columnaExtra.SetParent(ampliar ? transform : transform.parent, true);
        foreach (Nodo n in originales)
        {
            int x = n.ColumnaOriginal;
            n.posXNodo = ampliar && x >= ViajeCentral ? x + 1 : x;
        }
        if (ampliar) columnaExtra.gameObject.SetActive(true);
        RecolectarNodos();
        var campania = CampaignManager.Instance;
        if (campania && campania.scAlientoNegroVFX)
            campania.scAlientoNegroVFX.SincronizarTrayecto();
    }

    // Permite reconstruir la lista tras reactivar/desactivar nodos en runtime
    public void RecolectarNodos()
    {
        listTodosNodos.Clear();
        foreach (Nodo child in transform.GetComponentsInChildren<Nodo>(true))
        {
            listTodosNodos.Add(child);
        }
    }


    public Nodo ObtenerNodoSegunXY(int X, int Y)
    {
        foreach (Nodo n in listTodosNodos)
        {
            if (n.posXNodo == X && n.posYNodo == Y)
            {
                return n;

            }

        }

        return null;
    } 
    
    
   
}
