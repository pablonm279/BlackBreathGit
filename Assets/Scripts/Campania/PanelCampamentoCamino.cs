using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static VistaCampaniaUI;

public sealed partial class PanelCampamentoCamino : MonoBehaviour
{
    const float Ancho = 1130;
    const float Alto = 714;
    const float Margen = 39;
    const float AnchoInterior = Ancho - 2 * Margen;
    static readonly Color Aviso = new Color32(240, 125, 107, 255);

    RectTransform marco;
    RectTransform lienzo;
    RectTransform anclaSequito;
    RectTransform enlaceProtector;
    TextMeshProUGUI relato;
    TextMeshProUGUI titulo;
    TextMeshProUGUI nombreSequito;
    TextMeshProUGUI nombreProtector;
    TextMeshProUGUI claseProtector;
    TextMeshProUGUI sinPlaza;
    Image retrato;
    RawImage iconoSequito;
    HoverVistaCampania hoverSequito;
    HoverVistaCampania hoverProtector;
    MenuSequitos menu;
    Personaje protector;
    int idSequito;
    UnityAction sobornar;
    UnityAction advertir;
    UnityAction forzar;
    UnityAction irse;
    BotonEventoCampania[] botones;
    TextMeshProUGUI[] textosBotones;
    TextMeshProUGUI[] consecuencias;
    TMP_SpriteAsset iconos;

    public static PanelCampamentoCamino Mostrar(GameObject anfitrion, int idSequito, Personaje protector,
        bool hayPlaza, bool alcanzaOro, UnityAction sobornar, UnityAction advertir, UnityAction forzar, UnityAction irse)
    {
        if (anfitrion == null)
            return null;

        Transform vista = anfitrion.transform.Find("Panel Campamento en el Camino");
        var panel = vista != null ? vista.GetComponent<PanelCampamentoCamino>() : Crear(anfitrion);
        if (panel == null)
            return null;

        panel.ConfigurarEncuentro(idSequito, protector, hayPlaza, alcanzaOro, sobornar, advertir, forzar, irse);
        anfitrion.SetActive(true);
        panel.gameObject.SetActive(true);
        return panel;
    }

    static PanelCampamentoCamino Crear(GameObject anfitrion)
    {
        Canvas canvas = anfitrion.GetComponentInParent<Canvas>(true);
        var textura = Resources.Load<Texture2D>("PanelEventosCampania/FondoCampamentoCamino");
        if (canvas == null || textura == null)
            return null;

        RectTransform rect = Rect(anfitrion.transform, "Panel Campamento en el Camino");
        var panel = rect.gameObject.AddComponent<PanelCampamentoCamino>();
        panel.marco = rect;
        panel.lienzo = (RectTransform)canvas.rootCanvas.transform;
        panel.iconos = Resources.Load<TMP_SpriteAsset>("Imagenes/RecursosSprites/IconosTextoCombate/melee");
        if (panel.iconos != null)
            TextoIconosCombate.NormalizarSpriteAsset(panel.iconos);

        foreach (Transform hijo in anfitrion.transform)
            if (hijo != rect)
                hijo.gameObject.SetActive(false);
        if (anfitrion.TryGetComponent<Graphic>(out var fondoAnterior))
            fondoAnterior.enabled = false;

        panel.vistaDecisiones = Rect(rect, "Vista de decisiones");
        Ubicar(panel.vistaDecisiones, 0, 0, Ancho, Alto);
        var soporte = Rect(panel.vistaDecisiones, "Pizarra opaca");
        Ubicar(soporte, 5, 5, Ancho - 10, Alto - 10);
        Sólido(soporte, new Color32(28, 27, 25, 255));
        var fondo = Rect(panel.vistaDecisiones, "Borde de campamento");
        Ubicar(fondo, 0, 0, Ancho, Alto);
        Textura(fondo, textura, true);

        panel.titulo = Texto(panel.vistaDecisiones, "Título", 40, Marfil, estilo: FontStyles.Bold);
        panel.titulo.characterSpacing = 1;
        Ubicar(panel.titulo.rectTransform, Margen, 26, AnchoInterior - 100, 52);
        panel.relato = Texto(panel.vistaDecisiones, "Relato", 27, Marfil);
        panel.relato.textWrappingMode = TextWrappingModes.Normal;
        AjustarTexto(panel.relato, 20, 27);
        Ubicar(panel.relato.rectTransform, Margen, 83, AnchoInterior, 92);

        panel.CrearContactos();
        panel.botones = new BotonEventoCampania[4];
        panel.textosBotones = new TextMeshProUGUI[4];
        panel.consecuencias = new TextMeshProUGUI[4];
        panel.CrearDecisión(0, 292, 91, Marfil, () => panel.Ejecutar(panel.sobornar));
        panel.CrearDecisión(1, 389, 104, Aviso, () => panel.Ejecutar(panel.advertir));
        panel.CrearDecisión(2, 499, 105, Marfil, () => panel.Ejecutar(panel.forzar));
        panel.CrearDecisión(3, 616, 70, Bronce, () => panel.Ejecutar(panel.irse));
        panel.AjustarMarco();
        return panel;
    }

    void ConfigurarEncuentro(int id, Personaje candidato, bool plaza, bool oro,
        UnityAction accionSobornar, UnityAction accionAdvertir, UnityAction accionForzar, UnityAction accionIrse)
    {
        hoverSequito.Ocultar();
        hoverProtector.Ocultar();
        alturaActual = Alto;
        if (vistaResultado != null)
            vistaResultado.gameObject.SetActive(false);
        vistaDecisiones.gameObject.SetActive(true);
        AjustarMarco();
        protector = candidato;
        idSequito = id;
        menu = CampaignManager.Instance != null ? CampaignManager.Instance.scMenuSequito : null;
        sobornar = accionSobornar;
        advertir = accionAdvertir;
        forzar = accionForzar;
        irse = accionIrse;

        titulo.text = L("Campamento en el Camino", "Roadside Camp", "Acampamento na Estrada", "路边营地");
        relato.text = CampamentoEnCamino.TextoLlegada;

        string séquito = VistaSequitoCampania.Nombre(menu, id);
        nombreSequito.text = string.IsNullOrEmpty(séquito) ? T("Séquito") : séquito;
        MostrarIconoSequito(VistaSequitoCampania.Icono(menu, id));
        nombreProtector.text = (L("Protector", "Protector", "Protetor", "守卫")) + " · " + (candidato != null ? candidato.sNombre : "—");
        claseProtector.text = FichaPersonajeCampania.ClaseYNivel(candidato);
        sinPlaza.text = L("No hay espacio suficiente", "No room in the caravan", "Sem vaga na caravana", "车队没有空位");
        sinPlaza.gameObject.SetActive(candidato != null && !plaza);
        retrato.sprite = candidato != null ? candidato.spRetrato : null;
        retrato.enabled = retrato.sprite != null;

        textosBotones[0].text = L("Sobornar", "Bribe", "Subornar", "贿赂");
        textosBotones[1].text = L("Advertirles del peligro", "Warn Them", "Alertar sobre o perigo", "警告他们危险将至");
        textosBotones[2].text = L("Forzarlos", "Force Them to Join", "Recrutar à força", "强迫他们");
        textosBotones[3].text = L("Irse", "Leave", "Ir embora", "离开");
        consecuencias[0].text = L("Pagá 500 de oro para reclutar al séquito y a su protector.",
            "Pay 500 gold to recruit the retinue and its protector.",
            "Pague 500 de ouro para recrutar o séquito e seu protetor.",
            "支付 500 金币，招募随行团和他们的守卫。");
        consecuencias[1].text = L(
            "Pasás cinco horas intentando convencerlos.\nDespués empieza una batalla para defender el campamento. Si ganás, se unen a la caravana.",
            "Spend five hours making your case.\nA battle to defend the camp follows. Win, and they’ll join the caravan.",
            "Passe cinco horas tentando convencê-los.\nEm seguida, começa uma batalha pela defesa do acampamento. Se vencer, o grupo se junta à caravana.",
            "花五小时说服他们。\n随后将打响营地保卫战。如果获胜，他们就会加入车队。");
        consecuencias[2].text = L("Sometés al protector y el séquito se une a la caravana. Perdés 20 de Esperanza.",
            "Overpower the protector and force the retinue to join. Lose 20 Hope.",
            "Renda o protetor e obrigue o séquito a seguir com a caravana. Você perde 20 de Esperança.",
            "制服守卫后，随行团将加入车队。失去 20 点希望。");

        consecuencias[3].text = L("Seguís camino sin intervenir.",
            "Move on without getting involved.",
            "Siga viagem sem intervir.",
            "不加干预，继续赶路。");

        botones[0].interactable = oro && sobornar != null;
        textosBotones[0].alpha = botones[0].interactable ? 1f : 0.55f;
        botones[1].interactable = advertir != null;
        botones[2].interactable = forzar != null;
        botones[3].interactable = irse != null;
    }

    void MostrarIconoSequito(Sprite sprite)
    {
        iconoSequito.enabled = sprite != null;
        if (sprite == null)
            return;

        iconoSequito.texture = sprite.texture;
        UnityEngine.Rect zona = sprite.rect;
        // Las placas del menú llevan el medallón del séquito en el extremo izquierdo.
        if (zona.width > zona.height * 3f)
        {
            float lado = zona.height * 0.84f;
            zona = new UnityEngine.Rect(zona.x + zona.width * 0.018f,
                zona.y + zona.height * 0.08f, lado, lado);
        }
        iconoSequito.uvRect = new UnityEngine.Rect(zona.x / sprite.texture.width, zona.y / sprite.texture.height,
            zona.width / sprite.texture.width, zona.height / sprite.texture.height);
    }

    void CrearContactos()
    {
        var fondo = Franja("Séquito y protector", 177, 101);
        const float mitad = AnchoInterior * 0.5f;
        var divisor = Rect(fondo, "Divisor de contactos");
        Ubicar(divisor, mitad - 1, 10, 1, 81);
        Sólido(divisor, new Color32(128, 106, 79, 150));

        var enlaceSequito = Rect(fondo, "Consultar séquito");
        Ubicar(enlaceSequito, 14, 16, mitad - 23, 69);
        var superficieSequito = Sólido(enlaceSequito, Color.clear, true);
        var símbolo = Rect(enlaceSequito, "Ícono del séquito");
        Ubicar(símbolo, 12, 8, 55, 53);
        iconoSequito = Textura(símbolo, null);
        nombreSequito = Texto(enlaceSequito, "Nombre del séquito", 26, Marfil, TextAlignmentOptions.MidlineLeft);
        nombreSequito.fontStyle = FontStyles.Underline;
        AjustarTexto(nombreSequito, 18, 26);
        Ubicar(nombreSequito.rectTransform, 77, 0, mitad - 116, 69);
        hoverSequito = enlaceSequito.gameObject.AddComponent<HoverVistaCampania>();
        hoverSequito.Configurar(v => VistaSequitoCampania.Mostrar(v, anclaSequito, menu, idSequito),
            activo =>
            {
                superficieSequito.color = activo ? new Color32(167, 117, 61, 34) : Color.clear;
                nombreSequito.color = activo ? new Color32(255, 228, 183, 255) : Marfil;
            });
        anclaSequito = Rect(vistaDecisiones, "Ancla lateral del séquito");
        Ubicar(anclaSequito, Ancho, 178, 0, 70);

        enlaceProtector = Rect(fondo, "Consultar protector");
        Ubicar(enlaceProtector, mitad + 12, 7, mitad - 25, 87);
        Sólido(enlaceProtector, Color.clear, true);
        var pequeño = Rect(enlaceProtector, "Retrato del protector");
        Ubicar(pequeño, 0, 6, 75, 75);
        retrato = pequeño.gameObject.AddComponent<Image>();
        retrato.preserveAspect = true;
        retrato.raycastTarget = false;

        nombreProtector = Texto(enlaceProtector, "Nombre del protector", 25, Marfil);
        AjustarTexto(nombreProtector, 18, 25);
        Ubicar(nombreProtector.rectTransform, 87, 2, mitad - 126, 32);
        claseProtector = Texto(enlaceProtector, "Clase y nivel", 21, Bronce);
        Ubicar(claseProtector.rectTransform, 87, 35, mitad - 126, 25);
        sinPlaza = Texto(enlaceProtector, "No hay espacio suficiente", 21, Aviso);
        Ubicar(sinPlaza.rectTransform, 87, 61, mitad - 126, 24);
        hoverProtector = enlaceProtector.gameObject.AddComponent<HoverVistaCampania>();
        hoverProtector.Configurar(v => FichaPersonajeCampania.Mostrar(v, enlaceProtector, protector),
            activo => nombreProtector.color = activo ? new Color32(255, 228, 183, 255) : Marfil);
    }

    void CrearDecisión(int índice, float y, float alto, Color tono, UnityAction alPulsar)
    {
        var fila = Franja("Decisión", y, alto);
        var placa = Rect(fila, "Acción");
        Ubicar(placa, 16, (alto - 54) / 2, 326, 54);
        var etiqueta = Texto(placa, "Acción", 26, Marfil, TextAlignmentOptions.Center);
        AjustarTexto(etiqueta, 18, 26);
        Ubicar(etiqueta.rectTransform, 12, 1, 302, 52);
        botones[índice] = Botón(placa, etiqueta, alPulsar);
        textosBotones[índice] = etiqueta;

        var divisor = Rect(fila, "Divisor");
        Ubicar(divisor, 360, 13, 1, alto - 26);
        Sólido(divisor, new Color32(128, 106, 79, 150));
        float inicio = 380;
        if (índice == 1)
        {
            var espadas = Texto(fila, "Aviso de combate", 32, Aviso, TextAlignmentOptions.Center);
            espadas.spriteAsset = iconos;
            espadas.text = iconos != null ? "<sprite index=0 tint=1>" : "⚔";
            Ubicar(espadas.rectTransform, inicio - 2, (alto - 36) / 2, 36, 36);
            inicio += 43;
        }

        var consecuencia = Texto(fila, "Consecuencia", 25, tono, TextAlignmentOptions.MidlineLeft);
        consecuencia.textWrappingMode = TextWrappingModes.Normal;
        AjustarTexto(consecuencia, 19, 25);
        Ubicar(consecuencia.rectTransform, inicio, 5, AnchoInterior - inicio - 13, alto - 10);
        consecuencias[índice] = consecuencia;
    }

    RectTransform Franja(string nombre, float y, float alto)
    {
        var borde = Rect(vistaDecisiones, nombre);
        Ubicar(borde, Margen, y, AnchoInterior, alto);
        Sólido(borde, new Color32(132, 110, 82, 205));
        var interior = Rect(borde, "Fondo");
        Ubicar(interior, 1, 1, AnchoInterior - 2, alto - 2);
        Sólido(interior, new Color32(27, 26, 23, 255));
        return borde;
    }

    void Ejecutar(UnityAction acción)
    {
        hoverSequito.Ocultar();
        hoverProtector.Ocultar();
        acción?.Invoke();
    }

    void LateUpdate()
    {
        if (marco != null && lienzo != null)
            AjustarMarco();
    }

    void AjustarMarco()
    {
        bool mostrandoResultado = vistaResultado != null && vistaResultado.gameObject.activeSelf;
        float anchoActual = mostrandoResultado ? AnchoResultado : Ancho;
        float escalaAnterior = Mathf.Min(lienzo.rect.width * 0.65f / Ancho, lienzo.rect.height * 0.77f / Alto);
        float escala = mostrandoResultado
            ? Mathf.Min(lienzo.rect.width * 0.46f / anchoActual, lienzo.rect.height * 0.48f / alturaActual)
            : escalaAnterior * 0.70f;
        var padre = marco.parent.lossyScale;
        var visual = lienzo.lossyScale;
        marco.anchorMin = marco.anchorMax = marco.pivot = new Vector2(0.5f, 0.5f);
        marco.sizeDelta = new Vector2(anchoActual, alturaActual);
        marco.localScale = new Vector3(escala * visual.x / padre.x, escala * visual.y / padre.y, 1);
        Vector2 centro = lienzo.rect.center;
        if (mostrandoResultado)
            centro.y += lienzo.rect.height * 0.105f;
        marco.position = lienzo.TransformPoint(centro);
    }
}


