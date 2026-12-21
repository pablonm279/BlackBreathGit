using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed partial class MenuAscua
{
    RectTransform bloquePresagios, anclaProtectorFicha;
    readonly RectTransform[] controlesPresagio = new RectTransform[2];
    readonly TMP_Text[] nombresPresagio = new TMP_Text[2];
    readonly string[] efectosPresagio = new string[2];
    TMP_Text puntoPresagios, vacioPresagios;
    RectTransform destelloIzquierdo, destelloDerecho;
    string ultimoPresagio1, ultimoPresagio2;

    void CrearPresagios()
    {
        primero=panel.Find("txtPresagio1").GetComponent<TMP_Text>();
        segundo=panel.Find("txtPresagio2").GetComponent<TMP_Text>();
        primero.gameObject.SetActive(false);segundo.gameObject.SetActive(false);
        bloquePresagios=Fila(Nuevo(panel,"Presagios"),Eje,634,510,106);
        Arte(bloquePresagios,"Separador",0,-43,370,12,Alfa(Oro,.47f));
        var titulo=Caja(Nuevo(bloquePresagios,"Encabezado de presagios"),0,-18,235,26);
        var etiqueta=Texto(titulo,"Presagios",0,0,225,26,17,Oro,SC);
        etiqueta.characterSpacing=6f;
        Idiomas(etiqueta,"PRESAGIOS","OMENS","PRESSÁGIOS","预兆");
        var ayudaOriginal=panel.Find("ImPresagio").GetComponent<PrePartidaTooltip>();
        var b=Control(titulo,pulso);
        b.onClick.AddListener(()=>AbrirPresagios(titulo));
        VincularAyudaDeFoco(titulo,(origen,visible)=>
            MostrarAyuda(origen,visible,L("Presagios","Omens","Presságios","预兆"),"Destello",
                ayudaOriginal.ObtenerTextoActual(),false));

        for(int i=0;i<2;i++)
        {
            int orden=i;
            var boton=Caja(Nuevo(bloquePresagios,"Presagio "+(i+1)),0,17,230,30);
            controlesPresagio[i]=boton;
            var nombre=Texto(boton,"Nombre",0,0,230,30,22,Brasa,Relato);
            nombre.fontStyle=FontStyles.Italic;
            nombre.textWrappingMode=TextWrappingModes.NoWrap;
            nombre.overflowMode=TextOverflowModes.Ellipsis;
            nombresPresagio[i]=nombre;
            Control(boton,pulso).onClick.AddListener(()=>AbrirPresagios(boton));
            VincularAyudaDeFoco(boton,(origen,visible)=>
                MostrarAyuda(origen,visible,nombre.text,"Destello",efectosPresagio[orden]??"",false));
        }
        puntoPresagios=Texto(bloquePresagios,"Punto medio",0,17,18,28,22,Oro,SC);
        puntoPresagios.text="·";
        vacioPresagios=Texto(bloquePresagios,"Sin presagios",0,17,455,31,22,Marfil,Relato);
        vacioPresagios.fontStyle=FontStyles.Italic;
        destelloIzquierdo=Arte(bloquePresagios,"Destello",-235,17,17,17,Oro).rectTransform;
        destelloDerecho=Arte(bloquePresagios,"Destello",235,17,17,17,Oro).rectTransform;
    }

    void AbrirPresagios(Transform origen)
    {
        AbrirHoja(origen,L("Presagios del camino","Omens of the road","Presságios do caminho","路途预兆"),
            (primero.text+"\n\n"+segundo.text).Trim());
    }

    static bool DesarmarPresagio(string s,out string titulo,out string cuerpo)
    {
        titulo="";cuerpo="";
        if(string.IsNullOrEmpty(s))return false;
        int a=s.IndexOf("<b>",System.StringComparison.Ordinal);
        int b=s.IndexOf("</b>",System.StringComparison.Ordinal);
        if(a<0 || b<=a+3)return false;
        titulo=s.Substring(a+3,b-a-3).Trim().TrimEnd(':','：').TrimEnd();
        cuerpo=s.Substring(b+4).TrimStart();
        if(cuerpo.StartsWith("</color>",System.StringComparison.Ordinal))
            cuerpo=cuerpo.Substring(8).TrimStart();
        return titulo.Length>0;
    }

    void ActualizarPresagios()
    {
        ultimoPresagio1=primero.text;ultimoPresagio2=segundo.text;
        string n1,n2;
        bool uno=DesarmarPresagio(ultimoPresagio1,out n1,out efectosPresagio[0]);
        bool dos=DesarmarPresagio(ultimoPresagio2,out n2,out efectosPresagio[1]);
        bool bloque=PrePartidaManager.MostrarPreviaPresagios(idZona) && !string.IsNullOrEmpty(ultimoPresagio1);
        bloquePresagios.gameObject.SetActive(bloque);
        controlesPresagio[0].gameObject.SetActive(uno);
        controlesPresagio[1].gameObject.SetActive(dos);
        vacioPresagios.gameObject.SetActive(!uno && !dos);
        vacioPresagios.text=ultimoPresagio1??"";
        nombresPresagio[0].text=n1;nombresPresagio[1].text=n2;
        float a=uno?Mathf.Clamp(nombresPresagio[0].GetPreferredValues(n1).x/U+14f,49f,450f):0;
        float b=dos?Mathf.Clamp(nombresPresagio[1].GetPreferredValues(n2).x/U+14f,49f,450f):0;
        const float gap=20;
        bool paralelo=uno && dos && a+b+gap<=450f;
        DisponerPresagios(paralelo,a,b,uno,dos);
    }

    void DisponerPresagios(bool paralelo,float a,float b,bool uno,bool dos)
    {
        puntoPresagios.gameObject.SetActive(paralelo);
        float ancho=0,y=17f;
        if(paralelo)
        {
            float primeroX=-(b+20)*.5f,segundoX=(a+20)*.5f;
            PresagioFila(0,primeroX,y,a);
            PresagioFila(1,segundoX,y,b);
            Caja(puntoPresagios.transform,(a-b)*.5f,y,18,28);
            ancho=a+b+20;
        }
        else if(uno && dos)
        {
            PresagioFila(0,0,10,a);
            PresagioFila(1,0,39,b);
            ancho=Mathf.Max(a,b);y=24.5f;
        }
        else if(uno || dos)
        {
            ancho=uno?a:b;
            PresagioFila(uno?0:1,0,y,ancho);
        }
        else ancho=Mathf.Clamp(vacioPresagios.GetPreferredValues(vacioPresagios.text).x/U,0,449);
        float x=Mathf.Min(245,ancho*.5f+20);
        Caja(destelloIzquierdo,-x,y,17,17);
        Caja(destelloDerecho,x,y,17,17);
    }

    void PresagioFila(int i,float x,float y,float ancho)
    {
        Caja(controlesPresagio[i],x,y,ancho,29);
        Caja(nombresPresagio[i].transform,0,0,Mathf.Max(22,ancho-5),29);
    }

    void VincularAyudaDeFoco(RectTransform control,System.Action<PrePartidaTooltip,bool> mostrar)
    {
        var tooltip=control.GetComponent<PrePartidaTooltip>() ?? control.gameObject.AddComponent<PrePartidaTooltip>();
        var foco=control.gameObject.AddComponent<FocoFichaPrepartida>();
        foco.tooltip=tooltip;
        tooltip.VistaPersonalizada=(origen,visible)=>{
            if(visible || !foco.FocoTeclado)mostrar(origen,visible);
        };
    }

    bool PosicionarFichaProtector(RectTransform ficha)
    {
        if(!anclaProtectorFicha || !(ficha.parent is RectTransform cont))return false;
        var borde=panel.Find("Identidad de la caravana") as RectTransform;
        if(!borde)return false;
        var refIzq=cont.InverseTransformPoint(borde.TransformPoint(borde.rect.xMin,0,0));
        var refY=cont.InverseTransformPoint(anclaProtectorFicha.TransformPoint(anclaProtectorFicha.rect.center));
        Rect r=cont.rect;
        float interno=14*U,gap=12*U;
        float escalaBase=.8f*EscalaAyudasViaje;
        float espacio=Mathf.Max(1,refIzq.x-r.xMin-interno-gap);
        float escala=Mathf.Min(escalaBase,espacio/Mathf.Max(1,ficha.rect.width),
            Mathf.Max(1,r.height-2*interno)/Mathf.Max(1,ficha.rect.height));
        ficha.localScale=Vector3.one*escala;
        Vector2 sem=ficha.rect.size*(escala*.5f);
        float x=Mathf.Clamp(refIzq.x-gap-sem.x,r.xMin+interno+sem.x,r.xMax-interno-sem.x);
        float y=Mathf.Clamp(refY.y,r.yMin+interno+sem.y,r.yMax-interno-sem.y);
        ficha.localPosition=new Vector3(x,y,0);
        return true;
    }
}

internal sealed class FocoFichaPrepartida : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    internal PrePartidaTooltip tooltip;
    internal bool FocoTeclado { get; private set; }
    bool dentro;
    public void OnPointerEnter(PointerEventData e)=>dentro=true;
    public void OnPointerExit(PointerEventData e)=>dentro=false;
    public void OnSelect(BaseEventData e)
    {
        if(e is PointerEventData)return;
        FocoTeclado=true;
        if(tooltip)tooltip.VistaPersonalizada?.Invoke(tooltip,true);
    }
    public void OnDeselect(BaseEventData e)
    {
        FocoTeclado=false;
        if(!dentro && tooltip)tooltip.VistaPersonalizada?.Invoke(tooltip,false);
    }
    void OnDisable()
    {
        dentro=FocoTeclado=false;
        if(tooltip)tooltip.VistaPersonalizada?.Invoke(tooltip,false);
    }
}
