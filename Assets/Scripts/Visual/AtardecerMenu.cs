using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// Sólo existe mientras se muestra el menú. Los sprites y materiales de disco no se editan.
public sealed class AtardecerMenu : MonoBehaviour
{
    [Range(0,1)] public float bruma = .78f, polvo = .85f, luz = .85f, nubes = .75f;
    [Range(0,1)] public float aliento = .85f, sombra = .8f, relampago = .48f;
    [Range(0,1)] public float hojas = 1, cuervos = 1, motas = 1, profundidad = .8f;
    [Range(0,1)] public float titulo = .85f, botones = .9f, sonido = .65f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Registrar()
    {
        SceneManager.sceneLoaded -= Instalar;
        SceneManager.sceneLoaded += Instalar;
    }

    static void Instalar(Scene escena, LoadSceneMode modo)
    {
        if (escena.name != "ES-MenuPrincipal") return;
        foreach (var raiz in escena.GetRootGameObjects())
            if (raiz.name == "CanvasFondos" && !raiz.TryGetComponent<AtardecerMenu>(out _))
                raiz.AddComponent<AtardecerMenu>();
    }

    readonly System.Random azar = new System.Random();
    readonly List<Material> materiales = new List<Material>();
    readonly List<Image> originales = new List<Image>();
    readonly List<GameObject> creados = new List<GameObject>();
    readonly List<(Button boton, Image halo)> focos = new List<(Button, Image)>();
    readonly List<Image> halos = new List<Image>();
    Shader shader;
    Texture2D ruido;
    Material valle, humo, cielo, oro, suave, destellos;
    readonly List<(RectTransform rect, Vector2 tam)> planos = new List<(RectTransform, Vector2)>();
    Image fondo;
    RectTransform camino, frente, velo, borde;
    GameObject previo;
    Parallaxcontroller parallax;
    Vector2 entrada, inicio;
    VientoMenu aire;
    AudioSource viento, eventos;
    AudioClip alas, soplo, crujido;
    float t, rafaga, vuelo, pulso, nube, flash, nivel = -1;
    bool suspendido, listo;

    float Entre(float min, float max) => Mathf.Lerp(min,max,(float)azar.NextDouble());

    Material Capa(int modo)
    {
        var m = new Material(shader) { hideFlags = HideFlags.DontSave };
        m.SetFloat("_Modo", modo);
        m.SetTexture("_Noise", ruido);
        materiales.Add(m);
        return m;
    }

    T Crear<T>(Transform padre, string nombre) where T : Graphic
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer));
        creados.Add(go);
        go.layer = padre.gameObject.layer;
        go.transform.SetParent(padre,false);
        var g = go.AddComponent<T>();
        g.raycastTarget = false;
        return g;
    }

    Image Halo(Transform padre, Vector2 tam, Color color)
    {
        var h = Crear<Image>(padre,"Luz del ocaso");
        h.material = suave;
        h.transform.SetAsFirstSibling();
        h.rectTransform.sizeDelta = tam;
        h.color = color;
        h.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        return h;
    }

    void Revestir(Image img, Material m)
    {
        if (!img || img.material != img.defaultMaterial) return;
        originales.Add(img);
        img.material = m;
    }

    void Start()
    {
        shader = Resources.Load<Shader>("AtardecerMenu");
        camino = transform.Find("Camino_caravana") as RectTransform;
        frente = transform.Find("PrimerPlano") as RectTransform;
        parallax = GetComponentInChildren<Parallaxcontroller>();
        var menu = FindFirstObjectByType<MenuController>();
        var ui = menu && menu.logoEspaniol ? menu.logoEspaniol.transform.parent : null;
        if (!shader || !shader.isSupported || !camino || !frente || !ui || !parallax) return;
        previo = ui.Find("ContainerPrePartida")?.gameObject;
        if (!previo) return;
        inicio = parallax.targetNormalized;
        foreach (var plano in parallax.layers)
            if (plano.rect) planos.Add((plano.rect,plano.rect.sizeDelta));
        var datos = new byte[128*128];
        azar.NextBytes(datos);
        ruido = new Texture2D(128,128,TextureFormat.R8,false,true) { wrapMode=TextureWrapMode.Repeat };
        ruido.LoadRawTextureData(datos);
        ruido.Apply(false,true);
        valle = Capa(0); humo = Capa(1); cielo = Capa(2); oro = Capa(3); suave = Capa(4); destellos = Capa(5);
        var paisaje = Crear<Image>(transform,"Bruma y luz del valle");
        paisaje.material = valle;
        velo = paisaje.rectTransform;
        velo.SetSiblingIndex(frente.GetSiblingIndex());
        var neblina = Crear<Image>(transform,"Aliento tras la caravana");
        neblina.material = humo;
        borde = neblina.rectTransform;
        var nubesFondo = transform.Find("Nubes")?.GetComponent<Image>();
        if (nubesFondo) nubesFondo.raycastTarget = false;
        Revestir(nubesFondo, cielo);
        aire = Crear<VientoMenu>(transform,"Viento del camino");
        foreach (var logo in new[]{menu.logoIngles,menu.logoEspaniol,menu.logoPortugues,menu.logoChino})
        {
            if (!logo) continue;
            foreach (var img in logo.GetComponentsInChildren<Image>(true))
                if (img.name=="Logo" && img.color.maxColorComponent>.1f) Revestir(img,oro);
            halos.Add(Halo(logo.transform,new Vector2(130,470),new Color(1,.56f,.2f,0)));
        }
        var lista = ui.Find("Botonera");
        if (lista)
        {
            fondo = Halo(ui,new Vector2(580,820),new Color(.02f,.014f,.01f,.66f));
            fondo.rectTransform.anchorMin = fondo.rectTransform.anchorMax = new Vector2(1,0);
            fondo.rectTransform.anchoredPosition = new Vector2(-120,180);
            fondo.transform.SetSiblingIndex(lista.GetSiblingIndex());
            foreach (var b in lista.GetComponentsInChildren<Button>(true))
            {
                var h = Halo(b.transform,new Vector2(186,42),new Color(.11f,.74f,.65f,0));
                h.material=destellos;
                focos.Add((b,h));
            }
        }
        viento = gameObject.AddComponent<AudioSource>();
        eventos = gameObject.AddComponent<AudioSource>();
        viento.loop = true;
        viento.playOnAwake = eventos.playOnAwake = false;
        alas = Resources.Load<AudioClip>("Cuervos_escape");
        soplo = Resources.Load<AudioClip>("Sonidos/aliento");
        viento.clip = Resources.Load<AudioClip>("VFX/Viento");
        crujido = CrearCrujido();
        rafaga=Entre(1,4); vuelo=Entre(25,40); pulso=Entre(1,3); nube=Entre(5,14); flash=Entre(34,75);
        listo=true;
        Mostrar(!previo.activeInHierarchy);
    }

    // Ráfaga de hojarasca y un breve chirrido de eje, con envolventes independientes.
    AudioClip CrearCrujido()
    {
        const int hz=22050;
        var muestras=new float[hz*2];
        float anterior=0, fase=0;
        for(int j=0;j<muestras.Length;j++)
        {
            float s=j/(float)hz, r=Entre(-1,1);
            fase+=Mathf.PI*2*(188+27*Mathf.Sin(9*s)+5*Mathf.Sin(41*s))/hz;
            float eje=Mathf.Exp(-32*(s-.82f)*(s-.82f));
            muestras[j]=Mathf.Sin(s*Mathf.PI*.5f)*(.09f*(r-anterior)*Mathf.Abs(Mathf.Sin(14*s))
                +eje*(.26f*Mathf.Sin(fase)+.11f*Mathf.Sin(2.05f*fase)));
            anterior=r;
        }
        var clip=AudioClip.Create("Hojas y madera",muestras.Length,1,hz,false);
        clip.SetData(muestras,0);
        return clip;
    }

    void Mostrar(bool visible)
    {
        suspendido=!visible;
        // En prepartida continúa el mismo primer plano, sin reiniciar las partículas.
        foreach(var go in creados)
            if(go) go.SetActive(visible || (isActiveAndEnabled &&
                (go==aire.gameObject || go==borde.gameObject || go==velo.gameObject)));
        foreach(var img in originales)
            if(img) img.material=visible ? (img.name=="Nubes" ? cielo : oro) : null;
        parallax.targetNormalized=inicio;
        foreach(var (rect,tam) in planos) if(rect) rect.sizeDelta=tam;
        if (!visible) { viento.Stop(); eventos.Stop(); }
        else if (viento.clip) { viento.volume=0; viento.Play(); nivel=-1; }
    }

    void OnDisable() { if(listo && parallax) Mostrar(false); }
    void OnEnable() { if(listo && previo) Mostrar(!previo.activeInHierarchy); }

    void OnDestroy()
    {
        foreach(var m in materiales) Destroy(m);
        foreach(var go in creados) if(go) Destroy(go);
        if(ruido) Destroy(ruido);
        if(crujido) Destroy(crujido);
        if(viento) Destroy(viento);
        if(eventos) Destroy(eventos);
    }

    float Ciclo(ref float inicioEvento,float duracion,float min,float max,AudioClip clip=null,float volumen=0)
    {
        float edad=t-inicioEvento;
        if(edad<0) return 0;
        if(!suspendido && edad<Time.unscaledDeltaTime && clip && volumen>0) eventos.PlayOneShot(clip,volumen);
        if(edad>=duracion) { inicioEvento+=Entre(min,max); return 0; }
        return edad/duracion;
    }

    void AnimarCamino()
    {
        velo.sizeDelta=camino.rect.size;
        velo.localScale=camino.localScale;
        velo.anchoredPosition=camino.anchoredPosition;
        borde.localScale=aire.rectTransform.localScale=frente.localScale;
        const float alturaAliento=.30f;
        borde.sizeDelta=Vector2.Scale(frente.rect.size,new Vector2(1,alturaAliento));
        borde.anchoredPosition=frente.anchoredPosition-Vector2.up*(frente.rect.height*(1-alturaAliento)*.5f*frente.localScale.y);
        aire.rectTransform.sizeDelta=frente.rect.size;
        aire.rectTransform.anchoredPosition=frente.anchoredPosition;

        float hojasT=Ciclo(ref rafaga,6,8,15,crujido,.54f*hojas);
        // Ciclo mide de inicio a inicio. Tras los 10 s de vuelo quedan 60–90 s de pausa.
        float avesT=Ciclo(ref vuelo,10,70,100,alas,.51f*cuervos);
        float alientoT=Ciclo(ref pulso,13,30,60,soplo,.36f*aliento);
        float paso=Ciclo(ref nube,12,15,30);

        float intensidad=(.75f+.12f*Mathf.Sin(alientoT*Mathf.PI))*aliento;
        valle.SetFloat("_Reloj",t);
        valle.SetVector("_Clima",new Vector4(suspendido ? 0 : bruma,polvo,suspendido ? 0 : sombra*Mathf.Sin(paso*Mathf.PI),paso*1.6f-.3f));
        valle.SetVector("_Luz",new Vector4(suspendido ? 0 : luz,0,0,0));
        humo.SetFloat("_Reloj",t);
        humo.SetFloat("_Fuerza",intensidad);
        if(borde.gameObject.activeSelf!=(intensidad>.001f)) borde.gameObject.SetActive(intensidad>.001f);
        aire.Animar(t,hojasT,suspendido ? 0 : avesT,hojas,cuervos,motas,intensidad);
    }

    void LateUpdate()
    {
        if(!listo || !previo) return;
        if(previo.activeInHierarchy!=suspendido) Mostrar(!previo.activeInHierarchy);

        float dt=Time.unscaledDeltaTime;
        t+=dt;
        AnimarCamino();
        float destello=AccessibilitySettings.ReduceFlashes?0:Ciclo(ref flash,1.35f,45,90);
        if(suspendido) return;
        Vector2 cursor=EntradaPuntero.Posicion;
        Vector2 dir=new Vector2(cursor.x/Mathf.Max(1,Screen.width)-.5f,cursor.y/Mathf.Max(1,Screen.height)-.5f);
        entrada=Vector2.Lerp(entrada,Vector2.ClampMagnitude(dir,.6f),1-Mathf.Exp(-dt*2));
        parallax.targetNormalized=AccessibilitySettings.ReduceCameraSway?inicio:inicio+entrada*(.115f*profundidad);
        if(t-dt<5)
        {
            float zoom=1-.019f*profundidad*(1-Mathf.SmoothStep(0,1,t/5));
            foreach(var (rect,tam) in planos) rect.sizeDelta=tam*zoom;
        }
        float volumen=sonido*Mathf.Clamp01(t/3);
        if(Mathf.Abs(volumen-nivel)>.001f || (volumen==0 && nivel!=0))
        {
            nivel=volumen;
            AjustesAudio.AplicarVolumenSfx(viento,.085f*nivel);
            AjustesAudio.AplicarVolumenSfx(eventos,.18f*nivel);
        }

        cielo.SetFloat("_Reloj",t);
        cielo.SetFloat("_Fuerza",nubes);
        cielo.SetVector("_Luz",new Vector4(0,relampago*Mathf.Sin(destello*Mathf.PI)*Mathf.Exp(-destello*4),0,0));
        oro.SetFloat("_Reloj",t);
        oro.SetFloat("_Fuerza",titulo);
        destellos.SetFloat("_Reloj",t);
        if(fondo) fondo.canvasRenderer.SetAlpha(botones);
        foreach(var h in halos) h.color=new Color(1,.56f,.2f,titulo*(.085f+.018f*Mathf.Sin(t))*Mathf.Clamp01(t/2));
        var seleccionado=EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
        foreach(var (b,h) in focos)
        {
            if(!b || !h) continue;
            var canvas=h.canvas;
            var cam=canvas && canvas.renderMode!=RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            bool activo=b.isActiveAndEnabled && b.IsInteractable() && (seleccionado==b.gameObject ||
                RectTransformUtility.RectangleContainsScreenPoint((RectTransform)b.transform,cursor,cam));
            var c=h.color;
            c.a=Mathf.MoveTowards(c.a,activo ? .135f*botones : 0,dt*.8f);
            h.color=c;
        }
    }
}
