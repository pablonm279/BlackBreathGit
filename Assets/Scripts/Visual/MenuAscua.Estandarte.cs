using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed partial class MenuAscua
{
    RectTransform modalEstandarte;
    Button editarEstandarte;
    TMP_InputField entradaNombreCaravana;
    AtajoBotonMando volverEstandarte,aplicarEstandarte;
    bool editabaNombre;
    TMP_Text nombreCaravana, nombreColor, nombreForma, tituloColor;
    GameObject bloqueFormas;
    ScrollRect selectorFormas;
    RectTransform contenidoFormas;
    GameObject ultimoFocoFormas;
    const int ColumnasFormas=7, ColumnasColores=12;
    const float PasoForma=57f, AltoVistaFormas=PasoForma*4f;
    IdentidadCaravana elegidoCaravana, borradorCaravana;
    readonly List<Texture2D> texturasEstandarte = new();
    readonly List<(CanvasGroup grupo, bool interactable)> gruposBloqueadosEstandarte = new();
    readonly List<List<Selectable>> filasEstandarte = new();
    readonly Image[] bordesCapas = new Image[3];
    readonly Image[] bordesColor = new Image[EstandartesCaravana.OrdenColores.Length];
    readonly Image[] bordesForma = new Image[EstandartesCaravana.OrdenFormas.Length+1];
    readonly Selectable[] botonesCapas = new Selectable[3];
    Texture2D texturaEstandarte, texturaBorrador;
    int capaEstandarte;
    static readonly Vector2 AbajoDerecha = new(1, 0);

    internal IdentidadCaravana IdentidadElegida => IdentidadCaravana.Normalizar(elegidoCaravana);
    internal bool EditandoEstandarte => modalEstandarte && modalEstandarte.gameObject.activeSelf;

    Texture2D GuardarEstandarte(Texture2D t) { texturasEstandarte.Add(t); return t; }
    void SoltarEstandartes()
    {
        foreach (var tex in texturasEstandarte) if (tex) Destroy(tex);
        texturasEstandarte.Clear();
    }

    internal void LimpiarIdentidadPrepartida()
    {
        if (EditandoEstandarte) CerrarEstandarte(false);
        elegidoCaravana = null;
        RefrescarIdentidad();
    }

    string NombreIdentidad(IdentidadCaravana id) =>
        !string.IsNullOrWhiteSpace(id?.nombre) ? id.nombre : L("Caravana","Caravan","Caravana","商队");

    RawImage VistaEstandarte(Transform padre, string nombre, float x, float y, float ancho, float alto, Texture2D tex)
    {
        var imagen = Caja(Nuevo(padre, nombre), x, y, ancho, alto).gameObject.AddComponent<RawImage>();
        imagen.raycastTarget = false;
        imagen.texture = tex;
        return imagen;
    }

    void CrearPanelEstandarte()
    {
        var cuadro = Caja(Nuevo(panel, "Identidad de la caravana"), -212, -258, 364, 374, AbajoDerecha);
        Pintar(cuadro,null,Tinta(0x14130E,.96f));
        Borde(cuadro);
        texturaEstandarte = GuardarEstandarte(EstandartesCaravana.Componer(null,true));
        VistaEstandarte(cuadro,"Paño",0,-120,166,79.39f,texturaEstandarte);
        nombreCaravana = Texto(cuadro,"Nombre",0,-63,324,44,34,Claro,Relato);
        nombreCaravana.richText = false;
        nombreCaravana.overflowMode = TextOverflowModes.Ellipsis;

        editarEstandarte = BotonEstandarte(cuadro,"Personalizar",0,-19,150,33, pulso,
            "Personalizar","Customize","Personalizar","自定义");
        editarEstandarte.onClick.AddListener(AbrirEstandarte);
        Arte(cuadro,"Separador",0,13,246,16,Alfa(Oro,.8f));

        Caja(rotuloProtector,-212,-219,350,32,AbajoDerecha);
        Caja(ayudaProtector,-212,-219,345,32,AbajoDerecha);
        Caja(filaProtector,-212,-175,430,54,AbajoDerecha).localScale=Vector3.one*.79f;
        Caja(partida,-212,-104,425,88,AbajoDerecha).localScale=Vector3.one*.79f;
        // El aviso de región bloqueada reemplaza a Partir, dentro del mismo panel derecho.
        Caja(bloqueo.transform,-212,-105,333,67,AbajoDerecha);
        bloqueo.textWrappingMode = TextWrappingModes.Normal;
        bloqueo.overflowMode = TextOverflowModes.Ellipsis;
        // El arte queda detrás de los controles originales: conservamos sus nombres y eventos.
        // Partir está antes que el protector en la jerarquía original: poner todos
        // los controles por encima de la placa sin cambiar sus padres ni eventos.
        rotuloProtector.SetAsLastSibling();
        filaProtector.SetAsLastSibling();
        ayudaProtector.SetAsLastSibling();
        partida.SetAsLastSibling();
        bloqueo.transform.SetAsLastSibling();
        CrearEditorEstandarte();
        traducciones.Add(()=> { nombreCaravana.text=NombreIdentidad(elegidoCaravana); ActualizarRotulosEstandarte(); });
        RefrescarIdentidad();
    }

    void RefrescarIdentidad()
    {
        if (!texturaEstandarte) return;
        nombreCaravana.text = NombreIdentidad(elegidoCaravana);
        EstandartesCaravana.Dibujar(texturaEstandarte,DiseñoVisible(elegidoCaravana),true);
    }
    static IdentidadCaravana DiseñoVisible(IdentidadCaravana id) => string.IsNullOrEmpty(id?.fondo) ? null : id;

    static void SeleccionarEstandarte(Selectable control)
    {
        if(control)EnfocarMenu(control.transform);
    }

    Button BotonEstandarte(Transform padre, string id, float x, float y, float w, float h, string sonido,
        string es=null,string en=null,string pt=null,string zh=null, bool primario=false)
    {
        var r=Caja(Nuevo(padre,id),x,y,w,h);
        var b=Control(r,sonido);
        Grupo(r).alpha=1;
        var placa=Arte(r,null,0,0,w-2,h-2,Tinta(primario?0x583D20u:0x211C15u));
        var borde=Arte(r,null,0,0,w,h,Tinta(0x997943,.54f));
        borde.transform.SetAsFirstSibling();
        r.GetComponent<FocoAscua>().cambiar=f=>{
            placa.color=Color.Lerp(Tinta(primario?0x583D20u:0x211C15u),Tinta(0x775832),(f-.86f)/.14f);
            borde.color=Color.Lerp(Tinta(0x997943,.54f),Claro,(f-.86f)/.14f);
        };
        if(es!=null)
            Idiomas(Texto(r,"Etiqueta",0,0,w-10,h-5,primario?21:18,Claro,SC),es,en,pt,zh);
        return b;
    }

    void CrearEditorEstandarte()
    {
        modalEstandarte=Nuevo(panel,"Editor de estandarte");
        Extender(modalEstandarte);
        Pintar(modalEstandarte,null,Tinta(0x080704,.84f),true);
        var cuadro=Caja(Nuevo(modalEstandarte,"Taller de estandartes"),0,0,934,628);
        Pintar(cuadro,null,Tinta(0x191710),true); Borde(cuadro);
        Arte(cuadro,"Luz",-229,-100,648,515,Tinta(0xAE7137,.17f));
        Idiomas(Texto(cuadro,"Título",-223,-259,424,54,35,Brasa,Relato,TextAlignmentOptions.Left),
            "Nombre y estandarte","Name & banner","Nome e estandarte","名称与旗帜");
        Idiomas(Texto(cuadro,"Nombre",-223,-207,424,22,17,Oro,SC,TextAlignmentOptions.Left),
            "Nombre de la caravana","Caravan name","Nome da caravana","商队名称");
        var entrada=Caja(Nuevo(cuadro,"Nombre de la caravana"),-224,-172,408,41);
        var fondo=Pintar(entrada,null,Tinta(0x0E0D0A),true);
        Borde(entrada);
        var area=Caja(Nuevo(entrada,"Área de edición"),0,0,380,37);
        area.gameObject.AddComponent<RectMask2D>();
        var valor=Texto(area,"Valor",0,0,380,37,23,Claro,Relato,TextAlignmentOptions.MidlineLeft);
        valor.enableAutoSizing=false; valor.richText=false;
        valor.overflowMode=TextOverflowModes.Overflow;
        var sug=Texto(area,"Ejemplo",0,0,380,37,22,Secundario,Relato,TextAlignmentOptions.MidlineLeft);
        Idiomas(sug,"Caravana","Caravan","Caravana","商队");
        entradaNombreCaravana=entrada.gameObject.AddComponent<TMP_InputField>();
        entradaNombreCaravana.targetGraphic=fondo;
        entradaNombreCaravana.textViewport=area;
        entradaNombreCaravana.textComponent=valor;
        entradaNombreCaravana.placeholder=sug;
        entradaNombreCaravana.lineType=TMP_InputField.LineType.SingleLine;
        entradaNombreCaravana.richText=false;
        entradaNombreCaravana.shouldActivateOnSelect=false;
        TecladoPantallaSteamDeck.AlTerminar(entradaNombreCaravana,VolverDeNombre);
        entradaNombreCaravana.characterLimit=128;
        entradaNombreCaravana.colors=new ColorBlock { normalColor=Color.white, highlightedColor=Color.white,
            selectedColor=Tinta(0xD8B473), pressedColor=Color.white, disabledColor=Color.gray, colorMultiplier=1f, fadeDuration=.12f };
        entradaNombreCaravana.onValueChanged.AddListener(v=>
        {
            if(borradorCaravana==null || !string.IsNullOrEmpty(Input.compositionString))return;
            string limpio=IdentidadCaravana.SanearNombre(v);
            if(limpio!=v)
            {
                entradaNombreCaravana.SetTextWithoutNotify(limpio);
                entradaNombreCaravana.caretPosition=Mathf.Min(entradaNombreCaravana.caretPosition,limpio.Length);
            }
            borradorCaravana.nombre=limpio;
        });

        texturaBorrador=GuardarEstandarte(EstandartesCaravana.Componer(null,true));
        Arte(cuadro,null,-403,-19,7,201,Tinta(0xA7804B));
        Arte(cuadro,"Destello",-403,-124,18,18,Brasa);
        VistaEstandarte(cuadro,"Vista previa",-219,-24,360,172.17f,texturaBorrador);
        VistaEstandarte(cuadro,"Escala del mapa",-394,105,66,31.56f,texturaBorrador);
        Idiomas(Texto(cuadro,"Escala",-252,105,197,25,16,Secundario,Relato,TextAlignmentOptions.Left),
            "Vista reducida","Small preview","Vista reduzida","缩略预览");
        Idiomas(Texto(cuadro,"Diseños",-225,157,409,27,17,Oro,SC,TextAlignmentOptions.Left),
            "Combinaciones","Presets","Combinações","预设");
        var filaPresets = new List<Selectable>();
        for(int i=0;i<EstandartesCaravana.Presets.Length;i++)
        {
            var p=EstandartesCaravana.Presets[i];
            var b=BotonEstandarte(cuadro,"Combinación "+(i+1),-398+i*69,196,64,44,pulso);
            VistaEstandarte(b.transform,"Paño",0,0,53,25.35f,GuardarEstandarte(EstandartesCaravana.Componer(p,true)));
            b.onClick.AddListener(()=> {
                string n=IdentidadCaravana.SanearNombre(entradaNombreCaravana.text);
                borradorCaravana=p.Copia();
                borradorCaravana.nombre=n;
                ActualizarEditorEstandarte();
            });
            filaPresets.Add(b);
        }
        Idiomas(Texto(cuadro,"Capas",225,-263,407,31,18,Oro,SC,TextAlignmentOptions.Left),
            "CAPAS","LAYERS","CAMADAS","图层");
        var filaCapas = new List<Selectable>();
        for(int i=0;i<3;i++)
        {
            int indice=i;
            var b=BotonEstandarte(cuadro,"Capa "+i,225+(i-1)*138,-219,130,48,pulso,
                new[]{"Fondo","Media","Frontal"}[i],new[]{"Background","Middle","Front"}[i],
                new[]{"Fundo","Intermediária","Frontal"}[i],new[]{"背景","中层","前层"}[i]);
            bordesCapas[i]=Arte(b.transform,null,0,20,114,3,Alfa(Oro,0));
            filaCapas.Add(b);
            botonesCapas[i]=b;
            b.onClick.AddListener(()=>{capaEstandarte=indice; ActualizarEditorEstandarte();});
        }
        tituloColor=Texto(cuadro,"Color activo",142,-161,240,25,17,Oro,SC,TextAlignmentOptions.Left);
        nombreColor=Texto(cuadro,"Color",354,-161,180,25,17,Marfil,Relato,TextAlignmentOptions.Right);
        var filasColores = new List<List<Selectable>>();
        for (int i=0;i<bordesColor.Length;i+=ColumnasColores) filasColores.Add(new List<Selectable>());
        for(int i=0;i<EstandartesCaravana.OrdenColores.Length;i++)
        {
            string id=EstandartesCaravana.OrdenColores[i];
            int fila=i/ColumnasColores;
            var b=BotonEstandarte(cuadro,"Color "+id,42+(i%ColumnasColores)*33,-127+fila*34,31,29,pulso);
            Arte(b.transform,null,0,-1,24,21,EstandartesCaravana.ColorPaleta(id));
            bordesColor[i]=Arte(b.transform,null,0,11,21,3,Color.clear);
            filasColores[fila].Add(b);
            b.onClick.AddListener(()=>{
                AsegurarDiseño();
                if(capaEstandarte==0)borradorCaravana.fondo=id;
                else if(capaEstandarte==1)borradorCaravana.colorMedia=id;
                else borradorCaravana.colorFrontal=id;
                ActualizarEditorEstandarte();
            });
        }
        bloqueFormas=Nuevo(cuadro,"Formas").gameObject;
        Extender(R(bloqueFormas.transform));
        Idiomas(Texto(bloqueFormas.transform,"Formas",138,-59,235,25,17,Oro,SC,TextAlignmentOptions.Left),
            "FORMA","SHAPE","FORMA","图案");
        nombreForma=Texto(bloqueFormas.transform,"Forma activa",354,-59,180,25,18,Marfil,Relato,TextAlignmentOptions.Right);
        int numFilas=(bordesForma.Length+ColumnasFormas-1)/ColumnasFormas;
        var filasFormas=new List<List<Selectable>>(numFilas);
        for (int i=0;i<numFilas;i++) filasFormas.Add(new List<Selectable>());
        CrearSelectorDesplazableFormas(bloqueFormas.transform, numFilas);
        for(int i=0;i<bordesForma.Length;i++)
        {
            string id=i==0?"":EstandartesCaravana.OrdenFormas[i-1];
            int fila=i/ColumnasFormas;
            float centroFila=(fila+.5f)*PasoForma;
            float x=29+(i%ColumnasFormas)*PasoForma;
            var b=BotonEstandarte(contenidoFormas,"Forma "+id,x,centroFila,52,53,pulso);
            Caja(b.transform,x,centroFila,52,53,new Vector2(0,1));
            bordesForma[i]=Arte(b.transform,null,0,22,38,3,Color.clear);
            if(i==0)
                Arte(b.transform,null,0,0,21,2,Brasa).rectTransform.localRotation=Quaternion.Euler(0,0,39);
            else
            {
                var textura=GuardarEstandarte(EstandartesCaravana.Miniatura(id));
                bool simbolo=textura.width==textura.height;
                var mini=VistaEstandarte(b.transform,"Silueta",0,0,simbolo?41:44,simbolo?41:21,textura);
                mini.color=Brasa;
            }
            filasFormas[fila].Add(b);
            b.onClick.AddListener(()=>{
                AsegurarDiseño();
                if(capaEstandarte==1)borradorCaravana.formaMedia=id;
                else borradorCaravana.formaFrontal=id;
                ActualizarEditorEstandarte();
            });
        }

        Arte(cuadro,"Separador",0,227,843,18,Alfa(Oro,.7f));
        var original=BotonEstandarte(cuadro,"Original",-324,266,200,42,cierre,
            "Bandera original","Original banner","Bandeira original","原始旗帜");
        var cancelar=BotonEstandarte(cuadro,"Cancelar",129,266,132,42,cierre,
            "Cancelar","Cancel","Cancelar","取消");
        var aceptar=BotonEstandarte(cuadro,"Aplicar",305,266,170,43,pulso,
            "Aplicar","Apply","Aplicar","应用",true);
        original.onClick.AddListener(()=>{
            borradorCaravana=RecetaOriginal(IdentidadCaravana.SanearNombre(entradaNombreCaravana.text));
            ActualizarEditorEstandarte();
        });
        volverEstandarte=AtajoBotonMando.Volver(cancelar);
        aplicarEstandarte=AtajoBotonMando.Principal(aceptar);
        cancelar.onClick.AddListener(()=>CerrarEstandarte(false));
        aceptar.onClick.AddListener(()=>CerrarEstandarte(true));

        filasEstandarte.Add(new List<Selectable>{entradaNombreCaravana});
        filasEstandarte.Add(filaCapas);
        filasEstandarte.AddRange(filasColores);
        filasEstandarte.AddRange(filasFormas);
        filasEstandarte.Add(filaPresets);
        filasEstandarte.Add(new List<Selectable>{original,cancelar,aceptar});
        modalEstandarte.gameObject.SetActive(false);
    }

    void CrearSelectorDesplazableFormas(Transform padre,int filas)
    {
        var marco=Caja(Nuevo(padre,"Catálogo de formas"),232,86,426,AltoVistaFormas);
        var vista=Caja(Nuevo(marco,"Área visible"),-11,0,402,AltoVistaFormas);
        Pintar(vista,null,Tinta(0x100E0A,.6f),true);
        vista.gameObject.AddComponent<RectMask2D>();
        contenidoFormas=Nuevo(vista,"Todos los motivos");
        contenidoFormas.anchorMin=new Vector2(0,1);
        contenidoFormas.anchorMax=new Vector2(1,1);
        contenidoFormas.pivot=new Vector2(.5f,1);
        contenidoFormas.sizeDelta=new Vector2(0,filas*PasoForma*U);
        contenidoFormas.anchoredPosition=Vector2.zero;

        var pista=Caja(Nuevo(marco,"Desplazamiento de formas"),204,0,16,AltoVistaFormas-6);
        Pintar(pista,null,Tinta(0x16120D),true);
        var guia=Nuevo(pista,"Guía");
        Extender(guia);
        guia.offsetMin=new Vector2(2,0)*U;
        guia.offsetMax=new Vector2(-2,0)*U;
        var pulgar=Nuevo(guia,"Control");
        Extender(pulgar);
        var imagen=Pintar(pulgar,null,Tinta(0xA77D49),true);
        var barra=pista.gameObject.AddComponent<Scrollbar>();
        barra.direction=Scrollbar.Direction.BottomToTop;
        barra.handleRect=pulgar;
        barra.targetGraphic=imagen;
        barra.navigation=new Navigation { mode=Navigation.Mode.None };

        selectorFormas=marco.gameObject.AddComponent<ScrollRect>();
        selectorFormas.viewport=vista;
        selectorFormas.content=contenidoFormas;
        selectorFormas.horizontal=false;
        selectorFormas.vertical=true;
        selectorFormas.inertia=false;
        selectorFormas.movementType=ScrollRect.MovementType.Clamped;
        selectorFormas.scrollSensitivity=PasoForma*U;
        selectorFormas.verticalScrollbar=barra;
        selectorFormas.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.Permanent;
    }

    static float PosicionVisibleForma(float elementoArriba,float elementoAbajo,float desplazado,float visible,float total)
    {
        float limite=Mathf.Max(0,total-visible);
        if(limite<=0)return 1;
        if(elementoArriba<desplazado)desplazado=elementoArriba;
        else if(elementoAbajo>desplazado+visible)desplazado=elementoAbajo-visible;
        return 1-Mathf.Clamp01(desplazado/limite);
    }

    void SeguirFocoFormas(GameObject foco)
    {
        if(foco==ultimoFocoFormas)return;
        ultimoFocoFormas=foco;
        if(!foco || !selectorFormas || !(foco.transform is RectTransform carta) || carta.parent!=contenidoFormas)return;
        float arriba=-carta.anchoredPosition.y-carta.rect.height*.5f;
        selectorFormas.verticalNormalizedPosition=PosicionVisibleForma(arriba,arriba+carta.rect.height,
            contenidoFormas.anchoredPosition.y,selectorFormas.viewport.rect.height,contenidoFormas.rect.height);
    }

    static IdentidadCaravana RecetaOriginal(string nombre=null) => new IdentidadCaravana
        { version=1,nombre=nombre,colorMedia="bronce",colorFrontal="lienzo" };

    void AsegurarDiseño()
    {
        if(DiseñoVisible(borradorCaravana)!=null) return;
        var n=borradorCaravana.nombre;
        borradorCaravana=IdentidadCaravana.Nuevo();
        borradorCaravana.nombre=n;
    }

    void AbrirEstandarte()
    {
        if(EditandoEstandarte || CinematicaInicio.EnCurso || confirmar.gameObject.activeSelf || hoja.gameObject.activeSelf)return;
        borradorCaravana=elegidoCaravana?.Copia()??RecetaOriginal();
        entradaNombreCaravana.SetTextWithoutNotify(borradorCaravana.nombre ?? "");
        capaEstandarte=2;
        gruposBloqueadosEstandarte.Clear();
        foreach(Transform hijo in panel)
        {
            if (hijo == modalEstandarte) continue;
            var grupo=Grupo(hijo);
            gruposBloqueadosEstandarte.Add((grupo,grupo.interactable));
            grupo.interactable=false;
        }
        ayudaActiva=null;
        modalEstandarte.SetAsLastSibling();
        modalEstandarte.gameObject.SetActive(true);
        ActualizarEditorEstandarte();
        Canvas.ForceUpdateCanvases();
        selectorFormas.verticalNormalizedPosition=1;
        ultimoFocoFormas=null;
        // El teclado/mando puede enfocar el nombre sin abrir edición automáticamente.
        SeleccionarEstandarte(botonesCapas[capaEstandarte]);
    }

    internal bool TerminarNombre()
    {
        if(!EditandoEstandarte || (!entradaNombreCaravana.isFocused && !editabaNombre))return false;
        entradaNombreCaravana.DeactivateInputField();
        VolverDeNombre();
        return true;
    }

    void VolverDeNombre()
    {
        editabaNombre=false;
        SeleccionarEstandarte(botonesCapas[capaEstandarte]);
    }

    internal bool CerrarEstandarte(bool aplicar)
    {
        if(!EditandoEstandarte)return false;
        editabaNombre=false;
        if(aplicar)
        {
            borradorCaravana.nombre = IdentidadCaravana.SanearNombre(entradaNombreCaravana.text).Trim();
            elegidoCaravana = IdentidadCaravana.Normalizar(borradorCaravana);
            RefrescarIdentidad();
        }
        entradaNombreCaravana.DeactivateInputField();
        modalEstandarte.gameObject.SetActive(false);
        foreach(var (grupo,interactable) in gruposBloqueadosEstandarte)
            if(grupo)grupo.interactable=interactable;
        gruposBloqueadosEstandarte.Clear();
        borradorCaravana=null;
        SeleccionarEstandarte(editarEstandarte);
        return true;
    }

    void ActualizarEditorEstandarte()
    {
        for(int i=0;i<3;i++)bordesCapas[i].color=i==capaEstandarte?Brasa:Color.clear;
        string color=ColorDeCapa(), forma=FormaDeCapa();
        for(int i=0;i<bordesColor.Length;i++)
            bordesColor[i].color=color==EstandartesCaravana.OrdenColores[i]?Brasa:Color.clear;
        for(int i=0;i<bordesForma.Length;i++)
            bordesForma[i].color=(i==0?string.IsNullOrEmpty(forma):forma==EstandartesCaravana.OrdenFormas[i-1])?Brasa:Color.clear;
        bloqueFormas.SetActive(capaEstandarte!=0);
        ActualizarRotulosEstandarte();
        NavegarEstandarte();
        EstandartesCaravana.Dibujar(texturaBorrador,DiseñoVisible(borradorCaravana),true);
    }

    string ColorDeCapa() => capaEstandarte==0 ? borradorCaravana?.fondo : capaEstandarte==1
        ? borradorCaravana?.colorMedia : borradorCaravana?.colorFrontal;
    string FormaDeCapa() => capaEstandarte==1?borradorCaravana?.formaMedia:borradorCaravana?.formaFrontal;

    void ActualizarRotulosEstandarte()
    {
        if(!tituloColor)return;
        tituloColor.text=capaEstandarte switch
        {
            0=>L("COLOR DE FONDO","BACKGROUND COLOR","COR DO FUNDO","背景颜色"),
            1=>L("COLOR DE LA CAPA MEDIA","MIDDLE LAYER COLOR","COR DA CAMADA DO MEIO","中层颜色"),
            _=>L("COLOR DE LA CAPA FRONTAL","FRONT LAYER COLOR","COR DA CAMADA FRONTAL","前层颜色")
        };
        nombreColor.text=NombrePiezaEstandarte(ColorDeCapa());
        nombreForma.text=NombrePiezaEstandarte(FormaDeCapa());
    }

    // Navegación cerrada dentro del diálogo, sin búsquedas hacia el carrusel de regiones.
    void NavegarEstandarte()
    {
        var filas=new List<List<Selectable>>();
        foreach(var f in filasEstandarte) if(f[0].gameObject.activeInHierarchy)filas.Add(f);
        for(int y=0;y<filas.Count;y++)
        {
            var fila=filas[y];
            var arriba=filas[(y+filas.Count-1)%filas.Count];
            var abajo=filas[(y+1)%filas.Count];
            for(int x=0;x<fila.Count;x++)
            {
                float t=fila.Count==1?.5f:(float)x/(fila.Count-1);
                fila[x].navigation=new Navigation
                {
                    mode=Navigation.Mode.Explicit, selectOnLeft=fila[(x+fila.Count-1)%fila.Count],
                    selectOnRight=fila[(x+1)%fila.Count], selectOnUp=arriba[Mathf.RoundToInt(t*(arriba.Count-1))],
                    selectOnDown=abajo[Mathf.RoundToInt(t*(abajo.Count-1))]
                };
            }
        }
    }

    void TickEstandarte()
    {
        if(!EditandoEstandarte) return;
        bool escribiendo=editabaNombre=entradaNombreCaravana.isFocused;
        volverEstandarte.enabled=aplicarEstandarte.enabled=!escribiendo;
        if(EventSystem.current)
        {
            var actual=EventSystem.current.currentSelectedGameObject;
            if(!actual || !actual.transform.IsChildOf(modalEstandarte))
            {
                SeleccionarEstandarte(botonesCapas[capaEstandarte]);
                actual=EventSystem.current.currentSelectedGameObject;
            }
            if(!escribiendo && !EntradaMando.ClicProgramado && actual && actual.TryGetComponent<Selectable>(out var origen))
            {
                var nav=origen.navigation;
                var destino=EntradaMando.CrucetaDown(0)?nav.selectOnUp:EntradaMando.CrucetaDown(1)?nav.selectOnRight:
                    EntradaMando.CrucetaDown(2)?nav.selectOnDown:EntradaMando.CrucetaDown(3)?nav.selectOnLeft:null;
                if(destino && destino.IsInteractable())
                {
                    SeguirFocoFormas(destino.gameObject);
                    SeleccionarEstandarte(destino);
                }
            }
            if(Input.GetKeyDown(KeyCode.Tab))
            {
                var nodos=new List<Selectable>();
                foreach(var f in filasEstandarte)
                    if(f[0].gameObject.activeInHierarchy)nodos.AddRange(f);
                int indice=nodos.FindIndex(s=>s.gameObject==actual);
                int paso=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift)?-1:1;
                if(nodos.Count>0)SeleccionarEstandarte(nodos[(indice+paso+nodos.Count)%nodos.Count]);
            }
            // No reposicionar al pasar la rueda: solo al recibir un foco distinto por navegación.
            SeguirFocoFormas(EventSystem.current.currentSelectedGameObject);
        }
    }
    static string NombrePiezaEstandarte(string id) => id switch
    {
        "lacre" => L("Lacre", "Seal red", "Lacre", "封蜡红"),
        "oxido" => L("Óxido", "Rust", "Ferrugem", "铁锈色"),
        "oro" => L("Oro viejo", "Old gold", "Ouro velho", "古金色"),
        "lienzo" => L("Lino", "Linen", "Linho", "亚麻色"),
        "hueso" => L("Hueso", "Bone", "Osso", "骨白"),
        "bronce" => L("Bronce", "Bronze", "Bronze", "青铜色"),
        "carbon" => L("Carbón", "Charcoal", "Carvão", "炭黑"),
        "tinta" => L("Tinta", "Ink", "Tinta", "墨蓝"),
        "fresno" => L("Ceniza", "Ash", "Cinza", "灰蓝"),
        "pino" => L("Pino", "Pine", "Pinheiro", "松绿"),
        "salvia" => L("Salvia", "Sage", "Sálvia", "鼠尾草绿"),
        "mora" => L("Mora", "Mulberry", "Amora", "桑葚紫"),
        "rombo" => L("Rombo", "Diamond", "Losango", "菱形"),
        "banda" => L("Banda", "Diagonal", "Faixa", "斜带"),
        "punta" => L("Punta", "Point", "Ponta", "尖角"),
        "medallon" => L("Medallón", "Medallion", "Medalhão", "圆章"),
        "caballete" => L("Caballete", "Chevron", "Divisa", "人字纹"),
        "poste" => L("Palo", "Pale", "Pala", "竖带"),
        "orla" => L("Orla", "Border", "Orla", "双边纹"),
        "aspa" => L("Aspa", "Saltire", "Asna", "斜十字"),
        "estrella" => L("Lucero", "Star", "Estrela", "启明星"),
        "abeto" => L("Abeto", "Fir", "Abeto", "冷杉"),
        "muralla" => L("Bastión", "Bastion", "Bastião", "堡垒"),
        "llama" => L("Ascua", "Ember", "Brasa", "余烬"),
        "luna" => L("Luna", "Moon", "Lua", "月牙"),
        "alas" => L("Cuervo", "Raven", "Corvo", "渡鸦"),
        "astas" => L("Ciervo", "Stag", "Cervo", "雄鹿"),
        "farol" => L("Farol", "Lantern", "Lanterna", "提灯"),
        "cimas" => L("Cumbres", "Peaks", "Picos", "山峰"),
        "rueda" => L("Rueda", "Wheel", "Roda", "车轮"),
        "espada" => L("Espada", "Sword", "Espada", "长剑"),
        "trigal" => L("Espiga", "Wheat", "Trigo", "麦穗"),
        "marfil" => L("Marfil claro", "Ivory", "Marfim", "象牙白"),
        "plata" => L("Plata fría", "Cool silver", "Prata fria", "冷银灰"),
        "hierro" => L("Hierro", "Iron", "Ferro", "铁灰"),
        "granate" => L("Granate", "Garnet", "Granada", "石榴红"),
        "bermellon" => L("Bermellón", "Vermilion", "Vermelhão", "朱红"),
        "teja" => L("Teja", "Terracotta", "Terracota", "陶土红"),
        "ambar" => L("Ámbar", "Amber", "Âmbar", "琥珀黄"),
        "musgo" => L("Musgo", "Moss", "Musgo", "苔绿"),
        "turquesa" => L("Turquesa", "Turquoise", "Turquesa", "绿松石色"),
        "glaciar" => L("Glaciar", "Glacier", "Glaciar", "冰川蓝"),
        "ultramar" => L("Ultramar", "Ultramarine", "Ultramarino", "群青"),
        "amatista" => L("Amatista", "Amethyst", "Ametista", "紫水晶色"),
        "corona" => L("Corona", "Crown", "Coroa", "王冠"),
        "llave" => L("Llave", "Key", "Chave", "钥匙"),
        "balanza" => L("Balanza", "Scales", "Balança", "天平"),
        "reloj_arena" => L("Reloj de arena", "Hourglass", "Ampulheta", "沙漏"),
        "martillo" => L("Martillo", "Hammer", "Martelo", "铁锤"),
        "yunque" => L("Yunque", "Anvil", "Bigorna", "铁砧"),
        "herradura" => L("Herradura", "Horseshoe", "Ferradura", "马蹄铁"),
        "mano" => L("Mano abierta", "Open hand", "Mão aberta", "手掌"),
        "ojo" => L("Ojo", "Eye", "Olho", "眼睛"),
        "sol" => L("Sol", "Sun", "Sol", "太阳"),
        "rosa" => L("Rosa silvestre", "Wild rose", "Rosa silvestre", "野玫瑰"),
        "hoja_roble" => L("Hoja de roble", "Oak leaf", "Folha de carvalho", "橡叶"),
        "lobo" => L("Lobo", "Wolf", "Lobo", "狼"),
        "oso" => L("Oso", "Bear", "Urso", "熊"),
        "serpiente" => L("Serpiente", "Serpent", "Serpente", "蛇"),
        "jabali" => L("Jabalí", "Boar", "Javali", "野猪"),
        "cuerno" => L("Cuerno", "Horn", "Corneta", "号角"),
        "draco" => L("Draco", "Drake", "Draco", "幼龙"),
        "puente" => L("Puente", "Bridge", "Ponte", "石桥"),
        "ancla" => L("Ancla", "Anchor", "Âncora", "锚"),
        _=>L("Ninguna","None","Nenhuma","无")
    };

}

