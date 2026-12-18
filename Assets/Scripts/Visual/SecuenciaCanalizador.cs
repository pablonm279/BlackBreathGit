using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.IO;
using Pose = UnidadPoseController.TipoPoseActual;

// Una topología por apariencia. Las dos primeras coordenadas XY son las muñecas.
internal sealed class SecuenciaCanalizador
{
    readonly UnidadPoseController pc;
    readonly PerfilAnimacionIlustrada perfil;
    internal const float Ancho = 1.17f, Alto = 1.06f;
    internal readonly float AjusteApoyo;
    internal readonly float AjusteHorizontal;
    readonly float centroPiesRig;
    readonly Sprite atlas;
    readonly Vector2[] uv;
    readonly ushort[] indices;
    readonly short[][] datos;
    readonly int[] contacto, largo;
    readonly float[] puntos, puente;
    UIVertex[] capas = new UIVertex[2];
    int clip;
    float fase, cuadro, mezcla, preparacion, esperaRestante;
    bool esperando, visible;
    // Reacciones sin clip propio: esquiva y caída se arman deformando el rig ya muestreado.
    const float DuracionEsquiva = .36f, DuracionCaida = .62f;
    float esquiva, caida = -1f;
    internal bool RostroEstable => clip < 2 && mezcla >= 1 && esquiva <= 0;
    internal bool Muriendo => caida >= 0f;
    internal void Esquivar() { if (!Muriendo) esquiva = DuracionEsquiva; }
    internal void Caer() { if (!Muriendo) { caida = 0f; esquiva = 0f; } }
    internal bool Soporte => clip==7 || clip==8 || clip==9 || clip==10 || clip==11 || clip==15;

    internal static SecuenciaCanalizador Crear(UnidadPoseController pc, PerfilAnimacionIlustrada perfil)
    {
        if(perfil==null || !perfil.Coincide(pc)) return null;
        int k=perfil.name=="CanalizadorApariencia1"?1:perfil.name=="CanalizadorApariencia2"?2:0;
        if(k==0) return null;
        var ruta="CanalizadorV2/"+k;
        var tex=Resources.Load<Texture2D>(ruta);
        var bin=Resources.Load<TextAsset>(ruta+"Rig");
        return tex && bin ? new SecuenciaCanalizador(pc,perfil,tex,bin.bytes) : null;
    }
    SecuenciaCanalizador(UnidadPoseController c, PerfilAnimacionIlustrada p, Texture2D tex, byte[] raw)
    {
        pc=c; perfil=p;
        bool conCapucha = p.name=="CanalizadorApariencia2";
        AjusteApoyo = conCapucha ? -.015f : -.01f;
        // Compensa el anclaje del Image (13,8 % del ancho) y el desplazamiento de cada perfil.
        AjusteHorizontal = conCapucha ? -.158f : -.148f;
        // Punto medio entre las suelas de cada rig: [-95, 230] y [-70, 198].
        centroPiesRig = conCapucha ? 67.5f : 64f;
        using var r=new BinaryReader(new MemoryStream(raw));
        int n=r.ReadInt32(), m=r.ReadInt32(), clips=r.ReadInt32();
        uv=new Vector2[n]; indices=new ushort[m];
        puntos=new float[4+2*n]; puente=new float[puntos.Length];
        for(int j=0;j<n;j++) uv[j]=new Vector2(r.ReadSingle()/1024,1-r.ReadSingle()/1024);
        for(int j=0;j<m;j++) indices[j]=r.ReadUInt16();
        datos=new short[clips][]; contacto=new int[clips]; largo=new int[clips];
        for(int i=0;i<clips;i++)
        {
            largo[i]=r.ReadUInt16(); contacto[i]=r.ReadUInt16();
            datos[i]=new short[largo[i]*puntos.Length];
            int len=datos[i].Length*2;
            System.Buffer.BlockCopy(raw,(int)r.BaseStream.Position,datos[i],0,len);
            r.BaseStream.Position+=len;
        }
        atlas=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        Reiniciar();
    }
    internal void Liberar()
    {
        if(Application.isPlaying) Object.Destroy(atlas); else Object.DestroyImmediate(atlas);
    }
    internal void Reiniciar()
    {
        clip=0; fase=cuadro=0; esperando=replicando=visible=false; mezcla=1; caida=-1f; esquiva=0f; Muestrear();
    }
    void Cambiar(int siguiente)
    {
        System.Array.Copy(puntos,puente,puntos.Length);
        mezcla=0; clip=siguiente; cuadro=0; esperando=replicando=false;
    }
    internal void PoseNueva(Pose p)
    {
        if(p==Pose.Mover || p==Pose.RecibirDanio) Reiniciar();
        if(p==Pose.Atacar && clip<2) Cambiar(2);
        if(p==Pose.Habilidad && clip<2) Cambiar(10);
    }
    internal void Lanzar(Habilidad h)
    {
        int id=h switch
        {
            DescargaArcana _=>2, DescargaDePoder _=>3, DescargaDesintegradora _=>4,
            HojaDeEnergia _=>5, SifonArcano _=>6, EscudoEnergetico _=>7,
            Instatransporte _=>8, ManifestacionArcana _=>9, AcumularEnergia _=>10,
            AcumulacionInestable _=>11, NucleoInestable _=>12, VorticeArcano _=>13,
            DisipacionArcana _=>14, SobrecargaControlada _=>15, _=>-1
        };
        if(id<0) return;
        Cambiar(id);
        preparacion=id switch
        {
            2=>.43f, 3=>.26f, 4=>.25f+Mathf.Max(.1f,pc.duracionPoseHabilidad),
            5=>Mathf.Max(.1f,MeleeTimingUtility.CalcularPreImpactoMs(pc)*.001f),
            _=>1.25f
        };
        esperaRestante=preparacion+.2f;
        esperando=true;
    }
    // La reacción ya parte de la defensa. Abrir la guardia y soltar la descarga.
    internal void ReplicarEscudo()
    {
        if(Muriendo) return;
        Cambiar(7);
        cuadro=contacto[7]*.68f;
        preparacion=.18f;
        esperaRestante=.64f;
        esperando=replicando=true;
    }
    bool replicando;
    internal void Impactar()
    {
        if(!esperando) return;
        if(replicando) { Cambiar(2); mezcla=1; }
        esperando=replicando=false; cuadro=contacto[clip]; Muestrear();
    }
    internal void Paso(float dt,float respiracion,Pose pose)
    {
        esquiva=Mathf.Max(0f,esquiva-dt);
        if(Muriendo) { caida+=dt; return; }
        fase=(fase+48*dt*respiracion)%largo[0];
        mezcla=Mathf.Min(1,mezcla+dt*9);
        if(esperando)
        {
            cuadro=Mathf.Min(contacto[clip],cuadro+dt*contacto[clip]/preparacion);
            esperaRestante-=dt;
            if(esperaRestante<=0 || (cuadro>=contacto[clip] && clip==3)) esperando=false;
        }
        else if(clip>=2)
        {
            cuadro+=dt*48;
            if(clip==10 && pose==Pose.Habilidad) cuadro=Mathf.Min(cuadro,contacto[clip]+6);
            if(cuadro>=largo[clip]-1) Cambiar(Reposo());
        }
        Muestrear();
    }
    int Reposo()=>perfil.origenTurnoActivo!=null && pc.ObtenerPoseReposoActual()==perfil.origenTurnoActivo?1:0;
    internal Sprite Evaluar(Pose p)
    {
        visible=Muriendo || (p!=Pose.Mover && p!=Pose.RecibirDanio);
        if(!visible) return null;
        if(!Muriendo && clip<2 && clip!=Reposo()) Cambiar(Reposo());
        return atlas;
    }
    void Muestrear()
    {
        float t=clip<2?fase:cuadro;
        int a=(int)t,b=a+1;
        if(b>=largo[clip]) b=clip<2?0:a;
        float f=t-a,w=Mathf.SmoothStep(0,1,mezcla);
        var buffer=datos[clip];
        a*=puntos.Length; b*=puntos.Length;
        for(int j=0;j<puntos.Length;j++)
        {
            float x=Mathf.LerpUnclamped(buffer[a+j],buffer[b+j],f)/32;
            puntos[j]=Mathf.LerpUnclamped(puente[j],x,w);
        }
    }
    internal Vector2 Mano(int lado)=>Normal(2*lado);
    internal float ApoyoX => perfil.apoyo.x + perfil.desplazamientoHorizontal + AjusteHorizontal;
    Vector2 Normal(int j)=>new Vector2(ApoyoX+(puntos[j]-centroPiesRig)*perfil.escalaHorizontal*Ancho/1024f,
                                      perfil.apoyo.y+AjusteApoyo-puntos[j+1]*Alto/768f);
    // Captura sólo la geometría de la pose visible; no avanza ni cambia su animación.
    internal Sprite CapturarFantasma(Sprite actual, Rect rect, Vector3 desplazamiento, out List<UIVertex> malla)
    {
        malla=null;
        if(actual!=atlas) return actual;
        using var vh=new VertexHelper();
        // Una capa opaca: el fantasma aplica su propio color y transparencia.
        vh.AddVert(Vector3.zero,new Color32(255,255,255,255),Vector2.zero);
        if(!Ajustar(vh,rect,desplazamiento,actual) || vh.currentIndexCount==0) return perfil.reposo;
        malla=new List<UIVertex>(vh.currentIndexCount);
        vh.GetUIVertexStream(malla);
        return actual;
    }
    internal bool Ajustar(VertexHelper vh,Rect rect,Vector3 offset,Sprite actual)
    {
        if(!visible || actual!=atlas) return false;
        int vertices = vh.currentVertCount;
        if (vertices == 0) return true;
        // Shadow y Outline anteponen copias de los dos triángulos de la imagen.
        // El último grupo conserva el color original y sirve de referencia.
        int cantidad = vertices % 6 == 0 ? vertices / 6 : 1;
        if (capas.Length < cantidad) capas = new UIVertex[cantidad];
        for (int i = 0; i < cantidad; i++)
            vh.PopulateUIVertex(ref capas[i], 6 * i);
        Vector3 origen = capas[cantidad - 1].position;
        Vector2 pies = rect.min + Vector2.Scale(rect.size, new Vector2(ApoyoX, perfil.apoyo.y+AjusteApoyo));
        float alto = rect.height*.85f;
        // Esquiva: paso corto hacia atrás (+x en el dibujo) agachándose un poco.
        float e = esquiva>0f ? Mathf.Sin(Mathf.PI*Mathf.SmoothStep(0f,1f,1f-esquiva/DuracionEsquiva)) : 0f;
        // Caída: cede hacia atrás con aceleración, rebota apenas y queda tendido.
        float c = Muriendo ? Mathf.Clamp01(caida/DuracionCaida) : 0f;
        float giro = Muriendo ? 82f*Mathf.Deg2Rad*(c*c) : 0f;
        float rebote = Muriendo ? Mathf.Clamp01((caida-DuracionCaida)/.16f) : 0f;
        giro -= 4f*Mathf.Deg2Rad*Mathf.Sin(Mathf.PI*rebote);
        float cg = Mathf.Cos(giro), sg = Mathf.Sin(giro);
        vh.Clear();
        for (int i = 0; i < cantidad; i++)
        {
            var v = capas[i];
            Vector3 delta = offset + (v.position - origen);
            int inicio = vh.currentVertCount;
            for (int j = 0; j < uv.Length; j++)
            {
                Vector2 p = rect.min + Vector2.Scale(rect.size, Normal(4 + 2*j));
                if (e > 0f || Muriendo)
                {
                    Vector2 d = p - pies;
                    float h = Mathf.Max(0f, d.y)/alto;
                    if (e > 0f)
                    {
                        d.x += e*rect.width*(.06f + .05f*h);
                        d.y *= 1f - .05f*e;
                    }
                    if (Muriendo)
                    {
                        d.y *= 1f - .12f*c;
                        d = new Vector2(d.x*cg + d.y*sg, -d.x*sg + d.y*cg);
                        d.x += rect.width*.05f*c;
                    }
                    p = pies + d;
                }
                v.position = (Vector3)p + delta;
                v.uv0 = uv[j];
                vh.AddVert(v);
            }
            for (int j = 0; j < indices.Length; j += 3)
                vh.AddTriangle(inicio + indices[j], inicio + indices[j+1], inicio + indices[j+2]);
        }
        return true;
    }
}

