using UnityEngine;
using UnityEngine.UI;
using Pose = UnidadPoseController.TipoPoseActual;

// Las coordenadas del atlas están medidas desde el suelo, en alturas de pie.
internal sealed class SecuenciaCaballero
{
    internal enum Clip { Reposo, Vertical, Horizontal, Partir, Respuesta, Grito, Marca, Cura, Hombro, Defensa, Caida }
    private sealed class Dibujo
    {
        internal Sprite sprite;
        internal Vector2 basePx, tam, guarda, eje;
        internal float alto, largo;
    }
    private readonly Dibujo[] claves = new Dibujo[20], idle = new Dibujo[336];
    private readonly UnidadPoseController pc;
    private readonly PerfilAnimacionIlustrada perfil;
    private Dibujo actual;
    private Clip clip;
    internal const float VelocidadVertical=1.15f;
    private const float VelocidadPartir=1.15f;
    private const int CargaBaseMs=600;
    internal const int PreparacionPartirMs=(int)(CargaBaseMs/VelocidadPartir+.5f);
    internal const int RecuperacionPartirMs=(int)(425f/VelocidadPartir+.5f);
    private float reloj, contacto, reaccion, fuerza, dx, dy, giro, tela, entrada;
    private double fase;
    private bool espera, atento, defensa;
    internal bool RostroEstable => clip == Clip.Reposo && reaccion <= 0 && (!atento || entrada >= .2f);
    internal bool Muriendo => clip == Clip.Caida;

    internal static UnidadAnimacionIlustrada Motor(Unidad u)
    {
        if (!(u is ClaseCaballero) || !u.TryGetComponent(out UnidadPoseController c) || c.targetImage == null) return null;
        return c.targetImage.GetComponent<UnidadAnimacionIlustrada>();
    }

    internal static SecuenciaCaballero Crear(UnidadPoseController c, PerfilAnimacionIlustrada p)
    {
        if (p == null || !p.Coincide(c)) return null;
        var n = p.name == "CaballeroApariencia1" ? 1 : p.name == "CaballeroApariencia2" ? 2 : 0;
        if (n == 0) return null;
        var s = new SecuenciaCaballero(c,p);
        if (s.Cargar("CaballeroV1/"+n+"/"))
        {
            s.apoyos=new PosesDeApoyo("CaballeroV1/"+n+"/Apoyos",37);
            return s;
        }
        s.Liberar();
        return null;
    }

    private SecuenciaCaballero(UnidadPoseController c, PerfilAnimacionIlustrada p)
    {
        pc = c;
        perfil = p;
    }

    private static Dibujo CrearDibujo(Texture2D tex, Rect r, Vector2 origen, float alto)
    {
        float escala = tex.width / 2048f;
        var rect = new Rect(r.position*escala,r.size*escala);
        return new Dibujo { sprite = Sprite.Create(tex,rect,Vector2.one*.5f,100*escala,0,SpriteMeshType.FullRect),
            tam=r.size, basePx=origen, alto=alto };
    }

    private bool Cargar(string ruta)
    {
        var datos = Resources.Load<TextAsset>(ruta+"poses");
        if (!datos) return false;
        var lineas = datos.text.Trim().Split('\n');
        if (lineas.Length != claves.Length) return false;
        Texture2D tex = null;
        for (int i=0;i<claves.Length;i++)
        {
            var campos=lineas[i].Trim().Split(',');
            int[] v=new int[13];
            if (campos.Length!=13) return false;
            for(int j=0;j<v.Length;j++) if (!int.TryParse(campos[j],out v[j])) return false;
            if (i%8==0) tex=Resources.Load<Texture2D>(ruta+"a"+v[0]);
            if (!tex || v[7]<=0) return false;
            var d=claves[i]=CrearDibujo(tex,new Rect(v[1],v[2],v[3],v[4]),new Vector2(v[5],v[6]),v[7]);
            d.guarda=new Vector2(v[8],v[9]);
            Vector2 hoja=new Vector2(v[10],v[11])-d.guarda;
            d.largo=hoja.magnitude;
            d.eje=hoja.normalized;
            // Dirección medida desde el pomo hasta el centro de la guarda en el dibujo.
            bool cobre=perfil.name=="CaballeroApariencia2";
            if (i==16) d.eje=(cobre ? new Vector2(79,28) : new Vector2(75,25)).normalized;
            if (i==17) d.eje=(cobre ? new Vector2(-55,64) : new Vector2(-52,61)).normalized;
            if (i==3) d.eje=(cobre ? new Vector2(-100,-37) : new Vector2(-98,-36)).normalized;
            if (i==2) d.eje=(cobre ? new Vector2(-93,2) : new Vector2(-86,3)).normalized;
        }
        for(int i=0;i<idle.Length;i++)
        {
            if (i%25==0) tex=Resources.Load<Texture2D>(ruta+"i"+(i/25));
            if (!tex) return false;
            idle[i]=CrearDibujo(tex,new Rect(4+408*(i%5),1644-408*(i%25/5),392,400),new Vector2(213,11),356);
        }
        return true;
    }

    PosesDeApoyo apoyos;
    internal void Liberar()
    {
        apoyos?.Liberar();
        foreach (var lista in new[]{idle,claves})
            foreach (var d in lista)
                if (d?.sprite != null)
                {
                    if (Application.isPlaying) Object.Destroy(d.sprite);
                    else Object.DestroyImmediate(d.sprite);
                }
    }

    internal void Reiniciar()
    {
        clip=Clip.Reposo;
        fase=reaccion=reloj=entrada=0;
        atento=defensa=espera=false;
    }
    internal void Cambiar(Pose pose)
    {
        if (Muriendo) return;
        if (pose==Pose.Atacar) Lanzar(Clip.Vertical);
        if (pose==Pose.Mover) { AudioCaballero.Accion("Marcha"); clip=Clip.Reposo; espera=false; }
    }
    enum Corte { Base, Sagrado, Sediento, Congelado }
    Corte corte;
    internal void Lanzar(Clip valor, bool sincronizar=false, Habilidad fuente=null)
    {
        if (Muriendo) return;
        if (valor==Clip.Defensa || valor==Clip.Caida) AudioCaballero.Accion(valor.ToString());
        if (valor==Clip.Respuesta) AudioCaballero.Accion("Replica");
        clip=valor;
        corte=fuente switch {
            CorteVerticalSagrado _ => Corte.Sagrado,
            CorteVerticalSediento _ => Corte.Sediento,
            CorteVerticalCongelado _ => Corte.Congelado,
            _ => Corte.Base
        };
        espera=sincronizar;
        contacto=valor==Clip.Partir ? CargaBaseMs*.001f : valor==Clip.Respuesta ? pc.duracionPoseAtacar*.5f : MeleeTimingUtility.CalcularPreImpactoMs(pc)*.001f;
        reloj=0;
        reaccion=0;
    }
    internal void Impactar()
    {
        if (!espera) return;
        contacto=reloj;
        espera=false;
    }
    internal void Reaccion(bool esquiva)
    {
        if (Muriendo || espera) return;
        AudioCaballero.Accion(esquiva ? "Esquiva" : "Armadura");
        reaccion=esquiva?.42f:.29f;
        fuerza=esquiva?1f:.48f;
    }
    internal void Paso(float dt,float respiracion)
    {
        reloj+=dt*(clip==Clip.Partir ? VelocidadPartir : clip==Clip.Vertical ? VelocidadVertical : 1f);
        entrada+=dt;
        fase+=dt*respiracion;
        reaccion=Mathf.Max(0,reaccion-dt);
    }

    private float giroBrazos, recorrido, alzada, empuje;
    private float escalaCuerpo=1f;
    private const float ApoyoPieDelanteroPartirX=-.35f;
    private const float LargoHoja=.522f;
    private static float S(float t) => Mathf.SmoothStep(0,1,Mathf.Clamp01(t));
    private Sprite Usar(Dibujo d,float x=0,float y=0,float angulo=0,float manto=0,float escalaPelirrojo=1f)
    {
        actual=d;
        escalaCuerpo=escalaPelirrojo!=1f && perfil.name=="CaballeroApariencia2" ? escalaPelirrojo : 1f;
        float r=reaccion>0 ? fuerza*Mathf.Sin(Mathf.PI*reaccion/(fuerza==1f?.42f:.29f)) : 0;
        dx=x+.065f*r; dy=y-.028f*r; giro=(angulo-7*r)*Mathf.Deg2Rad; tela=manto;
        return d.sprite;
    }
    // Los guanteletes guían el movimiento. El atlas conserva la misma hoja
    // del reposo como pieza rígida en las tres páginas de cada apariencia.
    private Sprite Partir(float faseGolpe, float despues)
    {
        if (despues<0)
        {
            if (faseGolpe<.7f)
            {
                float carga=S(faseGolpe/.54f);
                float salida=S((faseGolpe-.53f)/.22f);
                giroBrazos=-7+15*carga+48*salida;
                recorrido=-.047f+.078f*carga-.113f*salida;
                empuje=-.085f*salida;
                return Usar(claves[16],.028f*carga-.045f*salida,-.033f+.047f*carga-.128f*salida,-4*carga+15*salida,.022f*carga);
            }
            float u=Mathf.Clamp01((faseGolpe-.7f)/.30f);
            giroBrazos=-49+106*u;
            recorrido=.111f-.247f*u;
            empuje=.076f-.048f*u;
            return Usar(claves[17],.04f-.10f*u,.083f-.169f*u,-7+16*u,.028f+.026f*u);
        }
        if (despues<.31f)
        {
            float k=S(despues/.078f);
            float rebote=S((despues-.10f)/.21f);
            giroBrazos=-20+24*k-14*rebote;
            recorrido=.074f-.087f*k+.073f*rebote;
            empuje=-.068f+.057f*k;
            // En la apariencia pelirroja, el contacto y la primera recuperacion
            // vienen dibujados mas grandes que el alzado y la salida.
            return Usar(claves[3],-.029f*k+.017f*rebote,.024f-.048f*k+.025f*rebote,3*k-2*rebote,.047f*(1-rebote),.80f);
        }
        float volver=S((despues-.31f)/.19f);
        giroBrazos=-8-27*volver;
        recorrido=.03f+.104f*volver;
        return Usar(claves[1],-.02f*(1-volver),-.025f+.055f*volver,4-5*volver,.01f,.82f);
    }

    private Sprite Barrido(float faseGolpe,float despues)
    {
        if (despues<0)
        {
            // Un único giro continuo de cintura durante el cruce frontal.
            float carga=S(faseGolpe/.61f), paso=S((faseGolpe-.54f)/.57f);
            giroBrazos=-22+32*carga-24*paso;
            recorrido=-.034f+.057f*carga+.053f*paso;
            empuje=.081f*carga-.196f*paso;
            return Usar(claves[18],.043f*carga-.105f*paso,-.026f*carga,-5*carga+9*paso,.052f*paso);
        }
        if (despues<.12f)
        {
            float u=1-(1-despues/.12f)*(1-despues/.12f);
            giroBrazos=-5+17*u;
            recorrido=-.054f-.042f*u;
            empuje=.026f-.074f*u;
            return Usar(claves[2],-.03f-.043f*u,-.028f,1+3*u,.05f);
        }
        float cola=S((despues-.12f)/.255f);
        recorrido=.062f-.071f*cola;
        giroBrazos=5-22*cola;
        empuje=-.021f+.082f*cola;
        return Usar(claves[19],-.058f+.064f*cola,-.038f+.043f*cola,5-6*cola,.066f*(1-cola));
    }

    private Sprite Vertical(float t,float despues)
    {
        if(despues<0)
        {
            // Preparación y apoyo por variante. Todas convergen en la misma señal de impacto.
            float carga=corte==Corte.Sagrado?.34f:corte==Corte.Congelado?.68f:.55f;
            float inicio=corte==Corte.Sediento?.33f:corte==Corte.Congelado?.65f:.49f;
            float alzar=S(t/carga), bajar=S((t-inicio)/(1.06f-inicio));
            giroBrazos=15-38*alzar+88*bajar;
            recorrido=-.092f+.16f*alzar-.253f*bajar;
            empuje=.065f*alzar-.021f*bajar;
            float arco=alzar*(1-bajar);
            float alto=corte==Corte.Sagrado?1:corte==Corte.Sediento?-1:corte==Corte.Congelado?-.5f:0;
            giroBrazos-=alto*22*arco;
            recorrido+=alto*.07f*arco;
            empuje+=(corte==Corte.Sediento?-.11f:corte==Corte.Congelado?.082f:0)*arco;
            return Usar(claves[17],.042f*alzar-.102f*bajar,.024f*alzar-.066f*bajar+.038f*alto*arco,-4*alzar+12*bajar-4*alto*arco,.04f*bajar);
        }
        float remate=S(despues/.085f),recoger=S((despues-.09f)/.22f);
        giroBrazos=-17+20*remate-13*recoger;
        recorrido=.044f-.048f*remate+.038f*recoger;
        empuje=-.021f+.022f*remate;
        float rebote=remate*(1-recoger);
        if(corte==Corte.Sagrado) { giroBrazos-=18*rebote; recorrido+=.081f*rebote; }
        if(corte==Corte.Sediento) { empuje-=.102f*rebote; giroBrazos+=12*rebote; }
        if(corte==Corte.Congelado) { recorrido-=.036f*rebote; giroBrazos-=17*rebote; }
        return Usar(claves[1],-.07f+.111f*recoger,-.056f+.032f*remate+.036f*recoger,9-13*recoger,.022f*(1-recoger));
    }

    internal Sprite Evaluar(Pose pose,Sprite origen)
    {
        // Avanzar igualmente el rig base para que la salida conserve su fase.
        Sprite original=EvaluarRig(pose,origen);
        int n=-1;
        // 11 cuadros de bajada, 13 de incorporación y 13 de caída.
        int f=Mathf.RoundToInt(reloj*48f);
        if(clip==Clip.Cura)
        {
            if(f>=3 && f<=13) n=f-3;
            if(f>=45 && f<=57) n=11+f-45;
        }
        if(clip==Clip.Caida && f>=6 && f<=18) n=24+f-6;
        if(pose==Pose.Mover && !Muriendo)n=-1;
        return apoyos.Seleccionar(n,original);
    }
    Sprite EvaluarRig(Pose pose,Sprite origen)
    {
        empuje=giroBrazos=recorrido=0;
        float t=reloj;
        float aire=Mathf.Sin((float)(fase%7)*Mathf.PI*4/7);
        float viento=Mathf.Sin((float)(fase%7)*Mathf.PI*6/7-.6f);
        bool guardia=pc.poseIdle!=null && pc.poseIdle==pc.poseTurnoActivo && pc.poseIdle!=perfil.origenIdle;
        bool turno=!guardia && (pose==Pose.Idle?origen:pc.ObtenerPoseReposoActual())==perfil.origenTurnoActivo;
        if (turno!=atento || guardia!=defensa) { entrada=0; atento=turno; defensa=guardia; }
        if (Muriendo)
        {
            if(t<.24f)
            {
                float golpe=S(t/.065f)*(1-S((t-.065f)/.13f));
                float flexion=S((t-.07f)/.17f);
                giroBrazos=11*flexion-18*golpe;
                return Usar(claves[15],.06f*golpe-.054f*flexion,-.153f*flexion,9*flexion-5*golpe,.018f);
            }
            if (t<.39f)
            {
                float apoyo=1-S((t-.24f)/.15f);
                return Usar(claves[3],-.026f*apoyo,.094f*apoyo-.028f,2-7*apoyo,.017f);
            }
            float cae=1-S((t-.39f)/.38f);
            return Usar(claves[11],.022f*cae,.048f*cae,-5*cae,.018f*cae);
        }
        if (pose==Pose.Mover) return Usar(claves[9]);
        if (clip>=Clip.Vertical && clip<=Clip.Respuesta)
        {
            bool lateral=clip==Clip.Horizontal, pesado=clip==Clip.Partir, respuesta=clip==Clip.Respuesta;
            float a=S(t/Mathf.Max(.08f,contacto));
            bool preparando=(espera && t<3f) || t<contacto;
            float progreso=Mathf.Clamp01(t/Mathf.Max(.08f,contacto));
            float desdeGolpe=preparando ? -1f : t-contacto;
            if (clip==Clip.Vertical && desdeGolpe<.31f) return Vertical(progreso,desdeGolpe);
            if (pesado && desdeGolpe<.50f) return Partir(progreso,desdeGolpe);
            if (lateral && desdeGolpe<.375f) return Barrido(progreso,desdeGolpe);
            if (preparando)
            {
                if (respuesta) return Usar(claves[8],.018f*a,-.026f*a,-3*a,.012f*a);
                return Usar(claves[0],.015f*a,.022f*a,-5*a,.014f*a);
            }
            espera=false;
            float golpe=t-contacto;
            float fin=pesado?.50f:respuesta?.27f:lateral?.375f:.31f;
            if (golpe<fin)
            {
                float impulso=Mathf.Sin(Mathf.PI*S(golpe/fin));
                float arrastre=Mathf.Sin(Mathf.PI*golpe/fin);
                if (respuesta) return Usar(claves[13],-.034f*impulso,.03f*impulso,-3*impulso,.022f*arrastre);
                return Usar(claves[1],-.02f*impulso,-.021f*impulso,1.6f*impulso,.026f*arrastre);
            }
            if (clip==Clip.Vertical && golpe<fin+.16f && !defensa)
            {
                float resto=1-S((golpe-fin)/.16f);
                giroBrazos=-2*resto;
                recorrido=.023f*resto;
                return Usar(claves[15],-.055f*resto,-.054f*resto,7*resto,.016f*resto);
            }
            if (golpe<fin+.16f && !defensa) return Usar(claves[15],0,-.035f*(1-S((golpe-fin)/.16f)),0,.012f);
        }
        if (clip==Clip.Defensa && (t<.64f || defensa))
            return Usar(claves[8],0,-.022f*Mathf.Sin(Mathf.PI*S(t/.33f))+.007f*aire,0,.014f*viento);
        if (clip==Clip.Cura)
        {
            // Plantar el pie adelantado, bajar una rodilla, curar y transferir
            // el peso al centro antes de recuperar la guardia.
            if(t<.14f)
            {
                float apoyo=S(t/.14f);
                giroBrazos=14*apoyo;
                return Usar(claves[15],-.044f*apoyo,-.11f*apoyo,6*apoyo,.012f);
            }
            if(t<.26f)
            {
                float apoyo=1-S((t-.14f)/.12f);
                return Usar(claves[3],-.03f,.125f*apoyo,-6*apoyo,.014f);
            }
            if(t<.93f)
            {
                float pulso=Mathf.Sin(Mathf.PI*(t-.26f)/.67f);
                float alzar=.019f*(1-S((t-.26f)/.12f))+.021f*S((t-.8f)/.13f);
                return Usar(claves[6],-.012f*pulso,alzar-.022f*pulso,3*pulso,.009f*viento);
            }
            if(t<1.07f)
            {
                float pierna=S((t-.93f)/.14f);
                return Usar(claves[3],-.029f,.127f*pierna,-6*pierna,.019f);
            }
            if(t<1.24f)
            {
                float fin=1-S((t-1.07f)/.17f);
                giroBrazos=14*fin;
                return Usar(claves[15],-.044f*fin,-.11f*fin,6*fin,.013f*fin);
            }
        }
        else if (clip>=Clip.Grito && clip<=Clip.Hombro)
        {
            float dur=clip==Clip.Marca?.95f:1.08f;
            // Sostener el grito un segundo más sin ralentizar la entrada ni la recuperación.
            if (clip==Clip.Grito) t-=Mathf.Clamp(t-.67f*dur,0f,1f);
            float u=t/dur, pulso=S(u/.22f)*(1-S((u-.67f)/.33f));
            if (u<1)
            {
                if (clip==Clip.Grito) return Usar(claves[4],.018f*pulso,.035f*pulso,-3*pulso,.023f*pulso);
                if (clip==Clip.Marca) return Usar(claves[5],-.042f*pulso,0,2*pulso,.014f*pulso);
                return Usar(claves[7],0,.014f*pulso,-2*Mathf.Sin(2*Mathf.PI*u)*pulso,.014f*pulso);
            }
        }
        clip=Clip.Reposo;
        if (defensa) return Usar(claves[8],0,.007f*aire,0,.014f*viento);
        if (atento) return Usar(claves[15],-.02f*S(entrada/.2f),.009f*aire-.018f*(1-S(entrada/.2f)),.7f*aire,.018f*viento);
        return Usar(idle[(int)(fase*48%336)]);
    }

    private static Vector2 Rotar(Vector2 v,float grados)
    {
        float a=grados*Mathf.Deg2Rad;
        float c=Mathf.Cos(a),s=Mathf.Sin(a);
        return new Vector2(c*v.x-s*v.y,s*v.x+c*v.y);
    }

    private Vector2 Articular(Vector2 p)
    {
        var d=actual;
        p/=d.alto;
        if (alzada>0)
        {
            var centroManos=d.guarda/d.alto-d.eje*.076f;
            p.y+=alzada*(1-S(((p-centroManos).magnitude-.112f)/.158f));
        }
        if (giroBrazos!=0 || recorrido!=0 || empuje!=0)
        {
            Vector2 origen=d.guarda/d.alto;
            Vector2 centro=origen-d.eje*.083f;
            float influencia=1-S(((p-centro).magnitude-.121f)/.175f);
            // Repartir el giro entre el puño y el codo para conservar
            // el ancho del antebrazo durante la preparación de Partir.
            if (d==claves[16]) influencia*=S((p.y-.867f)/.151f);
            // En el cruce de perfil, desacoplar la cara del descenso de los brazos.
            if (clip==Clip.Horizontal && d==claves[2])
                influencia*=1-S((p.y-origen.y)/.095f);
            if (d==claves[17])
                influencia*=(1-S((p.y-.662f)/.06f))*(1-S((p.x+.21f)/.085f));
            if (clip==Clip.Vertical && d==claves[1])
                influencia*=S((p.x+.345f)/.118f)*S((p.y-.178f)/.092f);
            p+=(Rotar(p-centro,giroBrazos)-(p-centro)+new Vector2(empuje,recorrido))*influencia;
        }
        // Mantener el mismo apoyo al pasar del alzado al golpe y cerrar la zancada al recuperar.
        if (clip==Clip.Vertical && d==claves[1])
        {
            float u=reloj-contacto;
            float cierre=S((u-.115f)/.195f);
            float ajuste=.78f+.22f*S(u/.076f)-.25f*cierre;
            p.x*=1+(ajuste-1)*(1-S((p.y-.11f)/.36f));
        }
        if (clip==Clip.Vertical)
        {
            // Seguir el arco del cuerpo por encima de los brazos, con pies fijos.
            float pecho=S((p.y-.44f)/.29f);
            float vuelo=S((p.x-.11f)/.24f)*S((p.y-.25f)/.23f);
            float u=reloj-contacto;
            if (d==claves[17])
            {
                float avance=S((reloj/Mathf.Max(.08f,contacto)-.62f)/.38f);
                p.x-=.069f*avance*pecho;
                p.y+=.103f*vuelo*avance;
            }
            else if (d==claves[1])
            {
                float entradaGolpe=1-S(u/.10f);
                float retorno=S((u-.13f)/.18f);
                p.x+=(.084f*entradaGolpe+.099f*retorno)*pecho;
                p.y+=(-.021f*entradaGolpe+.036f*retorno)*pecho;
                p.y-=vuelo*(.105f*entradaGolpe+.127f*retorno);
            }
            else if (d==claves[15])
            {
                float llegada=1-S((u-.31f)/.16f);
                p.x-=.071f*llegada*pecho;
                p.y+=(.085f*vuelo-.035f*pecho)*llegada;
            }
        }
        if (clip==Clip.Cura || clip==Clip.Caida)
        {
            // La bota se queda en el suelo. La flexión se concentra sobre la rodilla.
            float rodilla=S((p.y-.045f)/.21f)*(1-S((p.y-.23f)/.2f));
            p.x+=dy*rodilla*(p.x<0 ? .62f : -.42f);
            if(d==claves[15])
            {
                float baja=S(-dy/.135f);
                float atras=S((p.x-.025f)/.125f)*(1-S((p.y-.15f)/.29f));
                p.x-=.079f*baja*atras;
                p.y-=.056f*baja*atras*S(p.y/.14f);
            }
            if(d==claves[3])
            {
                float recoge=1-S(dy/.127f);
                p.x+=recoge*(p.x<0 ? .054f : -.105f)*(1-S(p.y/.37f));
            }
        }
        float peso=S((p.y-.11f)/.38f);
        float capa=S((p.x-.18f)/.24f)*S((p.y-.14f)/.25f);
        float ang=giro*peso;
        float cos=Mathf.Cos(ang),sin=Mathf.Sin(ang);
        var pose=new Vector2(p.x*cos-(p.y-.4f)*sin+dx*peso+tela*capa,
            .4f+p.x*sin+(p.y-.4f)*cos+dy*peso+tela*.55f*capa);
        if (escalaCuerpo==1f) return pose;
        // Conservar el apoyo del pie delantero; la hoja conserva su largo propio.
        return new Vector2(ApoyoPieDelanteroPartirX+(pose.x-ApoyoPieDelanteroPartirX)*escalaCuerpo,pose.y*escalaCuerpo);
    }

    private UIVertex[] capas = new UIVertex[2];

    internal void Ajustar(VertexHelper vh,Rect rect,Vector3 offset)
    {
        if(apoyos.Ajustar(vh,rect,offset,perfil.escalaHorizontal))return;
        if (actual==null || vh.currentVertCount==0) return;
        // Shadow y Outline de uGUI anteponen copias de los dos triángulos
        // de Image.Simple. El último grupo conserva el tinte de la imagen.
        int vertices=vh.currentVertCount;
        int cantidad=vertices%6==0 ? vertices/6 : 1;
        if (capas.Length<cantidad) capas=new UIVertex[cantidad];
        for (int j=0;j<cantidad;j++) vh.PopulateUIVertex(ref capas[j],6*j);
        Vector3 origen=capas[cantidad-1].position;
        var uv=UnityEngine.Sprites.DataUtility.GetOuterUV(actual.sprite);
        Vector2 centro=rect.min+Vector2.Scale(rect.size,new Vector2(.55f,.088f));
        Vector2 tam=new Vector2(rect.width*perfil.escalaHorizontal*.75f,rect.height)*.864f;
        int n=actual.largo>0 ? 48 : reaccion>0 || giro!=0 ? 18 : 1;
        // Si el extremo cae por debajo del suelo, corregir el apoyo desde
        // las manos antes de transformar la malla, sin doblar la unión.
        alzada=0;
        if (actual.largo>0)
        {
            var baseHoja=Articular(actual.guarda);
            alzada=Mathf.Max(0,-baseHoja.y-DireccionHoja(baseHoja).y*LargoHoja*ProyeccionHoja())/escalaCuerpo;
        }
        vh.Clear();
        for(int j=0;j<cantidad;j++)
        {
            var v=capas[j];
            Vector3 delta=offset+(v.position-origen);
            int inicio=vh.currentVertCount;
            DibujarCapa(vh,v,centro,tam,delta,n,inicio,uv);
            if (actual.largo>0 && ProyeccionHoja()>.01f) DibujarHoja(vh,v,centro,tam,delta);
        }
    }

    float ProyeccionHoja()
    {
        if(clip!=Clip.Cura) return 1;
        return 1-S((reloj-.045f)/.208f)+S((reloj-.93f)/.215f);
    }
    private Vector2 DireccionHoja(Vector2 baseHoja)
    {
        Vector2 pomo=Articular(actual.guarda-actual.eje*(.152f*actual.alto));
        Vector2 dir=(baseHoja-pomo).normalized;
        if(clip==Clip.Cura)
        {
            float apoyo=S((reloj-.015f)/.13f)*(1-S((reloj-1.055f)/.14f));
            dir=Vector2.Lerp(dir,new Vector2(-.79f,-.61f),apoyo).normalized;
            if(!atento && !defensa)
            {
                var reposo=idle[(int)(fase*48%336)];
                Vector2 direccion=reposo.largo>0 ? reposo.eje : new Vector2(-.72f,.69f);
                float vuelve=S((reloj-1.09f)/.15f);
                float entra=1-S(reloj/.105f);
                dir=Vector2.Lerp(dir,direccion,Mathf.Max(vuelve,entra)).normalized;
            }
        }
        return dir;
    }

    private void DibujarHoja(VertexHelper vh,UIVertex v,Vector2 centro,Vector2 tam,Vector3 offset)
    {
        Vector2 baseHoja=Articular(actual.guarda);
        Vector2 dir=DireccionHoja(baseHoja);
        Vector2 normal=new Vector2(-dir.y,dir.x);
        int inicio=vh.currentVertCount;
        for (int j=0;j<4;j++)
        {
            float u=j%2,w=j/2;
            Vector2 p=baseHoja+dir*(u*(LargoHoja*ProyeccionHoja()+.008f)-.004f)+normal*((w-.5f)*.080f);
            v.position=(Vector3)(centro+Vector2.Scale(tam,p))+offset;
            v.uv0=new Vector2((1376+u*640)/2048f,(562+w*96)/2048f);
            vh.AddVert(v);
        }
        vh.AddTriangle(inicio,inicio+2,inicio+3);
        vh.AddTriangle(inicio,inicio+3,inicio+1);
    }

    private void DibujarCapa(VertexHelper vh, UIVertex v, Vector2 centro, Vector2 tam,
        Vector3 offset, int n, int inicio, Vector4 uv)
    {
        for (int y=0;y<=n;y++)
        for (int x=0;x<=n;x++)
        {
            float u=x/(float)n,w=y/(float)n;
            Vector2 p=Articular(new Vector2(actual.tam.x*u,actual.tam.y*w)-actual.basePx);
            v.position=(Vector3)(centro+Vector2.Scale(tam,p))+offset;
            v.uv0=new Vector2(Mathf.Lerp(uv.x,uv.z,u),Mathf.Lerp(uv.y,uv.w,w));
            vh.AddVert(v);
            if (x==0 || y==0) continue;
            int i=inicio+y*(n+1)+x;
            vh.AddTriangle(i-n-2,i-1,i);
            vh.AddTriangle(i-n-2,i,i-n-1);
        }
    }
}

// Poses de enlace horneadas con los anclajes del rig a 48 Hz. El espacio local
// de referencia mantiene el origen del lienzo y la huella de los pies en cada celda.
internal sealed class PosesDeApoyo
{
    const int Columnas=6, Ancho=672, Alto=544;
    const float Escala=464f; // 290 unidades de captura por 1,6 texeles.
    readonly Sprite[] cuadros;
    readonly Texture2D atlas;
    int indice=-1;

    internal PosesDeApoyo(string ruta,int cantidad)
    {
        cuadros=new Sprite[cantidad];
        atlas=Resources.Load<Texture2D>(ruta);
    }

    internal Sprite Seleccionar(int n,Sprite original)
    {
        indice=-1;
        if(n<0 || n>=cuadros.Length || !atlas) return original;
        indice=n;
        if(!cuadros[n])
        {
            float factor=atlas.width/(float)(Ancho*Columnas);
            var rect=new Rect(n%Columnas*Ancho*factor, atlas.height-(1+n/Columnas)*Alto*factor,Ancho*factor,Alto*factor);
            cuadros[n]=Sprite.Create(atlas,rect,Vector2.one*.5f,100*factor,0,SpriteMeshType.FullRect);
            cuadros[n].name="Apoyo_"+n;
        }
        return cuadros[n];
    }

    internal bool Ajustar(VertexHelper vh,Rect rect,Vector3 offset,float anchoPerfil)
    {
        if(indice<0 || vh.currentVertCount==0) return false;
        var uv=UnityEngine.Sprites.DataUtility.GetOuterUV(cuadros[indice]);
        float ancho=anchoPerfil/1.36533333f;
        UIVertex v=default,baseVert=default;
        int primero=Mathf.Max(0,vh.currentVertCount-6);
        for(int i=0;i<vh.currentVertCount;i++)
        {
            vh.PopulateUIVertex(ref v,i);
            float x=Mathf.InverseLerp(uv.x,uv.z,v.uv0.x);
            float y=Mathf.InverseLerp(uv.y,uv.w,v.uv0.y);
            var extra=Vector3.zero;
            if(i<primero)
            {
                vh.PopulateUIVertex(ref baseVert,primero+i%6);
                if(baseVert.uv0==v.uv0)extra=v.position-baseVert.position;
            }
            float localX=(x*Ancho-128f)/Escala;
            float localY=(y*Alto-12.8f)/Escala;
            v.position=new Vector3(rect.xMin+rect.width*(.55f+(localX-.55f)*ancho),rect.yMin+rect.height*localY,0)+offset+extra;
            vh.SetUIVertex(v,i);
        }
        return true;
    }

    internal void Liberar()
    {
        foreach(var sp in cuadros)
        {
            if(!sp)continue;
            if(Application.isPlaying) Object.Destroy(sp);
            else Object.DestroyImmediate(sp);
        }
        indice=-1;
    }
}
