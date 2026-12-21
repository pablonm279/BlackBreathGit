using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Una nota marginal. Coordenadas en píxeles para que la marca no herede escalas ni animaciones del HUD.
public sealed class PanelSendero : MonoBehaviour
{
    RectTransform panel,capa;
    TextMeshProUGUI frase,orden,ayuda,ampliar,plegar,salir;
    RectTransform filete;
    readonly List<MarcaSendero> marcas=new();
    readonly Dictionary<string,string[]> textos=new();
    bool detalle,compacto,mostrarGlifos;
    AtajoBotonMando cerrarDetalle, plegarNota;
    Transform focoTrasCambio;
    int ancho,alto;
    float escala;
    string idioma;
    internal bool RedibujarDetalle => panel.gameObject.activeSelf && ancho==0;
    public string Clave {get;private set;}
    static Color tinta=new Color32(23,17,14,238), cobre=new Color32(226,154,84,255),
        oro=new Color32(246,202,135,255), hueso=new Color32(255,242,216,255);
    static RectTransform Caja(Transform padre,string n)
    {
        var r=new GameObject(n,typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(padre,false);
        r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);
        return r;
    }
    static void Lugar(RectTransform r,float x,float y,float w,float h)
    {
        r.anchoredPosition=new Vector2(Mathf.Round(x),-Mathf.Round(y));
        r.sizeDelta=new Vector2(Mathf.Ceil(w),Mathf.Ceil(h));
    }
    static Image Placa(RectTransform r,Color color)
    {
        var i=r.gameObject.AddComponent<Image>();i.color=color;i.raycastTarget=false;return i;
    }
    TextMeshProUGUI Letra(string nombre,TMP_FontAsset fuente,Color tono)
    {
        var t=Caja(panel,nombre).gameObject.AddComponent<TextMeshProUGUI>();
        TipografiaInterfaz.Asignar(t,fuente);
        t.alignment=TextAlignmentOptions.MidlineLeft;
        t.color=tono;t.raycastTarget=false;t.enableAutoSizing=false;t.textWrappingMode=TextWrappingModes.Normal;
        return t;
    }
    TextMeshProUGUI Control(string nombre,Action a)
    {
        var t=Letra(nombre,TipografiaInterfaz.Datos,oro);
        t.alignment=TextAlignmentOptions.Center;t.raycastTarget=true;
        var b=t.gameObject.AddComponent<Button>();b.targetGraphic=t;b.onClick.AddListener(()=>a());
        var colores=b.colors;colores.highlightedColor=Color.white;colores.normalColor=new Color(.90f,.88f,.86f);
        b.colors=colores;
        return t;
    }
    internal static PanelSendero Crear(Transform padre,Action cerrarNota,Action finalizar)
    {
        var r=Caja(padre,"Guía del bosque");
        var c=r.gameObject.AddComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=30500;
        r.gameObject.AddComponent<GraphicRaycaster>();
        var v=r.gameObject.AddComponent<PanelSendero>();
        v.capa=Caja(r,"Plano de lectura");
        v.panel=Caja(v.capa,"Margen");
        Placa(v.panel,tinta);
        v.filete=Caja(v.panel,"Canto");Placa(v.filete,cobre);
        v.frase=v.Letra("Viajera",TipografiaInterfaz.Relato,oro);
        v.frase.fontStyle=FontStyles.Italic;
        v.orden=v.Letra("Acción",TipografiaInterfaz.Datos,hueso);
        v.ayuda=v.Letra("Detalle",TipografiaInterfaz.Detalle,new Color32(224,211,192,255));
        v.ampliar=v.Control("Pista",()=>{
            v.detalle=!v.detalle;v.ancho=0;
            if(EntradaMando.ModoMandoActivo)v.focoTrasCambio=v.ampliar.transform;
        });
        v.plegar=v.Control("Plegar",()=>{
            v.detalle=false;cerrarNota();
            if(EntradaMando.ModoMandoActivo)v.focoTrasCambio=v.plegar.transform;
        });
        v.salir=v.Control("Terminar guía",finalizar);
        v.cerrarDetalle=AtajoBotonMando.Volver(v.ampliar);
        v.plegarNota=AtajoBotonMando.Volver(v.plegar);
        v.cerrarDetalle.ZonaDelCursor=v.plegarNota.ZonaDelCursor=v.panel;
        RespuestaSonoraUI.Vincular(v.salir.GetComponent<Button>(),"Cierre");
        v.Ocultar();return v;
    }
    internal void Ocultar()
    {
        focoTrasCambio=null;
        if(panel.gameObject.activeSelf) panel.gameObject.SetActive(false);
        foreach(var m in marcas)if(m.gameObject.activeSelf)m.gameObject.SetActive(false);
    }
    void Idioma(string codigo)
    {
        idioma=codigo;textos.Clear();
        foreach(string linea in Resources.Load<TextAsset>("Tutoriales/Bosque/"+codigo).text.Split('\n'))
        {
            var f=linea.Trim().Split('|');
            if(f.Length==4)textos[f[0]]=f;
        }
    }
    float Texto(TextMeshProUGUI t,string valor,float size,float x,float y,float w)
    {
        t.gameObject.SetActive(valor.Length>0);
        if(valor.Length==0)return 0;
        t.fontSize=size;t.text=valor;
        float h=Mathf.Ceil(t.GetPreferredValues(valor,w,10000).y)+2;
        Lugar(t.rectTransform,x,y,w,h);return h;
    }
    void Componer(float k)
    {
        var f=textos[Clave];var ui=textos["ui"];
        float fs=Mathf.Max(13,Mathf.Round(15*k*EscaladoFuentesGlobal.EscalaDeDibujo));
        float pad=Mathf.Ceil(11*k), lado=Mathf.Max(24,Mathf.Round(29*k));
        float max=Mathf.Min(Screen.width*.34f,354*k);
        float min=Mathf.Min(max,172*k);
        string voz=compacto||f[3].Length==0?"":"«"+f[3]+"»";
        string aviso=compacto?ui[1]:f[1];
        bool final=!compacto&&Clave=="cierre", extra=detalle&&!compacto;
        cerrarDetalle.enabled=extra&&!final;
        plegarNota.enabled=!compacto&&!cerrarDetalle.enabled;
        RespuestaSonoraUI.Vincular(ampliar.GetComponent<Button>(),extra?"Cierre":"Pulso");
        RespuestaSonoraUI.Vincular(plegar.GetComponent<Button>(),compacto?"Pulso":"Cierre");
        ampliar.gameObject.SetActive(!compacto&&!final);
        salir.gameObject.SetActive(final||extra);
        ampliar.text=detalle?"×":"?";
        plegar.text=compacto?"+":"–";
        salir.text=final?ui[2]:ui[3];
        ampliar.fontSize=plegar.fontSize=fs+2;salir.fontSize=fs;
        orden.fontSize=fs;frase.fontSize=fs+1;
        float natural=Mathf.Max(orden.GetPreferredValues(aviso).x,frase.GetPreferredValues(voz).x);
        // B se dibuja junto al botón dentro de la nota, lejos del HUD superior.
        float huecoB=mostrarGlifos&&!compacto?Mathf.Max(32f,32*k):0f;
        float controles=lado*(compacto||final?1:2)+huecoB;
        float w=compacto?orden.GetPreferredValues(aviso).x+pad*2+lado:
            Mathf.Clamp(extra?max:natural+2*pad+controles,min,max);
        float tx=w-2*pad-controles;
        float y=pad*.75f;
        float vf=Texto(frase,voz,fs+1,pad,y,tx);
        if(vf>0)y+=vf+4*k;
        y+=Texto(orden,aviso,fs,pad,y,vf>=lado?w-2*pad:tx);
        ayuda.gameObject.SetActive(extra);
        if(extra)y+=5*k+Texto(ayuda,f[2],fs,pad,y+5*k,w-2*pad);
        if(extra||final)
        {
            y+=4*k;
            Lugar(salir.rectTransform,pad,y,w-pad*2,lado);y+=lado;
        }
        float h=Mathf.Max(lado+4,y+pad*.75f);
        Lugar(plegar.rectTransform,w-lado,2,lado,lado);
        Lugar(ampliar.rectTransform,w-2*lado-(extra?0:huecoB),2,lado,lado);
        Lugar(filete,0,0,Mathf.Max(2,2*k),h);
        panel.sizeDelta=new Vector2(Mathf.Ceil(w),Mathf.Ceil(h));
    }
    internal void Dibujar(string clave,bool plegado,RectTransform foco,bool combate,List<Transform> nodos)
    {
        capa.localScale=Vector3.one/Mathf.Max(.01f,GetComponent<Canvas>().scaleFactor);
        string codigo=BitacoraTextos.T("es","en","pt","zh");
        bool nuevo=Clave!=clave;
        if(nuevo)detalle=false;
        float k=Mathf.Clamp(Mathf.Min(Screen.width/1536f,Screen.height/864f),.73f,2.4f);
        if(nuevo||ancho!=Screen.width||alto!=Screen.height||compacto!=plegado||mostrarGlifos!=EntradaMando.MostrarGlifos||idioma!=codigo||escala!=EscaladoFuentesGlobal.EscalaDeDibujo)
        {
            if(idioma!=codigo)Idioma(codigo);
            ancho=Screen.width;alto=Screen.height;Clave=clave;compacto=plegado;escala=EscaladoFuentesGlobal.EscalaDeDibujo;
            mostrarGlifos=EntradaMando.MostrarGlifos;
            Componer(k);
        }
        panel.gameObject.SetActive(true);
        bool izq=clave=="encuentro" || clave=="tareas";
        float margen=16*k;
        var pos=new Vector2(izq?margen:ancho-margen-panel.sizeDelta.x,combate?Mathf.Max(42*k,alto*.115f):alto*.102f);
        Lugar(panel,pos.x,pos.y,panel.sizeDelta.x,panel.sizeDelta.y);
        if(focoTrasCambio)
        {
            AtajoBotonMando.Enfocar(focoTrasCambio);
            focoTrasCambio=null;
        }
        int usados=0;
        if(!compacto)
        {
            if(nodos!=null && (detalle || clave=="inicio"))
            {
                var cam=Camera.main;
                if(cam)foreach(var n in nodos)
                {
                    var centro=n.TryGetComponent<NodoVisualRework>(out var visual)?visual.CentroGuia:n.position;
                    Vector3 p=cam.WorldToScreenPoint(centro);
                    if(p.z>0 && p.y>alto*.18f && p.y<alto*.89f && p.x>18*k && p.x<ancho-18*k)
                        Marcar(usados++,n,p,k,true,0);
                }
            }
            if(foco && foco.gameObject.activeInHierarchy)
            {
                var c=foco.GetComponentInParent<Canvas>()?.rootCanvas;
                var cam=c && c.renderMode!=RenderMode.ScreenSpaceOverlay?c.worldCamera:null;
                var p=RectTransformUtility.WorldToScreenPoint(cam,foco.TransformPoint(foco.rect.center));
                var sup=RectTransformUtility.WorldToScreenPoint(cam,foco.TransformPoint(new Vector3(foco.rect.center.x,foco.rect.yMax)));
                if(p.x>0&&p.x<ancho && sup.y<alto-40*k && sup.y>0 && foco.rect.height>0)
                    Marcar(usados++,foco,new Vector2(p.x,sup.y+(combate?40:15)*k),k,false,-90);
            }
        }
        for(int i=usados;i<marcas.Count;i++)marcas[i].gameObject.SetActive(false);
    }
    void Marcar(int i,Transform objetivo,Vector2 p,float k,bool aro,float angulo)
    {
        if(i==marcas.Count)
        {
            var r=Caja(capa,"Señal");r.SetAsFirstSibling();r.pivot=new Vector2(.5f,.5f);
            var m=r.gameObject.AddComponent<MarcaSendero>();m.raycastTarget=false;marcas.Add(m);
        }
        marcas[i].Fijar(objetivo,p,k,aro,angulo);
    }
}

[RequireComponent(typeof(CanvasRenderer))]
internal sealed class MarcaSendero : MaskableGraphic
{
    Transform destino;
    bool aro;
    float escala;
    internal void Fijar(Transform obj,Vector2 p,float k,bool circulo,float angulo)
    {
        var centro=new Vector2(Mathf.Round(p.x),Mathf.Round(p.y)-Screen.height);
        if(obj!=destino || !gameObject.activeSelf || (rectTransform.anchoredPosition-centro).sqrMagnitude>Mathf.Pow(5*k,2))
            rectTransform.anchoredPosition=centro;
        destino=obj;gameObject.SetActive(true);
        if(aro==circulo&&escala==k)return;
        aro=circulo;escala=k;
        rectTransform.sizeDelta=Vector2.one*(aro?48:25)*k;
        rectTransform.localRotation=Quaternion.Euler(0,0,angulo);
        SetVerticesDirty();
    }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        void Linea(Vector2 a,Vector2 b,float grosor,Color32 tono)
        {
            Vector2 n=Vector2.Perpendicular((b-a).normalized)*grosor*.5f;
            int i=vh.currentVertCount;
            foreach(var p in new[]{a-n,a+n,b+n,b-n})vh.AddVert(p*escala,tono,Vector2.zero);
            vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);
        }
        for(int capa=0;capa<2;capa++)
        {
            Color32 tono=capa==0?new Color32(40,17,9,213):new Color32(255,150,66,255);
            float g=capa==0?3.5f:1.6f;
            if(aro)
            {
                for(int i=0;i<64;i++)
                {
                    if(i%16<2)continue;
                    Vector2 Punto(float j)=>new Vector2(Mathf.Cos(j*Mathf.PI/32),Mathf.Sin(j*Mathf.PI/32))*23;
                    Linea(Punto(i),Punto(i+1.08f),g,tono);
                }
            }
            else
            {
                Linea(new Vector2(-9,0),new Vector2(8,0),g,tono);
                Linea(new Vector2(1,6),new Vector2(8,0),g,tono);
                Linea(new Vector2(1,-6),new Vector2(8,0),g,tono);
            }
        }
    }
}
