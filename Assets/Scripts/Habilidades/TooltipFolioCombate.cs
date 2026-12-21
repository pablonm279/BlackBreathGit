using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Retícula de Folio para los dos paneles reales de combate. El texto se toma del
// mismo formateador que antes; las fórmulas, los enlaces y el modo no viven acá.
[DisallowMultipleComponent]
internal sealed class TooltipFolioCombate : MonoBehaviour
{
    const float Margen = 15f;
    const float LadoIconoPA = 16f, HuecoIconoPA = 4f;
    static Texture2D texturaPuntosAccion;
    static TMP_SpriteAsset atlasPuntosAccion;
    static readonly Regex UnidadPuntosEsfuerzo = new(@"(?<![\p{L}])(?:AP|PA|点行动点)(?![\p{L}])", RegexOptions.Compiled);
    static readonly Regex IconoAPAnterior = new(@"[ 	]*(?:<size=[^>]+>)?<sprite\s+name=""(?:ap|ap_usado)"">(?:</size>)?", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    const string EnlaceEsfuerzo = "skill-term:effort";
    const string RutaAtlasPARosa = "Imagenes/RecursosSprites/IconosTextoCombate/ap_usado";
    static readonly Color32 Fondo = new(32, 25, 22, 255);
    static readonly Color32 BordeExterior = new(159, 116, 69, 255);
    static readonly Color32 Borde = new(117, 90, 68, 255);
    static readonly Color32 OroTitulo = new(201, 171, 123, 255);
    static readonly Color32 TintaNarrativa = new(183, 169, 155, 255);
    static readonly Color32 Filete = new(91, 64, 43, 255);
    static readonly Color32 Separador = new(72, 55, 46, 255);
    static readonly Color32 Marfil = new(247, 231, 204, 255);
    static readonly Color32 Etiqueta = new(222, 181, 125, 255);
    static readonly Color32 Tenue = new(209, 189, 160, 255);

    static readonly Regex MarcaFila = new(
        @"<indent=\d+%><pos=3%>(?<label>[\s\S]*?)<pos=\d+%>(?<value>[\s\S]*?)</color></indent>",
        RegexOptions.Compiled);
    static readonly Regex Introduccion = new(
        @"<indent=0\.7em>(?<text><color=#8fcaf0><i>[\s\S]*?</i></color>)</indent>",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);
    const string TeclaMarcada = "<mark=#63482EFF><color=#FFF1D0><b> Y </b></color></mark>";
    static readonly Regex PieModo = new(
        @"<align=right><size=70%><i><color=#8a928e>(?<text>[\s\S]*?)</color></i></size></align>\s*$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);
    static readonly Regex Decoracion = new(
        @"<size=(?:15|40)%>\s*</size>|<color=#(?:5a6661|3f4744)><size=85%>-{8,}</size></color>|</?line-height(?:=[^>]+)?>",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);
    static readonly Regex Posiciones = new(@"</?(?:space|indent|pos|voffset)(?:=[^>]+)?>", RegexOptions.Compiled);
    static readonly Regex SoloTinta = new(@"<(?!sprite\b)[^>]+>", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    static readonly Regex ChipCoste = new(
        @"(?<n>\d+)\s*(?<sprite><sprite\s+name=""(?:ap|cooldown)"">)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    static readonly Regex TeclaY = new(@"""Y""|(?<![a-zA-Z])Y(?![a-zA-Z])", RegexOptions.Compiled);

    internal sealed class Datos
    {
        public string titulo = "", intro = "", pie = "";
        public readonly List<string> chips = new();
        public readonly Dictionary<int, string> puntosAccion = new();
        public readonly List<(string etiqueta, string valor)> filas = new();
    }

    internal static Datos Leer(string original, int idioma = TRADU.IdiomaEspanol)
    {
        var d = new Datos();
        string cuerpo = original?.Replace("\r", "").Trim() ?? "";
        int final = cuerpo.IndexOf('\n');
        if (final < 0) final = cuerpo.Length;
        string primero = cuerpo.Substring(0, final);
        // Sólo el encabezado del formateador conocido. Cualquier texto legado
        // no reconocido sigue visible como un bloque de cuerpo, sin adivinar campos.
        if (primero.Contains("<size=115%>") && primero.Contains("<b>"))
        {
            const string posCoste = "<pos=74%>";
            int coste = primero.IndexOf(posCoste, StringComparison.Ordinal);
            string titulo = coste < 0 ? primero : primero.Substring(0, coste);
            // Los nombres ya tienen peso visual en la fuente serif. Conservar su
            // tinta (incluidas debilidades), enlaces y sprite de alcance cuando existe.
            int cierre = titulo.LastIndexOf("</size>", StringComparison.Ordinal);
            if (cierre >= 0) titulo = titulo.Remove(cierre, "</size>".Length);
            d.titulo = Posiciones.Replace(titulo, "").Replace("<size=115%>", "")
                .Replace("<b>", "").Replace("</b>", "").Trim();
            if (coste >= 0)
            {
                string bruto = primero.Substring(coste + posCoste.Length);
                string plano = SoloTinta.Replace(bruto, "");
                var costes = ChipCoste.Matches(plano);
                if (costes.Count > 0 && string.IsNullOrWhiteSpace(ChipCoste.Replace(plano, "")))
                    foreach (Match chip in costes)
                    {
                        string cifra = chip.Groups["n"].Value;
                        string iconoCoste = chip.Groups["sprite"].Value;
                        if (iconoCoste.IndexOf("cooldown", StringComparison.OrdinalIgnoreCase) < 0)
                            d.puntosAccion.Add(d.chips.Count, cifra);
                        d.chips.Add("<b>" + cifra + "</b> " + UnidadChip(iconoCoste, idioma));
                    }
                else if (!string.IsNullOrWhiteSpace(plano))
                    d.chips.Add(Posiciones.Replace(bruto, "").Trim());
            }
            cuerpo = cuerpo.Substring(final);
        }

        Match pie = PieModo.Match(cuerpo);
        if (pie.Success)
        {
            d.pie = TeclaY.Replace(pie.Groups["text"].Value,
                TeclaMarcada, 1);
            cuerpo = cuerpo.Substring(0, pie.Index);
        }

        Match intro = Introduccion.Match(cuerpo);
        if (intro.Success)
        {
            d.intro = intro.Groups["text"].Value;
            cuerpo = cuerpo.Remove(intro.Index, intro.Length);
        }
        // La antigua introducción viene antes de la raya. Las capacidades sin
        // resumen (o con una introducción ajena a ese formato) no ganan texto ficticio.
        if (d.intro.Length == 0 && d.titulo.Length != 0)
        {
            Match separador = Decoracion.Match(cuerpo);
            if (separador.Success && separador.Value.Contains("--------"))
            {
                string candidato = LimpiarBloque(cuerpo.Substring(0, separador.Index));
                if (candidato.Length != 0 && !candidato.Contains("<indent="))
                {
                    d.intro = candidato;
                    cuerpo = cuerpo.Substring(separador.Index + separador.Length);
                }
            }
        }

        int cursor = 0;
        foreach (Match fila in MarcaFila.Matches(cuerpo))
        {
            AgregarBloque(d, cuerpo.Substring(cursor, fila.Index - cursor));
            string etiqueta = fila.Groups["label"].Value.Trim();
            // La etiqueta conserva sangría, glosario y color propio. El valor
            // continúa igual que en el modo escogido por el jugador.
            d.filas.Add((etiqueta, fila.Groups["value"].Value.Trim() + "</color>"));
            cursor = fila.Index + fila.Length;
        }
        AgregarBloque(d, cuerpo.Substring(cursor));
        return d;
    }

    static string UnidadChip(string sprite, int idioma)
    {
        bool recarga = sprite.IndexOf("cooldown", StringComparison.OrdinalIgnoreCase) >= 0;
        if (idioma == TRADU.IdiomaIngles) return recarga ? "CD" : "AP";
        if (idioma == TRADU.IdiomaPortugues) return recarga ? "recarga" : "PA";
        if (idioma == TRADU.IdiomaChinoSimplificado) return recarga ? "冷却" : "行动点";
        return recarga ? "recarga" : "PA";
    }

    static string LimpiarBloque(string s)
    {
        s = Decoracion.Replace(s, "").Trim();
        return string.IsNullOrWhiteSpace(SoloTinta.Replace(s, "")) ? "" : s;
    }

    static void AgregarBloque(Datos d, string bloque)
    {
        bloque = LimpiarBloque(bloque);
        if (bloque.Length != 0) d.filas.Add(("", bloque));
    }

    RectTransform marco, papel;
    Image icono, marcoIcono, rayaCabecera, rayaIntro, rayaPie;
    TextMeshProUGUI titulo, intro, pie;
    readonly List<(Image borde, Image relleno, TextMeshProUGUI texto, RawImage puntosAccion)> chips = new();
    readonly List<(TextMeshProUGUI etiqueta, TextMeshProUGUI valor, Image raya)> filas = new();
    TextMeshProUGUI controlador;
    Habilidad actual;
    string anterior;
    Datos datos;
    int idiomaAnterior = -1;
    bool interactivo, usaMandoBatalla;
    int versionPista = -1;
    bool tutorialEnPista;

    internal bool AlternarDetalle()
    {
        return usaMandoBatalla && controlador && controlador.TryGetComponent<TerminoHoverDetector>(out var detector)
            && detector.AlternarDetalle();
    }

    void LateUpdate()
    {
        if (usaMandoBatalla && datos != null && (versionPista != TextoMando.Version || tutorialEnPista != Hotkeys.TutorialBattle))
            PresentarPista(pie.spriteAsset);
    }

    void PresentarPista(TMP_SpriteAsset atlas)
    {
        versionPista = TextoMando.Version;
        tutorialEnPista = Hotkeys.TutorialBattle;
        string pista = datos.pie;
        if (usaMandoBatalla && EntradaMando.MostrarGlifos)
            pista = Hotkeys.TutorialBattle ? "" : pista.Replace(TeclaMarcada, GlifosTMP.Etiqueta(GlifoMando.StickDerClic));
        Presentar(pie, pista, atlas, false);
        rayaPie.gameObject.SetActive(pista.Length > 0);
    }
    Color? fondoAnterior;

    internal TextMeshProUGUI Controlador => controlador;

    internal void Preparar(TextMeshProUGUI original, Habilidad habilidad, TMP_SpriteAsset atlas, string descripcion, bool glosario = true, bool iconoDeCampania = false, bool mandoBatalla = false)
    {
        usaMandoBatalla = mandoBatalla;
        interactivo = glosario;
        controlador = original;
        controlador.text = descripcion;
        controlador.enabled = false; // la misma instancia conduce modo/Y; no pinta encima de la retícula
        if (!marco) Crear();
        marco.gameObject.SetActive(true);
        if (TryGetComponent(out Image anteriorFondo))
        {
            if (!fondoAnterior.HasValue) fondoAnterior = anteriorFondo.color;
        }
        if (anteriorFondo != null)
            anteriorFondo.color = Color.clear; // conserva su raycast, no su decoración
        int idioma = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
        if (actual != habilidad || anterior != descripcion || idiomaAnterior != idioma || datos == null)
        {
            actual = habilidad;
            anterior = descripcion;
            idiomaAnterior = idioma;
            datos = Leer(descripcion, idioma);
        }
        icono.sprite = habilidad ? (iconoDeCampania ? habilidad.ObtenerIconoUI() : habilidad.imHab) : null;
        marcoIcono.gameObject.SetActive(icono.sprite != null && datos.titulo.Length > 0);
        string nombreMate = Regex.Replace(datos.titulo, @"<color=#5dade2>", "<color=#C9AB7B>", RegexOptions.IgnoreCase);
        Presentar(titulo, nombreMate, atlas, true);
        Presentar(intro, datos.intro, atlas, true);
        if (datos.intro.Length > 0)
            intro.text = Regex.Replace(intro.text, @"<color=#[0-9a-fA-F]{6,8}>", "<color=#B7A99B>");
        PresentarPista(atlas);

        for (int i = 0; i < datos.chips.Count; i++)
        {
            if (i == chips.Count)
            {
                var borde = Imagen(papel, "Borde del coste", Borde);
                var relleno = Imagen(borde.rectTransform, "Fondo del coste", new Color32(62,42,28,255));
                var campo = Texto(borde.rectTransform, "Coste", TipografiaInterfaz.Datos, 17f,
                    Marfil, TextAlignmentOptions.Center);
                var marcador = new GameObject("Puntos de acción", typeof(RectTransform), typeof(RawImage));
                marcador.transform.SetParent(borde.rectTransform, false);
                var puntos = marcador.GetComponent<RawImage>();
                puntos.raycastTarget = false;
                chips.Add((borde, relleno, campo, puntos));
            }
            var chip = chips[i];
            chip.borde.gameObject.SetActive(true);
            bool costePA = datos.puntosAccion.TryGetValue(i, out string cifra);
            if (costePA && !texturaPuntosAccion)
                texturaPuntosAccion = Resources.Load<Texture2D>(UIContadorAP.RutaAPUsado);
            bool mostrarIcono = costePA && texturaPuntosAccion;
            chip.puntosAccion.texture = mostrarIcono ? texturaPuntosAccion : null;
            chip.puntosAccion.gameObject.SetActive(mostrarIcono);
            chip.borde.name = costePA ? BitacoraTextos.T(
                $"{cifra} puntos de acción", $"{cifra} action points",
                $"{cifra} pontos de ação", $"{cifra} 行动点") : "Borde del coste";
            Presentar(chip.texto, mostrarIcono ? "<b>" + cifra + "</b>" : datos.chips[i], atlas, true);
        }
        for (int i = datos.chips.Count; i < chips.Count; i++) chips[i].borde.gameObject.SetActive(false);

        for (int i = 0; i < datos.filas.Count; i++)
        {
            if (i == filas.Count)
                filas.Add((Texto(papel, "Etiqueta", TipografiaInterfaz.Datos, 18f, Etiqueta),
                           Texto(papel, "Valor", TipografiaInterfaz.Detalle, 18f, Marfil),
                           Imagen(papel, "Separador de fila", Separador)));
            var fila = filas[i];
            Presentar(fila.etiqueta, datos.filas[i].etiqueta, atlas, true);
            string valor = datos.filas[i].valor;
            var atlasValor = atlas;
            if (datos.filas[i].etiqueta.Contains(EnlaceEsfuerzo) && UnidadPuntosEsfuerzo.IsMatch(valor))
            {
                if (!atlasPuntosAccion) atlasPuntosAccion = Resources.Load<TMP_SpriteAsset>(RutaAtlasPARosa);
                string limpio = IconoAPAnterior.Replace(valor, "");
                if (atlasPuntosAccion && atlasPuntosAccion.GetSpriteIndexFromName("ap_usado") >= 0
                    && !limpio.Contains("<sprite"))
                {
                    TextoIconosCombate.NormalizarSpriteAsset(atlasPuntosAccion);
                    valor = UnidadPuntosEsfuerzo.Replace(limpio,
                        "<link=\"skill-term:ap\"><size=105%><sprite name=\"ap_usado\"></size></link>", 1);
                    atlasValor = atlasPuntosAccion;
                }
            }
            Presentar(fila.valor, valor, atlasValor, true);
            fila.raya.gameObject.SetActive(i + 1 < datos.filas.Count);
        }
        for (int i = datos.filas.Count; i < filas.Count; i++)
        {
            filas[i].etiqueta.gameObject.SetActive(false);
            filas[i].valor.gameObject.SetActive(false);
            filas[i].raya.gameObject.SetActive(false);
        }
    }

    internal void OcultarVista()
    {
        if (marco) marco.gameObject.SetActive(false);
        if (controlador) controlador.enabled = true;
        if (fondoAnterior.HasValue && TryGetComponent(out Image fondo)) fondo.color = fondoAnterior.Value;
    }

    void Crear()
    {
        marco = Imagen(transform, "Folio de Ascua • combate", Fondo).rectTransform;
        marco.gameObject.layer = gameObject.layer;
        LibroUI.Cubrir(marco);
        // Textura tenue, nunca la imagen ni el icono del widget de registro.
        var textura = LibroUI.Papel(marco, "Consejo", 0, 0, 1, 1);
        LibroUI.Cubrir(textura.rectTransform);
        textura.color = new Color(.94f, .82f, .73f, .19f);
        Marco(marco, 2, 1f, BordeExterior);
        Marco(marco, 6, .8f, Filete);
        for (int i = 0; i < 4; i++)
        {
            var r = Imagen(marco, "Marca del folio", Borde).rectTransform;
            var a = new Vector2(i & 1, i >> 1);
            r.anchorMin = r.anchorMax = a; r.pivot = Vector2.one * .5f;
            r.sizeDelta = new Vector2(4,4);
            r.anchoredPosition = new Vector2(a.x > 0 ? -7 : 7, a.y > 0 ? -7 : 7);
            r.localRotation = Quaternion.Euler(0,0,45);
        }
        papel = LibroUI.Caja(marco, "Retícula", 0, 0, 1, 1);
        papel.gameObject.layer = gameObject.layer;
        Ubicar(papel,0,0,1,1);
        marcoIcono = Imagen(papel, "Marco del icono", Borde);
        var sombraIcono = Imagen(marcoIcono.rectTransform, "Fondo del icono", Fondo);
        Ubicar(sombraIcono.rectTransform,1,1,28,28);
        icono = Imagen(marcoIcono.rectTransform, "Icono de la habilidad", Color.white);
        Ubicar(icono.rectTransform,2,2,26,26);
        icono.preserveAspect = true;
        rayaCabecera = Imagen(papel, "Filete de cabecera", Borde);
        rayaIntro = Imagen(papel, "Filete de introducción", Filete);
        rayaPie = Imagen(papel, "Filete de pie", Filete);
        titulo = Texto(papel, "Nombre", TipografiaInterfaz.Nombre, 27f, OroTitulo);
        intro = Texto(papel, "Introducción", TipografiaInterfaz.Relato, 18f, TintaNarrativa);
        intro.fontStyle = FontStyles.Italic;
        pie = Texto(papel, "Modo de descripción", TipografiaInterfaz.Detalle, 14f, Tenue, TextAlignmentOptions.TopRight);
    }

    void Presentar(TextMeshProUGUI texto, string contenido, TMP_SpriteAsset atlas, bool glosario)
    {
        bool visible = contenido.Length > 0;
        texto.gameObject.SetActive(visible);
        if (!visible) return;
        texto.spriteAsset = atlas;
        texto.text = TooltipFolioHabilidad.Entintar(contenido);
        texto.raycastTarget = interactivo && glosario && texto.text.Contains("<link=");
        if (texto.raycastTarget) TerminoHoverDetector.AsegurarEn(texto, actual);
    }

    // Maquetación con los tamaños de la malla de TMP. Si la ventana se achica se
    // gana ancho antes de ajustar la retícula: nunca se recortan campos ni el pie.
    internal Vector2 Medir(float ancho, float limiteAlto, bool colocar, float reservaCabecera = 0f)
    {
        ancho = Mathf.Max(140, ancho);
        float interior = ancho - 2 * Margen;
        float interiorCabecera = interior - reservaCabecera;
        float x = Margen, y = 13;
        bool hayTitulo = datos.titulo.Length > 0;
        bool hayIcono = marcoIcono.gameObject.activeSelf;
        float anchoIcono = hayIcono ? 39 : 0;
        float chipsW = 0, chipsH = 0;
        for (int i = 0; i < datos.chips.Count; i++)
        {
            var chip = chips[i];
            float espacioIcono = EspacioIconoChip(i);
            float anchoChip = AnchoChip(i, interiorCabecera);
            chipsW += anchoChip + (i == 0 ? 0 : 6f);
            chipsH = Mathf.Max(chipsH, Mathf.Max(Altura(chip.texto, anchoChip - 14f - espacioIcono),
                espacioIcono > 0 ? LadoIconoPA : 0f) + 8f);
        }
        bool chipsEnOtraLinea = chipsW > 0 && (!hayTitulo ||
            AnchoNatural(titulo) + anchoIcono + chipsW + 13 > interiorCabecera);
        float anchoTitulo = interiorCabecera - anchoIcono - (chipsW > 0 && !chipsEnOtraLinea ? chipsW + 13 : 0);
        float altoTitulo = hayTitulo ? Altura(titulo, anchoTitulo) : 0;
        float cabeceraH = Mathf.Max(hayIcono ? 30 : 0, Mathf.Max(altoTitulo, chipsEnOtraLinea ? 0 : chipsH));
        if (colocar && hayIcono) Ubicar(marcoIcono.rectTransform,x,y+(cabeceraH-30)/2,30,30);
        if (colocar && hayTitulo) Ubicar(titulo.rectTransform,x+anchoIcono,y+(cabeceraH-altoTitulo)/2,anchoTitulo,altoTitulo);
        if (colocar) ColocarChips(x, y, interiorCabecera, cabeceraH, chipsH, chipsEnOtraLinea);
        y += cabeceraH;
        if (chipsEnOtraLinea) y += (cabeceraH > 0 ? 5 : 0) + AltoChipsEnLineas(interiorCabecera, chipsH);
        bool cabecera = y > 13;
        if (cabecera)
        {
            if (colocar) Ubicar(rayaCabecera.rectTransform, x, y + 5, interior, 1);
            y += 11;
        }
        if (colocar)
        {
            rayaCabecera.gameObject.SetActive(cabecera);
            rayaIntro.gameObject.SetActive(datos.intro.Length != 0 && datos.filas.Count > 0);
        }
        if (datos.intro.Length != 0)
        {
            float h = Altura(intro, interior);
            if (colocar)
            {
                Ubicar(intro.rectTransform,x,y,interior,h);
                Ubicar(rayaIntro.rectTransform,x,y+h+3,interior,1);
            }
            y += h + 9;
        }

        float mayor = 0;
        for (int i = 0; i < datos.filas.Count; i++)
            if (datos.filas[i].etiqueta.Length > 0) mayor = Mathf.Max(mayor, AnchoNatural(filas[i].etiqueta));
        float col = Mathf.Clamp(mayor + 11, interior * .29f, interior * .43f);
        for (int i = 0; i < datos.filas.Count; i++)
        {
            var fila = filas[i];
            bool tieneEtiqueta = datos.filas[i].etiqueta.Length > 0;
            float w = tieneEtiqueta ? interior - col : interior;
            float alto = Mathf.Max(tieneEtiqueta ? Altura(fila.etiqueta, col - 10) : 0, Altura(fila.valor, w));
            if (colocar)
            {
                if (tieneEtiqueta) Ubicar(fila.etiqueta.rectTransform,x,y+2,col-10,alto);
                Ubicar(fila.valor.rectTransform,x+(tieneEtiqueta?col:0),y+2,w,alto);
                Ubicar(fila.raya.rectTransform,x,y+alto+4,interior,1);
            }
            bool esfuerzoFinal = i == datos.filas.Count - 1 &&
                datos.filas[i].etiqueta.Contains(EnlaceEsfuerzo);
            y += alto + (esfuerzoFinal ? 4f : 5f);
        }
        if (pie.gameObject.activeSelf)
        {
            bool esfuerzoFinal = datos.filas.Count > 0 &&
                datos.filas[datos.filas.Count - 1].etiqueta.Contains(EnlaceEsfuerzo);
            y += esfuerzoFinal ? 2f : 5f;
            float h = Altura(pie, interior);
            if (colocar)
            {
                Ubicar(rayaPie.rectTransform,x,y,interior,1);
                Ubicar(pie.rectTransform,x,y+6,interior,h);
            }
            y += h + 6;
        }
        float natural = y + 11;
        float escala = Mathf.Clamp01(limiteAlto / Mathf.Max(natural,1));
        if (colocar)
        {
            Ubicar(papel, (ancho-ancho*escala)/2f, 0, ancho, natural);
            papel.localScale = new Vector3(escala, escala, 1);
        }
        return new Vector2(ancho, natural * escala);
    }

    float AltoChipsEnLineas(float interior, float alto)
    {
        float x = 0, y = alto;
        for (int i = 0; i < datos.chips.Count; i++)
        {
            float w = AnchoChip(i, interior);
            if (x > 0 && x + w > interior) { x = 0; y += alto + 4; }
            x += w + 6;
        }
        return y;
    }

    void ColocarChips(float x, float y, float interior, float cabecera, float alto, bool envolver)
    {
        float derecha = x + interior, cursor = derecha;
        float baseY = envolver ? y + cabecera + (cabecera > 0 ? 5 : 0) : y + (cabecera - alto) / 2;
        for (int i = datos.chips.Count - 1; i >= 0; i--)
        {
            var chip = chips[i];
            float w = AnchoChip(i, interior);
            if (envolver && cursor < derecha && cursor - w < x) { cursor = derecha; baseY += alto + 4; }
            Ubicar(chip.borde.rectTransform,cursor-w,baseY,w,alto);
            Ubicar(chip.relleno.rectTransform,1,1,w-2,alto-2);
            float espacioIcono = EspacioIconoChip(i);
            Ubicar(chip.texto.rectTransform,7,2,w-14-espacioIcono,alto-4);
            if (espacioIcono > 0)
                Ubicar(chip.puntosAccion.rectTransform, w-7-LadoIconoPA, (alto-LadoIconoPA)*.5f, LadoIconoPA, LadoIconoPA);
            cursor -= w+6;
        }
    }

    float EspacioIconoChip(int i) => chips[i].puntosAccion.gameObject.activeSelf ? LadoIconoPA + HuecoIconoPA : 0f;
    float AnchoChip(int i,float limite) => Mathf.Min(limite, Mathf.Max(49, AnchoNatural(chips[i].texto) + 14 + EspacioIconoChip(i)));
    static float AnchoNatural(TextMeshProUGUI t) => t.GetPreferredValues(t.text, 9999, 0).x;
    static float Altura(TextMeshProUGUI t, float w)
        => Mathf.Ceil(t.GetPreferredValues(t.text, Mathf.Max(12, w), 0).y) + 1;

    static TextMeshProUGUI Texto(Transform padre, string nombre, TMP_FontAsset fuente, float tamano, Color color,
        TextAlignmentOptions alineacion = TextAlignmentOptions.TopLeft)
    {
        // TMP no calcula métricas válidas antes de Awake. El Folio se prepara
        // mientras sus dos paneles están inactivos para elegir dónde mostrarlo.
        // Inicializar sólo el nuevo texto en una raíz activa, sin mostrar el panel.
        bool dormido = !padre.gameObject.activeInHierarchy;
        var caja = LibroUI.Caja(dormido ? null : padre,nombre,0,0,1,1);
        var t = caja.gameObject.AddComponent<TextMeshProUGUI>();
        if (dormido) caja.SetParent(padre, false);
        t.gameObject.layer = padre.gameObject.layer;
        TipografiaInterfaz.Asignar(t,fuente);
        t.fontSize=tamano; t.color=color; t.alignment=alineacion; t.richText=true;
        t.overflowMode=TextOverflowModes.Overflow; t.textWrappingMode=TextWrappingModes.Normal;
        t.margin=Vector4.zero; t.raycastTarget=false;
        EscaladoFuentesGlobal.RegistrarTamanoBase(t);
        return t;
    }

    static Image Imagen(Transform padre, string nombre, Color tinta)
    {
        var imagen = LibroUI.Imagen(padre,nombre,0,0,1,1,null,tinta);
        imagen.gameObject.layer = padre.gameObject.layer;
        return imagen;
    }

    static void Marco(RectTransform padre, float s, float grosor, Color c)
    {
        Tramo(padre,Vector2.up,Vector2.one,new Vector2(s,-s-grosor),new Vector2(-s,-s),c);
        Tramo(padre,Vector2.zero,Vector2.right,new Vector2(s,s),new Vector2(-s,s+grosor),c);
        Tramo(padre,Vector2.zero,Vector2.up,new Vector2(s,s),new Vector2(s+grosor,-s),c);
        Tramo(padre,Vector2.right,Vector2.one,new Vector2(-s-grosor,s),new Vector2(-s,-s),c);
    }

    static void Tramo(RectTransform padre, Vector2 desde, Vector2 hasta, Vector2 min, Vector2 max, Color c)
    {
        var r = Imagen(padre,"Filete del folio",c).rectTransform;
        r.anchorMin=desde; r.anchorMax=hasta; r.offsetMin=min; r.offsetMax=max;
    }

    static void Ubicar(RectTransform r,float x,float y,float ancho,float alto)
    {
        r.anchorMin = r.anchorMax = r.pivot = Vector2.up;
        r.anchoredPosition = new Vector2(x,-y);
        r.sizeDelta = new Vector2(Mathf.Max(1,ancho),Mathf.Max(1,alto));
    }
}

