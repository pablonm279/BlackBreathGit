using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal sealed class BotonEventoCampania : Button
{
    // Mantiene el tipo de botón que identifica el sistema de mando.
    internal System.Action<bool> FocoSello;
    internal bool UsaCruceta = true;
    Outline brillo;
    TextMeshProUGUI etiqueta;
    Color colorEtiqueta;

    internal void Configurar(Graphic superficie, TextMeshProUGUI texto, UnityAction alPulsar)
    {
        targetGraphic = superficie;
        etiqueta = texto;
        colorEtiqueta = texto.color;

        brillo = gameObject.AddComponent<Outline>();
        brillo.effectColor = new Color32(235, 176, 105, 210);
        brillo.effectDistance = new Vector2(1.25f, -1.25f);
        brillo.enabled = false;

        var tonos = colors;
        tonos.colorMultiplier = 1.35f;
        tonos.normalColor = new Color(0.70f, 0.68f, 0.66f);
        tonos.highlightedColor = new Color(1f, 0.94f, 0.82f);
        tonos.selectedColor = tonos.highlightedColor;
        tonos.pressedColor = new Color(0.55f, 0.48f, 0.41f);
        tonos.fadeDuration = 0.10f;
        colors = tonos;

        RespuestaSonoraUI.Vincular(this);
        onClick.AddListener(alPulsar);
    }

    protected override void DoStateTransition(SelectionState estado, bool instantaneo)
    {
        base.DoStateTransition(estado, instantaneo);
        FocoSello?.Invoke(estado == SelectionState.Highlighted || estado == SelectionState.Selected);
        if (brillo == null || etiqueta == null)
            return;

        bool resaltado = estado == SelectionState.Highlighted || estado == SelectionState.Selected;
        brillo.enabled = resaltado;
        etiqueta.color = resaltado ? new Color32(255, 236, 201, 255) : colorEtiqueta;
    }


}

