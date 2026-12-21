using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using V = UnityEngine.Vector3;

// La campaña decide el resultado entre la ida y el regreso. La escena no hace tiradas.
public sealed class ScoutExplorationSequenceFx : MonoBehaviour
{
    static ScoutExplorationSequenceFx activa;
    readonly List<V> puntos = new();
    readonly List<float> distancias = new();
    readonly List<ModeloExploradorMapa> grupo = new();
    readonly List<Renderer> ocultos = new();
    readonly List<SpriteRenderer> brumas = new();
    float longitud, escala, tiempo;
    Camera camara;
    bool cerrado;
    Matrix4x4 proyeccionInicial;
    Vector2 centroZoom;
    bool zoomAplicado;
    RectTransform progreso;
    MapDecorator terreno;
    CampaignManager campaña;
    CanvasGroup interfaz;
    Texture2D viñeta, niebla;
    Sprite velo;
    Transform mundo;
    CampaignManager.ResultadoExploradoresCampania resultado;

    public static IEnumerator ReproducirTrayecto(Nodo origen,Nodo destino,float duracion)
    {
        if(activa) activa.Cerrar();
        if(!origen || !destino || !CampaignManager.Instance) yield break;
        var fx=new GameObject("Exploración",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),
            typeof(CanvasGroup)).AddComponent<ScoutExplorationSequenceFx>();
        activa=fx;
        bool listo=false;
        try { listo=fx.Preparar(CampaignManager.Instance,origen,destino); }
        catch(System.Exception e) { Debug.LogException(e); }
        if(!listo){fx.Cerrar();yield break;}
        yield return fx.Animar(duracion);
    }

    public static IEnumerator ReproducirResultado(CampaignManager.ResultadoExploradoresCampania res,float duracion)
    {
        var fx=activa;
        if(!fx) yield break;
        fx.resultado=res;
        try { if(res!=null) yield return fx.Animar(duracion); }
        finally { if(fx) fx.Cerrar(); }
    }

    IEnumerator Animar(float duracion)
    {
        float reloj=0;
        while(this && !cerrado && reloj<duracion){
            float dt=Mathf.Min(Time.unscaledDeltaTime,duracion-reloj);
            reloj+=dt;
            Cuadro(reloj/duracion,dt);
            yield return null;
        }
    }

    bool Preparar(CampaignManager cm,Nodo origen,Nodo destino)
    {
        campaña=cm;
        var mapa=cm.scMapaManager;
        if(!mapa || !mapa.goCaravana) return false;
        var convoy=mapa.goCaravana;
        var lider=convoy.GetComponentInChildren<temblequecaravana>();
        escala=lider?lider.transform.TransformVector(V.forward).magnitude:mapa.ObtenerPasoMapa()/65;
        escala=Mathf.Max(.001f,escala);
        terreno=cm.scAtributosZona?cm.scAtributosZona.GetComponent<MapDecorator>():null;
        var conexion=origen.ObtenerConexionHacia(destino);
        var camino=conexion!=null && conexion.linea?conexion.linea.GetComponent<LineRenderer>():null;
        V a=origen.transform.position,b=destino.transform.position;
        // El LineRenderer existente sólo proporciona la geometría del camino.
        if(camino && camino.positionCount>=2){
            V Punto(int i)=>camino.useWorldSpace?camino.GetPosition(i):camino.transform.TransformPoint(camino.GetPosition(i));
            int fin=camino.positionCount-1;
            bool inverso=(Punto(fin)-a).sqrMagnitude<(Punto(0)-a).sqrMagnitude;
            for(int i=0;i<=fin;i++) Agregar(Punto(inverso?fin-i:i));
        }
        if(puntos.Count<2){ puntos.Clear();distancias.Clear();longitud=0;Agregar(a);Agregar(b); }
        if(longitud<.01f) return false;
        camara=convoy.GetComponentInChildren<Camera>();
        if(!camara) camara=Camera.main;
        if(!camara) return false;
        // El punto medio queda fijo en pantalla durante toda la ida y la vuelta.
        proyeccionInicial=camara.projectionMatrix;
        var medio=camara.WorldToViewportPoint((a+b)*.5f);
        if(medio.z>0)
            centroZoom=new Vector2(Mathf.Clamp01(medio.x)*2-1,Mathf.Clamp01(medio.y)*2-1);
        foreach(var nodo in new[]{origen,destino})
            foreach(Transform hijo in nodo.transform)
                if(hijo.name.Contains("Nodo"))
                    foreach(var r in hijo.GetComponentsInChildren<Renderer>(true))
                        if(!r.forceRenderingOff && !(r is LineRenderer)) ocultos.Add(r);
        mundo=new GameObject("Partida de reconocimiento").transform;
        for(int i=0;i<5;i++) grupo.Add(new ModeloExploradorMapa(mundo,i,escala,cm.intTipoClima));
        CrearAmbiente();
        return true;
    }

    void Agregar(V punto)
    {
        if(puntos.Count>0){
            float tramo=V.ProjectOnPlane(punto-puntos[^1],V.up).magnitude;
            if(tramo<.0001f)return;
            longitud+=tramo;
        }
        puntos.Add(punto);
        distancias.Add(longitud);
    }

    V Ruta(float distancia)
    {
        int i=distancias.BinarySearch(Mathf.Clamp(distancia,0,longitud));
        if(i>=0) return puntos[i];
        i=~i;
        return V.Lerp(puntos[i-1],puntos[i],Mathf.InverseLerp(distancias[i-1],distancias[i],distancia));
    }

    V Suelo(V punto)
    {
        if(terreno && terreno.TrySampleSurface(punto,out var lugar,out _,.12f*escala)) return lugar;
        return punto;
    }

    static float Suave(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
    static float Pulso(float a,float b,float x)=>Suave(a,a+(b-a)*.36f,x)*(1-Suave(b-(b-a)*.36f,b,x));
    // Velocidad constante en el tramo central, con salida y frenado graduales.
    static float Recorrido(float x)
    {
        x=Mathf.Clamp01(x);
        const float r=.15f;
        if(x<r)return x*x/(2*r*(1-r));
        if(x>1-r)return 1-(1-x)*(1-x)/(2*r*(1-r));
        return (x-r*.5f)/(1-r);
    }

    void Cuadro(float p,float dt)
    {
        if(!camara || !campaña) return;
        tiempo+=dt;
        bool vuelta=resultado!=null;
        bool huida=vuelta && !resultado.exito;
        bool noche=campaña.EsNocheActual();
        float foco=vuelta?1-Suave(.70f,1,p):Suave(0,.19f,p);
        float bruma=vuelta?1-Suave(.02f,.43f,p):Suave(.79f,1,p);
        float senda=Mathf.Min(longitud*.19f,10.6f*escala);
        float frente=longitud-senda*.24f;
        var tr=camara.transform;
        // Escalar alrededor del ancla en coordenadas de proyección, sin trasladar la cámara.
        var zoom=Matrix4x4.identity;
        float extra=.10f*foco;
        zoom.m00=zoom.m11=1+extra;
        zoom.m03=-extra*centroZoom.x;
        zoom.m13=-extra*centroZoom.y;
        camara.projectionMatrix=zoom*proyeccionInicial;
        zoomAplicado=true;
        progreso.anchorMax=new Vector2(vuelta ? .5f+.5f*p : .5f*p,1);
        foreach(var r in ocultos) if(r) r.forceRenderingOff=foco>.18f;
        interfaz.alpha=foco;
        for(int i=0;i<brumas.Count;i++){
            var t=brumas[i].transform;
            brumas[i].color=new Color(1,1,1,.79f*bruma);
            t.rotation=tr.rotation;
            t.position=Suelo(Ruta(frente-senda*i*.19f))+escala*(V.up*(1+i%2)+
                tr.right*(2*Mathf.Sin(tiempo*.8f+i*2))-tr.forward*(3+i*.23f));
            t.localScale=new V(17+i%3,9+i%2*4,1)*escala;
        }
        for(int i=0;i<grupo.Count;i++){
            float fila=i*.25f;
            // En la vuelta el guía sale primero de la bruma. Invertir también las filas evita cruces.
            float retraso=vuelta?(huida?.043f:.018f)*fila:fila*.042f;
            float avance=vuelta?Mathf.InverseLerp(.045f+retraso,(huida?.72f:.83f)+retraso,p):
                Mathf.InverseLerp(.045f+retraso,.73f+retraso*.4f,p);
            float mover=Suave(0,.13f,avance)*(1-Suave(.88f,1,avance));
            float buscar=vuelta?0:Pulso(.69f,1.04f,p);
            float filaRuta=vuelta?1-fila:fila;
            float d=Mathf.Lerp(senda*(1-filaRuta),frente-senda*filaRuta,vuelta?1-Recorrido(avance):Recorrido(avance));
            V tangente=V.ProjectOnPlane(Ruta(d+escala)-Ruta(d-escala),V.up).normalized;
            if(tangente.sqrMagnitude<.5f)tangente=V.forward;
            float lado=i%2==0?-1:1;
            float z=(i==0?0:lado*(1.07f+.33f*i/4f))+Mathf.Sin(tiempo*2+i*4)*.3f*mover;
            z+=lado*(buscar*1.25f+(huida?.64f*mover:0));
            V sitio=Suelo(Ruta(d)+V.Cross(V.up,tangente)*escala*z);
            float giro=vuelta?180:buscar*lado*(i==0?6:34);
            float mirar=huida?lado*Pulso(.12f+i*.084f,.42f+i*.084f,p):vuelta?0:
                i==4?-Pulso(.31f,.53f,p):i==1?Pulso(.48f,.67f,p):0;
            float alpha=vuelta?(i<resultado.civilesDevueltos?Suave(.01f,.16f,p)*(1-Suave((huida?.68f:.78f)+retraso,.93f+retraso,p)):0):
                Suave(.04f+retraso,.17f+retraso,p)*(1-Suave(.875f,.999f,p));
            grupo[i].Posar(sitio,Quaternion.LookRotation(tangente)*Quaternion.Euler(0,giro,0),tiempo,dt,mover,
                buscar,mirar,alpha,noche,huida,vuelta && resultado.exito && resultado.critico,tr.rotation);
        }
    }

    void CrearAmbiente()
    {
        var canvas=GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder=7800;
        var scaler=GetComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1920,1080);
        scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        interfaz=GetComponent<CanvasGroup>();
        interfaz.alpha=0;
        interfaz.blocksRaycasts=false;
        viñeta=new Texture2D(128,128,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        niebla=new Texture2D(128,128,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        for(int y=0;y<128;y++) for(int x=0;x<128;x++){
            float u=x/63.5f-1,v=y/63.5f-1,r=u*u+v*v;
            viñeta.SetPixel(x,y,new Color(.02f,.016f,.014f,Mathf.Max(.51f*Suave(.32f,1.85f,r),.83f*Suave(.52f,1,-v))));
            float humo=Mathf.PerlinNoise(u*2+4,v*2+7);
            niebla.SetPixel(x,y,new Color(.27f,.31f,.32f,(1-Suave(0,1,r))*(.31f+.25f*humo)));
        }
        viñeta.Apply(false,true);
        niebla.Apply();
        velo=Sprite.Create(niebla,new Rect(0,0,128,128),new Vector2(.5f,.5f),128,0,SpriteMeshType.FullRect);
        for(int i=0;i<6;i++){
            var nube=new GameObject("Bruma").AddComponent<SpriteRenderer>();
            nube.sprite=velo;
            nube.transform.SetParent(mundo,false);
            brumas.Add(nube);
        }
        var fondo=VistaCampaniaUI.Rect(transform,"Viñeta");
        fondo.anchorMin=Vector2.zero;
        fondo.anchorMax=Vector2.one;
        fondo.offsetMin=fondo.offsetMax=Vector2.zero;
        fondo.gameObject.AddComponent<RawImage>().texture=viñeta;
        var texto=VistaCampaniaUI.Texto(transform,"Exploración",38,new Color32(235,216,181,255),TextAlignmentOptions.Center);
        texto.rectTransform.anchorMin=texto.rectTransform.anchorMax=new Vector2(.5f,0);
        texto.rectTransform.sizeDelta=new Vector2(840,72);
        texto.rectTransform.anchoredPosition=new Vector2(0,84);
        texto.text=campaña.LocExploradores("Misión en progreso…","Mission in progress…","Missão em andamento…","任务进行中…");
        var linea=VistaCampaniaUI.Rect(transform,"Trayecto");
        linea.anchorMin=linea.anchorMax=new Vector2(.5f,0);
        linea.anchoredPosition=new Vector2(0,44);
        linea.sizeDelta=new Vector2(420,3);
        VistaCampaniaUI.Sólido(linea,new Color32(93,76,55,220));
        progreso=VistaCampaniaUI.Rect(linea,"Avance");
        progreso.anchorMin=Vector2.zero;
        progreso.anchorMax=Vector2.up;
        progreso.offsetMin=progreso.offsetMax=Vector2.zero;
        VistaCampaniaUI.Sólido(progreso,VistaCampaniaUI.Bronce);
    }

    void Cerrar()
    {
        Limpiar();
        Destroy(gameObject);
    }

    void OnDestroy()=>Limpiar();

    void Limpiar()
    {
        if(cerrado)return;
        cerrado=true;
        if(activa==this) activa=null;
        if(camara && zoomAplicado) camara.ResetProjectionMatrix();
        foreach(var r in ocultos) if(r) r.forceRenderingOff=false;
        if(mundo) Destroy(mundo.gameObject);
        foreach(var modelo in grupo) modelo.Dispose();
        if(velo) Destroy(velo);
        if(niebla) Destroy(niebla);
        if(viñeta) Destroy(viñeta);
    }
}
