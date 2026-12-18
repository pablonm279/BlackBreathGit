using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class AdornosPasoVientoHelado
{
    Material esculturas, llamas, columnas;
    readonly List<GameObject> originalesOcultos = new List<GameObject>();
    readonly List<GameObject> sustitutos = new List<GameObject>();

    void Ocultar(GameObject original)
    {
        if (original == null || !original.activeSelf) return;
        originalesOcultos.Add(original);
        original.SetActive(false);
    }

    void LiberarEsculturas()
    {
        foreach (var pieza in sustitutos)
            if (pieza != null) { pieza.SetActive(false); Liberar(pieza); }
        sustitutos.Clear();
        foreach (var original in originalesOcultos)
            if (original != null) original.SetActive(true);
        originalesOcultos.Clear();
        Liberar(esculturas);
        esculturas = null;
        Liberar(llamas);
        Liberar(columnas);
        llamas = columnas = null;
    }

    Mesh Registrar(EsculturaPaso modelo,string nombre)
    {
        var mesh = modelo.Malla(nombre);
        mallas.Add(mesh);
        return mesh;
    }

    GameObject Instalar(Mesh mesh, Vector3 posicion, float escala=1)
    {
        var go = new GameObject(mesh.name) { layer=zona.TexturaTerreno.gameObject.layer, hideFlags=HideFlags.DontSave };
        go.transform.SetParent(raiz.transform,false);
        go.transform.position=posicion;
        go.transform.localScale=Vector3.one*escala;
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        var dibujo=go.AddComponent<MeshRenderer>();
        dibujo.sharedMaterial=esculturas;
        dibujo.shadowCastingMode=ShadowCastingMode.Off;
        return go;
    }

    void CrearEsculturas()
    {
        var shader = Resources.Load<Shader>("PasoVientoHeladoEsculturas");
        if (shader == null || !shader.isSupported) return;
        esculturas = new Material(shader) { name="Piedra, piel y brasas del Paso", hideFlags=HideFlags.DontSave };
        foreach (int tipo in new[]{0,5})
        {
            var poste = new EsculturaPaso(731+tipo);
            poste.Efigie(Vector3.zero,1,0,tipo==5);
            siluetas[tipo]=Registrar(poste,tipo==0 ? "Efigie de carnero" : "Piedras votivas");
        }
        ConvertirPoblados();
        // Referencia horizontal de la entrada al Paso. Mantener la aldea detrás del
        // desfiladero para conservar el paralaje al recorrer el mapa de oeste a este.
        float x=terreno.min.x+terreno.size.x*.33f;
        float y=zona.TexturaTerreno.transform.position.y;
        float z=terreno.max.z;
        var arcos = new EsculturaPaso(837);
        arcos.Arcos();
        Instalar(Registrar(arcos,"Arcos de pizarra"),new Vector3(x-17,y-3.55f,z+2.84f));
        var aldea = new EsculturaPaso(1929);
        aldea.Aldea();
        var loma=new Vector3(x+9.7f,y-17.9f,z+41.2f);
        const float escalaLoma=1.35f;
        var poblado=Instalar(Registrar(aldea,"Aldea Kale’Tav en la ladera"),loma,escalaLoma);
        CrearParticulasAldea(aldea,poblado.transform);
        Ocultar(transform.Find("ALDEAFONDO")?.gameObject);

        Vector4 borde=Shader.GetGlobalVector("_PasoCornisaFrontal");
        if (borde.y<0 && borde.x>terreno.min.z && borde.x<terreno.center.z)
        {
            var labio=new Vector3(x+8.42f,y,borde.x+1.44f);
            var cascada=new EsculturaPaso(2731);
            cascada.Cascada((dx,dz)=>Superficie(labio+new Vector3(dx,0,dz)).y-y);
            Instalar(Registrar(cascada,"Cascada helada de la cornisa"),labio);
        }
        CrearCostillas(x,y);
    }

    // Mismos flipbooks, shaders y canales de partículas que AmbienteBosqueArdiente.
    // Los emisores viven bajo la malla y se retiran con la raíz al regenerar el mapa.
    void CrearParticulasAldea(EsculturaPaso aldea, Transform loma)
    {
        var fuego = Resources.Load<Shader>("BosqueArdienteFuegoMapa");
        var llama = Resources.Load<Texture2D>("BosqueArdienteFlipbookLlama");
        if (fuego != null && fuego.isSupported && llama != null)
        {
            llamas = new Material(fuego) { name="Llamas del bosque en el Paso", hideFlags=HideFlags.DontSave };
            llamas.SetTexture("_Flipbook",llama);
            llamas.SetFloat("_UsarFlipbook",1);
            foreach (var foco in aldea.fogatas) CrearEmisor(loma,foco,false);
        }
        var ambiente = Resources.Load<Shader>("BosqueArdienteAmbiente");
        var humo = Resources.Load<Texture2D>("BosqueArdienteFlipbookHumo");
        if (ambiente != null && ambiente.isSupported && humo != null)
        {
            columnas = new Material(ambiente) { name="Humo de las carpas", hideFlags=HideFlags.DontSave };
            columnas.SetFloat("_Modo",5);
            columnas.SetTexture("_Flipbook",humo);
            columnas.SetFloat("_UsarFlipbook",1);
            foreach (var salida in aldea.respiraderos) CrearEmisor(loma,salida,true);
        }
    }

    void CrearEmisor(Transform loma,Vector4 punto,bool humo)
    {
        var go = new GameObject(humo ? "Humo del respiradero" : "Fogata de la aldea") { layer=loma.gameObject.layer };
        go.transform.SetParent(loma,false);
        float s=punto.w;
        go.transform.localPosition=(Vector3)punto+Vector3.up*(humo ? .09f : .379f)*s;
        var ps=go.AddComponent<ParticleSystem>();
        ps.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
        ps.useAutoRandomSeed=false;
        ps.randomSeed=(uint)(719+loma.childCount*83);
        var principal=ps.main;
        principal.loop=true;
        principal.prewarm=true;
        principal.playOnAwake=true;
        principal.maxParticles=humo ? 38 : 22;
        principal.startSpeed=0;
        principal.startLifetime=humo ? new ParticleSystem.MinMaxCurve(3.3f,4.55f) : new ParticleSystem.MinMaxCurve(1.05f,2.26f);
        principal.startSize3D=!humo;
        principal.startSize=new ParticleSystem.MinMaxCurve(.71f*s,1.13f*s);
        var forma=ps.shape;
        forma.enabled=true;
        forma.shapeType=ParticleSystemShapeType.Sphere;
        forma.radius=(humo ? .041f : .106f)*s;
        var emision=ps.emission;
        emision.rateOverTime=humo ? 6 : 8;
        var velocidad=ps.velocityOverLifetime;
        velocidad.enabled=true;
        velocidad.space=ParticleSystemSimulationSpace.Local;
        if(humo)
        {
            // Sale casi vertical y la corriente lo inclina hacia la izquierda.
            var deriva=AnimationCurve.EaseInOut(0,.12f,1,1);
            velocidad.x=new ParticleSystem.MinMaxCurve(-.92f,deriva);
            velocidad.z=new ParticleSystem.MinMaxCurve(.2f,deriva);
            velocidad.y=new ParticleSystem.MinMaxCurve(.72f,AnimationCurve.Linear(0,1.1f,1,.71f));
        }
        else
        {
            velocidad.x=-.033f;
            velocidad.y=.139f;
        }
        var ruido=ps.noise;
        ruido.enabled=true;
        ruido.quality=ParticleSystemNoiseQuality.Low;
        ruido.strength=humo ? .092f : .018f;
        ruido.frequency=humo ? .32f : .93f;
        ruido.scrollSpeed=humo ? .07f : .108f;
        var escala=ps.sizeOverLifetime;
        escala.enabled=true;
        var tono=ps.colorOverLifetime;
        tono.enabled=true;
        var gradiente=new Gradient();
        var dibujo=ps.GetComponent<ParticleSystemRenderer>();
        dibujo.sharedMaterial=humo ? columnas : llamas;
        dibujo.shadowCastingMode=ShadowCastingMode.Off;
        dibujo.receiveShadows=false;
        dibujo.sortMode=ParticleSystemSortMode.Distance;
        if (humo)
        {
            dibujo.SetActiveVertexStreams(new List<ParticleSystemVertexStream> {
                ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Color,ParticleSystemVertexStream.UV,
                ParticleSystemVertexStream.AgePercent,ParticleSystemVertexStream.StableRandomX });
            principal.startRotation=new ParticleSystem.MinMaxCurve(0,Mathf.PI*2);
            escala.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.51f),
                new Keyframe(.48f,1.37f),new Keyframe(1,2.27f)));
            gradiente.SetKeys(new[] { new GradientColorKey(new Color(.21f,.20f,.20f),0),
                new GradientColorKey(new Color(.33f,.34f,.36f),1) },
                new[] { new GradientAlphaKey(.03f,0),new GradientAlphaKey(.21f,.13f),
                    new GradientAlphaKey(.135f,.54f),new GradientAlphaKey(0,1) });
        }
        else
        {
            principal.startSizeX=new ParticleSystem.MinMaxCurve(.52f*s,.92f*s);
            principal.startSizeY=new ParticleSystem.MinMaxCurve(.87f*s,1.59f*s);
            principal.startRotation=new ParticleSystem.MinMaxCurve(-.15f,.12f);
            // El shader del bosque lee la fase en rojo y la edad en verde.
            principal.startColor=new ParticleSystem.MinMaxGradient(new Color(.1f,1,1,.8f),new Color(.92f,1,1,.97f));
            escala.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.62f),
                new Keyframe(.19f,1),new Keyframe(.68f,.77f),new Keyframe(1,.24f)));
            gradiente.SetKeys(new[] { new GradientColorKey(new Color(1,0,1),0),new GradientColorKey(Color.white,1) },
                new[] { new GradientAlphaKey(0,0),new GradientAlphaKey(.93f,.11f),new GradientAlphaKey(.79f,.39f),
                    new GradientAlphaKey(.41f,.72f),new GradientAlphaKey(0,1) });
        }
        tono.color=gradiente;
        ps.Play(false);
    }

    void Update()
    {
        if (llamas!=null) llamas.SetFloat("_Reloj",Time.time);
    }

    void ConvertirPoblados()
    {
        // Conservar las raíces de MapDecorator para que el despeje de caminos siga ocultando el conjunto.
        string casa=zona.PasoVientoHelado_aldeatribal?.name+"(Clone)";
        string efigie=zona.PasoVientoHelado_efigie?.name+"(Clone)";
        var carpas=new Mesh[3];
        foreach (Transform hijo in decorador.transform)
        {
            bool carpa=hijo.name==casa;
            if (!carpa && hijo.name!=efigie) continue;
            var quad=hijo.Find("Canvas/Quad");
            if (quad==null || !decorador.TrySampleSurface(hijo.position,out var pie,out _)) continue;
            float ruido=Mathf.PerlinNoise(pie.x*.79f,pie.z*.83f);
            int tipo=ruido>.58f ? 2 : ruido>.42f ? 1 : 0;
            if (carpa && carpas[tipo]==null)
            {
                var modelo=new EsculturaPaso(61+tipo);
                modelo.Carpa(Vector3.zero,1,0,tipo);
                carpas[tipo]=Registrar(modelo,"Carpa del Paso "+tipo);
            }
            Ocultar(quad.gameObject);

            var pieza=Instalar(carpa ? carpas[tipo] : siluetas[0],pie,carpa ? .68f+.27f*ruido : 1.48f);
            pieza.transform.SetParent(hijo,true);
            // Primero compensar la escala no uniforme del prefab, después orientar la malla.
            pieza.transform.Rotate(0,(ruido-.5f)*48f,0);
            sustitutos.Add(pieza);
            // La sombra comparte la máscara de contacto y se retira con la carpa al abrir un camino.
            if (carpa && hijo.gameObject.activeSelf)
                adornos.Add(new Adorno { objeto=pieza, centro=pie, radio=1.29f, proyeccion=1.12f });
        }
    }

    void CrearCostillas(float x,float y)
    {
        for(int i=0;i<9;i++)
        {
            var p=new Vector3(x-7.5f+(i%3-1)*3,y,terreno.center.z-6.45f+i/3*1.4f);
            if (!decorador.TrySampleSurface(p,out p,out var normal) || normal.y<.92f || p.y<y-.97f) continue;
            var huella=new Adorno { centro=p,eje=Vector3.right,semilargo=2.4f,semiancho=1.5f,radio=1.1f };
            bool libre=true;
            foreach(var n in nodos)
                if(DistanciaXZ(n,p)<3.65f) libre=false;
            foreach(Transform objeto in decorador.transform)
            {
                if(!objeto.gameObject.activeSelf || DistanciaXZ(objeto.position,p)>=3.05f) continue;
                if(objeto.name.StartsWith("PasoVientoHelado")) { libre=false; break; }
            }
            foreach(var t in caminos)
                if(DistanciaTroncoCamino(huella,t.a,t.b)<t.margen+1.65f) libre=false;
            if(!libre) continue;
            var restosColoso=new EsculturaPaso(572);
            restosColoso.Coloso((dx,dz)=>Superficie(p+new Vector3(dx,0,dz)).y-p.y);
            huella.objeto=Instalar(Registrar(restosColoso,"Coloso bajo la nieve"),p);
            adornos.Add(huella);
            break;
        }
    }
}
