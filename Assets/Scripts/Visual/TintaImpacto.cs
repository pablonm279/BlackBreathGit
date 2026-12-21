using UnityEngine;
using UnityEngine.UI;

// Una malla reutilizable por ilustración. Las trazas están en el plano del dibujo,
// expresadas en alturas de personaje y orientadas según el golpe, aun con escala X negativa.
[DisallowMultipleComponent]
public sealed class TintaImpacto : MaskableGraphic
{
    enum Motivo { Corte, Punta, Golpe, Acero, Brasa, Hielo, Rayo, Acido, Arcano, Sombra,
                  Luz, Sangre, Tierra, Disipar, Veneno, Ceniza, Regenerar, Reparar, Negacion }
    struct Pulso
    {
        public Motivo motivo;
        public Vector3 origen, x, y;
        public float tiempo, vida, escala;
        public int cantidad;
        public bool fuerte;
        public Color tinta, luz;
    }
    readonly Pulso[] pulsos=new Pulso[6];
    int siguiente;
    UnidadPoseController guardiaSostenida;

    static TintaImpacto Obtener(Unidad u,bool negacion=false)
    {
        if(!BattleVisualJuice.Enabled || !u || !u.gameObject.activeInHierarchy || u.EstaOcultoVisualmenteParaJugador()) return null;
        Image im=u.uImage;
        if(u.TryGetComponent(out UnidadPoseController pc) && pc.targetImage) im=pc.targetImage;
        if(!im || !im.isActiveAndEnabled || !im.canvas) return null;
        // La máscara del personaje recorta los impactos a su silueta. El sello
        // necesita su propia malla para poder quebrarse también fuera de ella.
        string nombre=negacion ? "Negación mágica" : "Tinta de impacto";
        Transform capa=im.transform.Find(nombre);
        var fx=capa ? capa.GetComponent<TintaImpacto>() : null;
        if(!fx)
        {
            var go=new GameObject(nombre,typeof(RectTransform),typeof(CanvasRenderer));
            go.transform.SetParent(im.transform,false);
            fx=go.AddComponent<TintaImpacto>();
            fx.maskable=!negacion;
            fx.raycastTarget=false;
        }
        fx.enabled=true;
        return fx;
    }

    internal static float Direccion(Unidad fuente,Unidad u)
    {
        float dx=fuente ? u.transform.position.x-fuente.transform.position.x : 0;
        return Mathf.Abs(dx)>.001f ? Mathf.Sign(dx) : -VfxKit.Frente(u);
    }

    internal static void Golpe(Unidad fuente,Unidad u,int tipo,bool critico,bool muerte)
    {
        var fx=Obtener(u);
        if(!fx) return;
        float lado=Direccion(fuente,u);
        bool oscuro=u.estado_Corrupto || u.TieneTag("Corrompido") || u.TieneTag("Corrupto");
        bool sangre=!u.esEtereo && !u.TieneTag("Nomuerto") &&
            (u.goSANGRE || u.TieneTag("Humanoide") || u.TieneTag("Animal") || u.TieneTag("Bestia"));
        Motivo m=tipo switch
        {
            1=>Motivo.Corte, 2=>Motivo.Punta, 3=>Motivo.Golpe, 4=>Motivo.Brasa,
            5=>Motivo.Hielo, 6=>Motivo.Rayo, 7=>Motivo.Acido, 8=>Motivo.Arcano,
            9=>Motivo.Sombra, 11=>Motivo.Luz, _=>Motivo.Golpe
        };
        fx.Emitir(u,m,lado,critico||muerte);
        if(tipo>=1 && tipo<=3 && (critico||muerte||oscuro))
            fx.Emitir(u,oscuro ? Motivo.Acido : sangre ? Motivo.Sangre :
                u.esEtereo ? Motivo.Disipar : Motivo.Acero,lado,false,.035f);
        if(muerte)
        {
            fx.Emitir(u,oscuro ? Motivo.Sombra : u.esEtereo ? Motivo.Disipar : Motivo.Ceniza,lado,true,.12f);
            if(!u.esEtereo && !u.unidadVoladora && !u.esInmobil)
                fx.Emitir(u,Motivo.Tierra,lado,true,.64f);
        }
    }

    internal static void Bloqueo(Unidad u,bool magia)
    {
        var fx=Obtener(u,magia);
        if(!fx) return;
        // Conservar la guardia que ya tenía al contacto sin iniciar una pose nueva.
        if(magia && !fx.guardiaSostenida && u.TryGetComponent(out UnidadPoseController pose) && pose.EsObjetivoHostil)
        {
            fx.guardiaSostenida=pose;
            pose.EnterPoseObjetivoHostil();
        }
        fx.Emitir(u,magia ? Motivo.Negacion : Motivo.Acero,-VfxKit.Frente(u),false,estado:!magia);
    }

    internal static void Recuperacion(Unidad u, bool armadura)
    {
        var fx=Obtener(u);
        if(fx) fx.Emitir(u,armadura ? Motivo.Reparar : Motivo.Regenerar,1,false,estado:true);
    }

    internal static void Estado(Unidad u,string estado,bool aplicado)
    {
        // Al perder acumulaciones se atenúa la capa persistente sin un fogonazo de magia.
        if(!aplicado) return;
        Motivo m;
        switch(estado)
        {
            case "burning": m=Motivo.Brasa;break;
            case "poison": m=Motivo.Veneno;break;
            case "acid": m=Motivo.Acido;break;
            case "frozen": m=Motivo.Hielo;break;
            case "bleeding": m=Motivo.Sangre;break;
            default:return;
        }
        var fx=Obtener(u);
        if(fx) fx.Emitir(u,m,1,false,.075f,true);
    }

    void Emitir(Unidad u,Motivo motivo,float lado,bool fuerte,float demora=0,bool estado=false)
    {
        int slot=siguiente;
        // Reutilizar primero un hueco libre para no cortar las colas de los remates.
        for(int i=0;i<pulsos.Length;i++)
        {
            int n=(siguiente+i)%pulsos.Length;
            if(pulsos[n].vida<=0) {slot=n;break;}
        }
        siguiente=(slot+1)%pulsos.Length;
        ref Pulso p=ref pulsos[slot];
        p.motivo=motivo;
        p.tiempo=-demora;
        p.vida=motivo==Motivo.Negacion ? .64f :
            motivo==Motivo.Ceniza || motivo==Motivo.Sombra ? .67f :
            estado || motivo==Motivo.Disipar ? .5f : fuerte ? .39f : .29f;
        p.fuerte=fuerte;
        p.cantidad=(fuerte ? 8 : 4)+(int)GraphicsQuality.GetParticles()*(fuerte ? 4 : 2);
        p.escala=estado ? .56f : fuerte ? 1.22f : .90f;
        float altura=estado && motivo==Motivo.Hielo ? .18f : .53f;
        Vector3 centro=motivo==Motivo.Tierra ? VfxKit.Pies(u) : VfxKit.Pecho(u,altura);
        if(estado && motivo==Motivo.Brasa && u.puntoEntrante) centro=u.puntoEntrante.position;
        float medida=Vector3.Distance(VfxKit.Pecho(u,1),VfxKit.Pecho(u,0));
        float escala=Mathf.Clamp(medida,VfxKit.Cas*.72f,VfxKit.Cas*1.9f);
        if(motivo==Motivo.Acero) centro.x-=lado*escala*.11f;
        if(motivo==Motivo.Negacion)
        {
            centro.x-=lado*escala*.16f;
            escala*=.85f;
        }
        if(estado && motivo==Motivo.Sangre)
        {
            centro.x+=escala*TintaEstados.DesplazamientoSangrado;
            escala*=TintaEstados.EscalaSangrado;
        }
        p.origen=transform.InverseTransformPoint(centro);
        p.x=transform.InverseTransformVector(Vector3.right*(escala*lado));
        p.y=transform.InverseTransformVector(Vector3.up*escala);
        (p.tinta,p.luz)=Paleta(motivo);
        if(estado)
        {
            if(motivo==Motivo.Sangre)
            {
                p.tinta=new Color32(36,1,5,255);
                p.luz=new Color32(185,20,22,255);
            }
            p.cantidad=Mathf.Min(5,p.cantidad);
            p.luz=Color.Lerp(p.tinta,p.luz,.72f);
            p.luz.a=.88f;
            p.tinta.a=.81f;
        }
        if(AccessibilitySettings.ReduceFlashes)
        {
            p.luz=Color.Lerp(p.tinta,p.luz,.45f);
            p.cantidad=Mathf.Max(3,p.cantidad/2);
        }
        SetVerticesDirty();
    }

    static (Color,Color) Paleta(Motivo m)
    {
        switch(m)
        {
            case Motivo.Regenerar:return (new Color32(31,52,41,255),new Color32(145,177,119,255));
            case Motivo.Reparar:return (new Color32(57,44,30,255),new Color32(198,156,106,255));
            case Motivo.Sangre:return (new Color32(55,7,13,255),new Color32(199,37,28,255));
            case Motivo.Acero:return (new Color32(70,44,28,255),new Color32(199,156,96,255));
            case Motivo.Brasa:return (new Color32(108,28,11,255),new Color32(228,124,50,255));
            case Motivo.Hielo:return (new Color32(45,69,82,255),new Color32(170,197,203,255));
            case Motivo.Rayo:return (new Color32(62,108,212,255),new Color32(248,253,225,255));
            case Motivo.Acido:return (new Color32(80,59,16,255),new Color32(202,176,74,255));
            case Motivo.Veneno:return (new Color32(39,50,24,255),new Color32(139,160,75,255));
            case Motivo.Sombra:return (new Color32(20,10,28,255),new Color32(175,89,205,255));
            case Motivo.Disipar:return (new Color32(36,51,58,255),new Color32(143,168,174,255));
            case Motivo.Negacion:return (new Color32(25,31,67,204),new Color32(179,255,244,204));
            case Motivo.Arcano:return (new Color32(81,48,143,255),new Color32(133,234,244,255));
            case Motivo.Luz:return (new Color32(223,140,44,255),new Color32(255,250,202,255));
            case Motivo.Tierra:return (new Color32(68,46,32,255),new Color32(194,157,108,255));
            case Motivo.Ceniza:return (new Color32(18,14,16,255),new Color32(107,87,71,255));
            default:return (new Color32(79,46,33,255),new Color32(255,224,174,255));
        }
    }

    protected override void OnDisable()
    {
        if(guardiaSostenida) guardiaSostenida.ExitPoseObjetivoHostil();
        guardiaSostenida=null;
        System.Array.Clear(pulsos,0,pulsos.Length);
        base.OnDisable();
    }

    void Update()
    {
        if(!BattleVisualJuice.Enabled){enabled=false;return;}
        if(BattleManager.Instance && BattleManager.Instance.PausaCombateActiva) return;
        Avanzar(Time.deltaTime);
    }

    internal void Avanzar(float dt)
    {
        bool vivo=false;
        for(int i=0;i<pulsos.Length;i++)
        {
            ref Pulso p=ref pulsos[i];
            if(p.vida<=0) continue;
            p.tiempo+=dt;
            if(p.tiempo>=p.vida) p.vida=0;
            else vivo=true;
        }
        if(vivo) SetVerticesDirty();
        else enabled=false;
    }

    // Dos triángulos afilados con luz en el lomo y cola de tinta.
    static void Trazo(VertexHelper vh,in Pulso p,Vector2 a,Vector2 b,float ancho,Color cola,Color punta,float alpha)
    {
        Vector2 d=b-a;
        Vector2 n=new Vector2(-d.y,d.x).normalized*ancho;
        Vector2 c=a+d*.68f;
        int i=vh.currentVertCount;
        cola.a*=alpha;punta.a*=alpha;
        vh.AddVert(p.origen+p.x*a.x+p.y*a.y,cola,Vector2.zero);
        vh.AddVert(p.origen+p.x*(c.x+n.x)+p.y*(c.y+n.y),punta,Vector2.zero);
        vh.AddVert(p.origen+p.x*b.x+p.y*b.y,punta,Vector2.zero);
        vh.AddVert(p.origen+p.x*(c.x-n.x)+p.y*(c.y-n.y),cola,Vector2.zero);
        vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);
    }

    // Arco interrumpido: el lomo se afina en los dos extremos del barrido.
    static void Arco(VertexHelper vh,in Pulso p,float radio,float inicio,float largo,
        float espesor,float alpha, float aspecto=1f)
    {
        int baseVert=vh.currentVertCount;
        Color filo=p.luz, sombra=p.tinta;
        filo.a*=alpha;
        sombra.a*=alpha*.4f;
        for(int i=0;i<=10;i++)
        {
            float t=i*.1f;
            float ang=inicio+largo*t;
            Vector3 dir=p.x*Mathf.Cos(ang)+p.y*(aspecto*Mathf.Sin(ang));
            float d=espesor*Mathf.Sin(t*Mathf.PI);
            vh.AddVert(p.origen+dir*radio,filo,Vector2.zero);
            vh.AddVert(p.origen+dir*(radio-d),sombra,Vector2.zero);
            if(i==0) continue;
            int n=baseVert+i*2;
            vh.AddTriangle(n-2,n-1,n);vh.AddTriangle(n,n-1,n+1);
        }
    }

    // La magia se corta delante del pecho. El sello se abre en dos y las esquirlas
    // salen a contrapelo del ataque (el eje X local apunta hacia el defensor).
    static void Negacion(VertexHelper vh,in Pulso p,float t)
    {
        float abrir=Mathf.Clamp01(t/.16f);
        float rotura=Mathf.Clamp01((t-.32f)/.68f);
        float salida=rotura*(2-rotura);
        float radio=.15f+.078f*abrir*(2-abrir)-.026f*rotura;
        float alpha=1-rotura*rotura;
        Color turquesa=Color.Lerp(p.tinta,p.luz,.57f);
        Vector2 eje=new Vector2(.64f,.77f);
        Vector2 normal=new Vector2(-eje.y,eje.x);
        float angulo=Mathf.Atan2(eje.y,eje.x);
        for(int lado=-1;lado<=1;lado+=2)
        {
            Pulso mitad=p;
            Vector2 delta=normal*(lado*.105f*salida)+Vector2.left*(.076f*salida);
            mitad.origen+=p.x*delta.x+p.y*delta.y;
            float inicio=angulo+(lado<0 ? Mathf.PI : 0)+.06f+.47f*rotura;
            float largo=(3.02f-.94f*rotura)*(.58f+.42f*abrir);
            Arco(vh,mitad,radio,inicio,largo,.059f,alpha);
            Arco(vh,mitad,radio+.026f,inicio+.27f,largo*.71f,.014f,alpha*.8f);
            // Dos puntas de la runa, separadas por el tajo.
            Vector2 vertice=normal*(lado*radio*.81f);
            for(int punta=-1;punta<=1;punta+=2)
            {
                Vector2 baseRuna=eje*(punta*radio*.53f);
                Trazo(vh,mitad,baseRuna,vertice,.029f,p.tinta,turquesa,alpha);
                Trazo(vh,mitad,baseRuna,vertice,.012f,turquesa,p.luz,alpha);
            }
            Trazo(vh,mitad,vertice,normal*(lado*radio*1.36f),.016f,p.luz,p.luz,alpha);
        }
        float corte=Mathf.Clamp01((t-.1f)/.14f);
        if(corte>0 && t<.58f)
        {
            float brillo=Mathf.Clamp01((.58f-t)/.27f);
            Vector2 a=eje*(-.32f+.36f*(1-brillo)), b=eje*(-.32f+.69f*corte);
            Trazo(vh,p,a,b,.046f,p.tinta,turquesa,brillo);
            Trazo(vh,p,a,b,.017f,p.luz,p.luz,brillo);
        }
        for(int i=0;i<p.cantidad;i++)
        {
            float r=Mathf.Repeat(i*.618034f+.21f,1);
            float u=Mathf.Clamp01((t-.19f-r*.14f)/(.52f+r*.15f));
            if(u<=0 || u>=1) continue;
            float ang=(i%2==0 ? -1 : 1)*(.18f+1.05f*r);
            Vector2 dir=new Vector2(-Mathf.Cos(ang),Mathf.Sin(ang));
            Vector2 pos=dir*(radio+(.19f+.2f*r)*u*(2-u))+Vector2.down*(.11f*u*u);
            Trazo(vh,p,pos-dir*(.13f*(1-u)),pos,.018f*(1-u),turquesa,p.luz,1-u*u);
        }
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        for(int j=0;j<pulsos.Length;j++)
        {
            ref Pulso p=ref pulsos[j];
            if(p.vida<=0 || p.tiempo<0) continue;
            float t=p.tiempo/p.vida;
            float ancho=p.escala*(1-t);
            Motivo m=p.motivo;
            if(m==Motivo.Negacion)
            {
                Negacion(vh,p,t);
                continue;
            }
            if(m==Motivo.Regenerar || m==Motivo.Reparar)
            {
                // Dos costuras que cierran hacia el pecho, o tres láminas que encajan.
                float cierre=(1-t)*(1-t);
                float alpha=Mathf.Sin(Mathf.PI*t);
                for(int lado=-1;lado<=1;lado+=2)
                {
                    for(int i=0;i<(m==Motivo.Reparar ? 3 : 2);i++)
                    {
                        float x=lado*(.068f+.13f*cierre);
                        float y=.06f-i*.065f;
                        Vector2 a=new Vector2(x,y);
                        Vector2 b=m==Motivo.Reparar ? new Vector2(x*.18f,y-.035f) :
                            new Vector2(x*.4f,y+.12f*t-.1f);
                        Trazo(vh,p,a,b,.016f,p.tinta,p.luz,alpha);
                    }
                }
                continue;
            }
            if(m==Motivo.Disipar || m==Motivo.Arcano || m==Motivo.Sombra || m==Motivo.Acero && p.fuerte)
            {
                float radio=p.escala*(.12f+.21f*t*(2-t));
                float sentido=m==Motivo.Sombra ? -1 : 1;
                for(int g=0;g<3;g++)
                    Arco(vh,p,radio,g*2.0944f+sentido*t*2.4f,1.46f,.021f*ancho,.85f*(1-t));
            }
            if(m==Motivo.Tierra)
                Arco(vh,p,.12f+.41f*t*(2-t),.1f,2.94f,.042f*ancho,.78f*(1-t),.19f);
            if(p.fuerte && t<.34f && m!=Motivo.Ceniza && m!=Motivo.Tierra && m!=Motivo.Sombra)
            {
                float luz=1-t/.34f;
                Trazo(vh,p,Vector2.down*.16f*luz,Vector2.up*.18f*luz,.022f*luz,p.tinta,p.luz,luz);
                Trazo(vh,p,Vector2.left*.18f*luz,Vector2.right*.2f*luz,.014f*luz,p.tinta,p.luz,luz);
            }
            if(t<.52f && (m==Motivo.Corte || m==Motivo.Punta || m==Motivo.Golpe || m==Motivo.Rayo))
            {
                float q=t/.52f;
                Vector2 eje=new Vector2(1,m==Motivo.Corte ? -.63f : m==Motivo.Punta ? .12f : .46f);
                Vector2 a=eje*(q*.33f-.37f)*p.escala, b=eje*(.12f+q*.32f)*p.escala;
                Trazo(vh,p,a,b,.026f*ancho,p.tinta,p.tinta,.78f*(1-q));
                Trazo(vh,p,a+Vector2.up*.01f,b,.012f*ancho,p.luz,p.luz,1-q);
                if(p.fuerte) Trazo(vh,p,new Vector2(-.1f,-.18f),new Vector2(.115f,.21f),.013f*ancho,p.tinta,p.luz,1-q);
            }
            for(int i=0;i<p.cantidad;i++)
            {
                float r=Mathf.Repeat(.37f+i*.618034f,1);
                float a=i*2.39996f+.35f;
                float x=Mathf.Cos(a),y=Mathf.Sin(a);
                float u=Mathf.Clamp01(t*(1.28f-.28f*r));
                if(u>=1) continue;
                float k=p.escala*(.17f+.3f*r);
                float radio=k*(1-(1-u)*(1-u));
                Vector2 pos=new Vector2(x*.76f+.38f,y)*radio;
                Vector2 dir=new Vector2(x+.45f,y);
                float largo=.079f*ancho,grosor=.012f*ancho,alpha=1-u*u;
                switch(m)
                {
                    case Motivo.Sangre:case Motivo.Acido:
                        pos=new Vector2((.82f+.55f*x)*k*u,(.45f+y)*k*u-.51f*u*u);
                        dir=new Vector2(k*(.82f+.55f*x),(.45f+y)*k-1.02f*u);
                        largo=.055f*ancho;grosor=.018f*ancho;break;
                    case Motivo.Acero:
                        pos.x-=radio*.78f; pos.y-=.24f*u*u;dir.x-=.78f;dir.y-=u*.65f;largo*=1.7f;break;
                    case Motivo.Hielo:case Motivo.Arcano:case Motivo.Luz:case Motivo.Rayo:
                        pos=new Vector2(x,y)*radio;dir=new Vector2(x,y);
                        largo*=m==Motivo.Hielo ? 1.6f : 1.1f;grosor*=m==Motivo.Hielo ? 1.7f : .9f;break;
                    case Motivo.Tierra:
                        pos=new Vector2(x*radio*1.55f,.017f+Mathf.Abs(y)*.12f*4*u*(1-u));
                        dir=new Vector2(x,.32f-u*.64f);largo*=1.6f;grosor*=2.5f;alpha*=.72f;break;
                    case Motivo.Brasa:case Motivo.Veneno:case Motivo.Ceniza:
                    case Motivo.Sombra:case Motivo.Disipar:
                        float deriva=Mathf.Sin(a+u*4)*.08f;
                        pos=new Vector2(.18f*x+deriva,k*u*1.18f+.09f*y-.07f);
                        dir=new Vector2(.35f*Mathf.Cos(a+u*4),1);
                        grosor*=m==Motivo.Ceniza || m==Motivo.Sombra ? 2.2f : 1.3f;
                        largo*=m==Motivo.Sombra ? 1.8f : .65f;break;
                }
                Vector2 cola=pos-dir.normalized*largo;
                Trazo(vh,p,cola,pos,grosor,p.tinta,Color.Lerp(p.luz,p.tinta,u*.75f),alpha);
            }
        }
    }
}
