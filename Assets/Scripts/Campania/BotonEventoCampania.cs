using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal sealed class BotonEventoCampania : Button
{
    static AudioSource sonidoEntrada;
    static AudioSource sonidoClic;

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

        onClick.AddListener(() => Reproducir(ref sonidoClic, "sfxContainerClick"));
        onClick.AddListener(alPulsar);
    }

    public override void OnPointerEnter(PointerEventData eventData)
    {
        base.OnPointerEnter(eventData);
        if (IsActive() && IsInteractable())
            Reproducir(ref sonidoEntrada, "sfxContainerHover");
    }

    protected override void DoStateTransition(SelectionState estado, bool instantaneo)
    {
        base.DoStateTransition(estado, instantaneo);
        if (brillo == null || etiqueta == null)
            return;

        bool resaltado = estado == SelectionState.Highlighted || estado == SelectionState.Selected;
        brillo.enabled = resaltado;
        etiqueta.color = resaltado ? new Color32(255, 236, 201, 255) : colorEtiqueta;
    }

    static void Reproducir(ref AudioSource fuente, string nombre)
    {
        // Son las fuentes compartidas por los demás menús de campaña, fuera del modal.
        if (fuente == null || !fuente.isActiveAndEnabled)
        {
            GameObject objeto = GameObject.Find(nombre);
            if (objeto != null)
                fuente = objeto.GetComponent<AudioSource>();
        }

        if (fuente != null && fuente.isActiveAndEnabled)
            fuente.Play();
    }
}

