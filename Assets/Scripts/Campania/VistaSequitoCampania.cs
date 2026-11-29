using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static VistaCampaniaUI;

internal static class VistaSequitoCampania
{
    static GameObject Prefab(MenuSequitos menu, int id)
    {
        if (menu == null)
            return null;
        return id switch
        {
            4 => menu.Sequito004Artistas,
            5 => menu.Sequito005Herboristas,
            6 => menu.Sequito006Desertores,
            7 => menu.Sequito007Cronistas,
            8 => menu.Sequito008Refugiados,
            9 => menu.Sequito009Nobles,
            10 => menu.Sequito010Clerigos,
            11 => menu.Sequito011Esclavos,
            _ => null
        };
    }

    internal static Sprite Icono(MenuSequitos menu, int id)
    {
        var prefab = Prefab(menu, id);
        return prefab != null && prefab.TryGetComponent<Image>(out var imagen) ? imagen.sprite : null;
    }

    internal static string Nombre(MenuSequitos menu, int id)
    {
        var prefab = Prefab(menu, id);
        return prefab != null && prefab.TryGetComponent<Sequito>(out var séquito) && séquito.txtNombre != null
            ? T(séquito.txtNombre.text) : "";
    }

    internal static void Mostrar(HoverVistaCampania hover, RectTransform ancla, MenuSequitos menu, int id)
    {
        var prefab = Prefab(menu, id);
        if (prefab == null)
            return;
        hover.Mostrar(ancla, SequitoPanelVisual.TamanioPanel, 0.9f, true,
            ventana => CrearVista(ventana, prefab), MedirAlto);
    }

    static void CrearVista(RectTransform ventana, GameObject prefab)
    {
        var fondo = Rect(ventana, "Marco del séquito");
        fondo.anchorMin = Vector2.zero;
        fondo.anchorMax = Vector2.one;
        fondo.offsetMin = fondo.offsetMax = Vector2.zero;
        MarcoDeConsulta(fondo, sobrio: true);

        // El clon se prepara bajo un padre inactivo. Solo se activan los componentes
        // que rellenan los textos de la ficha y los que dibujan la interfaz.
        GameObject clon = Object.Instantiate(prefab, ventana, false);
        var séquito = clon.GetComponent<Sequito>();
        var contenido = clon.transform.Find("Contenido") as RectTransform;
        if (séquito == null || contenido == null)
        {
            Object.Destroy(clon);
            return;
        }

        foreach (MonoBehaviour control in clon.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (control == null)
                continue;
            if (control is Selectable boton)
            {
                boton.gameObject.SetActive(false);
            }
            else if (!(control is UIBehaviour) && !(control is SequitoArtistas) &&
                !(control is SequitoHerboristas) && !(control is SequitoDesertores) &&
                !(control is SequitoCronistas) && !(control is SequitoRefugiados) &&
                !(control is SequitoNobles) && !(control is SequitoClerigos) && !(control is SequitoEsclavos))
            {
                control.enabled = false;
            }
        }

        foreach (Transform hijo in clon.transform)
            if (hijo != contenido)
                hijo.gameObject.SetActive(false);
        if (clon.TryGetComponent<Graphic>(out var miniatura))
            miniatura.enabled = false;

        if (séquito.txtNombre != null)
            séquito.txtNombre.text = T(séquito.txtNombre.text);
        contenido.SetParent(ventana, false);
        SequitoPanelVisual.Aplicar(séquito, contenido);
        ventana.gameObject.AddComponent<RectMask2D>();
        if (séquito.txtmecanicas != null &&
            séquito.txtmecanicas.transform.parent.TryGetComponent<Image>(out var fondoMecánicas))
            fondoMecánicas.enabled = false;
        contenido.anchorMin = contenido.anchorMax = contenido.pivot = new Vector2(0.5f, 1);
        contenido.anchoredPosition = new Vector2(0, -14);
        var separadorAcciones = contenido.Find("SeqSeparadorAcciones");
        if (separadorAcciones != null)
            separadorAcciones.gameObject.SetActive(false);
        var placaVenta = contenido.Find("FondoVentaBálsamos");
        if (placaVenta != null)
            placaVenta.gameObject.SetActive(false);
        contenido.gameObject.SetActive(true);
        clon.SetActive(true);
        // Algunas fichas muestran acciones según el nodo desde su OnEnable.
        ventana.gameObject.AddComponent<OcultarAccionesConsulta>();
    }

    static float MedirAlto(RectTransform ventana)
    {
        Canvas.ForceUpdateCanvases();
        float fondoTexto = 0;
        foreach (var texto in ventana.GetComponentsInChildren<TextMeshProUGUI>())
        {
            if (!texto.isActiveAndEnabled || string.IsNullOrWhiteSpace(texto.text))
                continue;

            texto.ForceMeshUpdate();
            Bounds bloque = texto.textBounds;
            if (bloque.size.y <= 0)
                continue;

            Vector3 bordeInferior = texto.rectTransform.TransformPoint(new Vector3(0, bloque.min.y, 0));
            fondoTexto = Mathf.Max(fondoTexto, -ventana.InverseTransformPoint(bordeInferior).y);
        }
        return Mathf.Clamp(fondoTexto + 38f, 300f, SequitoPanelVisual.TamanioPanel.y);
    }
}
