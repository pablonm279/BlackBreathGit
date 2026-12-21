using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// Una malla de tinta por claro, con planos separados para el bosque y las orillas.
public sealed class VidaGlain
{
    readonly List<Vector3> puntos = new List<Vector3>(6000);
    readonly List<Color32> colores = new List<Color32>(6000);
    readonly List<int> indices = new List<int>(9000);
    readonly MaterialPropertyBlock bloque = new MaterialPropertyBlock();
    readonly Mesh mesh, gotas;
    readonly MeshRenderer frente;
    readonly Material tintaLluvia;
    readonly Material tinta;
    readonly MeshRenderer capa;
    readonly MeshRenderer fondo;
    readonly bool lluvia;
    readonly string claro;
    readonly Vector2 escala, origen;
    Vector3 esquina, dx, dy;
    Vector3 baseOrilla, ejeXOrilla, ejeYOrilla;
    float anchoOrilla;
    float t;
    readonly System.Random azarAves = new System.Random();
    float proximoCruce;
    readonly MeshRenderer planos;
    readonly Material paisaje;
    Vector3 referencia;
    bool tieneReferencia;
    static readonly Color32 carbon = new Color32(20,14,21,255);
    static readonly Color32 negro = new Color32(10,8,14,255);
    static readonly int BosqueId = Shader.PropertyToID("_Bosque");
    readonly float lindero, profundidad;

    public VidaGlain(Transform padre, MeshRenderer baseFondo)
    {
        fondo = baseFondo;
        var mat = fondo.sharedMaterial;
        claro = mat.mainTexture.name;
        lluvia = mat.GetFloat("_Lluvia") > .5f;
        // Camino tiene raices y un sendero continuo. El signo evita recortar esa pintura.
        lindero = claro == "Camino" ? -.55f : claro == "Frente" ? .618f :
                  claro == "Santuario" ? .615f : claro == "Ciervo" ? .607f : .631f;
        profundidad = claro == "Corazon" ? .28f : claro == "Santuario" ? .37f :
                      claro == "Frente" ? .57f : .48f;
        escala = mat.mainTextureScale;
        origen = mat.mainTextureOffset;
        var shader = Resources.Load<Shader>("Glain/Siluetas");
        if (!shader || !shader.isSupported) return;
        tinta = new Material(shader) { hideFlags = HideFlags.DontSave };
        mesh = new Mesh { name = "Trazos de Glain", hideFlags = HideFlags.DontSave };
        mesh.MarkDynamic();
        var go = new GameObject("Orillas de Glain",typeof(MeshFilter),typeof(MeshRenderer));
        go.layer = fondo.gameObject.layer;
        go.transform.SetParent(padre,false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        capa = go.GetComponent<MeshRenderer>();
        capa.sharedMaterial = tinta;
        capa.shadowCastingMode = ShadowCastingMode.Off;
        capa.receiveShadows = false;
        capa.sortingOrder = -45;
        if (lluvia)
        {
            var veloLluvia = new GameObject("Lluvia de Glain",typeof(MeshFilter),typeof(MeshRenderer));
            veloLluvia.layer = go.layer;
            veloLluvia.transform.SetParent(go.transform,false);
            gotas = new Mesh { name = "Gotas de Glain", hideFlags = HideFlags.DontSave };
            gotas.MarkDynamic();
            veloLluvia.GetComponent<MeshFilter>().sharedMesh = gotas;
            frente = veloLluvia.GetComponent<MeshRenderer>();
            tintaLluvia = new Material(tinta) { renderQueue = 3000, hideFlags = HideFlags.DontSave };
            frente.sharedMaterial = tintaLluvia;
            frente.shadowCastingMode = ShadowCastingMode.Off;
            frente.receiveShadows = false;
            RenderOrderHelper.OrdenarLluvia(frente);
        }
        proximoCruce = azarAves.Next(20,56);

        // La arboleda del jefe ya integra su dosel; no superponer troncos ajenos a esa composicion.
        if (claro == "Lamentos") return;
        var shaderPlanos = Resources.Load<Shader>("Glain/Planos");
        var ramas = Resources.Load<Texture2D>("Glain/Copa");
        var troncos = Resources.Load<Texture2D>("Glain/Troncos");
        var filtro = fondo.GetComponent<MeshFilter>();
        if (!shaderPlanos || !shaderPlanos.isSupported || !ramas || !troncos || !filtro) return;
        paisaje = new Material(shaderPlanos) { hideFlags = HideFlags.DontSave };
        paisaje.mainTexture = mat.mainTexture;
        paisaje.mainTextureScale = escala;
        paisaje.mainTextureOffset = origen;
        paisaje.SetTexture("_Copa",ramas);
        paisaje.SetTexture("_Troncos",troncos);
        float fase = claro == "Camino" ? .24f : claro == "Frente" ? .55f : claro == "Santuario" ? .9f : lluvia && claro == "Ciervo" ? .36f : .75f;
        bool invertir = claro == "Santuario" || claro == "Ciervo";
        float altura = claro == "Camino" ? .94f : invertir ? 1.01f : .973f;
        paisaje.SetVector("_Lugar",new Vector4(lluvia?1:0,fase,invertir?1:0,altura));
        var velo = new GameObject("Lindero y dosel",typeof(MeshFilter),typeof(MeshRenderer));
        velo.layer = go.layer;
        velo.transform.SetParent(go.transform,false);
        velo.GetComponent<MeshFilter>().sharedMesh = filtro.sharedMesh;
        planos = velo.GetComponent<MeshRenderer>();
        planos.sharedMaterial = paisaje;
        planos.shadowCastingMode = ShadowCastingMode.Off;
        planos.receiveShadows = false;
        planos.sortingOrder = -44;
    }

    public void Liberar()
    {
        if (!capa) return;
        capa.enabled = false;
        if (frente)
        {
            frente.enabled = false;
            if (Application.isPlaying) { Object.Destroy(gotas); Object.Destroy(tintaLluvia); }
            else { Object.DestroyImmediate(gotas); Object.DestroyImmediate(tintaLluvia); }
        }
        if (paisaje)
        {
            if (Application.isPlaying) Object.Destroy(paisaje);
            else Object.DestroyImmediate(paisaje);
        }
        if (Application.isPlaying)
        {
            Object.Destroy(capa.gameObject); Object.Destroy(mesh); Object.Destroy(tinta);
        }
        else
        {
            Object.DestroyImmediate(capa.gameObject); Object.DestroyImmediate(mesh); Object.DestroyImmediate(tinta);
        }
    }

    // Coordenadas de dibujo en un alto de referencia de 540, con ancho segun la camara.
    public void Dibujar(Camera cam, float reloj, float intensidad)
    {
        if (!capa) return;
        capa.enabled = cam && fondo && fondo.enabled && intensidad > 0;
        if (planos) planos.enabled = capa.enabled;
        if (frente) frente.enabled = capa.enabled;
        if (!capa.enabled) return;
        t = reloj;
        var tr = capa.transform;
        float ancho = 540f*cam.aspect;
        float z = Vector3.Dot(fondo.transform.position-cam.transform.position,cam.transform.forward)-.32f;
        fondo.GetPropertyBlock(bloque);
        var color = bloque.GetColor("_Color");
        if (color.a == 0) color = Color.white;
        color.a = Clamp01(intensidad);
        tinta.SetColor("_Tinte",color);
        if (planos)
        {
            Transform plano = planos.transform, baseArte = fondo.transform;
            plano.SetPositionAndRotation(baseArte.position-baseArte.forward*.012f,baseArte.rotation);
            Vector3 tam = baseArte.lossyScale, padre = tr.lossyScale;
            plano.localScale = new Vector3(tam.x/padre.x,tam.y/padre.y,tam.z/padre.z);
            Vector3 relativa = Quaternion.Inverse(baseArte.rotation)*(cam.transform.position-baseArte.position);
            if (!tieneReferencia) { referencia = relativa; tieneReferencia = true; }
            Vector3 delta = relativa-referencia;
            // Desplazar la pintura y la mascara que oculta los troncos con la misma proyeccion.
            float k = profundidad * Clamp01(intensidad);
            var bosque = new Vector4(Clamp(delta.x*escala.x*k/tam.x,-.045f,.045f),
                Clamp(delta.y*escala.y*k/tam.y,-.016f,.016f),
                Clamp(delta.z*k/Max(.1f,-referencia.z),-.075f,.075f), lindero);
            bloque.SetVector(BosqueId,bosque);
            fondo.SetPropertyBlock(bloque);
            if (bloque.HasVector("_MainTex_ST"))
            {
                var st = bloque.GetVector("_MainTex_ST");
                paisaje.mainTextureScale = new Vector2(st.x,st.y);
                paisaje.mainTextureOffset = new Vector2(st.z,st.w);
            }
            paisaje.SetVector(BosqueId,bosque);
            paisaje.SetVector("_Vista",new Vector4(Clamp(delta.x*.026f,-.015f,.015f),
                Clamp(delta.y*.025f,-.01f,.01f),Clamp(delta.z*.042f,-.035f,.035f),t));
            paisaje.SetColor("_Tinte",color);
        }
        puntos.Clear(); colores.Clear(); indices.Clear();
        if (frente)
        {
            tintaLluvia.SetColor("_Tinte",color);
            PrepararPlano(cam,tr,ancho,cam.nearClipPlane+.5f);
            Lluvia(ancho);
            ActualizarMalla(gotas);
            puntos.Clear(); colores.Clear(); indices.Clear();
        }
        PrepararPlano(cam,tr,ancho,z);
        Bandada(ancho);
        Hojas(ancho);
        int variante = claro == "Camino" ? 1 : claro == "Frente" ? 2 : claro == "Ciervo" ? 3 : claro == "Corazon" ? 4 : 5;
        PrepararOrillas(cam,tr,ancho);
        Orilla(0,1,variante);
        Orilla(ancho,-1,variante+7);
        ActualizarMalla(mesh);
    }

    void PrepararPlano(Camera cam, Transform tr, float ancho, float z)
    {
        esquina = tr.InverseTransformPoint(cam.ViewportToWorldPoint(new Vector3(0,0,z)));
        dx = (tr.InverseTransformPoint(cam.ViewportToWorldPoint(new Vector3(1,0,z)))-esquina)/ancho;
        dy = (tr.InverseTransformPoint(cam.ViewportToWorldPoint(new Vector3(0,1,z)))-esquina)/540;
    }

    void ActualizarMalla(Mesh destino)
    {
        destino.Clear();
        destino.SetVertices(puntos); destino.SetColors(colores);
        destino.SetTriangles(indices,0,true);
    }

    // Solo se encuadra al entrar o cambiar de aspecto. Al mover la camara
    // permanecen las mismas raices en el mundo, mas cerca que el bosque.
    void PrepararOrillas(Camera cam, Transform tr, float ancho)
    {
        if (!Approximately(anchoOrilla,ancho))
        {
            anchoOrilla = ancho;
            float distancia = Vector3.Dot(fondo.transform.position-cam.transform.position,cam.transform.forward);
            float z = Max(cam.nearClipPlane+.1f, distancia*.54f);
            baseOrilla = cam.ViewportToWorldPoint(new Vector3(0,0,z));
            ejeXOrilla = (cam.ViewportToWorldPoint(new Vector3(1,0,z))-baseOrilla)/ancho;
            ejeYOrilla = (cam.ViewportToWorldPoint(new Vector3(0,1,z))-baseOrilla)/540f;
        }
        esquina = tr.InverseTransformPoint(baseOrilla);
        dx = tr.InverseTransformVector(ejeXOrilla);
        dy = tr.InverseTransformVector(ejeYOrilla);
    }

    void Punto(Vector2 p, Color32 c)
    {
        puntos.Add(esquina+dx*p.x+dy*p.y); colores.Add(c);
    }

    void Trazo(Vector2 a,Vector2 b,float inicio,float fin,Color32 c)
    {
        Vector2 n = new Vector2(a.y-b.y,b.x-a.x).normalized;
        int i = puntos.Count;
        Punto(a-n*inicio,c); Punto(a+n*inicio,c); Punto(b+n*fin,c); Punto(b-n*fin,c);
        indices.Add(i); indices.Add(i+1); indices.Add(i+2);
        if (fin>0) { indices.Add(i); indices.Add(i+2); indices.Add(i+3); }
    }

    static float Semilla(int i) => Repeat(Sin(i*71.33f)*761.7f,1);

    // Dos distancias de lluvia sobre el paisaje. Los impactos siguen en el VFX de combate.
    void Lluvia(float ancho)
    {
        float inclinacion = .24f+.042f*Sin(t*1.15f)+.014f*Sin(t*2.6f);
        int cantidad = RoundToInt(205f*ancho/960f);
        for (int j=0;j<cantidad;j++)
        {
            bool cerca = j%4==0;
            float s = Semilla(j+307);
            float velocidad = (cerca?530:340)*(1+.38f*s);
            float caida = t*velocidad+Semilla(j+497)*590;
            float y = 545-Repeat(caida,590);
            float x = Repeat(Semilla(j+853)*(ancho+36)-caida*.24f+9*Sin(t*.92f+s*5),ancho+36)-18;
            float largo = (cerca?21:11)*(1+.52f*s);
            float radio = cerca?.73f:.48f;
            byte alfa = (byte)((cerca?94:59)*(.72f+.38f*s));
            Vector2 gota = new Vector2(x,y);
            Trazo(gota,gota+new Vector2(inclinacion*largo,largo),radio,radio*.24f,
                new Color32(191,213,229,alfa));
        }
    }

    void Bandada(float ancho)
    {
        const float duracion = 9f;
        if (t < proximoCruce) return;
        if (t-proximoCruce >= duracion)
        {
            proximoCruce = t+azarAves.Next(45,91);
            return;
        }
        float x = (t-proximoCruce)/duracion*(ancho+240)-60;
        for(int i=0;i<7;i++)
        {
            float s=Semilla(i+1);
            Vector2 p=new Vector2(x-i*24,433+55*s+11*Sin(t*1.6f+i)+x*.022f);
            float ala=Sin(t*(11+s*4)+i*4);
            float r=5+s*6;
            Trazo(p+Vector2.left*r*.55f,p+Vector2.right*r*.7f,r*.14f,0,negro);
            for(int lado=-1;lado<=1;lado+=2)
            {
                Vector2 codo=p+new Vector2(lado*.45f,.22f+.4f*ala)*r;
                Vector2 punta=p+new Vector2(lado,.88f*ala-.15f)*r;
                Trazo(p,codo,r*.11f,r*.15f,negro);
                Trazo(codo,punta,r*.16f,0,negro);
            }
        }
    }

    void Hojas(float ancho)
    {
        for(int j=1;j<=9;j++)
        {
            float s=Semilla(j);
            float f=Repeat(t*(.08f+.06f*s)+Semilla(j+88),1);
            Vector2 p=new Vector2(f*(ancho+24)-12,517-160*f-103*s+15*Sin(f*14+j));
            float giro=t*(4+s*2)+j;
            Vector2 v=new Vector2(3+4*s,4*Sin(giro));
            Trazo(p,p+v,.3f+1.6f*Abs(Cos(giro)),0,carbon);
        }
    }

    void Orilla(float x,float lado,int semilla)
    {
        Color32 corteza=lluvia?new Color32(62,53,64,255):new Color32(80,44,41,255);
        Color32 filo=lluvia?new Color32(101,93,106,255):new Color32(173,75,44,255);
        // Prolongar la tierra fuera del encuadre para cubrir paneos y retrocesos.
        Trazo(new Vector2(x-lado*125,-46),new Vector2(x+lado*68,-46),59,48,negro);
        Trazo(new Vector2(x+lado*68,-46),new Vector2(x+lado*196,-46),48,0,negro);
        // Raices partidas y astillas, con facetas a contraluz.
        for(int i=-9;i<17;i++)
        {
            float s=Semilla(i+semilla);
            Vector2 a=new Vector2(x+lado*(i*11-12),-9);
            Vector2 b=a+new Vector2(lado*(7+31*s),11+(1-i/17f)*(12+40*s));
            Trazo(a,b,20,0,carbon);
            Trazo(a+Vector2.up*7,b,7,0,corteza);
            Trazo(a+Vector2.up*12,b,1.8f,0,filo);
        }
        // Un solo tocon, alternando la orilla entre claros.
        if(semilla%2==0)
        {
            Vector2 raiz = new Vector2(x-lado*6,-8);
            Vector2 quiebre = raiz + new Vector2(lado*19,82);
            Trazo(raiz,quiebre,42,23,negro);
            for(int k=0;k<8;k++)
            {
                float r=Semilla(k+semilla*3);
                Vector2 a=quiebre+new Vector2(lado*(k*5-19),-4);
                Vector2 b=a+new Vector2(lado*(22*r-8),15+68*r);
                Trazo(a,b,8,0,negro);
                Trazo(a+Vector2.right*lado*3,b,2,0,corteza);
                Trazo(a+Vector2.right*lado*4,b,.75f,0,filo);
                Trazo(a,a-new Vector2(lado*(35-25*r),74),2.6f,0,corteza);
            }
            Trazo(raiz+Vector2.up*28,raiz+new Vector2(lado*131,6),28,0,negro);
            Trazo(raiz+Vector2.up*49,raiz+new Vector2(lado*105,12),4,0,corteza);
        }
        for(int j=0;j<4;j++)
        {
            float s=Semilla(semilla+j);
            float largo=(1-j*.15f)*(65+83*s)*(semilla%2==0?.81f:1.09f);
            float viento=Sin(1.85f*t+semilla+j*.44f)+.35f*Sin(4*t+j);
            Vector2 a=new Vector2(x+lado*(j*23-5+11*s),-5);
            Vector2 inicio=a;
            for(int k=1;k<=7;k++)
            {
                float f=k/7f;
                Vector2 b=inicio+new Vector2(lado*(f*(17+43*s+j*4)+Sin(k*2.1f+j)*5)+f*f*viento*11,largo*f);
                Trazo(a,b,(8-k)*.99f,(7-k)*.99f,negro);
                Trazo(a+Vector2.right*lado*2,b,1.5f*(1-f),0,corteza);
                if(k>1 && Semilla(k*8+j+semilla)>.24f)
                {
                    float dir=k%2==0?lado:-lado;
                    Vector2 rama=b+new Vector2(dir*(6+18*s)+viento*3,4+22*Semilla(k+j*4));
                    Trazo(b,rama,1.9f,0,negro);
                    Trazo(Vector2.Lerp(b,rama,.56f),rama+new Vector2(-dir*8,9),1.25f,0,negro);
                    if((j+k+semilla)%3!=0)
                    {
                        Vector2 punta=rama+new Vector2(dir*(9+5*s)+viento*4,6+6*Sin(t*3+k));
                        Vector2 centro=Vector2.Lerp(rama,punta,.42f);
                        Trazo(rama,centro,.5f,3.2f,carbon);
                        Trazo(centro,punta,3.2f,0,carbon);
                        Trazo(centro+Vector2.up*2,punta,.9f,0,filo);
                    }
                }
                a=b;
            }
        }
    }
}

