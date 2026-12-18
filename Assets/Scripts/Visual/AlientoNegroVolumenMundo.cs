using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Experimental.Rendering;

/// <summary>Backend visual local. No controla la marcha, el peligro ni el estado del Aliento.</summary>
internal sealed class AlientoNegroVolumenMundo : IDisposable
{
    const int LadoCampo = 48;
    const string RutaShader = "AlientoNegroVolumenMundo";
    const string RutaCampo = "AlientoNegroCampoDensidad";
    static readonly int IdExtremoMin = Shader.PropertyToID("_CajaMin");
    static readonly int IdExtremoMax = Shader.PropertyToID("_CajaMax");
    static readonly int IdMundoLocal = Shader.PropertyToID("_MundoAAncla");
    static readonly int IdAnclaLocal = Shader.PropertyToID("_AnclaLocal");
    static readonly int IdAvance = Shader.PropertyToID("_DireccionFlujo");
    static readonly int IdTinte = Shader.PropertyToID("_Tinte");
    static readonly int IdLuz = Shader.PropertyToID("_LuzDia");
    static readonly int IdNiebla = Shader.PropertyToID("_NieblaAtmosfera");
    static readonly int IdPasos = Shader.PropertyToID("_Pasos");
    static readonly int IdCaras = Shader.PropertyToID("_UsarCaras");
    static readonly int IdFaceLocal = Shader.PropertyToID("_CentroRostro");
    static readonly int IdPerfilVertical = Shader.PropertyToID("_PerfilVertical");
    static readonly int IdTiempo = Shader.PropertyToID("_Reloj");
    static Texture3D campo;
    static Mesh cubo;
    static int usosRecursos;
    readonly Transform ancla;
    readonly System.Collections.Generic.Dictionary<Camera, PosicionAparicion> posicionesAparicion =
        new System.Collections.Generic.Dictionary<Camera, PosicionAparicion>();
    struct PosicionAparicion
    {
        internal int ciclo;
        internal float carril;
    }
    Vector4 rostroBase;
    float relojAparicion;
    readonly GameObject carcasa;
    readonly Material material;
    readonly MeshRenderer renderer;
    readonly int pasadaCobertura;
    bool activo, liberado;

    public bool Activo => activo && !liberado && renderer && material;
    internal bool RostrosParaEnsayo { get; set; } = true;

    internal static bool IntentarCrear(Transform ancla, out AlientoNegroVolumenMundo resultado)
    {
        resultado = null;
        if (!ancla || !SystemInfo.supports3DTextures) return false;
        var shader = Resources.Load<Shader>(RutaShader);
        if (!shader || !shader.isSupported) return false;
        var mat = new Material(shader) { hideFlags=HideFlags.DontSave, name="Aliento Negro • volumen del mapa" };
        int vista = mat.FindPass("VOLUMEN");
        int cobertura = mat.FindPass("COBERTURANIEBLA");
        if (vista < 0 || cobertura < 0 || !PrepararRecursos())
        {
            Destruir(mat);
            return false;
        }
        try
        {
            resultado = new AlientoNegroVolumenMundo(ancla, mat, cobertura);
            usosRecursos++;
            return true;
        }
        catch (Exception ex)
        {
            Destruir(mat);
            LiberarSiSinUso();
            Debug.LogWarning("[Aliento Negro] No se pudo armar el volumen del mapa. Vuelve la capa anterior: " + ex.Message);
            return false;
        }
    }

    AlientoNegroVolumenMundo(Transform ancla, Material mat, int cobertura)
    {
        this.ancla=ancla; material=mat; pasadaCobertura=cobertura;
        material.SetTexture("_Campo", campo);
        var a=Resources.Load<Texture2D>("AlientoAparicion");
        var b=Resources.Load<Texture2D>("AlientoAparicionFrontal");
        var c=Resources.Load<Texture2D>("AlientoAparicionPerfil");
        material.SetTexture("_Aparicion", a);
        material.SetTexture("_AparicionFrontal", b ? b : a);
        material.SetTexture("_AparicionPerfil", c ? c : a);
        RostrosParaEnsayo=a || b || c;
        carcasa=new GameObject("Volumen mundo del Aliento (Runtime)") { layer=ancla.gameObject.layer, hideFlags=HideFlags.DontSave };
        carcasa.transform.SetParent(ancla,false);
        carcasa.AddComponent<MeshFilter>().sharedMesh=cubo;
        renderer=carcasa.AddComponent<MeshRenderer>();
        renderer.enabled=false;
        renderer.sharedMaterial=material;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        renderer.lightProbeUsage=LightProbeUsage.Off;
        renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        renderer.allowOcclusionWhenDynamic=false;
        renderer.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
    }

    internal bool Refrescar(ParticleSystem referencia, Color tinte, Vector4 niebla, int nivel, float reloj)
    {
        if (liberado || !ancla || !renderer || !referencia || !material) return false;
        var forma=referencia.shape;
        Vector3 centro=ancla.InverseTransformPoint(referencia.transform.TransformPoint(forma.position));
        Vector3 escala=Vector3.Max(new Vector3(1f, 1f, 1f), new Vector3(Mathf.Abs(forma.scale.x), Mathf.Abs(forma.scale.y), Mathf.Abs(forma.scale.z)));
        if (!float.IsFinite(centro.x) || !float.IsFinite(centro.y) || !float.IsFinite(centro.z)
            || !float.IsFinite(escala.x) || !float.IsFinite(escala.y) || !float.IsFinite(escala.z))
            return false;
        // Solo visual: conservar altura del cuerpo alto, descolgar la base hacia el terreno
        // y avanzar la proa unos pocos puntos porcentuales respecto al emisor.
        float frente=centro.x-.277f*escala.x;
        float baseAnterior=centro.y-Mathf.Max(1.8f,escala.y*.44f);
        var minimo=new Vector3(frente-.24f*escala.x, baseAnterior-Mathf.Max(1.25f,escala.y*.38f), centro.z-.61f*escala.z);
        var maximo=new Vector3(centro.x+2.45f*escala.x, centro.y+Mathf.Clamp(1.42f*escala.y,4.6f,9.0f), centro.z+.61f*escala.z);
        Vector3 avance=-ancla.localToWorldMatrix.MultiplyVector(Vector3.right);
        avance.y=0f;
        if (avance.sqrMagnitude<1e-5f || ancla.lossyScale.sqrMagnitude<=1e-5f) return false;
        carcasa.transform.localPosition=(minimo+maximo)*.5f;
        carcasa.transform.localScale=maximo-minimo;
        carcasa.layer=ancla.gameObject.layer;
        material.SetMatrix(IdMundoLocal,ancla.worldToLocalMatrix);
        material.SetVector(IdExtremoMin,minimo);
        material.SetVector(IdExtremoMax,maximo);
        material.SetVector(IdAnclaLocal,new Vector4(frente, centro.y, centro.z, escala.x));
        material.SetVector(IdPerfilVertical,new Vector4(baseAnterior,maximo.y-baseAnterior,minimo.y,centro.y));
        material.SetVector(IdAvance,avance.normalized);
        material.SetColor(IdTinte,tinte);
        var sol=RenderSettings.sun;
        float dia=sol && sol.isActiveAndEnabled ? Mathf.Clamp01(sol.intensity*.72f) : Mathf.Clamp01(RenderSettings.ambientLight.grayscale*1.4f);
        material.SetFloat(IdLuz,dia);
        material.SetVector(IdNiebla,niebla);
        material.SetInt(IdPasos,nivel<=0?28:nivel>=4?40:nivel>=2?36:32);
        material.SetFloat(IdCaras,RostrosParaEnsayo?1f:0f);
        rostroBase=new Vector4(frente+escala.x*.108f,centro.y+escala.y*.53f,centro.z,escala.z);
        relojAparicion=reloj;
        material.SetVector(IdFaceLocal,rostroBase);
        material.SetFloat(IdTiempo,reloj);
        return true;
    }

    internal void Mostrar(bool visible)
    {
        if (liberado || !renderer) return;
        if (activo!=visible)
        {
            if (visible) Camera.onPreCull+=PrepararProfundidad;
            else Camera.onPreCull-=PrepararProfundidad;
            activo=visible;
        }
        renderer.enabled=visible;
    }

    void PrepararProfundidad(Camera camara)
    {
        if (Activo && camara && camara.cameraType!=CameraType.Preview
            && camara.gameObject.scene==ancla.gameObject.scene
            && (camara.cullingMask & (1 << carcasa.layer))!=0)
        {
            camara.depthTextureMode|=DepthTextureMode.Depth;
            if (RostrosParaEnsayo)
                material.SetVector(IdFaceLocal,ColocarRostroEnCarril(camara));
        }
    }

    Vector4 ColocarRostroEnCarril(Camera camara)
    {
        int ciclo=Mathf.FloorToInt(relojAparicion*.05f);
        if (!posicionesAparicion.TryGetValue(camara,out var elegido) || elegido.ciclo!=ciclo)
        {
            // La cámara solo elige un carril fijo al iniciar el ciclo. No arrastra
            // la aparición: durante su vida el centro respeta el espacio del Aliento.
            float puntajeMejor=float.PositiveInfinity;
            elegido=new PosicionAparicion { ciclo=ciclo, carril=0 };
            for(int j=-2;j<=2;j++)
            {
                float carril=j*.173f;
                var punto=ancla.TransformPoint(new Vector3(rostroBase.x,rostroBase.y,rostroBase.z+rostroBase.w*carril));
                var v=camara.WorldToViewportPoint(punto);
                if(v.z<=camara.nearClipPlane) continue;
                float fuera=Mathf.Max(0,.10f-v.x)+Mathf.Max(0,v.x-.90f)
                    +Mathf.Max(0,.13f-v.y)+Mathf.Max(0,v.y-.90f);
                float zona=fuera*6+Mathf.Abs(v.x-.42f)+Mathf.Abs(v.y-.57f)*.52f+Mathf.Abs(carril)*.15f;
                if(zona>=puntajeMejor) continue;
                puntajeMejor=zona;
                elegido.carril=carril;
            }
            posicionesAparicion[camara]=elegido;
        }
        var posicion=rostroBase;
        posicion.z+=posicion.w*elegido.carril;
        return posicion;
    }

    internal bool DibujarCobertura(CommandBuffer buffer, Camera camara)
    {
        if (!Activo || !carcasa.activeInHierarchy || !camara || (camara.cullingMask & (1 << carcasa.layer))==0
            || camara.gameObject.scene!=ancla.gameObject.scene) return false;
        buffer.DrawMesh(cubo,carcasa.transform.localToWorldMatrix,material,0,pasadaCobertura);
        return true;
    }

    public void Dispose()
    {
        if (liberado) return;
        Mostrar(false);
        posicionesAparicion.Clear();
        liberado=true;
        Destruir(carcasa);
        Destruir(material);
        usosRecursos=Mathf.Max(0,usosRecursos-1);
        LiberarSiSinUso();
    }

    static bool PrepararRecursos()
    {
        if (!campo)
        {
            TextAsset datos=Resources.Load<TextAsset>(RutaCampo);
            byte[] rgba=datos ? datos.bytes : null;
            if (rgba==null || rgba.Length!=LadoCampo*LadoCampo*LadoCampo*4) return false;
            Texture3D textura=null;
            try
            {
                textura=new Texture3D(LadoCampo,LadoCampo,LadoCampo,GraphicsFormat.R8G8B8A8_UNorm,TextureCreationFlags.None)
                {
                    hideFlags=HideFlags.DontSave, name="Aliento • densidad 3D periódica", filterMode=FilterMode.Bilinear, wrapMode=TextureWrapMode.Repeat,
                };
                textura.SetPixelData(rgba,0);
                textura.Apply(false,true);
                campo=textura;
            }
            catch (Exception)
            {
                Destruir(textura);
                return false;
            }
        }
        if (!cubo)
        {
            cubo=new Mesh { name="Entrada y salida del volumen", hideFlags=HideFlags.DontSave };
            cubo.vertices=new[] {new Vector3(-.5f,-.5f,-.5f),new Vector3(.5f,-.5f,-.5f),new Vector3(.5f,.5f,-.5f),new Vector3(-.5f,.5f,-.5f),
                new Vector3(-.5f,-.5f,.5f),new Vector3(.5f,-.5f,.5f),new Vector3(.5f,.5f,.5f),new Vector3(-.5f,.5f,.5f)};
            cubo.triangles=new[] {0,2,1,0,3,2,4,5,6,4,6,7,0,1,5,0,5,4,3,7,6,3,6,2,0,4,7,0,7,3,1,2,6,1,6,5};
            cubo.RecalculateBounds();
            cubo.UploadMeshData(true);
        }
        return true;
    }

    static void LiberarSiSinUso()
    {
        if (usosRecursos!=0) return;
        Destruir(campo);
        Destruir(cubo);
        campo=null;
        cubo=null;
    }

    static void Destruir(UnityEngine.Object objeto)
    {
        if (!objeto) return;
        if (Application.isPlaying) UnityEngine.Object.Destroy(objeto);
        else UnityEngine.Object.DestroyImmediate(objeto);
    }
}