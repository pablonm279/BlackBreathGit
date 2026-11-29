using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// DEBUG (solo editor o build de desarrollo): fila de botones sobre el retrato del menu de personaje
// para herir, poner Moribundo, sumar/quitar Cicatrices, curar y matar al personaje seleccionado.
public static class HeridasDebugUI
{
    private const string NombreFila = "DebugHeridas";

    public static bool Disponible => Application.isEditor || Debug.isDebugBuild;

    public static void Asegurar(Image retrato, TMP_FontAsset fuente, Personaje personaje, Action refrescar)
    {
        if (retrato == null || !Disponible)
        {
            return;
        }

        Transform existente = retrato.transform.Find(NombreFila);
        GameObject fila = existente != null ? existente.gameObject : CrearFila(retrato.transform);
        bool visible = personaje != null && !personaje.Camp_Muerto;
        fila.SetActive(visible);
        if (!visible)
        {
            return;
        }

        fila.transform.SetAsLastSibling();
        for (int i = fila.transform.childCount - 1; i >= 0; i--)
        {
            UnityEngine.Object.Destroy(fila.transform.GetChild(i).gameObject);
        }

        CampaignManager cm = CampaignManager.Instance;
        Boton(fila.transform, fuente, "Leve", () => SistemaHeridasCampania.DebugHerir(personaje, GravedadHeridaCampania.Leve), refrescar);
        Boton(fila.transform, fuente, "Grave", () => SistemaHeridasCampania.DebugHerir(personaje, GravedadHeridaCampania.Grave), refrescar);
        Boton(fila.transform, fuente, "Moribundo", () => SistemaHeridasCampania.DebugHerir(personaje, GravedadHeridaCampania.Moribundo), refrescar);
        Boton(fila.transform, fuente, "+Cicatriz", () => personaje.Camp_Cicatrices++, refrescar);
        Boton(fila.transform, fuente, "-Cicatriz", () => personaje.Camp_Cicatrices = Mathf.Max(0, personaje.Camp_Cicatrices - 1), refrescar);
        Boton(fila.transform, fuente, "Curar", () => personaje.LimpiarHerida(), refrescar);
        Boton(fila.transform, fuente, "<color=#FF6B5B>Matar</color>", () => SistemaHeridasCampania.MatarPorHeridas(personaje, cm,
            "-[DEBUG] " + personaje.sNombre + " muere."), refrescar);
    }

    private static GameObject CrearFila(Transform padre)
    {
        GameObject fila = new GameObject(NombreFila, typeof(RectTransform), typeof(HorizontalLayoutGroup));
        RectTransform rect = fila.GetComponent<RectTransform>();
        rect.SetParent(padre, false);
        // Encima del retrato, alineada a su borde izquierdo (el retrato esta pegado al borde izquierdo de la pantalla).
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 0f);
        rect.anchoredPosition = new Vector2(0f, 8f);
        rect.sizeDelta = new Vector2(640f, 30f);
        HorizontalLayoutGroup layout = fila.GetComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.spacing = 4f;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        return fila;
    }

    private static void Boton(Transform padre, TMP_FontAsset fuente, string texto, Action accion, Action refrescar)
    {
        GameObject boton = TMP_DefaultControls.CreateButton(new TMP_DefaultControls.Resources());
        RectTransform rect = boton.GetComponent<RectTransform>();
        rect.SetParent(padre, false);
        rect.sizeDelta = new Vector2(86f, 28f);
        boton.GetComponent<Image>().color = new Color(0.18f, 0.12f, 0.2f, 0.9f);
        TextMeshProUGUI etiqueta = boton.GetComponentInChildren<TextMeshProUGUI>(true);
        if (fuente != null)
        {
            etiqueta.font = fuente;
        }
        etiqueta.fontSize = 14f;
        etiqueta.color = new Color(0.92f, 0.86f, 0.96f, 1f);
        etiqueta.text = texto;
        boton.GetComponent<Button>().onClick.AddListener(() =>
        {
            accion();
            CampaignManager.Instance?.RefrescarBarraPersonajesCampania(true);
            refrescar?.Invoke();
        });
    }
}
