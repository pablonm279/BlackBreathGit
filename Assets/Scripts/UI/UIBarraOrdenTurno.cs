using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UIBarraOrdenTurno : MonoBehaviour
{
    public GameObject prefabTarjetaBarraOrdenTurno;
    public List<Unidad> lUnidades = new List<Unidad>();
    private readonly List<GameObject> tarjetasInstanciadas = new List<GameObject>();
    private readonly List<UITarjetaBarraOrdenTurno> tarjetasComponentes = new List<UITarjetaBarraOrdenTurno>();
    private Coroutine actualizacionTrasSalidaRoutine;
    private Unidad unidadHoverHostil;

    internal void MostrarHoverHostil(Unidad unidad)
    {
        if (ReferenceEquals(unidadHoverHostil, unidad)) return;
        unidadHoverHostil = unidad;
        foreach (var tarjeta in tarjetasComponentes)
        {
            if (tarjeta != null)
                tarjeta.MostrarHoverHostil(unidad != null && tarjeta.scUnidad == unidad);
        }
    }

    private void OnDisable()
    {
        MostrarHoverHostil(null);
    }

    internal void EnfocarUnidad(Unidad unidad)
    {
        if (!unidad) return;
        foreach (var tarjeta in tarjetasComponentes)
        {
            if (tarjeta && tarjeta.scUnidad == unidad && tarjeta.gameObject.activeInHierarchy)
            {
                AtajoBotonMando.Enfocar(tarjeta.transform);
                return;
            }
        }
    }

    public void ActualizarBarraOrdenTurno()
    {
        BattleManager battleManager = BattleManager.Instance;
        if (battleManager == null)
        {
            return;
        }

        lUnidades.Clear();
        lUnidades.AddRange(battleManager.lUnidadesTotal);

        AsegurarCapacidadTarjetas(lUnidades.Count);
        if (ReproducirSalidasDerrotadas())
        {
            if (actualizacionTrasSalidaRoutine != null)
            {
                StopCoroutine(actualizacionTrasSalidaRoutine);
            }
            actualizacionTrasSalidaRoutine = StartCoroutine(ActualizarTrasSalidaDerrotada());
            return;
        }

        AplicarBarraOrdenTurno();
    }

    private void AplicarBarraOrdenTurno()
    {

        for (int i = 0; i < tarjetasInstanciadas.Count; i++)
        {
            GameObject tarjetaGo = tarjetasInstanciadas[i];
            if (tarjetaGo == null)
            {
                continue;
            }

            bool debeMostrarse = i < lUnidades.Count;
            if (tarjetaGo.activeSelf != debeMostrarse)
            {
                tarjetaGo.SetActive(debeMostrarse);
            }

            if (!debeMostrarse)
            {
                continue;
            }

            tarjetaGo.transform.SetSiblingIndex(i);

            UITarjetaBarraOrdenTurno scTarjeta = tarjetasComponentes[i];
            if (scTarjeta == null)
            {
                continue;
            }

            scTarjeta.Configurar(lUnidades[i], i);
            scTarjeta.MostrarHoverHostil(unidadHoverHostil != null && scTarjeta.scUnidad == unidadHoverHostil);
        }
    }

    private bool ReproducirSalidasDerrotadas()
    {
        bool haySalida = false;
        for (int i = 0; i < tarjetasComponentes.Count; i++)
        {
            UITarjetaBarraOrdenTurno tarjeta = tarjetasComponentes[i];
            if (tarjeta == null || !tarjeta.gameObject.activeInHierarchy || tarjeta.scUnidad == null)
            {
                continue;
            }

            bool fueDerrotada = tarjeta.scUnidad.HP_actual <= 0f && !lUnidades.Contains(tarjeta.scUnidad);
            if (!fueDerrotada)
            {
                continue;
            }

            tarjeta.ReproducirSalidaDerrotada();
            haySalida = true;
        }
        return haySalida;
    }

    private IEnumerator ActualizarTrasSalidaDerrotada()
    {
        yield return new WaitForSecondsRealtime(UITarjetaBarraOrdenTurno.DuracionSalidaDerrotada);
        actualizacionTrasSalidaRoutine = null;
        AplicarBarraOrdenTurno();
    }

    private void AsegurarCapacidadTarjetas(int cantidadNecesaria)
    {
        while (tarjetasInstanciadas.Count < cantidadNecesaria)
        {
            GameObject goTarjeta = Instantiate(prefabTarjetaBarraOrdenTurno, transform);
            UITarjetaBarraOrdenTurno scTarjeta = goTarjeta.GetComponentInChildren<UITarjetaBarraOrdenTurno>(true);
            if (scTarjeta == null)
            {
                Debug.LogError("UIBarraOrdenTurno: el prefab de tarjeta no contiene UITarjetaBarraOrdenTurno.");
                Destroy(goTarjeta);
                return;
            }

            tarjetasInstanciadas.Add(goTarjeta);
            tarjetasComponentes.Add(scTarjeta);
        }
    }
}
