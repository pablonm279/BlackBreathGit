using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Marca de aviso sobre el boton de Sequitos cuando los Curanderos terminan un encargo (pocion o ungüento) o cuando
// no pueden entregarlo porque el inventario esta lleno. Se apaga al abrir el panel de Curanderos.
// El boton se busca por el metodo que invoca (AbrirMenuSequitos), asi no depende del nombre del objeto en la escena.
public static class IndicadorCuranderosUI
{
    private const string NombreMarca = "MarcaCuranderos";
    private static readonly Color ColorNuevo = new Color(0.86f, 0.7f, 0.3f, 1f);
    private static readonly Color ColorLleno = new Color(0.85f, 0.28f, 0.22f, 1f);

    private static Transform botonSequitos;
    private static GameObject marca;
    private static Image fondo;
    private static TextMeshProUGUI simbolo;

    public static void Mostrar(bool inventarioLleno)
    {
        if (!Asegurar())
        {
            return;
        }

        marca.SetActive(true);
        fondo.color = inventarioLleno ? ColorLleno : ColorNuevo;
        simbolo.text = inventarioLleno ? "!" : "+";
    }

    public static void Ocultar()
    {
        if (marca != null)
        {
            marca.SetActive(false);
        }
    }

    private static bool Asegurar()
    {
        if (marca != null)
        {
            return true;
        }

        if (botonSequitos == null)
        {
            botonSequitos = BuscarBoton();
        }

        if (botonSequitos == null)
        {
            return false;
        }

        Transform existente = botonSequitos.Find(NombreMarca);
        if (existente != null)
        {
            marca = existente.gameObject;
        }
        else
        {
            marca = Crear(botonSequitos);
        }

        fondo = marca.GetComponent<Image>();
        simbolo = marca.GetComponentInChildren<TextMeshProUGUI>(true);
        return fondo != null && simbolo != null;
    }

    private static Transform BuscarBoton()
    {
        foreach (Button boton in Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            int cantidad = boton.onClick.GetPersistentEventCount();
            for (int i = 0; i < cantidad; i++)
            {
                if (boton.onClick.GetPersistentMethodName(i) == "AbrirMenuSequitos")
                {
                    return boton.transform;
                }
            }
        }

        return null;
    }

    private static GameObject Crear(Transform padre)
    {
        GameObject go = new GameObject(NombreMarca, typeof(RectTransform), typeof(Image), typeof(Outline), typeof(PulsoMarcaUI));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(padre, false);
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(-10f, -10f);
        rect.sizeDelta = new Vector2(24f, 24f);
        rect.localRotation = Quaternion.Euler(0f, 0f, 45f); // rombo

        Image imagen = go.GetComponent<Image>();
        imagen.raycastTarget = false;
        Outline borde = go.GetComponent<Outline>();
        borde.effectColor = new Color(0.05f, 0.04f, 0.03f, 0.9f);
        borde.effectDistance = new Vector2(1.5f, -1.5f);

        GameObject goTexto = new GameObject("Simbolo", typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform rTexto = goTexto.GetComponent<RectTransform>();
        rTexto.SetParent(rect, false);
        rTexto.anchorMin = Vector2.zero;
        rTexto.anchorMax = Vector2.one;
        rTexto.offsetMin = rTexto.offsetMax = Vector2.zero;
        rTexto.localRotation = Quaternion.Euler(0f, 0f, -45f); // el simbolo queda derecho
        TextMeshProUGUI texto = goTexto.GetComponent<TextMeshProUGUI>();
        TMP_FontAsset fuente = Resources.Load<TMP_FontAsset>("Fuentes/Cinzel/CinzelDecorative-Regular SDF");
        if (fuente != null)
        {
            texto.font = fuente;
        }
        texto.fontSize = 18f;
        texto.fontStyle = FontStyles.Bold;
        texto.alignment = TextAlignmentOptions.Center;
        texto.color = new Color(0.08f, 0.06f, 0.04f, 1f);
        texto.raycastTarget = false;
        return go;
    }
}
