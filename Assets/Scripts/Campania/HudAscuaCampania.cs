using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static BitacoraTextos;

// Solo elementos del HUD de campaña. Las imágenes de escena siguen siendo la base.
public sealed partial class HudAscuaCampania : MonoBehaviour
{
    readonly Dictionary<string, Sprite> arte = new();
    readonly List<Foco> focos = new();
    readonly List<Consejo> ayudas = new();
    Consejo ayudaAliento;
    readonly List<Transform> fichas = new();
    Transform lista;
    TextMeshProUGUI distancia, titulo, detalle;
    Image vapor, halo;
    readonly Image[] tramos = new Image[4];
    int nivel, idioma = -1;
    float horas = float.NaN;
    bool suspendido;
    static readonly Color marfil = new Color32(248,232,201,255);
    static readonly Color oro = new Color32(235,193,129,255);
    static readonly Color[] tintas = {new Color32(178,215,166,255), oro,
        new Color32(255,155,103,255), new Color32(255,114,100,255)};

    public static void Instalar(TextMeshProUGUI dato)
    {
        if (!dato || !dato.transform.parent || !dato.transform.parent.parent) return;
        Transform raiz = dato.transform.parent.parent;
        if (raiz.GetComponent<HudAscuaCampania>()) return;
        raiz.gameObject.AddComponent<HudAscuaCampania>().Preparar(dato);
    }

    Sprite Arte(string nombre)
    {
        if (arte.TryGetValue(nombre, out var sprite)) return sprite;
        var archivo = Resources.Load<TextAsset>("HudAscua/" + nombre);
        if (!archivo) { Debug.LogWarning("Falta HudAscua/" + nombre); return null; }
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Trilinear;
        if (!tex.LoadImage(archivo.bytes, true)) { Destroy(tex); return null; }
        sprite = Sprite.Create(tex, new Rect(0,0,tex.width,tex.height), Vector2.one*.5f,
            100, 0, SpriteMeshType.FullRect, nombre=="Consejo" ? Vector4.one*36 : Vector4.zero);
        sprite.name = nombre;
        arte.Add(nombre, sprite);
        return sprite;
    }

    void OnDestroy()
    {
        foreach (var s in arte.Values) if (s) { Destroy(s.texture); Destroy(s); }
    }

    static RectTransform Hijo(Transform padre, string nombre)
    {
        var r = new GameObject(nombre,typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(padre,false);
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.sizeDelta = r.anchoredPosition = Vector2.zero;
        return r;
    }

    static void Pos(RectTransform r,float x,float y,float w,float h)
    {
        r.anchorMin = r.anchorMax = r.pivot = Vector2.one*.5f;
        r.anchoredPosition = new Vector2(x,y);
        r.sizeDelta = new Vector2(w,h);
    }

    Image Capa(Transform padre, string nombre)
    {
        var img = Hijo(padre,"Ascua · "+nombre).gameObject.AddComponent<Image>();
        img.raycastTarget = false;
        if (nombre!="Tramo") img.sprite = Arte(nombre);
        return img;
    }

    void Marco(string ruta, string nombre)
    {
        var sitio = transform.Find(ruta);
        if (sitio) Capa(sitio,nombre);
    }

    void Preparar(TextMeshProUGUI dato)
    {
        const string arriba="V2-BarraSuperior/", equipo="V2-BarraPersonajes/",
            menu="V2-BarraSubmenus/", viaje="V2-PanelViaje/";
        Marco(arriba+"TopBarImagen","Cabecera");
        Marco(equipo+"ImagenPanel","Compania");
        Marco(menu+"ImagenFondoSubmenus","Libros");
        Marco(menu+"ImagenFondoSubmenus/Cresta Lunar","Lunas");
        Marco(viaje+"UIImagenFrente","Viaje");
        lista = transform.Find(equipo+"ListaPersonajes");
        foreach (string ruta in new[]{arriba+"CEsperanza/Esperanza",arriba+"CCiviles/Civiles",
            arriba+"CSuministros/Suministros",arriba+"CMateriales/Materiales",arriba+"COro/Oro",
            arriba+"CPresagios/Oro",arriba+"CClima/Clima",arriba+"UIDescripcionZona/NombreZonatxt",
            equipo+"TodosDescansar",equipo+"TodosGuardia",menu+"BotonDiario",menu+"BotonMejoras",
            menu+"BotonSequitos",viaje+"CCarga/Bueyes",viaje+"CFatiga/Fatiga",
            viaje+"btnAntorcha","btnOpciones"})
        {
            var t=transform.Find(ruta) as RectTransform;
            if (!t) continue;
            focos.Add(new Foco(t,this));
        }
        foreach (string ruta in new[]{arriba+"CEsperanza",arriba+"CCiviles",arriba+"CSuministros",
            arriba+"CMateriales",arriba+"COro",arriba+"CPresagios",arriba+"CClima/Clima","Clima",
            viaje+"btnAntorcha",viaje+"TooltipCFatiga",viaje+"TooltipCarga",arriba+"DescZona/Contenido","AlientoNegroWidget"})
        {
            var t=transform.Find(ruta.Contains("Tooltip") || ruta.EndsWith("Contenido")?ruta:ruta+"/Tooltip");
            if (!t || !t.TryGetComponent<Image>(out var fondo)) continue;
            var texto=t.GetComponentInChildren<TextMeshProUGUI>(true);
            if (!texto) continue;
            var consejo=new Consejo(fondo,texto,LibroUI.Arte("Consejo") ?? Arte("Consejo"),ruta=="AlientoNegroWidget",
                ruta.StartsWith(arriba+"C") && !ruta.Contains("Clima"));
            ayudas.Add(consejo);
            if(ruta=="AlientoNegroWidget") ayudaAliento=consejo;
        }
        foreach(string ruta in new[]{menu+"txtSequitos",menu+"txtCaravana",menu+"txtBitacora",
            arriba+"UIDescripcionZona/NombreZonatxt",equipo+"CantidadPersonajesTXT"})
        {
            var t=transform.Find(ruta);
            if (t && t.TryGetComponent<TextMeshProUGUI>(out var rotulo)) {
                rotulo.color=marfil; rotulo.characterSpacing=1.4f;
            }
        }
        Aliento(dato);
    }

    sealed class Foco
    {
        readonly RectTransform rect;
        readonly Image original;
        Image reflejo, flecha;
        TMP_Text nombre;
        Color reposo;
        Shadow sombra;
        readonly bool campamento,esperanza;
        readonly string acceso;
        float valor;
        readonly HudAscuaCampania hud;
        public Foco(RectTransform r,HudAscuaCampania hud){
            this.hud=hud;
            rect=r; original=r.GetComponent<Image>();
            esperanza=r.name=="Esperanza";campamento=r.name=="RellenoCirculoFondoDescanso";
            acceso=r.name switch{"BotonDiario"=>"Bitacora","BotonMejoras"=>"Caravana","BotonSequitos"=>"Sequito",
                "RellenoCirculoFondoDescanso"=>"Fogata",_=>null};
        }
        void Preparar(){
            var pieza=campamento?rect.Find("Acampar") as RectTransform:rect;
            if(!pieza)return;
            var s=esperanza?hud.Arte("Luz"):acceso!=null?LibroUI.Arte("Boton"+acceso+"Luz"):original?original.overrideSprite:null;
            if(!s)return;
            reflejo=LibroUI.Imagen(pieza,"Reflejo",0,0,1,1,s,Color.clear);
            LibroUI.Cubrir(reflejo.rectTransform);
            reflejo.preserveAspect=!esperanza;
            if(esperanza)reflejo.transform.SetAsFirstSibling();
            if(acceso!=null){
                var label=campamento?rect.Find("txt"):rect.parent.Find("txt"+(acceso=="Sequito"?"Sequitos":acceso));
                if(label && label.TryGetComponent<TMP_Text>(out nombre)){
                    reposo=nombre.color;
                    sombra=label.gameObject.AddComponent<Shadow>();
                    sombra.effectDistance=new Vector2(0,-1.2f);sombra.effectColor=Color.clear;
                }
            }
            if(rect.name=="Suministros"||rect.name=="Materiales"){
                // El tinte rojo del Selectable ocultaba el dibujo original.
                if(rect.TryGetComponent<Selectable>(out var boton))boton.transition=Selectable.Transition.None;
                flecha=LibroUI.Imagen(rect,"Soltar",0,0,22,22,LibroUI.Arte("FlechaSoltar"),Color.clear);
                flecha.rectTransform.anchorMin=flecha.rectTransform.anchorMax=new Vector2(.5f,1);
                flecha.rectTransform.anchoredPosition=new Vector2(0,6);
            }
        }
        public void Actualizar(Vector2 raton,Camera cam,float dt){
            if(!rect||!rect.gameObject.activeInHierarchy)return;
            bool dentro=RectTransformUtility.RectangleContainsScreenPoint(rect,raton,cam);
            if(!dentro && valor==0)return;
            if(!reflejo)Preparar();
            if(!reflejo)return;
            if(dentro && valor==0)LibroUI.Sonar("Roce");
            float nuevo=Mathf.MoveTowards(valor,dentro?1:0,dt*7);
            if(flecha){
                var cm=CampaignManager.Instance;
                bool puede=cm && (rect.name=="Suministros"?cm.GetSuministrosActuales()>=5:cm.GetMaterialesActuales()>=2);
                flecha.color=new Color(1,1,1,puede?nuevo:0);
                if(original)original.color=Color.white;
            }
            if(nuevo==valor && !flecha)return;
            valor=nuevo;
            float u=Mathf.SmoothStep(0,1,valor);
            if(acceso!=null){
                reflejo.color=new Color(1,1,1,u);
                if(nombre){
                    nombre.color=Color.Lerp(reposo,new Color32(255,232,161,255),u);
                    sombra.effectColor=new Color(1,.59f,.14f,u*(campamento?.8f:.5f));
                }
            }else if(esperanza){
                reflejo.color=new Color(1,.89f,.62f,.33f*u);
                reflejo.rectTransform.localScale=Vector3.one*(.8f+.55f*u);
            }else{
                if(original)reflejo.sprite=original.overrideSprite;
                reflejo.color=new Color(1,.83f,.47f,.32f*u);
                if(original)original.canvasRenderer.SetColor(Color.Lerp(Color.white,new Color(1.55f,1.42f,1.16f),u));
            }
        }
    }

    static Sprite candado;
    static Sprite CandadoActividad()
    {
        if(candado)return candado;
        // Contorno oscuro y bocallave recortada para que se lea incluso sobre iconos claros.
        var textura=new Texture2D(64,72,TextureFormat.RGBA32,true){name="Actividad fijada",wrapMode=TextureWrapMode.Clamp};
        Color32 tinta=new Color32(38,22,8,255), oroClaro=new Color32(255,218,86,255);
        for(int y=0;y<72;y++)
        for(int x=0;x<64;x++){
            float u=Mathf.Abs(x-31.5f), v=y-23;
            float arco=Mathf.Sqrt(u*u+Mathf.Pow(Mathf.Max(0,y-47),2));
            bool asa=y>=35 && arco>=6 && arco<=23;
            bool caja=u<=30 && Mathf.Abs(v)<=21 && u+Mathf.Abs(v)<=46;
            bool metal=(y>=35 && arco>=11 && arco<=18)
                || (u<=25 && Mathf.Abs(v)<=16 && u+Mathf.Abs(v)<=38);
            bool llave=u*u+(v-3)*(v-3)<38 || (u<3.5f && v>=-9 && v<=3);
            textura.SetPixel(x,y,metal && !llave ? oroClaro : caja || asa ? tinta : Color.clear);
        }
        textura.Apply(true,true);
        candado=Sprite.Create(textura,new Rect(0,0,64,72),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        return candado;
    }

    void Retratos()
    {
        if (!lista) return;
        for (int i=fichas.Count-1;i>=0;i--) if (!fichas[i]) fichas.RemoveAt(i);
        for(int i=0;i<lista.childCount;i++)
        {
            var t=lista.GetChild(i);
            if (fichas.Contains(t)) continue;
            var marco=t.Find("Marco");
            if (!marco) continue;
            // Dimensiones de la tarjeta de la maqueta en el espacio local del prefab.
            // La grilla ya define el tamaño final. También quedan dentro de la celda
            // el área interactiva y los avisos anclados a los extremos del prefab.
            t.localScale=Vector3.one;
            void Tarjeta(string ruta,float x,float y,float ancho,float alto){
                var r=t.Find(ruta) as RectTransform;
                if(!r)return;
                r.localScale=Vector3.one;
                Pos(r,x,y,ancho,alto);
            }
            foreach(string n in new[]{"Marcosombra","Marcosombra2","FondoRetrato"}){
                var sombra=t.Find(n);
                if(sombra && sombra.TryGetComponent<Image>(out var borde))borde.enabled=false;
            }
            if(marco.TryGetComponent<Image>(out var marcoImagen)){
                marcoImagen.sprite=LibroUI.Arte("BaseRetrato");
                marcoImagen.type=Image.Type.Simple;marcoImagen.color=Color.white;
                marcoImagen.preserveAspect=false;marcoImagen.raycastTarget=false;
                marco.SetAsFirstSibling();
            }
            Tarjeta("Marco",0,0,111,133);
            Tarjeta("RetratoMask",0,10,101,102);
            Tarjeta("Retrato",0,10,101,102);
            Tarjeta("Vida",0,10,101,102);
            Tarjeta("Muerto",0,10,101,102);
            Tarjeta("Seleccionado",0,0,127,149);
            var sel=t.Find("Seleccionado");
            if(sel&&sel.TryGetComponent<Image>(out var marcoActivo)){
                marcoActivo.sprite=LibroUI.Arte("FocoRetrato");
                marcoActivo.type=Image.Type.Simple;marcoActivo.color=Color.white;
                marcoActivo.raycastTarget=false;
            }
            Tarjeta("BotonFuncional",0,0,111,133);
            Tarjeta("Nombre",0,-53,107,24);
            foreach(string n in new[]{"Retrato","RetratoSombra"}){
                var foto=t.Find("RetratoMask/"+n) as RectTransform;
                if(!foto)continue;
                foto.localScale=Vector3.one;
                float h=102;
                if(foto.TryGetComponent<Image>(out var imagen)&&imagen.sprite){
                    var area=imagen.sprite.rect;
                    h=Mathf.Max(102,101*area.height/Mathf.Max(1,area.width));
                    imagen.preserveAspect=false;
                }
                Pos(foto,0,(102-h)*.5f,101,h);
            }
            var actividad=t.Find("btnActividad") as RectTransform;
            if(actividad){
                Pos(actividad,38,-19,100,100);
                actividad.localScale=Vector3.one*.42f;
                actividad.SetAsLastSibling();
                var pin=t.Find("imCandadoActividad") as RectTransform;
                if(pin && pin.TryGetComponent<Image>(out var indicador)){
                    Pos(pin,57,-19,16,18);
                    pin.localScale=Vector3.one;
                    pin.SetAsLastSibling();
                    indicador.sprite=CandadoActividad();
                    indicador.color=Color.white;
                    indicador.raycastTarget=false;
                }
            }
            var estados=t.Find("Estados");
            if(estados)estados.SetAsLastSibling();
            var nombre=t.Find("Nombre");
            if(nombre && nombre.TryGetComponent<TMP_Text>(out var label)){
                label.alignment=TextAlignmentOptions.Center;
                Fuente(label,18,pergamino);
                label.overflowMode=TextOverflowModes.Ellipsis;
            }
            fichas.Add(t);
        }
    }

    sealed class Consejo
    {
        readonly TextMeshProUGUI texto;
        readonly RectTransform caja;
        readonly CanvasGroup grupo;
        readonly Canvas capa;
        readonly Vector3[] esquinas=new Vector3[4];
        readonly bool aliento, recursoSuperior;
        RectTransform marcador;
        string anterior;
        float tiempo, escalaPrevia;
        Vector2 area;
        public Consejo(Image fondo,TextMeshProUGUI texto,Sprite placa,bool aliento,bool recursoSuperior)
        {
            this.texto=texto; this.aliento=aliento; this.recursoSuperior=recursoSuperior;
            caja=fondo.rectTransform;
            // Un componente ausente puede ser un objeto nulo de Unity en el editor.
            if (!caja.TryGetComponent<CanvasGroup>(out var existente))
                existente=caja.gameObject.AddComponent<CanvasGroup>();
            capa=caja.TryGetComponent<Canvas>(out var propia)?propia:caja.gameObject.AddComponent<Canvas>();
            capa.overrideSorting=true;capa.sortingOrder=29990;
            grupo=existente;
            grupo.blocksRaycasts=false;
            grupo.alpha=0;
            fondo.sprite=placa; fondo.type=Image.Type.Sliced; fondo.pixelsPerUnitMultiplier=3;
            fondo.color=Color.white;
            texto.raycastTarget=false;
            TipografiaInterfaz.Asignar(texto,TipografiaInterfaz.Detalle);
            texto.color=marfil; texto.alignment=TextAlignmentOptions.TopLeft;
            texto.textWrappingMode=TextWrappingModes.Normal;
            texto.overflowMode=TextOverflowModes.Overflow;
            texto.lineSpacing=3;
            texto.margin=Vector4.zero;
            texto.enableAutoSizing=false;
            var r=texto.rectTransform;
            r.localScale=Vector3.one;
            r.anchorMin=Vector2.zero; r.anchorMax=Vector2.one;
            r.offsetMin=new Vector2(21,16); r.offsetMax=new Vector2(-21,-16);
        }

        public void Indicar(RectTransform origen,string rotulo)
        {
            marcador=origen;
            anterior=null;
            if(origen) texto.text=rotulo;
            caja.gameObject.SetActive(origen!=null);
        }

        public void Mostrar(RectTransform raiz, float dt, string aviso)
        {
            if (!caja || !caja.gameObject.activeInHierarchy) {
                tiempo=0; anterior=null; if(grupo) grupo.alpha=0; return;
            }
            // Al activar un Canvas anidado Unity puede recuperar el orden del padre.
            if(!capa.overrideSorting)capa.overrideSorting=true;
            if(capa.sortingOrder!=29990)capa.sortingOrder=29990;
            tiempo+=dt;
            grupo.alpha=Mathf.SmoothStep(0,1,Mathf.Clamp01(tiempo/.13f));
            if (aliento && !string.IsNullOrEmpty(aviso) && string.IsNullOrWhiteSpace(texto.text)) texto.text=aviso;
            float ancho=Mathf.Min(aliento?580:caja.name=="TooltipCarga"?438:recursoSuperior?350*1.15f:350,raiz.rect.width-36);
            float factor=EscaladoFuentesGlobal.EscalaDeDibujo;
            if (anterior!=texto.text || factor!=escalaPrevia || area!=raiz.rect.size || (!marcador && !Mathf.Approximately(caja.rect.width,ancho)))
            {
                escalaPrevia=factor; area=raiz.rect.size;
                anterior=texto.text.Trim().Replace("#982a1b","#FF9B7C").Replace("#39a91b","#B6D897").Replace("#a0e812","#D3DE9B");
                if(aliento && !marcador)
                    anterior=anterior.Replace("<b>                  ","<b>").Replace("#8708a4","#EBC181")
                        .Replace("#7a1dd1","#D7A4FF").Replace("\n\n\n\n","\n\n").Replace("\n\n\n","\n");
                if (anterior!=texto.text) texto.text=anterior;

                var escala=caja.parent.lossyScale;
                caja.localScale=new Vector3(raiz.lossyScale.x/Mathf.Max(.001f,Mathf.Abs(escala.x)),
                    raiz.lossyScale.y/Mathf.Max(.001f,Mathf.Abs(escala.y)),1);
                texto.fontSize=17*factor;
                if(marcador) ancho=Mathf.Min(ancho,Mathf.Ceil(texto.GetPreferredValues(anterior,Mathf.Infinity,Mathf.Infinity).x)+44);
                caja.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,ancho);
                if(aliento) texto.alignment=marcador?TextAlignmentOptions.Center:TextAlignmentOptions.TopLeft;
                texto.lineSpacing=3;
                float limite=raiz.rect.height-32;
                float objetivo=limite;
                if(recursoSuperior){
                    // Medir antes de redistribuir las líneas para conservar la proporción por idioma.
                    float altoPrevio=texto.GetPreferredValues(anterior,Mathf.Min(350,ancho)-42,Mathf.Infinity).y+36;
                    objetivo=Mathf.Min(limite,altoPrevio*.85f);
                    texto.lineSpacing=0;
                }
                float margen=marcador?8:recursoSuperior?10:16;
                texto.rectTransform.offsetMin=new Vector2(21,margen);
                texto.rectTransform.offsetMax=new Vector2(-21,-margen);
                float contenido=texto.GetPreferredValues(anterior,ancho-42,Mathf.Infinity).y+2*margen+4;
                while(contenido>objetivo && texto.fontSize>(recursoSuperior && contenido<=limite?15*factor:13)){
                    texto.fontSize-=recursoSuperior?.5f:1;
                    contenido=texto.GetPreferredValues(anterior,ancho-42,Mathf.Infinity).y+2*margen+4;
                }
                float alto=recursoSuperior?Mathf.Max(objetivo,contenido):contenido;
                if(recursoSuperior)texto.alignment=TextAlignmentOptions.MidlineLeft;
                caja.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,alto);
            }
            // Anclar al control, sin desplazar sus zonas de interacción.
            var origen=caja.name=="Contenido"?caja.parent.parent.Find("UIDescripcionZona") as RectTransform:aliento?caja.parent as RectTransform:
                (caja.name=="TooltipCarga"?caja.parent.Find("CCarga/Bueyes") as RectTransform:
                caja.name=="TooltipCFatiga"?caja.parent.Find("CFatiga/Fatiga") as RectTransform:caja.parent as RectTransform);
            if(caja.name=="Tooltip" && origen && origen.name.StartsWith("C") && origen.name.Length>1){
                var icono=origen.Find(origen.name=="CPresagios"?"Oro":origen.name.Substring(1)) as RectTransform;
                if(icono)origen=icono;
            }
            if(caja.name=="Contenido" && origen)origen=origen.Find("NombreZonatxt") as RectTransform;
            if(caja.name=="Tooltip" && origen && origen.name=="Clima"){
                var climaVisible=raiz.Find("V2-BarraSuperior/CClima/Clima") as RectTransform;
                if(climaVisible && climaVisible.gameObject.activeInHierarchy)origen=climaVisible;
            }
            if(marcador) origen=marcador;
            if (!origen) return;
            origen.GetWorldCorners(esquinas);
            Vector3 centro=raiz.InverseTransformPoint((esquinas[0]+esquinas[2])*.5f);
            Rect zona=raiz.rect;
            float w=caja.rect.width*.5f, h=caja.rect.height*.5f;
            float y=centro.y>zona.center.y ? raiz.InverseTransformPoint(esquinas[0]).y-14-h :
                raiz.InverseTransformPoint(esquinas[2]).y+14+h;
            if(caja.name is "TooltipCarga" or "TooltipCFatiga")
                y=zona.yMin+AltoBarraInferior+14+h;
            if(centro.y>zona.center.y)y=Mathf.Min(y,zona.yMax-88-h);
            Vector3 destino=new Vector3(Mathf.Clamp(centro.x,zona.xMin+w+12,zona.xMax-w-12),
                Mathf.Clamp(y,zona.yMin+h+12,zona.yMax-h-12),centro.z);
            caja.position+=raiz.TransformPoint(destino)-caja.TransformPoint(caja.rect.center);
        }
    }

    string aviso;
    TextMeshProUGUI Etiqueta(Transform padre,string nombre,float x,float y,float ancho,float alto,float tam)
    {
        var r=Hijo(padre,nombre); Pos(r,x,y,ancho,alto);
        var t=r.gameObject.AddComponent<TextMeshProUGUI>();
        t.raycastTarget=false; t.alignment=TextAlignmentOptions.Center;
        t.textWrappingMode=TextWrappingModes.NoWrap;
        t.enableAutoSizing=true; t.fontSizeMax=tam; t.fontSizeMin=5;
        t.color=marfil;
        TipografiaInterfaz.Asignar(t,TipografiaInterfaz.Datos);
        return t;
    }

    void Aliento(TextMeshProUGUI dato)
    {
        if(!Arte("Bruma") || !Arte("Aliento")) return;
        distancia=dato;
        var w=dato.transform.parent;
        // Las referencias de tutorial, eventos y slider siguen en la jerarquía.
        foreach(var ruta in new[]{"Background","Fill Area/Fill","Handle Slide Area/Handle","LicheAliento"})
        {
            var t=w.Find(ruta);
            if (t && t.TryGetComponent<Image>(out var anterior)) anterior.color=Color.clear;
        }
        dato.enabled=false;
        var baseUI=Hijo(w,"Aliento · frente");
        var ayuda=w.Find("Tooltip");
        if (ayuda) baseUI.SetSiblingIndex(ayuda.GetSiblingIndex());
        Pos(baseUI,0,0,164,26);
        Capa(baseUI,"Aliento").raycastTarget=true;
        halo=Capa(baseUI,"Luz"); Pos(halo.rectTransform,-64,0,42,27);
        vapor=Capa(baseUI,"Bruma"); Pos(vapor.rectTransform,-65,0,30,26);
        titulo=Etiqueta(baseUI,"Peste",8,5,119,9,8.4f);
        TipografiaInterfaz.Asignar(titulo,TipografiaInterfaz.Nombre);
        detalle=Etiqueta(baseUI,"Margen",8,-3,119,8,7.3f);
        for (int i=0;i<4;i++)
        {
            tramos[i]=Capa(baseUI,"Tramo");
            Pos(tramos[i].rectTransform,-34+i*28,-8.3f,26,1.1f);
        }
    }

    void Refrescar(CampaignManager cm)
    {
        bool pausa=cm.scAtributosZona!=null && cm.scAtributosZona.ID==3;
        float margen=cm.GetDistanciaAlientoACaravana();
        if (idioma==Idioma && pausa==suspendido && Mathf.Approximately(margen,horas)) return;
        idioma=Idioma; suspendido=pausa; horas=margen;
        nivel=pausa?0:Mathf.Clamp((int)cm.GetTierAlientoNegro(),1,4);
        string nombre=T("Aliento Negro","Black Breath","Sopro Negro","黑息");
        if(titulo.text!=nombre){
            titulo.text=nombre;
            if(riel){
                float sobrante=Mathf.Max(0,titulo.rectTransform.rect.width-titulo.preferredWidth-4);
                titulo.raycastPadding=new Vector4(0,0,sobrante,0);
            }
        }
        string duracion=cm.FormatearDuracionHoras(Mathf.Abs(margen));
        detalle.text=pausa?T("En pausa","Paused","Em pausa","已暂停"):
            margen>0?T("Ventaja de ","Lead of ","Vantagem de ","领先 ")+duracion:
            margen==0?T("Te alcanzó","Caught up","Alcançou você","已追上"):
            T("Dentro de la peste · ","Inside the plague · ","Na peste · ","已陷入瘟疫 ")+duracion;
        string explicacion=detalle.text;
        if(riel&&!pausa&&margen!=0){
            int minutos=Mathf.RoundToInt(Mathf.Abs(margen)*60f);
            int dias=minutos/1440,hs=minutos/60%24,resto=minutos%60;
            string corto=dias>0?dias+T(" d "," d "," d ","天 "):"";
            if(hs>0||resto==0)corto+=hs+T(" h"," h"," h","时");
            if(resto>0)corto+=" "+resto+T(" min"," min"," min","分");
            detalle.text=(margen<0?"− ":"")+corto.Trim();
        }
        detalle.color=pausa?marfil:tintas[nivel-1];
        for(int i=0;i<4;i++) tramos[i].color=i<nivel?detalle.color:new Color(.31f,.29f,.23f);
        string estado=nivel switch {
            0=>T("La peste no avanza en esta región.","The plague does not advance in this region.","A peste não avança nesta região.","本区域内瘟疫不会推进。"),
            1=>T("La caravana viaja tranquila.","The caravan travels in safety.","A caravana viaja tranquila.","车队暂时安全。"),
            2=>T("Los Corrompidos acechan cerca.","The Corrupted are lurking nearby.","Os Corrompidos estão por perto.","腐化者就在附近。"),
            3=>T("La peste ya envuelve a la caravana.","The plague surrounds the caravan.","A peste envolve a caravana.","瘟疫已笼罩车队。"),
            _=>T("La peste ya se cobra vidas civiles.","The plague is killing civilians.","A peste já mata civis.","瘟疫正夺走平民的生命。")
        };
        aviso="<color=#EBC181><b>"+titulo.text+"</b></color>   "+explicacion+"\n\n"+
            (pausa?"":T("Peligro ","Danger ","Perigo ","危险 ")+nivel+"/4 · ")+estado;
        if(!pausa) aviso+="\n\n"+T(
            "El último aliento del Liche avanza mientras descansás. Seguí viaje para ganar distancia. La rueda indica la caravana y el rombo, el destino.",
            "The Lich’s last breath advances while you rest. Travel to gain ground. The wheel marks your caravan, the diamond your destination.",
            "O último sopro do Liche avança enquanto você descansa. Viaje para ganhar distância. A roda marca a caravana e o losango, o destino.",
            "休息时，巫妖的最后一息会逼近。继续赶路可拉开距离。车轮代表车队，菱形代表终点。");
    }

    Canvas lienzo;
    void LateUpdate()
    {
        if (!lienzo) lienzo=GetComponentInParent<Canvas>();
        if (!lienzo) return;
        var raiz=lienzo.rootCanvas;
        var cam=raiz.renderMode==RenderMode.ScreenSpaceOverlay?null:raiz.worldCamera;
        float dt=Time.unscaledDeltaTime;
        if(CampaignManager.Instance && !LibroUI.TutorialClasico)ActualizarMarcha(CampaignManager.Instance,(RectTransform)raiz.transform,dt);
        AjustarMandos(cueroAlto && cueroAlto.gameObject.activeInHierarchy && !LibroUI.TutorialClasico
            && !(BattleManager.Instance && BattleManager.Instance.LogCombateActivoPorEscena));
        Vector2 puntero=EntradaPuntero.Posicion;
        foreach(var f in focos) f.Actualizar(puntero,cam,dt);
        if(!LibroUI.TutorialClasico)Retratos();
        if (distancia && CampaignManager.Instance && vapor.gameObject.activeInHierarchy)
        {
            Refrescar(CampaignManager.Instance);
            float onda=suspendido?0:Mathf.Sin(Time.unscaledTime*(1.2f+nivel*.38f));
            if(!riel)vapor.rectTransform.anchoredPosition=new Vector2(-65+onda*.65f,onda*.35f);
            if(riel)ActualizarPaletaAliento(CampaignManager.Instance,onda);
            else halo.color=new Color(.56f,.99f,.75f,suspendido?0:.26f+.1f*onda);
        }
        foreach (var a in ayudas) a.Mostrar((RectTransform)raiz.transform,dt,aviso);
    }
}
