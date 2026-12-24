using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static BitacoraTextos;

// Una sola vista para la ruta, las lecciones tácticas y las ayudas contextuales.
// Los eventos del juego siguen siendo la autoridad para completar una acción.
[DefaultExecutionOrder(-9800)]
internal sealed class TutorialAscua : MonoBehaviour
{
    internal readonly struct Ficha
    {
        internal readonly string id, titulo, cuerpo, orden, voz;
        internal Ficha(string[] fila)
        {
            id = fila[0];
            titulo = fila[1];
            cuerpo = fila[2];
            orden = fila.Length > 3 ? fila[3] : "";
            voz = fila.Length > 4 ? fila[4] : "";
        }
    }

    static readonly Dictionary<string, Ficha> fichas = new Dictionary<string, Ficha>();
    static int idioma = -1;
    internal static bool Leer(string id, out Ficha ficha)
    {
        if (idioma != Idioma)
        {
            idioma = Idioma;
            fichas.Clear();
            var fuente = Resources.Load<TextAsset>("Tutoriales/Ascua/" + T("es", "en", "pt", "zh"));
            if (fuente != null)
                foreach (string linea in fuente.text.Split('\n'))
                {
                    string[] fila = linea.Trim().Split('|');
                    if (fila.Length >= 3) fichas[fila[0]] = new Ficha(fila);
                }
        }
        if (!fichas.TryGetValue(id, out ficha)) return false;
        if (id is "prebatalla2" or "prebatalla3" or "postbatalla2")
        {
            var pj = CampaignManager.Instance?.scMenuPersonajes?.listaPersonajes?.Find(p=>p && p.IDClase==4);
            string nombre = pj && !string.IsNullOrWhiteSpace(pj.sNombre) ? pj.sNombre : T("el Acechador","the Stalker","o Espreitador","潜行者");
            ficha = new Ficha(new[]{id,ficha.titulo,ficha.cuerpo.Replace("{pj}",nombre),ficha.orden.Replace("{pj}",nombre)});
        }
        return true;
    }

    static readonly Color marfil = new Color32(255, 241, 215, 255);
    static readonly Color oro = new Color32(255, 207, 121, 255);
    internal static Texture2D Arte(string nombre) => Resources.Load<Texture2D>("Tutoriales/Ascua/" + nombre);
    internal RectTransform caja;
    internal string Id { get; private set; }
    RawImage fondo, retrato, separador, banda, filete;
    TextMeshProUGUI punto;
    TextMeshProUGUI titulo, cuerpo, orden, autor, voz, principal, alterna, sonido, repetir, consulta, plegar;
    Action repasar;
    bool plegado;
    Ficha datos;
    Action avance, secundaria, silenciar, reproducir;
    string otroTexto, relato;
    float escala;
    bool compacto, mudo, recorrerConMando;
    string rotuloVuelta;
    AtajoBotonMando confirmarMando, volverMando;
    readonly List<Selectable> controles = new();
    int anchoAnterior, altoAnterior;

    static RectTransform Pieza(Transform padre, string nombre)
    {
        var r = (RectTransform)new GameObject(nombre, typeof(RectTransform)).transform;
        r.SetParent(padre, false);
        r.anchorMin = r.anchorMax = r.pivot = Vector2.up;
        return r;
    }

    static void Lugar(RectTransform r, float x, float y, float w, float h)
    {
        r.anchoredPosition = new Vector2(x, -y);
        r.sizeDelta = new Vector2(w, h);
    }

    RawImage Imagen(string nombre, Texture textura)
    {
        var i = Pieza(caja, nombre).gameObject.AddComponent<RawImage>();
        i.texture = textura;
        i.raycastTarget = false;
        return i;
    }

    static TextMeshProUGUI Letras(Transform padre, string nombre, TMP_FontAsset fuente, float tam, Color tono)
    {
        var t = Pieza(padre, nombre).gameObject.AddComponent<TextMeshProUGUI>();
        TipografiaInterfaz.Asignar(t, fuente);
        t.fontSize = tam;
        t.color = tono;
        t.alignment = TextAlignmentOptions.MidlineLeft;
        t.raycastTarget = false;
        t.enableAutoSizing = false;
        EscaladoFuentesGlobal.RegistrarTamanoBase(t);
        return t;
    }

    TextMeshProUGUI Boton(string nombre, Action pulsar, bool lleno = false)
    {
        var b = Imagen(nombre, lleno ? Arte("Boton") : Texture2D.whiteTexture);
        b.raycastTarget = true;
        if (!lleno) b.color = new Color(0.32f, 0.19f, 0.08f, .25f);
        var control = b.gameObject.AddComponent<Button>();
        control.targetGraphic = b;
        controles.Add(control);
        RespuestaSonoraUI.Vincular(control,"Pulso");
        var colores = control.colors;
        colores.highlightedColor = colores.selectedColor = new Color(1, .84f, .55f);
        control.colors = colores;
        control.onClick.AddListener(() => pulsar());
        var t = Letras(b.transform, "Texto", lleno ? TipografiaInterfaz.Nombre : TipografiaInterfaz.Datos, lleno ? 24 : 21, oro);
        t.alignment = TextAlignmentOptions.Center;
        t.rectTransform.anchorMax = Vector2.one;
        t.rectTransform.anchorMin = Vector2.zero;
        t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;
        return t;
    }

    internal static TutorialAscua Instalar(RectTransform r)
    {
        if (r.TryGetComponent<TutorialAscua>(out var previa)) return previa;
        var v = r.gameObject.AddComponent<TutorialAscua>();
        v.caja = r;
        foreach (Graphic g in r.GetComponents<Graphic>()) g.enabled = false;
        foreach (Transform h in r)
            if (!h.name.StartsWith("FLECHA", StringComparison.Ordinal))
                h.gameObject.SetActive(false);
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
        v.fondo = v.Imagen("Cuero", Arte("Fondo"));
        v.fondo.raycastTarget = true;
        v.retrato = v.Imagen("Retrato", Arte("Consejero"));
        v.separador = v.Imagen("Filete", Resources.Load<Texture2D>("Ascua/Separador"));
        v.separador.color = oro;
        v.autor = Letras(r, "Contramaestre", TipografiaInterfaz.Rotulo, 22, oro);
        v.voz = Letras(r, "Parlamento", TipografiaInterfaz.Relato, 22, new Color32(248,215,165,255));
        v.voz.fontStyle = FontStyles.Italic;
        v.titulo = Letras(r, "Encabezado", TipografiaInterfaz.Nombre, 30, new Color32(222,174,109,255));
        v.cuerpo = Letras(r, "Regla", TipografiaInterfaz.Datos, 23, marfil);
        v.banda = v.Imagen("Franja", Texture2D.whiteTexture);
        v.banda.color = new Color32(107,48,18,130);
        v.filete = v.Imagen("Acento", Texture2D.whiteTexture);
        v.filete.color = oro;
        v.punto = Letras(r,"Punto",TipografiaInterfaz.Datos,24,oro);
        v.orden = Letras(r, "Consigna", TipografiaInterfaz.Nombre, 23, oro);
        v.principal = v.Boton("AscuaContinuar", () => v.avance?.Invoke(), true);
        v.confirmarMando = AtajoBotonMando.Principal(v.principal.transform.parent);
        v.volverMando = AtajoBotonMando.Volver(v.principal.transform.parent);
        v.volverMando.enabled = false;
        v.alterna = v.Boton("AscuaConsulta", () => v.secundaria?.Invoke());
        v.sonido = v.Boton("AscuaVoz", () => v.silenciar?.Invoke());
        v.repetir = v.Boton("AscuaRepetir", () => v.reproducir?.Invoke());
        v.consulta = v.Boton("Repasar", () => v.repasar?.Invoke());
        v.consulta.fontSize = 30;
        v.plegar = v.Boton("Relato", () => { v.plegado = !v.plegado; v.Dibujar(); });
        return v;
    }

    internal void Mostrar(Ficha ficha, Action continuar, string opcion = null, Action otra = null,
        string narracion = null, Action mute = null, Action replay = null, bool silenciado = false, bool breve = false, Action anterior = null,
        string vuelta = null, bool navegar = false)
    {
        rotuloVuelta = vuelta;
        recorrerConMando = navegar || vuelta != null;
        volverMando.enabled = vuelta != null;
        confirmarMando.enabled = vuelta == null;
        RespuestaSonoraUI.Vincular(principal.GetComponentInParent<Button>(true), vuelta != null ? "Cierre" : "Pulso");
        repasar = anterior;
        plegado = false;
        datos = ficha;
        Id = ficha.id;
        avance = continuar;
        otroTexto = opcion;
        secundaria = otra;
        relato = narracion ?? ficha.voz;
        silenciar = mute;
        reproducir = replay;
        mudo = silenciado;
        compacto = breve;
        Dibujar();
        if (recorrerConMando && avance != null) AtajoBotonMando.Enfocar(principal.transform.parent);
    }

    internal void EnfocarConsulta(bool repaso)
    {
        AtajoBotonMando.Enfocar((repaso ? consulta : alterna).transform.parent);
    }

    // El ensayo del editor recorre idiomas sin cambiar las preferencias del jugador.
    internal string idiomaEnsayo;
    internal string Rotulo(string es, string en, string pt, string zh) => idiomaEnsayo switch
    {
        "en" => en, "pt" => pt, "zh" => zh, "es" => es,
        _ => T(es, en, pt, zh)
    };

    internal void Silencio(bool valor)
    {
        mudo = valor;
        sonido.text = valor ? Rotulo("Activar", "Unmute", "Ativar", "开启") : Rotulo("Silenciar", "Mute", "Silenciar", "静音");
    }

    static float Escribir(TextMeshProUGUI t, string s, float x, float y, float w)
    {
        t.gameObject.SetActive(!string.IsNullOrEmpty(s));
        if (!t.gameObject.activeSelf) return 0;
        t.text = s;
        float h = Mathf.Ceil(t.GetPreferredValues(s, w - 6, Mathf.Infinity).y) + 6;
        Lugar(t.rectTransform, x, y, w, h);
        return h;
    }

    static void Control(TextMeshProUGUI t, string s, float x, float y, float w, float h)
    {
        var r = (RectTransform)t.transform.parent;
        r.gameObject.SetActive(!string.IsNullOrEmpty(s));
        t.text = s ?? "";
        Lugar(r, x, y, w, h);
    }

    static string QuitarComillasExteriores(string texto)
    {
        string cita = texto.Trim();
        while (cita.Length >= 2)
        {
            char abrir = cita[0], cerrar = cita[cita.Length - 1];
            if (!((abrir == '"' && cerrar == '"') || (abrir == '«' && cerrar == '»') ||
                  (abrir == '“' && cerrar == '”') || (abrir == '「' && cerrar == '」') ||
                  (abrir == '『' && cerrar == '』'))) break;
            cita = cita.Substring(1, cita.Length - 2).Trim();
        }
        return cita;
    }

    void Dibujar()
    {
        escala = EscaladoFuentesGlobal.EscalaDeDibujo;
        anchoAnterior = Screen.width;
        altoAnterior = Screen.height;
        bool tieneRelato = !string.IsNullOrWhiteSpace(relato);
        bool habla = tieneRelato && !plegado;
        float w = habla ? 668 : compacto ? 524 : 558;
        const float x = 32;
        float interior = w - 2*x, y = 24;
        retrato.gameObject.SetActive(habla);
        separador.gameObject.SetActive(habla);
        autor.gameObject.SetActive(habla);
        voz.gameObject.SetActive(habla);
        Silencio(mudo);
        Control(plegar, tieneRelato ? (plegado ? "+" : "–") : null, w-x-43, y, 43, 43);
        Control(sonido, habla && silenciar != null ? sonido.text : null, w-x-164, y, 116, 43);
        Control(repetir, habla && reproducir != null ? Rotulo("Repetir", "Replay", "Repetir", "重播") : null, w-x-277, y, 108, 43);
        if (habla)
        {
            Lugar(retrato.rectTransform, x-4, y-6, 58, 58);
            float cabecera=Escribir(autor, Rotulo("Contramaestre","Steward","Contramestre","领队"),x+65,y+4,interior-65-(silenciar!=null?280:48));
            y+=Mathf.Max(55,cabecera+10);
            y+=Escribir(voz,"«"+QuitarComillasExteriores(relato)+"»",x,y,interior);
            Lugar(separador.rectTransform,x,y+2,interior,12);
            y+=20;
        }
        int reserva = plegado ? 50 : 0;
        Control(consulta, repasar == null ? null : "‹", w-x-44-reserva, y, 44, 43);
        float tituloH=Escribir(titulo,datos.titulo,x,y,interior-reserva-(repasar==null?0:50));
        y+=Mathf.Max(tituloH,plegado||repasar!=null ? 43:0)+4;
        y+=Escribir(cuerpo,datos.cuerpo,x,y,interior);
        banda.gameObject.SetActive(!string.IsNullOrEmpty(datos.orden));
        filete.gameObject.SetActive(banda.gameObject.activeSelf);
        punto.gameObject.SetActive(banda.gameObject.activeSelf);
        float alto=Escribir(orden,datos.orden,x+39,y+17,interior-49);
        if(alto>0)
        {
            Lugar(banda.rectTransform,x,y+9,interior,alto+16);
            Lugar(filete.rectTransform,x,y+9,4,alto+16);
            Escribir(punto,"•",x+15,y+17,22);
            y+=alto+25;
        }
        if(avance!=null||secundaria!=null)y+=12;
        Control(principal,avance!=null ? rotuloVuelta ?? Rotulo("Continuar  ›","Continue  ›","Continuar  ›","继续  ›"):null,x,y,205,52);
        Control(alterna,otroTexto,avance==null?x:x+218,y,avance==null?interior:interior-218,52);
        if(avance!=null||secundaria!=null)y+=52;
        y+=26;
        caja.sizeDelta = new Vector2(w,y);
        Lugar(fondo.rectTransform,0,0,w,y);
        Ajustar();
    }

    void Ajustar()
    {
        float h = Mathf.Max(1, Screen.height);
        float px = Mathf.Max(.46f, Mathf.Min(Screen.width / 1920f, h / 1080f) * (compacto ? .84f : .86f)) * AccessibilitySettings.FactorInterfaz(AccessibilitySettings.EscalaInterfaz);
        px = Mathf.Min(px, Screen.width * .40f / caja.rect.width);
        px = Mathf.Min(px, h * .81f / caja.rect.height);
        caja.localScale = Vector3.one * (px / Mathf.Max(.001f, Mathf.Abs(caja.parent.lossyScale.x)));
    }

    internal void Ubicar(bool derecha, float altura = .52f, Rect? evitar = null, float bajarEnAlturas = 0f)
    {
        Ajustar();
        var mitad = caja.rect.size * (.5f * Mathf.Abs(caja.lossyScale.x));
        float margen = Screen.height * .028f;
        if (Id == "mov4") altura = .48f;
        float y = Mathf.Clamp(Screen.height * altura, mitad.y + margen, Screen.height - mitad.y - margen);
        if (Id != null && (Id.StartsWith("Paso",StringComparison.Ordinal) || Id.StartsWith("Espada",StringComparison.Ordinal) || Id.StartsWith("Distra",StringComparison.Ordinal) || Id.StartsWith("Terminar",StringComparison.Ordinal)))
            y = Mathf.Max(mitad.y + Screen.height * .145f, Screen.height * .265f);
        y = Mathf.Max(mitad.y + margen, y - mitad.y * 2f * bajarEnAlturas);
        float x = margen + mitad.x;
        if (derecha) x = Screen.width - x;
        if (evitar.HasValue && new Rect(new Vector2(x, y) - mitad, mitad * 2).Overlaps(evitar.Value))
            x = Screen.width - x;
        caja.position = new Vector3(x, y, caja.position.z);
    }

    void Update()
    {
        if (!recorrerConMando || OpcionesCargarPlayerPrefsUI.HayAbierta || EntradaTextoUI.BloquearAtajos ||
            !AtajoBotonMando.RecibiriaClic(principal.transform.parent)) return;
        if (rotuloVuelta != null && EntradaMando.EscapeDown())
        {
            EntradaMando.ConsumirEscape();
            SonidoInterfaz.Pedir("Cierre");
            avance?.Invoke();
            return;
        }
        if (EntradaMando.HayMando) AtajosOpcionesMando.ReservarCruceta();
        AtajoBotonMando.RecorrerPanel(controles);
    }

    void LateUpdate()
    {
        if (Id != null && (anchoAnterior != Screen.width || altoAnterior != Screen.height || escala != EscaladoFuentesGlobal.EscalaDeDibujo))
            Dibujar();
    }
}

