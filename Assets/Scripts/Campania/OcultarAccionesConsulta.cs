using UnityEngine;
using UnityEngine.UI;

internal sealed class OcultarAccionesConsulta : MonoBehaviour
{
    void OnEnable()
    {
        foreach (Button botón in GetComponentsInChildren<Button>(true))
            botón.gameObject.SetActive(false);
    }
}
