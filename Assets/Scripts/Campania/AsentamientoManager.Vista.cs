using TMPro;
using UnityEngine;
using UnityEngine.UI;
using V = SequitoPanelVisual;

public partial class AsentamientoManager
{
    static readonly Color Ambar = new Color32(235, 199, 139, 255);
    static readonly Color Pergamino = new Color32(237, 220, 188, 255);
    static readonly Color Tiza = new Color32(220, 210, 189, 255);

    TextMeshProUGUI tituloRuinas, continuar;
    RenderTexture paisaje;

    RectTransform Marco(RectTransform raiz, bool arrasado)
    {
        foreach (Transform hijo in raiz) hijo.gameObject.SetActive(false);
        if (raiz.TryGetComponent(out Image fondo)) fondo.enabled = false;
        if (!arrasado) fondoPanelVisibleAntesDeTransicion = false;

        // La escala de la escena no es uniforme. Se conserva el área visible, sin deformar fuentes e iconos.
        Vector3 escala = raiz.localScale;
        var tam = Vector2.Scale(raiz.rect.size, escala);
        var panel = V.Rect(raiz, "VistaAsentamiento", 0, 0, tam.x, tam.y);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, .5f);
        panel.localScale = new Vector3(1 / escala.x, 1 / escala.y, 1);
        LibroDocumento.Vincular(panel, arrasado ? "Duelo" : "Acta");
        if (!arrasado) return panel;
        VistaCampaniaUI.Sólido(panel, new Color32(11, 12, 12, 255), true);
        var marco = VistaCampaniaUI.Sólido(V.Rect(panel, "Marco", 0, 0, tam.x, tam.y), Color.white);
        marco.sprite = LibroUI.Arte("Duelo");
        marco.type = Image.Type.Sliced;
        marco.pixelsPerUnitMultiplier = 2.6f;
        marco.enabled = marco.sprite != null;

        PrepararPaisaje();
        if (paisaje != null)
        {
            var aldea = V.Rect(panel, "Aldea", 17, 17, tam.x - 34, tam.y - 34).gameObject.AddComponent<RawImage>();
            aldea.raycastTarget = false;
            aldea.texture = paisaje;
            aldea.color = new Color32(255, 132, 116, 170);
        }
        return panel;
    }

    // Conservar el paisaje difuminado solo en el asentamiento arrasado.
    void PrepararPaisaje()
    {
        if (paisaje != null && paisaje.IsCreated()) return;
        var imagen = Resources.Load<Texture2D>("Imagenes/Fondo_Asentamiento");
        if (imagen == null) return;
        if (paisaje == null)
            paisaje = new RenderTexture(192, 128, 0) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var previo = RenderTexture.active;
        var paso = RenderTexture.GetTemporary(576, 384, 0);
        try
        {
            // Excluir el marco pintado en el original.
            Graphics.Blit(imagen, paso, new Vector2(.88f, .86f), new Vector2(.06f, .07f));
            Graphics.Blit(paso, paisaje);
        }
        finally
        {
            RenderTexture.active = previo;
            RenderTexture.ReleaseTemporary(paso);
        }
    }

    void OnDestroy()
    {
        LiberarTexturas();
        if (paisaje == null) return;
        paisaje.Release();
        Destroy(paisaje);
    }

    static void Emblema(RectTransform panel, float x, float y, float lado, Color tinta)
    {
        var icono = V.Rect(panel, "Emblema", x, y, lado, lado).gameObject.AddComponent<RawImage>();
        icono.texture = Resources.Load<Texture2D>("NodosCampania/04-asentamiento");
        icono.enabled = icono.texture != null;
        icono.raycastTarget = false;
        icono.color = tinta;
    }

    static RectTransform PrepararBoton(RectTransform padre, ref Button boton, string nombre, float x, float y, float w, float h)
    {
        if (boton == null)
        {
            var raiz = V.Rect(padre, nombre, x, y, w, h);
            VistaCampaniaUI.Sólido(raiz, Color.white, true);
            boton = raiz.gameObject.AddComponent<Button>();
        }
        var rect = (RectTransform)boton.transform;
        foreach (Transform hijo in rect)
            if (hijo.GetComponent<TextMeshProUGUI>() != null) hijo.gameObject.SetActive(false);
        rect.SetParent(padre, false);
        rect.name = nombre;
        rect.localScale = Vector3.one;
        VistaCampaniaUI.Ubicar(rect, x, y, w, h);
        boton.gameObject.SetActive(true);
        return rect;
    }


    void ConstruirRuinas()
    {
        // En la campaña es una ventana hermana, con su propio botón de continuar.
        if (panelAsentamientoArrasado == null)
        {
            var nueva = V.Rect(uiRoot.transform.parent, "UIAsentamientoDestruido", 0, 0, 0, 0);
            nueva.anchorMin = nueva.anchorMax = nueva.pivot = new Vector2(.5f, .5f);
            nueva.sizeDelta = Vector2.Scale(panelRoot.rect.size, panelRoot.localScale);
            panelAsentamientoArrasado = nueva.gameObject;
        }
        var raiz = (RectTransform)panelAsentamientoArrasado.transform;
        panelAsentamientoArrasado.SetActive(false);
        if (raiz.IsChildOf(uiRoot.transform)) raiz.SetParent(uiRoot.transform.parent, true);
        if (btnContinuarAsentamientoArrasado == null)
            btnContinuarAsentamientoArrasado = BuscarComponenteEnJerarquia<Button>(raiz, "Marcharse", "BtnContinuar", "BtnContinuarAsentamientoArrasado");
        var panel = Marco(raiz, true);
        float mitad = panel.sizeDelta.x / 2, y = panel.sizeDelta.y / 2;
        var brasa = new Color32(230, 147, 119, 255);
        Emblema(panel, mitad - 67, y - 249, 134, new Color32(203, 122, 103, 255));
        tituloRuinas = V.Texto(panel, "TituloRuinas", "", mitad - 451, y - 91, 902, 70, 38, brasa, TextAlignmentOptions.Center);
        tituloRuinas.font = TipografiaInterfaz.Portada;
        V.CrearSeparador(panel, "Cenizas", 0, y - 13, 702, 16);
        txtAsentamientoArrasado = V.Texto(panel, "Relato", "", mitad - 349, y + 22, 698, 99, 25, V.Marfil, TextAlignmentOptions.Center);
        txtAsentamientoArrasado.fontStyle = FontStyles.Italic;
        var rect = PrepararBoton(panel, ref btnContinuarAsentamientoArrasado, "ContinuarAsentamientoArrasado", mitad - 155, y + 172, 310, 64);
        V.EstiloBoton(btnContinuarAsentamientoArrasado, true);
        continuar = V.Texto(rect, "Continuar", "", 20, 0, 270, 64, 22, V.Marfil, TextAlignmentOptions.Center);
        continuar.font = TipografiaInterfaz.Rotulo;
        btnContinuarAsentamientoArrasado.onClick = new Button.ButtonClickedEvent();
        btnContinuarAsentamientoArrasado.onClick.AddListener(ContinuarAsentamientoArrasado);
    }

    void ActualizarRuinas()
    {
        tituloRuinas.text = Loc("Asentamiento arrasado", "Ruined settlement", "Assentamento devastado", "被摧毁的定居点");
        txtAsentamientoArrasado.text = Loc("El Aliento Negro consumió el asentamiento.\nEntre las casas vacías te esperan los Corrompidos.",
            "The Black Breath consumed this settlement.\nThe Corrupted await you among the empty houses.",
            "O Sopro Negro consumiu o assentamento.\nOs Corrompidos esperam por você entre as casas vazias.",
            "黑息吞噬了这片定居点。\n腐化者在空屋之间等着你。");
        continuar.text = Loc("Ir al combate", "Enter battle", "Ir à batalha", "进入战斗");
    }
}
