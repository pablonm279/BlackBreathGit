using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Paños V4: la malla mueve la tela, nunca el anclaje, el soporte ni la superficie de interacción.
internal static class EstandartesCaravanaUI
{
    const string Arte = "Ascua/EstadosCaravana/";
    static readonly Dictionary<TipoEstadoCaravana,Texture2D> texturas = new();
    static readonly Color Metal = new Color32(169,137,80,255);
    static readonly Color Canto = new Color32(220,194,140,255);
    static readonly Color Marfil = new Color32(241,219,164,255);
    static readonly TipoEstadoCaravana[] estadosBatalla =
    {
        TipoEstadoCaravana.Inspiracion, TipoEstadoCaravana.Acobardados,
        TipoEstadoCaravana.Compromiso, TipoEstadoCaravana.Desmotivacion
    };

    static RectTransform Rect(Transform padre, string nombre, float x, float y, float w, float h)
    {
        var r = new GameObject(nombre, typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(padre,false);
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0,1);
        r.sizeDelta = new Vector2(w,h);
        r.anchoredPosition = new Vector2(x,-y);
        return r;
    }

    static Image MetalPlano(Transform padre, string nombre, float x, float y, float w, float h, Color color)
    {
        Image imagen = Rect(padre,nombre,x,y,w,h).gameObject.AddComponent<Image>();
        imagen.color = color;
        imagen.raycastTarget = false;
        return imagen;
    }

    static Texture2D Textura(TipoEstadoCaravana tipo)
    {
        if (!texturas.TryGetValue(tipo,out var tex))
        {
            tex = Resources.Load<Texture2D>(Arte+(int)tipo);
            if (tex) texturas.Add(tipo,tex);
        }
        return tex;
    }

    internal static IconoEstadoCaravanaUI Crear(Transform padre, TipoEstadoCaravana tipo, float x, float y,
        float ancho, float alto, bool contador, bool halo)
    {
        var r = Rect(padre,"Estandarte_"+tipo,x,y,ancho,alto);
        var textura = Textura(tipo);
        if (halo && !AccessibilitySettings.ReduceFlashes)
        {
            var luz = Rect(r,"Halo discreto",-2,9,ancho+4,alto-7).gameObject.AddComponent<RawImage>();
            luz.texture = Resources.Load<Texture2D>("Ascua/Luz");
            luz.color = new Color32(209,166,99,37);
            luz.raycastTarget = false;
            luz.enabled = luz.texture;
        }
        var golpe = r.gameObject.AddComponent<Image>();
        golpe.color = Color.clear;
        golpe.raycastTarget = true;
        if (textura)
        {
            var pano = Rect(r,"Paño",0,0,ancho,alto).gameObject.AddComponent<PanoEstandarteCaravana>();
            pano.Configurar(textura,(int)tipo*.49f);
        }
        MetalPlano(r,"Barra bronce",1,2,ancho-2,2.8f,Metal);
        MetalPlano(r,"Filete de luz",2,2,ancho-4,.65f,Canto);
        var remache = MetalPlano(r,"Remache",ancho*.5f-2.1f,.8f,4.2f,4.2f,Canto);
        remache.rectTransform.localRotation = Quaternion.Euler(0,0,45);

        TMP_Text cuenta = null;
        if (contador)
        {
            cuenta = Rect(r,"Cargas pendientes",3,alto*.63f,ancho-6,alto*.24f).gameObject.AddComponent<TextMeshProUGUI>();
            cuenta.alignment = TextAlignmentOptions.Center;
            cuenta.textWrappingMode = TextWrappingModes.NoWrap;
            cuenta.raycastTarget = false;
        }
        var icono = r.gameObject.AddComponent<IconoEstadoCaravanaUI>();
        icono.Configurar(null,cuenta as TextMeshProUGUI);
        icono.PriorizarTooltip = true;
        if (contador && !halo)
          ContextualTips.Request("caravan_status_first", r, () => icono && icono.isActiveAndEnabled);
        return icono;
    }

    internal static string Tooltip(TipoEstadoCaravana tipo, int pendientes, bool activo, bool antesDeBatalla = false)
    {
        string cabecera = BitacoraTextos.T("Estado de la caravana","Caravan status","Estado da caravana","商队状态");
        string info = "<b>"+cabecera+"</b>\n<b>"+ManagerListaEstadosCaravana.NombreTraducido(tipo)+"</b>\n"
            +ManagerListaEstadosCaravana.DescripcionTraducida(tipo);
        if (antesDeBatalla)
            info += "\n"+BitacoraTextos.T("Se aplica al entrar en este combate.","Applies when this battle begins.",
                "Aplica-se ao entrar nesta batalha.","进入这场战斗时生效。");
        if (activo)
            info += "\n"+BitacoraTextos.T("En curso","In effect","Em efeito","生效中");
        if (pendientes > 0)
            info += "\n"+BitacoraTextos.T($"Cargas pendientes: {pendientes}",$"Pending stacks: {pendientes}",
                $"Acúmulos pendentes: {pendientes}",$"待用层数：{pendientes}");
        return info;
    }

    internal static void DibujarPreparacion(RectTransform padre, EstadosCaravana estados)
    {
        if (estados == null) return;
        int i = 0;
        foreach (var tipo in estadosBatalla)
        {
            int stacks = estados.CargasPendientesVisibles(tipo);
            bool activa = estados.EstadoEnCurso(tipo);
            if (stacks <= 0 && !activa) continue;
            var icono = Crear(padre,tipo,22+(i%2)*28,20+(i/2)*58,26,48,false,true);
            icono.Representar(null,stacks,Tooltip(tipo,stacks,activa,!activa),true,Marfil,TipografiaInterfaz.Datos,18);
            i++;
        }
    }
}

[RequireComponent(typeof(CanvasRenderer))]
internal sealed class PanoEstandarteCaravana : MaskableGraphic
{
    Texture2D textura;
    float fase;
    float tiempo;
    int cuadro = -1;
    bool reducido;
    public override Texture mainTexture => textura ? textura : Texture2D.whiteTexture;

    internal void Configurar(Texture2D png, float desfase)
    {
        textura=png;
        fase=desfase;
        raycastTarget=false;
        SetAllDirty();
    }

    void Update()
    {
        bool sinMovimiento=AccessibilitySettings.ReduceCameraSway || AccessibilitySettings.ReduceShake;
        float ahora=Time.unscaledTime;
        int siguiente=Mathf.FloorToInt(ahora*24f);
        if (sinMovimiento==reducido && (sinMovimiento || siguiente==cuadro)) return;
        reducido=sinMovimiento;
        cuadro=siguiente;
        tiempo=ahora;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (!textura) return;
        Rect r=GetPixelAdjustedRect();
        const int filas=10;
        float t = Mathf.Repeat(tiempo,19f);
        float progreso = Mathf.Clamp01((t-16.6f)/1.8f);
        float rafaga = reducido ? 0f : 1.6f*Mathf.Sin(Mathf.PI*progreso)*Mathf.Sin(2*Mathf.PI*progreso);
        for(int i=0;i<=filas;i++)
        {
            float v=i/(float)filas;
            float peso=(1f-v)*(1f-v);
            float vaiven = reducido ? 0f : .68f*Mathf.Sin(tiempo*1.8f+fase+v*2.2f);
            float x = peso*(vaiven+rafaga)*(r.width/42f);
            float y = Mathf.Lerp(r.yMin,r.yMax,v);
            vh.AddVert(new Vector3(r.xMin+x,y),color,new Vector2(0,v));
            vh.AddVert(new Vector3(r.xMax+x,y),color,new Vector2(1,v));
            if(i<filas)
            {
                int j=i*2;
                vh.AddTriangle(j,j+2,j+3);vh.AddTriangle(j,j+3,j+1);
            }
        }
    }
}
