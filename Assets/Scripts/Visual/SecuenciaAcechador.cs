using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using Pose = UnidadPoseController.TipoPoseActual;

// Acechador IV. Cada cel tiene su propio esqueleto y su propio rectángulo
// dentro del atlas. Las coordenadas se hornean a 48 muestras por segundo.
internal sealed class SecuenciaAcechador
{
    internal enum Clip { Reposo, Espada, Corte, Asesinar, Tiro, Veneno, Humo, Abrojos, Distraer, Sombras, Caida,
        Idle, Turno, Sigilo, Danio, Esquiva, Dash, Emboscada }
    sealed class Malla
    {
        public Vector2[] uv;
        public ushort[] indices;
        public int manga,antebrazo;
        public int hombro,codo;
    }
    struct Cuadro
    {
        public Vector2[] puntos;
        public Malla malla;
    }
    readonly Dictionary<Clip,Cuadro[]> clips=new Dictionary<Clip,Cuadro[]>();
    readonly UnidadPoseController pc;
    readonly PerfilAnimacionIlustrada perfil;
    readonly float ajusteAncho;
    readonly Unidad actor;
    readonly Sprite atlas;
    UIVertex[] capas = new UIVertex[2];
    Cuadro actual,siguiente;
    float fraccion,entrada;
    Clip visible;
    readonly Vector2[] salida=new Vector2[2048];
    Clip clip;
    double fase;
    float reloj, contacto;
    int cuadroImpacto;
    float faseAccion;
    bool espera, emboscadaTrasDash;
    Habilidad fuenteVfxEmboscada;
    Habilidad fuenteEspadaBasica;
    internal bool RostroEstable => clip == Clip.Reposo && entrada >= .092f;
    internal bool Muriendo => clip == Clip.Caida;

    internal static UnidadAnimacionIlustrada Motor(Unidad u)
    {
        if (!(u is ClaseAcechador) || !u.TryGetComponent(out UnidadPoseController c) || c.targetImage == null) return null;
        return c.targetImage.GetComponent<UnidadAnimacionIlustrada>();
    }

    internal static SecuenciaAcechador Crear(UnidadPoseController c, PerfilAnimacionIlustrada p)
    {
        if (p == null || !p.Coincide(c)) return null;
        int n = p.name=="AcechadorApariencia1" ? 1 : p.name=="AcechadorApariencia2" ? 2 : 0;
        if (n==0) return null;
        string ruta="AcechadorV2/"+n;
        var tex=Resources.Load<Texture2D>(ruta);
        var datos=Resources.Load<TextAsset>(ruta+"Rig");
        if (tex==null || datos==null) return null;
        var s=new SecuenciaAcechador(c,p,tex);
        if (s.Cargar(datos.bytes))
        {
            s.apoyos=new PosesDeApoyo("AcechadorV2/Apoyos"+n,27);
            return s;
        }
        s.Liberar();
        return null;
    }
    SecuenciaAcechador(UnidadPoseController c,PerfilAnimacionIlustrada p,Texture2D tex)
    {
        pc=c; perfil=p; actor=c.GetComponent<Unidad>();
        // Compensar el ancho del rectángulo y el cuerpo más angosto de la variante.
        ajusteAncho = p.name=="AcechadorApariencia2" ? 1.30f : 1.27f;
        atlas=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
    }
    bool Cargar(byte[] bytes)
    {
        using var r=new BinaryReader(new MemoryStream(bytes));
        if (r.ReadInt32()!=5) return false;
        int total=r.ReadInt32();
        if(total<1 || total>64)return false;
        var mallas=new Malla[total];
        for(int m=0;m<total;m++)
        {
            int vertices=r.ReadUInt16(), indices=r.ReadUInt16();
            if(vertices<3 || vertices>2048 || indices%3!=0)return false;
            var datos=mallas[m]=new Malla{uv=new Vector2[vertices],indices=new ushort[indices]};
            // El último patrón separa manga, cuerpo y antebrazo, en ese orden.
            if(m==total-1)
            {
                datos.manga=vertices==1166 ? 108 : 99;
                datos.antebrazo=vertices-108;
                datos.hombro=35;
                datos.codo=datos.antebrazo+25;
            }
            for(int i=0;i<vertices;i++)
                datos.uv[i]=new Vector2(r.ReadSingle()/2048f,1-r.ReadSingle()/2048f);
            for(int i=0;i<indices;i++)
                if((datos.indices[i]=r.ReadUInt16())>=vertices)return false;
        }
        for(int c=0;c<16;c++)
        {
            if(!System.Enum.TryParse(r.ReadString(),out Clip nombre) || clips.ContainsKey(nombre)) return false;
            var lista=clips[nombre]=new Cuadro[r.ReadUInt16()];
            if(lista.Length==0)return false;
            for(int f=0;f<lista.Length;f++)
            {
                int m=r.ReadByte();
                if(m>=total)return false;
                lista[f].malla=mallas[m];
                var puntos=lista[f].puntos=new Vector2[mallas[m].uv.Length];
                for(int i=0;i<puntos.Length;i++) puntos[i]=new Vector2(r.ReadInt16(),r.ReadInt16())*.0001f;
            }
        }
        return clips.Count==16 && !clips.ContainsKey(Clip.Reposo);
    }
    PosesDeApoyo apoyos;
    internal void Liberar()
    {
        apoyos?.Liberar();
        if (Application.isPlaying) Object.Destroy(atlas); else Object.DestroyImmediate(atlas);
        clips.Clear();
    }
    internal void Reiniciar()
    {
        clip=Clip.Reposo; fase=reloj=0; espera=false; actual=siguiente=default; visible=Clip.Reposo; entrada=fraccion=0;
        fuenteVfxEmboscada=null;
    }
    internal void Cambiar(Pose pose)
    {
        if(Muriendo) return;
        if(pose==Pose.Mover) { clip=Clip.Reposo; espera=false; }
        if(pose==Pose.Atacar && clip==Clip.Reposo) Lanzar(Clip.Espada);
    }
    enum Estilo { Base, Arcana, Filonegro, Consumevida }
    Estilo estilo;
    internal void Lanzar(Clip valor,bool sincronizar=false,Habilidad fuente=null)
    {
        if(Muriendo) return;
        // La pose de ataque puede lanzar Espada y evaluarla antes de recibir la habilidad en el mismo cuadro.
        emboscadaTrasDash=valor==Clip.Espada ? visible==Clip.Dash : valor==Clip.Emboscada &&
            (visible==Clip.Dash || (clip==Clip.Espada && reloj==0 && emboscadaTrasDash));
        if(valor==Clip.Emboscada && !clips.ContainsKey(valor)) clips[valor]=CrearEmboscada();
        clip=valor; reloj=0; espera=sincronizar;
        fuenteVfxEmboscada=valor==Clip.Emboscada && fuente is AtaqueEspadaCorta ? fuente : null;
        fuenteEspadaBasica=valor==Clip.Espada && fuente is AtaqueEspadaCorta ? fuente : null;
        estilo=fuente switch {
            AtaqueEspadaCortaArcana _ => Estilo.Arcana,
            AtaqueEspadaCortaFilonegro _ => Estilo.Filonegro,
            AtaqueEspadaCortaConsumevida _ => Estilo.Consumevida,
            _ => Estilo.Base
        };
        cuadroImpacto=valor==Clip.Asesinar?53:valor==Clip.Humo||valor==Clip.Abrojos?60:20;
        contacto=valor==Clip.Asesinar?.25f+pc.duracionPoseAtacar*.5f:
            cuadroImpacto==60?1.25f:MeleeTimingUtility.CalcularPreImpactoMs(pc)*.001f;
    }
    internal bool EsImpactoVfxEmboscada(Habilidad fuente) =>
        fuente!=null && fuente==fuenteVfxEmboscada && clip==Clip.Emboscada && !espera;

    internal bool EsImpactoVfxEspadaBasica(Habilidad fuente) =>
        fuente!=null && fuente==fuenteEspadaBasica && clip==Clip.Espada && !espera;

    internal bool PuntaEstelaEmboscada(Rect rect, Vector3 offset, out Vector3 punta)
    {
        punta=default;
        // Solo la bajada del filo y el contacto, sin dibujar la carga ni el retroceso.
        if(fuenteVfxEmboscada==null || clip!=Clip.Emboscada || visible!=Clip.Emboscada ||
            faseAccion<14.5f || faseAccion>22f || actual.malla==null) return false;
        int n=actual.puntos.Length;
        float mezcla=Mathf.SmoothStep(0,1,entrada/.092f);
        PrepararGiros(mezcla);
        // Coordenadas baricentricas de la punta en el triangulo del filo de cada atlas:
        // apariencia 1: pixel (24,410), apariencia 2: (28,407). Mismas deformaciones que la malla.
        Vector2 local;
        if(n==1166)
            local=.153128f*VerticeFilo(1150,mezcla)+.695413f*VerticeFilo(1160,mezcla)+.151459f*VerticeFilo(1159,mezcla);
        else if(n==1138)
            local=.148027f*VerticeFilo(1123,mezcla)+.134536f*VerticeFilo(1133,mezcla)+.717437f*VerticeFilo(1132,mezcla);
        else return false;
        Vector2 centro=rect.min+Vector2.Scale(rect.size,new Vector2(.55f,0f));
        Vector2 tam=new Vector2(rect.width*perfil.escalaHorizontal*.75f*ajusteAncho,rect.height*1.1693f)*.90f;
        punta=(Vector3)(centro+Vector2.Scale(tam,local))+offset;
        return true;
    }

    Vector2 VerticeFilo(int i,float mezcla) => Recoger(Punto(i,mezcla),i);

    internal void Impactar()
    {
        if(!espera) return;
        contacto=reloj; espera=false;
    }
    internal void Reaccion(bool esquiva)
    {
        if(clip==Clip.Reposo && actor.ObtenerEstaEscondido()==0)
            Lanzar(esquiva?Clip.Esquiva:Clip.Danio);
    }
    internal void Paso(float dt,float respiracion)
    {
        reloj+=dt; fase+=dt*respiracion; entrada+=dt;
    }
    internal Sprite Evaluar(Pose pose,Sprite origen)
    {
        // Avanzar igualmente el rig base para que la salida conserve su fase.
        Sprite original=EvaluarRig(pose,origen);
        int n=-1;
        // La fase incluye la espera de la señal de efecto. Nunca adelantar
        // los apoyos por tiempo de pared si la habilidad no se resolvió.
        int f=Mathf.RoundToInt(faseAccion);
        if(clip==Clip.Caida && f>=26 && f<=34) n=f-26;
        if(clip==Clip.Humo && f>=66 && f<=74) n=9+f-66;
        if(clip==Clip.Abrojos && f>=64 && f<=72 && actor.ObtenerEstaEscondido()==0) n=18+f-64;
        if(pose==Pose.Mover && !Muriendo)n=-1;
        return apoyos.Seleccionar(n,original);
    }
    Sprite EvaluarRig(Pose pose,Sprite origen)
    {
        if (pose==Pose.Mover && !Muriendo) return Mostrar(Clip.Dash,0);
        else
        {
            if(clip!=Clip.Reposo)
            {
                var lista=clips[clip];
                float f=reloj*48;
                if(clip==Clip.Espada || clip==Clip.Emboscada || clip==Clip.Corte || clip==Clip.Asesinar || clip==Clip.Humo || clip==Clip.Abrojos)
                {
                    if(espera && reloj>=3f) Impactar();
                    f=espera || reloj<contacto
                        ? Mathf.Min(cuadroImpacto-.001f,cuadroImpacto*reloj/Mathf.Max(.01f,contacto))
                        : cuadroImpacto+(reloj-contacto)*48;
                }
                faseAccion=f;
                if(clip==Clip.Emboscada && f<8 && emboscadaTrasDash)
                    return Mostrar(Clip.Sombras,35-.75f*f);
                if(clip==Clip.Emboscada && f>=37 && f<lista.Length && actor.ObtenerEstaEscondido()>0)
                    return Mostrar(Clip.Sombras,Mathf.Lerp(18,48,Rampa(37,63,f)));
                // Después del retroceso, flexionar con la secuencia articulada de agacharse.
                // Mantener la pose baja antes de pasar el apoyo a la mano.
                if(clip==Clip.Caida)
                {
                    if(f>=30) return Mostrar(clip,Mathf.Min(28+(f-30),lista.Length-1));
                    return Mostrar(Clip.Sombras,Mathf.Lerp(0,46,Rampa(3,31,f)));
                }
                if(clip==Clip.Humo && f>=74 && f<95)
                {
                    return Mostrar(Clip.Sombras,Mathf.Lerp(26,0,Rampa(74,95,f)));
                }
                if (clip==Clip.Asesinar || clip==Clip.Abrojos)
                {
                    float inicio=clip==Clip.Asesinar ? 78 : 72;
                    if(f>=inicio && actor.ObtenerEstaEscondido()==0)
                    {
                        if(f<inicio+32) return Mostrar(Clip.Sombras,Mathf.Lerp(48,0,(f-inicio)/32));
                    }
                    else if (f<lista.Length && !(clip==Clip.Abrojos && f>=inicio))
                        return Mostrar(clip,f);
                }
                else if(f<lista.Length || Muriendo) return Mostrar(clip,Mathf.Min(f,lista.Length-1));
                if (clip==Clip.Sombras) fase=0;
                clip=Clip.Reposo;
            }
            bool turno=(pose==Pose.Idle?origen:pc.ObtenerPoseReposoActual())==perfil.origenTurnoActivo;
            Clip reposo=actor.ObtenerEstaEscondido()>0?Clip.Sigilo:turno?Clip.Turno:Clip.Idle;
            return Mostrar(reposo,(float)(fase*48%clips[reposo].Length),true);
        }
    }
    // Una mezcla lineal de dos orientaciones acortaría el antebrazo en guardia.
    struct Giro
    {
        public Vector2 centro,origen;
        public float seno,coseno;
        public Vector2 Transformar(Vector2 v)
        {
            v-=origen;
            return centro+new Vector2(coseno*v.x-seno*v.y,seno*v.x+coseno*v.y);
        }
    }
    Giro manga,antebrazo;
    Giro InterpolarGiro(int eje,float mezcla)
    {
        Vector2 a=salida[eje],b=actual.puntos[eje];
        float angulo=Vector2.SignedAngle(actual.puntos[eje-1]-b,salida[eje-1]-a)*(1-mezcla)*Mathf.Deg2Rad;
        return new Giro { origen=b,centro=Vector2.Lerp(a,b,mezcla),seno=Mathf.Sin(angulo),coseno=Mathf.Cos(angulo) };
    }
    void PrepararGiros(float mezcla)
    {
        if(mezcla>=1 || actual.malla.manga==0)return;
        manga=InterpolarGiro(actual.malla.hombro,mezcla);
        antebrazo=InterpolarGiro(actual.malla.codo,mezcla);
        antebrazo.centro=manga.Transformar(antebrazo.origen);
    }
    Vector2 Punto(int i,float mezcla)
    {
        var p=Vector2.Lerp(actual.puntos[i],siguiente.puntos[i],fraccion);
        if(mezcla>=1)return p;
        if(actual.malla.manga!=0)
        {
            if(i<actual.malla.manga)return manga.Transformar(p);
            if(i>=actual.malla.antebrazo)return antebrazo.Transformar(p);
        }
        return Vector2.Lerp(salida[i],p,mezcla);
    }
    Sprite Mostrar(Clip destino,float tiempo,bool ciclo=false)
    {
        var lista=clips[destino];
        int i=Mathf.Min((int)tiempo,lista.Length-1);
        int j=i+1<lista.Length ? i+1 : ciclo ? 0 : i;
        // Sólo mezclar articulaciones que comparten malla y coordenadas de textura.
        if(visible!=destino || actual.malla!=lista[i].malla)
        {
            bool unir=actual.malla==lista[i].malla && visible!=destino;
            if(unir)
            {
                float peso=Mathf.SmoothStep(0,1,entrada/.092f);
                PrepararGiros(peso);
                for(int m=0;m<actual.puntos.Length;m++)salida[m]=Punto(m,peso);
            }
            entrada=unir ? 0 : 1;
            visible=destino;
        }
        actual=lista[i];
        siguiente=lista[j].malla==actual.malla ? lista[j] : actual;
        fraccion=tiempo-i;
        return atlas;
    }
    static float Rampa(float a,float b,float v) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,v));
    // La salida del escondite usa los mismos cels que la entrada, en reversa.
    // A partir del último cel articulado se separan manga, antebrazo y guante.
    // Se conservan el atlas, la tela, los apoyos y el reloj de impacto del arma.
    Cuadro[] CrearEmboscada()
    {
        var baseEspada=clips[Clip.Espada];
        var salidaSigilo=clips[Clip.Sombras];
        var resultado=new Cuadro[baseEspada.Length];
        var inicio=salidaSigilo[29];
        var m=inicio.malla;
        if(m.manga==0 || m!=baseEspada[0].malla) return baseEspada;
        bool segunda=perfil.name=="AcechadorApariencia2";
        for(int f=0;f<resultado.Length;f++)
        {
            if(f<8) { resultado[f]=salidaSigilo[42-f*2]; continue; }
            var cuadro=baseEspada[f];
            if(f>=48 || cuadro.malla!=m) { resultado[f]=cuadro; continue; }
            var p=(Vector2[])cuadro.puntos.Clone();
            resultado[f]=new Cuadro{puntos=p,malla=m};
            float alza=Rampa(8,14,f), baja=Rampa(16,20,f);
            float retira=Rampa(23,32,f), suelta=Rampa(32,48,f);
            float carga=alza-baja, peso=baja-retira;
            float sale=Rampa(8,16,f);
            float asienta=Rampa(20,22,f)*(1-Rampa(22,26,f));
            for(int j=0;j<p.Length;j++)
            {
                p[j]=Vector2.Lerp(inicio.puntos[j],p[j],sale);
                float arriba=Rampa(.07f,.65f,p[j].y);
                p[j]+=new Vector2(-.155f*carga-.125f*peso,.048f*carga-.068f*peso-.017f*asienta)*arriba;
                p[j].y-=.052f*carga*Rampa(.78f,.97f,p[j].y);
            }
            // Cada tramo gira rígido: sin acortar el filo al girar el guante.
            Vector2 hombro=p[m.hombro];
            var reposo=baseEspada[0].puntos;
            float humero=124*carga+87*peso+82*retira;
            float brazo=152*carga+32*peso-5*asienta+73*retira;
            float mano=-9*carga-8*peso+9*retira;
            float gesto=Rampa(8,14,f)-suelta;
            int fila=m.antebrazo+(segunda?7:6)*9;
            Vector2 muneca=Vector2.Lerp(reposo[fila],reposo[fila+8],segunda?.852f:.807f);
            var a=Quaternion.Euler(0,0,-humero);
            var b=Quaternion.Euler(0,0,-brazo);
            var g=Quaternion.Euler(0,0,-mano);
            Vector2 e=hombro+(Vector2)(a*(reposo[m.codo]-reposo[m.hombro]));
            Vector2 alzar=Vector2.up*(segunda?.084f:.067f)*carga;
            Vector2 w=alzar+e+(Vector2)(b*(muneca-reposo[m.codo]));
            for(int j=0;j<m.manga;j++)
                p[j]=Vector2.Lerp(p[j],hombro+.45f*alzar+(Vector2)(a*(reposo[j]-reposo[m.hombro])),gesto);
            for(int j=m.antebrazo;j<p.Length;j++)
            {
                Vector2 v=j<fila ? e+alzar*Mathf.Lerp(.45f,1,Rampa(2,6,(j-m.antebrazo)/9))+(Vector2)(b*(reposo[j]-reposo[m.codo])) :
                    w+(Vector2)(g*(reposo[j]-muneca));
                if(j>=fila && j<fila+9) v.y+=carga*(.011f-.014f*Mathf.Abs(j-fila-6.5f));
                p[j]=Vector2.Lerp(p[j],v,gesto);
            }
        }
        return resultado;
    }

    Vector2 Recoger(Vector2 p,int indice)
    {
        float f=faseAccion;
        if (fuenteEspadaBasica != null && clip == Clip.Espada && actual.malla.manga != 0)
        {
            // Recoger hombro y codo antes de cortar; barrido oblicuo a través del cuadro 20.
            // El guante y la hoja giran juntos, nunca por vértice ni a partir de la punta.
            float carga = Rampa(2, 11, f) * (1f - Rampa(12, 19, f));
            float corte = Rampa(14, 24, f) * (1f - Rampa(25, 46, f));
            float avance = Rampa(12, 20, f) * (1f - Rampa(22, 49, f));
            float brazo = (-18f * carga + 23f * corte) * Mathf.Deg2Rad;
            if (indice >= actual.malla.antebrazo)
            {
                Vector2 codo = Punto(actual.malla.codo, 1);
                Vector2 d = p - codo;
                p = codo + Mathf.Cos(brazo)*d + Mathf.Sin(brazo)*new Vector2(-d.y,d.x);
                p += new Vector2(0.048f*carga - 0.033f*avance, 0.015f*carga - 0.032f*avance);
            }
            else
            {
                float tronco = Rampa(0.09f, 0.66f, p.y);
                p += new Vector2(0.054f*carga - 0.042f*avance, -0.023f*carga - 0.032f*avance)*tronco;
            }
        }
        if(clip==Clip.Emboscada && emboscadaTrasDash && f<8)
            p.x-=.122f*(1-Rampa(0,8,f))*Rampa(.05f,.6f,p.y);
        if((clip==Clip.Espada || clip==Clip.Emboscada && f>=8) && estilo!=Estilo.Base && actual.malla.manga!=0)
        {
            float toma=Rampa(0,11,f)*(1-Rampa(11,20,f));
            float recoge=Rampa(20,27,f)*(1-Rampa(27,47,f));
            if(clip==Clip.Emboscada)
            {
                // Cadencias distintas sin adelantar ni retrasar el contacto.
                toma=estilo==Estilo.Arcana ? Rampa(8,12,f)*(1-Rampa(13,18,f)) :
                     estilo==Estilo.Filonegro ? Rampa(8,14,f)*(1-Rampa(16,20,f)) :
                     Rampa(8,11,f)*(1-Rampa(12,16,f));
                recoge=estilo==Estilo.Arcana ? Rampa(20,30,f)*(1-Rampa(30,42,f)) :
                       estilo==Estilo.Filonegro ? Rampa(20,24,f)*(1-Rampa(24,34,f)) :
                       Rampa(23,35,f)*(1-Rampa(35,47,f));
            }
            float pulso=estilo==Estilo.Arcana?toma-.5f*recoge:
                         estilo==Estilo.Filonegro?-toma+.69f*recoge:.47f*toma+recoge;
            if(indice>=actual.malla.antebrazo)
            {
                Vector2 codo=Punto(actual.malla.codo,1);
                float a=(clip==Clip.Emboscada?14:24)*pulso*Mathf.Deg2Rad;
                Vector2 d=p-codo;
                p=codo+Mathf.Cos(a)*d+Mathf.Sin(a)*new Vector2(-d.y,d.x);
            }
            float tronco=Rampa(.06f,.69f,p.y);
            p.x+=(estilo==Estilo.Consumevida?.102f*recoge-.06f*toma:.063f*pulso)*tronco;
            p.y-=(estilo==Estilo.Arcana?.042f:estilo==Estilo.Filonegro?.053f:-.028f)*pulso*tronco;
        }
        if (clip==Clip.Caida && f<30)
        {
            float golpe=Rampa(0,5,f)*(1-Rampa(5,15,f));
            p.x+=golpe*.091f*Rampa(.05f,.7f,p.y);
            float cae=Rampa(23,30,f);
            // Bajar la mano extendida sobre el apoyo. No doblar el extremo del filo.
            float mano=Rampa(-.2f,-.36f,p.x);
            p.y-=cae*(.073f*Rampa(.02f,.46f,p.y)+mano*(.092f-.32f*(p.x+.32f)));
        }
        if (clip==Clip.Caida && f>=30)
        {
            float apoyo=1-Rampa(30,41,f);
            p.y+=.062f*apoyo*Rampa(.04f,.38f,p.y);
            p.x-=.04f*apoyo;
        }
        if (clip==Clip.Humo && f>=62 && f<74)
        {
            float vuelve=Rampa(62,75,f);
            float tronco=Rampa(.05f,.65f,p.y);
            float mano=Rampa(-.28f,-.57f,p.x)*Rampa(.37f,.55f,p.y);
            p.x+=vuelve*(.062f*tronco+.089f*mano);
            p.y+=vuelve*(.039f*tronco-.124f*mano);
            // Cerrar la zancada desde los tobillos, con el peso sobre el pie adelantado.
            float posterior=Rampa(.115f,.315f,p.x)*Rampa(.29f,.46f,p.y);
            p.x-=.093f*posterior*vuelve;
            p.y+=.073f*posterior*vuelve;
            float tobillo=1-Rampa(.08f,.36f,p.y);
            p.x+=vuelve*tobillo*(.061f-.112f*Rampa(-.10f,.13f,p.x));
        }
        if (clip==Clip.Humo && f>=74)
        {
            float fin=1-Rampa(74,84,f);
            float hombro=Rampa(.09f,.67f,p.y);
            p.x-=.064f*fin*hombro;
            p.y-=.042f*fin*hombro;
            float brazo=Rampa(-.115f,-.28f,p.x)*Rampa(.22f,.40f,p.y);
            p.y-=.042f*fin*brazo;
        }
        if (clip==Clip.Abrojos && f>=72 && f<81)
        {
            float abre=1-Rampa(72,81,f);
            float talon=Rampa(.04f,.19f,p.x)*(1-Rampa(.08f,.29f,p.y));
            p.x-=.063f*abre*talon;
        }
        if (clip==Clip.Abrojos && f>=61 && f<72)
        {
            float toma=Rampa(61,72,f)*Rampa(-.19f,-.53f,p.x);
            p.x+=.072f*toma;
            p.y+=.105f*toma;
            float pie=Rampa(.015f,.16f,p.x)*(1-Rampa(.055f,.26f,p.y));
            p.x+=.084f*pie*Rampa(63,72,f);
        }
        return p;
    }

    internal void Ajustar(VertexHelper vh,Rect rect,Vector3 offset)
    {
        if(apoyos.Ajustar(vh,rect,offset,perfil.escalaHorizontal))return;
        if(actual.puntos==null || vh.currentVertCount==0) return;
        int n=vh.currentVertCount%6==0?vh.currentVertCount/6:1;
        if(capas.Length<n) capas=new UIVertex[n];
        for(int j=0;j<n;j++) vh.PopulateUIVertex(ref capas[j],6*j);
        Vector2 centro=rect.min+Vector2.Scale(rect.size,new Vector2(.55f,0f));
        Vector2 tam=new Vector2(rect.width*perfil.escalaHorizontal*.75f*ajusteAncho,rect.height*1.1693f)*.90f;
        var malla=actual.malla;
        float mezcla=Mathf.SmoothStep(0,1,entrada/.092f);
        PrepararGiros(mezcla);
        vh.Clear();
        for(int j=0;j<n;j++)
        {
            var v=capas[j];
            Vector3 delta=offset+(v.position-capas[n-1].position);
            int inicio=vh.currentVertCount;

            for(int i=0;i<actual.puntos.Length;i++)
            {
                Vector2 original=Punto(i,mezcla);
                v.position=(Vector3)(centro+Vector2.Scale(tam,Recoger(original,i)))+delta;
                // Revelar desde la empuñadura sin estirar el metal ni curvar el filo.
                v.color=capas[j].color;
                if(clip==Clip.Humo && faseAccion>=74 && faseAccion<83 ||
                   clip==Clip.Abrojos && faseAccion>=72 && faseAccion<81)
                {
                    bool humo=clip==Clip.Humo;
                    float salidaHoja=humo ? Rampa(74,83,faseAccion) : Rampa(72,81,faseAccion);
                    float limite=humo ? -.34f-.55f*salidaHoja : -.32f-.52f*salidaHoja;
                    float visibleHoja=Rampa(limite-.05f,limite+.04f,original.x);
                    float filo=humo ? Rampa(-.125f,-.208f,original.x) : 1;
                    Color32 tinta=v.color;
                    tinta.a=(byte)Mathf.RoundToInt(tinta.a*Mathf.Lerp(1,visibleHoja,filo));
                    v.color=tinta;
                }
                v.uv0=malla.uv[i];
                vh.AddVert(v);
            }
            var ix=malla.indices;
            for(int i=0;i<ix.Length;i+=3)
                vh.AddTriangle(inicio+ix[i],inicio+ix[i+1],inicio+ix[i+2]);
        }
    }
}
