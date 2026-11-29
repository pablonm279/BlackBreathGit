using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Mientras el jugador escribe en un campo de texto (o hay una ventana de escritura abierta, como Últimas palabras)
// no deben dispararse atajos de teclado: Hotkeys, Escape, flechas de la Bitacora, teclas de debug, etc.
public static class EntradaTextoUI
{
    public static bool EscribiendoTexto
    {
        get
        {
            EventSystem sistema = EventSystem.current;
            GameObject seleccionado = sistema != null ? sistema.currentSelectedGameObject : null;
            if (seleccionado == null)
            {
                return false;
            }

            TMP_InputField campoTmp = seleccionado.GetComponent<TMP_InputField>();
            if (campoTmp != null && campoTmp.isFocused)
            {
                return true;
            }

            InputField campo = seleccionado.GetComponent<InputField>();
            return campo != null && campo.isFocused;
        }
    }

    public static bool BloquearAtajos => EscribiendoTexto || UltimasPalabrasUI.VentanaAbierta;
}
