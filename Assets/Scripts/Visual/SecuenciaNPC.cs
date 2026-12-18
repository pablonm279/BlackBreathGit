using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Pose = UnidadPoseController.TipoPoseActual;

internal sealed class SecuenciaNPC
{
    sealed class Cuadro
    {
        public Sprite sprite;
        public Vector2 offset, tam;
        public int contacto;
    }
    readonly Dictionary<string,List<Cuadro>> clips = new Dictionary<string,List<Cuadro>>();
    static readonly Dictionary<string,int> turnos=new Dictionary<string,int>();
    bool furia;
    internal bool sinCuervo, martilloListo;
    // Los fragmentos comparten sprites con el atlas. Sólo clips es dueño de ellos.
    readonly Dictionary<string,List<Cuadro>> variantes = new Dictionary<string,List<Cuadro>>();
    void Componer(string nombre,int marca,params (string origen,int desde,int hasta)[] tramos)
    {
        var lista=new List<Cuadro>();
        foreach(var tramo in tramos)
        {
            if(!clips.TryGetValue(tramo.origen,out var fuente)) return;
            int a=tramo.desde<0 ? fuente.Count-1 : tramo.desde;
            int b=tramo.hasta<0 ? fuente.Count-1 : tramo.hasta;
            if(a>=fuente.Count || b>=fuente.Count) return;
            for(int i=a;;i+=a<b ? 1 : -1)
            {
                var q=fuente[i];
                lista.Add(new Cuadro { sprite=q.sprite,offset=q.offset,tam=q.tam,contacto=marca });
                if(i==b) break;
            }
        }
        if(marca<lista.Count) variantes[nombre]=lista;
    }
    void GestosPropios(string id)
    {
        switch(id)
        {
            case "PustulaCorrompida":
                // Cargar contra la roca y retraerse antes de que se abra la cáscara.
                Componer("Obstaculo",14,("Explosion",0,15),("Explosion",14,0)); break;
            case "TotemRitualKaleTav":
                Componer("Obstaculo",12,("Ritual",0,13),("Ritual",12,0)); break;
            case "Zarkilever":
                // Sin extender la lengua. La cabeza guía el contacto y los brazos quedan abajo.
                Componer("Mordisco",22,("Lenguetazo",0,26),("Lenguetazo",25,0)); break;
            case "LoboAlfaEspectral":
            case "LoboEspectral":
                Componer("Duelo",0,("Idle",0,42)); break;
            case "SoldadoVengador":
                Componer("Bloqueo",0,("Mazo",10,13),("Mazo",12,0)); break;
            case "AlabarderoVengador":
                Componer("PrimerGolpe",0,("Guardia",25,31),("Guardia",30,0)); break;
            case "GritoEscarcha":
                Componer("Absorber",0,("Abrazo",0,22),("Abrazo",21,0)); break;
            case "BrujaQuemada":
                Componer("Estertor",18,("Condena",0,20),("Condena",19,0),("Caida",1,-1)); break;
            case "BrujaKaleTav":
                // Curación sostenida, con y sin el acompañante.
                foreach(string prefijo in new[]{"","Sin"})
                    Componer(prefijo+"Sanar",40,(prefijo+"Frenesi",0,19),(prefijo+"Frenesi",18,9),
                        (prefijo+"Frenesi",10,21),(prefijo+"Frenesi",20,0));
                break;
            case "GulekGul":
                Componer("Soltar",0,("Levantar",-1,0));
                Componer("TacticasListo",22,("Levantar",-1,22),("Levantar",23,29),("Levantar",28,20),("Levantar",21,-1));
                Componer("DanioListo",0,("Preparado",0,20));
                Componer("EsquivaListo",0,("Preparado",0,24));
                break;
        }
    }

    // Anclar al suelo y articular sólo las zonas implicadas. Los puntos se
    // expresan en el espacio del atlas, sin cambiar la escala de la raíz.
    static float RampaGesto(float a,float b,float x) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
    Vector2 ArticularGesto(Vector2 p)
    {
        if(esLancero)
        {
            // Soltar el brazo libre desde el hombro en los últimos seis cuadros.
            float abre=RampaGesto(0,6,indicePose-clips[accion].Count+7);
            float mano=RampaGesto(-36,-82,p.x)*RampaGesto(90,143,p.y)*RampaGesto(218,174,p.y);
            p.x-=15*mano*abre;
            p.y+=9*mano*abre;
            return p;
        }
        float u=indicePose/(float)Mathf.Max(1,variantes[accion].Count-1);
        float pulso=Mathf.Sin(Mathf.PI*u);
        float suelo=clips["Idle"][0].offset.y;
        float altura=clips["Idle"][0].tam.y;
        float y=(p.y-suelo)/altura;
        float cuerpo=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.05f,.64f,y));
        float frente=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.08f,-.42f,p.x/altura));
        float peso=pulso*cuerpo*altura;
        switch(accion)
        {
            case "Duelo":
                float a=-.52f*pulso*frente*cuerpo;
                var nuca=new Vector2(-.23f*altura,suelo+.65f*altura);
                Vector2 d=p-nuca;
                p=nuca+new Vector2(d.x*Mathf.Cos(a)-d.y*Mathf.Sin(a),d.x*Mathf.Sin(a)+d.y*Mathf.Cos(a));
                p.y+=.053f*peso; p.x+=.046f*peso;
                break;
            case "Mordisco":
                float embate=Mathf.SmoothStep(0,1,Mathf.InverseLerp(10,22,indicePose))*
                    (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(26,46,indicePose)));
                float cabeza=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.56f,.83f,y));
                // El hocico se abre durante la carga. La articulación queda detrás
                // del ojo, la mandíbula recoge la lengua al cerrar en la marca 22.
                float cierre=RampaGesto(17,22,indicePose)*(1-RampaGesto(26,39,indicePose));
                float menton=RampaGesto(-22,-53,p.x)*RampaGesto(119,157,p.y)*RampaGesto(205,181,p.y);
                float lengua=RampaGesto(118,155,p.y)*RampaGesto(204,161,p.y)*
                    RampaGesto(27,12,Mathf.Abs(p.x+44));
                float frenteBoca=RampaGesto(-36,-66,p.x)*RampaGesto(163,222,p.y);
                // Distribuir el cierre sobre todo el cuello para no invertir el plano del hocico.
                p.y+=menton*(cierre*5f-embate*4f)+lengua*cierre*4f-frenteBoca*cierre*3f;
                p.x+=menton*cierre*4f;
                p.x+=altura*cuerpo*(.081f*pulso-embate*(.18f+.11f*cabeza));
                p.y-=altura*cabeza*embate*.058f;
                break;
            case "Obstaculo":
                p.x-=.148f*peso; p.y-=.05f*peso*frente; break;
            case "Absorber":
                p.x+=.081f*peso;
                p.y+=peso*(.09f+.18f*frente); break;
            case "Bloqueo":
                p.x+=.10f*peso; p.y-=.043f*peso; break;
            case "PrimerGolpe":
                p.x-=altura*cuerpo*(1-u)*.12f; break;
            case "Sanar":
            case "SinSanar":
                // Trazar un arco ascendente con la mano libre y extenderla al tótem.
                float mano=RampaGesto(15,-36,p.x)*RampaGesto(-68,-34,p.x)*
                    RampaGesto(84,143,p.y)*RampaGesto(199,171,p.y);
                float invocar=RampaGesto(0,21,indicePose)*(1-RampaGesto(43,62,indicePose));
                float ofrenda=RampaGesto(23,40,indicePose)*(1-RampaGesto(42,61,indicePose));
                p.y+=mano*(invocar*22f-ofrenda*15f);
                p.x-=ofrenda*(10f*mano+9f*cuerpo);
                break;
            case "DanioListo":
                float impacto=indicePose<4 ? RampaGesto(0,4,indicePose) : 1-RampaGesto(4,20,indicePose);
                p.x+=altura*cuerpo*.049f*impacto;
                p.y-=altura*cuerpo*.092f*impacto;
                break;
            case "EsquivaListo":
                float atras=RampaGesto(0,10,indicePose)*(1-RampaGesto(12,24,indicePose));
                p.x+=altura*cuerpo*atras*(.095f+.075f*y);
                p.y+=altura*cuerpo*atras*.039f;
                break;
        }
        return p;
    }
    UIVertex[] capasGesto=new UIVertex[2];
    void MallaGesto(VertexHelper vh, Vector4 uv,Vector2 basePies,float escala,float horizontal,Vector3 offset)
    {
        int capas=vh.currentVertCount%6==0 ? vh.currentVertCount/6 : 1;
        if(capasGesto.Length<capas) capasGesto=new UIVertex[capas];
        for(int j=0;j<capas;j++) vh.PopulateUIVertex(ref capasGesto[j],6*j);
        vh.Clear();
        int n=accion=="Mordisco" || accion=="Sanar" || accion=="SinSanar" ? 32 : 18;
        for(int j=0;j<capas;j++)
        {
            var v=capasGesto[j];
            Vector3 delta=offset+(v.position-capasGesto[capas-1].position);
            for(int y=0;y<=n;y++) for(int x=0;x<=n;x++)
            {
                float a=(float)x/n,b=(float)y/n;
                Vector2 p=ArticularGesto(actual.offset+Vector2.Scale(actual.tam,new Vector2(a,b)));
                p.x*=horizontal;
                v.position=(Vector3)(basePies+p*escala)+delta;
                v.uv0=new Vector2(Mathf.Lerp(uv.x,uv.z,a),Mathf.Lerp(uv.y,uv.w,b));
                int i=vh.currentVertCount;vh.AddVert(v);
                if(x==0 || y==0) continue;
                vh.AddTriangle(i-n-2,i-1,i);vh.AddTriangle(i-n-2,i,i-n-1);
            }
        }
    }

    bool Existe(string nombre) => clips.ContainsKey(nombre) || variantes.ContainsKey(nombre);
    List<Cuadro> Serie(string nombre)
    {
        if(sinCuervo && clips.TryGetValue("Sin"+nombre,out var alterna)) return alterna;
        if(sinCuervo && variantes.TryGetValue("Sin"+nombre,out var sin)) return sin;
        return variantes.TryGetValue(nombre,out var version) ? version : clips[nombre];
    }
    float revisarEstado;
    readonly Unidad unidad;
    readonly UnidadPoseController pc;
    Cuadro actual;
    string accion;
    List<Cuadro> entradaAla;
    bool enlazando, vuelveATurno, recuperar;
    float posicionEnlace;
    float reloj, pre;
    double fase, tiempoDash;
    bool enDash, esTreant, esLancero, esEspectroBosque;
    EspectroPlanoMaterialVisual planoEspectro;
    bool planoInicializado;
    internal bool RedibujarMallaEspectral => esEspectroBosque;
    float planoMaterial;
    double faseDisolucion;
    float etereoDisolucion, retrocesoDisolucion;
    string reaccionDisolucion;
    Cuadro poseDisolucion;
    internal bool desplazamientoMelee;
    float impulsoTreant;
    internal bool Muriendo => accion == "Caida" || accion=="Estertor";

    SecuenciaNPC(Unidad u, UnidadPoseController controlador)
    {
        unidad=u;
        pc=controlador;
        fase=Mathf.Abs(u.GetInstanceID()%337)/48.0;
    }

    internal static string Identificador(Unidad u)
    {
        string id=u is EnemigoUnidadRufianEspadachin ? "RufianEspadachin" :
                  u is EnemigoUnidadRufianMazo ? "RufianConMazo" :
                  u.GetComponent<IABallestaRufian>()!=null ? "RufianConBallesta" :
                  u.GetComponent<EspadaCortaLadron>()!=null ? "Ladron" :
                  u.GetComponent<IAMordidaPerroAdiestrado>()!=null ? "PerroAdiestrado" :
                  u.GetComponent<GolpeDesertor>()!=null ? "Desertor1" :
                  u.GetComponent<AtaqueArcoDesertor>()!=null ? "Desertor2" :
                  u.GetComponent<GolpeMiliciano1>()!=null ? "Miliciano1" :
                  u.GetComponent<BallestaMiliciano>()!=null ? "Miliciano2" :
                  u.GetComponent<GolpeManifestacion>()!=null ? "ManifestacionArcana" :
                  u.GetComponent<ReaccionEscurridizo>()!=null ? "ZarkilAcechador" :
                  u.GetComponent<IARayoZarkil>()!=null ? "ZarkilAlado" :
                  u.GetComponent<IARayoZarkilComandante>()!=null ? "ZarkilComandante" :
                  u.GetComponent<GarraZarkilGuerrero>()!=null ? "ZarkilGuerrero" :
                  u.GetComponent<IAZarkilGrito>()!=null ? "ZarkilVociferador" :
                  u.GetComponent<IAGarraZarkilever>()!=null ? "Zarkilever" :
                  u.GetComponent<IAAlimaniaAcido>()!=null ? "AlimaniaCorrompida" :
                  u.GetComponent<IADevorarSangre>()!=null ? "DevoradorCorrompido" :
                  u.GetComponent<IAGarraGuerreroCorrompido>()!=null ? "GuerreroCorrompido" :
                  u.GetComponent<IAPustulaCorrompida>()!=null ? "PustulaCorrompida" :
                  u.GetComponent<IAMordidaVagranilo>()!=null ? "Vagranilo" :
                  u.GetComponent<IAMordidaVagraniloMayor>()!=null ? "VagraniloMayor" :
                  u.GetComponent<IAGolpeAlabarda>()!=null ? "AlabarderoVengador" :
                  u.GetComponent<IAArqueroVengador>()!=null ? "ArqueroVengador" :
                  u.GetComponent<IARayoNecrotico>()!=null ? "PredicadorKadryn" :
                  u.GetComponent<IAGolpeMazoKadryn>()!=null ? "SoldadoVengador" :
                  u.GetComponent<AtaqueVaina>()!=null ? "ArbolLamentos" :
                  u.GetComponent<AtaqueRaiz>()!=null ? "RaizMaldita" :
                  u.GetComponent<IACondenaRaices>()!=null ? "ArbolMaldito" :
                  u.GetComponent<IACondenaFerozBruja>()!=null ? "BrujaQuemada" :
                  u.GetComponent<CariciadelBosque>()!=null ? "DriadaQuemada" :
                  u.GetComponent<GolpeEspectroBosque>()!=null ? "EspectroBosque" :
                  u.GetComponent<GolpeFuegoFatuo>()!=null ? "FuegoFatuo" :
                  u.GetComponent<GolpeFeerico>()!=null ? "HadaCeniza" :
                  u.GetComponent<IAMordiscoArdiente>()!=null ? "LoboAlfaEspectral" :
                  u.GetComponent<IAGarraEspectral>()!=null ? "LoboEspectral" :
                  u.GetComponent<IAGarraOsoEspectral>()!=null ? "OsoEspectral" :
                  u.GetComponent<IAEnterrarRaizFuego>()!=null ? "RaizArdiendo" :
                  u.GetComponent<GolpeEnredadera>()!=null ? "TreantEspectral" :
                  u.GetComponent<EnemigoGritoEscarcha>()!=null ? "GritoEscarcha" :
                  u.GetComponent<EnemigoSuspiroEscarcha>()!=null ? "SuspiroEscarcha" :
                  u.GetComponent<EnemigoUnidadBrujaKaleTav>()!=null ? "BrujaKaleTav" :
                  u.GetComponent<GarraCanibalKaleTav>()!=null ? "CanibalKaleTav" :
                  u.GetComponent<IACorteHozEfigie>()!=null ? "EfigieAnimada" :
                  u.GetComponent<IAGolpeHachaTribal>()!=null ? "GuerreroKaleTav" :
                  u.GetComponent<EnemigoGulekGul>()!=null ? "GulekGul" :
                  u.GetComponent<IALanzaTribalproy>()!=null ? "LanceroKaleTav" :
                  u.GetComponent<IAGarraDracoHielo>()!=null ? "DracoHielo" :
                  u.GetComponent<IAGarraFaagdan>()!=null ? "Faagdan" :
                  u.GetComponent<IAPicotazoRompehielo>()!=null ? "PajaroRompehielos" :
                  u.GetComponent<IAProgresoRitual>()!=null ? "TotemRitualKaleTav" :
                  u.GetComponent<IAArcoGoblin>()!=null ? "GoblinPrueba" :
                  null;
        return id;
    }

    // Cada clase dispone de cuatro diseños y seis combinaciones de reserva.
    // Se reserva la apariencia hasta el fin de la batalla, incluso si muere la unidad.
    static readonly Dictionary<Unidad,string> milicia = new Dictionary<Unidad,string>();
    static readonly System.Random azarMilicia = new System.Random();
    static int lanceros, ballesteros;
    static int inicioLanza, inicioBallesta;

    internal static void ReiniciarMilicia()
    {
        milicia.Clear();
        lanceros = ballesteros = 0;
        inicioLanza = azarMilicia.Next(4);
        inicioBallesta = azarMilicia.Next(4);
    }

    static string AparienciaMilicia(Unidad unidad, bool lanza)
    {
        if (milicia.TryGetValue(unidad, out string previa)) return previa;
        int n = lanza ? lanceros++ : ballesteros++;
        int inicio = lanza ? inicioLanza : inicioBallesta;
        // Nueve plazas de campaña y una patrulla externa por tipo como máximo.
        if (n >= 10)
            Debug.LogError("Se superó la reserva de apariencias de milicia para esta clase.");
        int indice = n < 8 ? n / 4 * 4 + (inicio + n) % 4 : 8 + (inicio + n) % 2;
        string skin = ((char)('A' + indice)).ToString();
        milicia.Add(unidad, skin);
        return skin;
    }

    internal static SecuenciaNPC Crear(Unidad u, UnidadPoseController pc)
    {
        string id=Identificador(u);
        if(id==null) return null;
        var sec = new SecuenciaNPC(u,pc);
        bool esMilicia=id=="Miliciano1" || id=="Miliciano2";
        bool aliado=id=="Desertor1" || id=="Desertor2" || id=="ManifestacionArcana";
        int n=0;
        if(aliado) turnos.TryGetValue(id,out n);
        string skin=esMilicia ? AparienciaMilicia(u,id=="Miliciano1")
                              : aliado && (n & 1)==0 ? "B" : "A";
        string ruta = "Enemigos48/" + id + "/" + skin + "/";
        if (sec.Cargar(ruta))
        {
            sec.ConfigurarTalla(id);
            sec.GestosPropios(id);
            if (aliado) turnos[id] = n + 1;
            if (esMilicia || (aliado && skin == "B"))
            {
                Sprite retrato = Resources.Load<Sprite>(ruta + "Retrato");
                if (retrato != null) u.uRetrato = retrato;
            }
            return sec;
        }
        sec.Liberar();
        return null;
    }

    bool Cargar(string ruta)
    {
        var csv=Resources.Load<TextAsset>(ruta+"clips");
        if (csv==null) return false;
        var paginas=new Dictionary<int,Texture2D>();
        foreach (string linea in csv.text.Split('\n'))
        {
            if (string.IsNullOrWhiteSpace(linea)) continue;
            var c=linea.Trim().Split(',');
            if (c.Length!=9) return false;
            var v=new int[8];
            for(int i=0;i<v.Length;i++) if(!int.TryParse(c[i+1],out v[i])) return false;
            if(!paginas.TryGetValue(v[0],out var tex))
            {
                tex=Resources.Load<Texture2D>(ruta+"p"+v[0]);
                if(tex==null) return false;
                paginas.Add(v[0],tex);
            }
            float s=tex.width/2048f;
            var sp=Sprite.Create(tex,new Rect(v[1]*s,v[2]*s,v[3]*s,v[4]*s),Vector2.one*.5f,100f*s,0,SpriteMeshType.FullRect);
            if(!sp) return false;
            sp.name=c[0].StartsWith("Aleteo") ? "Rayo" : c[0];
            if(!clips.TryGetValue(c[0],out var lista)) clips.Add(c[0],lista=new List<Cuadro>());
            lista.Add(new Cuadro{sprite=sp,tam=new Vector2(v[3],v[4]),offset=new Vector2(v[5],v[6]),contacto=v[7]});
        }
        foreach(var k in new[]{"Idle","Turno","Dash","Esquiva","Danio","Caida"})
            if(!clips.ContainsKey(k)) return false;
        if(unidad is EnemigoUnidadRufianMazo && !(clips.ContainsKey("Mazo") && clips.ContainsKey("Furia") && clips.ContainsKey("Enfurecido"))) return false;
        if(unidad is EnemigoUnidadRufianEspadachin && !(clips.ContainsKey("Tajo") && clips.ContainsKey("Oportunista") && clips.ContainsKey("Daga"))) return false;
        if(unidad.GetComponent<IABallestaRufian>()!=null && !(clips.ContainsKey("Tiro") && clips.ContainsKey("Empujon"))) return false;
        if(unidad.GetComponent<EspadaCortaLadron>()!=null && !(clips.ContainsKey("Acecho") && clips.ContainsKey("Corte") && clips.ContainsKey("Frasco"))) return false;
        // Comprobación de clips
        if(unidad.GetComponent<IAMordidaPerroAdiestrado>()!=null && !(clips.ContainsKey("Mordida"))) return false;
        if(unidad.GetComponent<GolpeDesertor>()!=null && !(clips.ContainsKey("Golpe"))) return false;
        if(unidad.GetComponent<GolpeFeerico>()!=null && (!clips.ContainsKey("Golpe") || !clips.ContainsKey("Burla")
            || clips["Golpe"][0].contacto <= 0 || clips["Burla"][0].contacto <= 0)) return false;
        if(unidad.GetComponent<AtaqueArcoDesertor>()!=null && !(clips.ContainsKey("Tiro"))) return false;
        if(unidad.GetComponent<GolpeMiliciano1>()!=null && !(clips.ContainsKey("Estocada"))) return false;
        if(unidad.GetComponent<BallestaMiliciano>()!=null && !(clips.ContainsKey("Tiro"))) return false;
        if(unidad.GetComponent<GolpeManifestacion>()!=null && !(clips.ContainsKey("Golpe") && clips.ContainsKey("Descarga"))) return false;
        if(unidad.GetComponent<ReaccionEscurridizo>()!=null && !(clips.ContainsKey("Garra") && clips.ContainsKey("Escurridizo"))) return false;
        if(unidad.GetComponent<IARayoZarkil>()!=null && !(clips.ContainsKey("Rayo"))) return false;
        if(unidad.GetComponent<IARayoZarkilComandante>()!=null && !(clips.ContainsKey("Garra") && clips.ContainsKey("Rayo") && clips.ContainsKey("Marca") && clips.ContainsKey("Llamada"))) return false;
        if(unidad.GetComponent<GarraZarkilGuerrero>()!=null && !(clips.ContainsKey("Garra") && clips.ContainsKey("Mirada"))) return false;
        if(unidad.GetComponent<IAZarkilGrito>()!=null && !(clips.ContainsKey("Garra") && clips.ContainsKey("Grito"))) return false;
        if(unidad.GetComponent<IAGarraZarkilever>()!=null && !(clips.ContainsKey("Garra") && clips.ContainsKey("Lenguetazo"))) return false;
        if(unidad.GetComponent<IAAlimaniaAcido>()!=null && !(clips.ContainsKey("Acido") && clips.ContainsKey("Proliferar"))) return false;
        if(unidad.GetComponent<IADevorarSangre>()!=null && !(clips.ContainsKey("Devorar") && clips.ContainsKey("Garra"))) return false;
        if(unidad.GetComponent<IAGarraGuerreroCorrompido>()!=null && !(clips.ContainsKey("Barrido"))) return false;
        if(unidad.GetComponent<IAPustulaCorrompida>()!=null && !(clips.ContainsKey("Explosion"))) return false;
        if(unidad.GetComponent<IAMordidaVagranilo>()!=null && !(clips.ContainsKey("Mordida") && clips.ContainsKey("Chirrido"))) return false;
        if(unidad.GetComponent<IAMordidaVagraniloMayor>()!=null && !(clips.ContainsKey("Mordida") && clips.ContainsKey("Chirrido"))) return false;
        if(unidad.GetComponent<IAGolpeAlabarda>()!=null && !(clips.ContainsKey("Estocada") && clips.ContainsKey("Guardia"))) return false;
        if(unidad.GetComponent<IAArqueroVengador>()!=null && !(clips.ContainsKey("Tiro"))) return false;
        if(unidad.GetComponent<IARayoNecrotico>()!=null && !(clips.ContainsKey("Rayo") && clips.ContainsKey("Liturgia") && clips.ContainsKey("Oracion"))) return false;
        if(unidad.GetComponent<IAGolpeMazoKadryn>()!=null && !(clips.ContainsKey("Mazo"))) return false;
        if(unidad.GetComponent<AtaqueVaina>()!=null && !(clips.ContainsKey("Vaina") && clips.ContainsKey("Lamento") && clips.ContainsKey("Crecimiento"))) return false;
        if(unidad.GetComponent<AtaqueRaiz>()!=null && !(clips.ContainsKey("Latigo"))) return false;
        if(unidad.GetComponent<IACondenaRaices>()!=null && !(clips.ContainsKey("Condena") && clips.ContainsKey("Llamada"))) return false;
        if(unidad.GetComponent<IACondenaFerozBruja>()!=null && !(clips.ContainsKey("Llamarada") && clips.ContainsKey("Condena") && clips.ContainsKey("Invocar"))) return false;
        if(unidad.GetComponent<CariciadelBosque>()!=null && !(clips.ContainsKey("Caricia") && clips.ContainsKey("Espinas") && clips.ContainsKey("Enredar"))) return false;
        if(unidad.GetComponent<GolpeEspectroBosque>()!=null && !(clips.ContainsKey("Golpe") && clips.ContainsKey("Perdicion"))) return false;
        if(unidad.GetComponent<GolpeFuegoFatuo>()!=null && !(clips.ContainsKey("Encarnar"))) return false;
        if(unidad.GetComponent<IAMordiscoArdiente>()!=null && !(clips.ContainsKey("Aullido") && clips.ContainsKey("Mordida"))) return false;
        if(unidad.GetComponent<IAGarraEspectral>()!=null && !(clips.ContainsKey("Garra"))) return false;
        if(unidad.GetComponent<IAGarraOsoEspectral>()!=null && !(clips.ContainsKey("Garra"))) return false;
        if(unidad.GetComponent<IAEnterrarRaizFuego>()!=null && !(clips.ContainsKey("Ataque") && clips.ContainsKey("Llamarada") && clips.ContainsKey("Enterrarse") && clips.ContainsKey("Emerger"))) return false;
        if(unidad.GetComponent<GolpeEnredadera>()!=null && !(clips.ContainsKey("Enredadera"))) return false;
        if(unidad.GetComponent<EnemigoGritoEscarcha>()!=null && !(clips.ContainsKey("Garra") && clips.ContainsKey("Abrazo"))) return false;
        if(unidad.GetComponent<EnemigoSuspiroEscarcha>()!=null && !(clips.ContainsKey("Roce"))) return false;
        if(unidad.GetComponent<EnemigoUnidadBrujaKaleTav>()!=null && !(clips.ContainsKey("Baston") && clips.ContainsKey("Vuelo") && clips.ContainsKey("Descarga") && clips.ContainsKey("Frenesi") && clips.ContainsKey("SinIdle") && clips.ContainsKey("SinVuelo"))) return false;
        if(unidad.GetComponent<GarraCanibalKaleTav>()!=null && !(clips.ContainsKey("Garra"))) return false;
        if(unidad.GetComponent<IACorteHozEfigie>()!=null && !(clips.ContainsKey("Corte"))) return false;
        if(unidad.GetComponent<IAGolpeHachaTribal>()!=null && !(clips.ContainsKey("Hachazo"))) return false;
        if(unidad.GetComponent<EnemigoGulekGul>()!=null && !(clips.ContainsKey("Preparado") && clips.ContainsKey("Martillo") && clips.ContainsKey("Ligero") && clips.ContainsKey("Roca") && clips.ContainsKey("Tacticas") && clips.ContainsKey("Pisoton") && clips.ContainsKey("Levantar"))) return false;
        if(unidad.GetComponent<IALanzaTribalproy>()!=null && !(clips.ContainsKey("Arrojar") && clips.ContainsKey("Estocada") && clips.ContainsKey("Trampas"))) return false;
        if(unidad.GetComponent<IAGarraDracoHielo>()!=null && !(clips.ContainsKey("Garra") && clips.ContainsKey("Picado") && clips.ContainsKey("Escamas") && clips.ContainsKey("Aliento"))) return false;
        if(unidad.GetComponent<IAGarraFaagdan>()!=null && !(clips.ContainsKey("Garra") && clips.ContainsKey("Mordisco") && clips.ContainsKey("Embestida"))) return false;
        if(unidad.GetComponent<IAPicotazoRompehielo>()!=null && !(clips.ContainsKey("Picotazo") && clips.ContainsKey("VueloAlto"))) return false;
        if(unidad.GetComponent<IAProgresoRitual>()!=null && !(clips.ContainsKey("Ritual"))) return false;
        if(unidad.GetComponent<IAArcoGoblin>()!=null && !(clips.ContainsKey("Tiro"))) return false;
        return clips["Idle"].Count == (unidad.GetComponent<GolpeFeerico>() != null ? 48 : 336);
    }

    internal void Liberar()
    {
        foreach(var lista in clips.Values) foreach(var q in lista)
            if(Application.isPlaying) Object.Destroy(q.sprite); else Object.DestroyImmediate(q.sprite);
        variantes.Clear();
        clips.Clear();
    }
    internal static SecuenciaNPC De(Unidad u)
    {
        if(!u || !u.TryGetComponent(out UnidadPoseController controlador) || !controlador.targetImage) return null;
        return controlador.targetImage.GetComponent<UnidadAnimacionIlustrada>()?.npc;
    }
    // DelayCombateAsync usa tiempo real sin pausa. La marca queda reservada
    // para el evento, incluso si cambia la velocidad durante el avance.
    int revision;
    bool pendienteImpacto;
    int revisionAcercamientoHada;
    float acercamientoHadaMundoX;

    // El cuerpo remata el avance a la altura de la marca del clip, sin
    // trasladar la casilla, transform de la unidad, collider ni sus HUD.
    internal void AcercarCuerpoParaGolpeHada(Unidad objetivo)
    {
        if (accion != "Golpe" || !pendienteImpacto || !objetivo || objetivo.HP_actual <= 0) return;
        revisionAcercamientoHada = revision;
        float x = objetivo.transform.position.x - unidad.transform.position.x;
        // Límite a este lado del centro; con un objetivo ya cerca no hay empuje extra.
        acercamientoHadaMundoX = Mathf.Sign(x) * Mathf.Min(.18f, Mathf.Max(0f, Mathf.Abs(x) - .36f));
    }

    Vector3 AcercamientoHadaEnImagen()
    {
        if (accion != "Golpe" || enDash || Muriendo || revisionAcercamientoHada != revision ||
            Mathf.Abs(acercamientoHadaMundoX) < .001f || AccessibilitySettings.ReduceCameraSway) return Vector3.zero;
        var clip = Serie("Golpe");
        int contacto = clip[0].contacto;
        float ida = Mathf.SmoothStep(0f, 1f, indicePose / Mathf.Max(1f, contacto - 3f));
        float vuelta = Mathf.SmoothStep(1f, 0f,
            (indicePose - contacto - 2f) / Mathf.Max(1f, clip.Count - contacto - 4f));
        var local = pc.targetImage.rectTransform.InverseTransformVector(new Vector3(acercamientoHadaMundoX, 0f, 0f));
        return new Vector3(local.x, local.y, 0f) * ida * vuelta;
    }

    internal int PrepararContacto(string clip,float segundos)
    {
        if (martilloListo && clip=="Tacticas") clip="TacticasListo";
        if ((Muriendo && !(clip=="Estertor" && accion=="Caida")) ||
            !Existe(clip) || Serie(clip)[0].contacto <= 0) return 0;
        Lanzar(clip,segundos);
        pendienteImpacto=true;
        return revision;
    }
    internal void ResolverContacto(int token,bool aplicar)
    {
        if (token==0 || token!=revision || !pendienteImpacto) return;
        if (!aplicar) { Reiniciar(); return; }
        pendienteImpacto=false;
        reloj=pre;
        if (pc && pc.targetImage)
            pc.targetImage.GetComponent<UnidadAnimacionIlustrada>()?.RefrescarContactoNPC();
    }

    internal void MostrarAhora()
    {
        if (pc && pc.targetImage) pc.targetImage.GetComponent<UnidadAnimacionIlustrada>()?.RefrescarContactoNPC();
    }

    internal int PrepararObstaculo()
    {
        // Elegir un gesto de fuerza de la propia unidad. Nunca usar muerte,
        // transformación, invocación o una preparación de estado.
        if (variantes.ContainsKey("Obstaculo")) return PrepararContacto("Obstaculo",.25f);
        if (martilloListo) return PrepararContacto("Martillo",.25f);
        foreach (string nombre in golpesObstaculo)
            if (clips.ContainsKey(nombre)) return PrepararContacto(nombre,.25f);
        return 0;
    }
    static readonly string[] golpesObstaculo = { "Barrido","Tajo","Corte","Golpe","Empujon","Mazo","Estocada",
        "Hachazo","Ligero","Baston","Garra","Mordida","Picotazo","Enredadera","Latigo","Ataque","Caricia",
        "Encarnar","Roce","Tiro","Acido","Rayo","Llamarada","Vaina","Condena" };

    internal void Lanzar(string clip,float contacto=0)
    {
        if((Muriendo && !(clip=="Estertor" && accion=="Caida")) || !Existe(clip)) return;
        if(martilloListo && (clip=="Danio" || clip=="Esquiva" || clip=="Tacticas") && variantes.ContainsKey(clip+"Listo"))
        {
            if(pendienteImpacto && clip!="Tacticas") return;
            clip+="Listo";
        }
        if(accion=="Soltar" && (clip=="Danio" || clip=="Esquiva")) return;
        if(pendienteImpacto && (clip=="Danio" || clip=="Esquiva")) return;
        revision++; pendienteImpacto=false;
        if(clip=="Furia"){furia=true;revisarEstado=1.3f;}
        if(accion=="Explosion" && clip=="Caida" && unidad.HP_actual<=0 && reloj>=.45f){
            accion="Caida";reloj=clips[clip].Count/48f;pre=0;return;
        }
        entradaAla=null;
        if(clip=="Rayo" && clips.ContainsKey("Aleteo0"))
        {
            // El aleteo dura 30 cuadros. Elegir la entrada mas cercana.
            int par=enlazando ? 0 : ((int)(fase*48%30)+1)%30/2;
            clips.TryGetValue("Aleteo"+par,out entradaAla);
        }
        enlazando=recuperar=false;
        if(esEspectroBosque && clip=="Caida")
        {
            poseDisolucion=actual ?? clips["Idle"][0];
            faseDisolucion=fase;
            etereoDisolucion=MallaEspectralViva ? 1f-Mathf.SmoothStep(0,1,planoMaterial) : 0f;
            reaccionDisolucion=accion;
            retrocesoDisolucion=FactorRetroceso();
        }
        accion=clip;
        reloj=0;
        pre=contacto;
    }
    internal void Reiniciar(){pendienteImpacto=false;enlazando=recuperar=false;entradaAla=null;accion=null;reloj=0;poseDisolucion=null;}
    internal void Paso(float delta,float deltaReal=-1f)
    {
        if(Muriendo && unidad.HP_actual>0) Reiniciar();
        if(esEspectroBosque && !Muriendo)
        {
            if(!planoEspectro) planoEspectro=unidad.GetComponent<EspectroPlanoMaterialVisual>();
            float destino=planoEspectro ? (planoEspectro.EnPlanoMaterial ? 1f : 0f) : 0f;
            planoMaterial=planoInicializado ? Mathf.MoveTowards(planoMaterial,destino,delta/.24f) : destino;
            planoInicializado=true;
        }
        if(!Muriendo && (unidad.estado_congelado>0 || unidad.estado_aturdido>0)) return;
        if(furia && (revisarEstado-=delta)<=0) {
            revisarEstado=.25f;
            furia=unidad.TieneBuffNombre("<b>¡Enfurecido!</b>");
        }
        if(enDash) tiempoDash+=delta;
        if(esTreant)
            impulsoTreant=Mathf.MoveTowards(impulsoTreant,enDash ? 1f : 0f,delta/(enDash ? .12f : .18f));
        if(enlazando)
            posicionEnlace=Mathf.MoveTowards(posicionEnlace,vuelveATurno ? clips["Enlace"].Count-1 : 0,delta*48f);
        fase+=delta*UnidadAmbientMotionFx.ObtenerFactorRespiracion(unidad);
        if (pendienteImpacto)
            reloj=Mathf.Min(pre-.00001f,reloj+(deltaReal<0 ? delta : deltaReal));
        else reloj+=delta;
    }
    internal Sprite Evaluar(Pose pose,Sprite origen)
    {
        // Las IA pueden desplazarse sin tener un sprite poseMover asignado.
        // Durante el trayecto manda el movimiento real, incluso con una pose preparada.
        // El avance melee y el regreso son visuales y no cambian de casilla.
        if((unidad.movimientoEnCurso || desplazamientoMelee) && unidad.HP_actual>0 && !Muriendo &&
           accion!="Explosion" && accion!="Danio" && accion!="Esquiva")
        {
            if(!enDash) tiempoDash=0;
            enDash=true;
            var pasos=Serie("Dash");
            actual=pasos[(int)(tiempoDash*48%pasos.Count)];
            return actual.sprite;
        }
        enDash=false;
        if(esTreant && (accion!=null || unidad.HP_actual<=0)) impulsoTreant=0f;
        if(esEspectroBosque && accion=="Caida" && poseDisolucion!=null)
        {
            actual=poseDisolucion;
            return actual.sprite;
        }
        if(accion!=null)
        {
            var serie=Serie(accion);
            int golpe=serie[0].contacto;
            float frame=pre>0 && golpe>0 ?
                (reloj<pre ? reloj*golpe/pre : golpe+(reloj-pre)*48f) : reloj*48f;
            if(frame<serie.Count || Muriendo || accion=="Explosion")
            {
                indicePose=Mathf.Min((int)frame,serie.Count-1);
                actual=entradaAla!=null && indicePose<entradaAla.Count ? entradaAla[indicePose] : serie[indicePose];
                return actual.sprite;
            }
            if(accion=="Furia" || accion=="Absorber" || accion=="Mordisco") fase=0;
            if(accion=="Duelo") fase=variantes["Duelo"].Count/48f;
            if(clips.ContainsKey("Enlace") && (esLancero || (accion!="Danio" && accion!="Esquiva")) && accion!="Dash")
            {
                fase=0;
                recuperar=true;
                // El lancero termina el gesto en diagonal, a media transición de la guardia.
                bool desdeGuardia=accion=="Mordisco" && variantes.ContainsKey(accion);
                bool activoLancero=esLancero && (pc.EsObjetivoHostil || (pc.poseTurnoActivo!=null && origen==pc.poseTurnoActivo)
                    || (BattleManager.Instance!=null && BattleManager.Instance.unidadActiva==unidad));
                posicionEnlace=desdeGuardia ? clips["Enlace"].Count-1 : esLancero ? Mathf.Min(activoLancero?5:4,clips["Enlace"].Count-1) : 0;
                enlazando=esLancero || desdeGuardia;
                vuelveATurno=false;
            }
            entradaAla=null;
            accion=null;
        }
        var ciclo=Serie(martilloListo && clips.ContainsKey("Preparado") ? "Preparado" : clips.ContainsKey("Acecho") && unidad.ObtenerEstaEscondido()>0 ? "Acecho" : furia ? "Enfurecido" : (pc.EsObjetivoHostil || pc.poseTurnoActivo!=null && origen==pc.poseTurnoActivo || BattleManager.Instance!=null && BattleManager.Instance.unidadActiva==unidad) ? "Turno" : "Idle");
        // Los ataques reconstruidos terminan en Idle 0. Si conserva el turno,
        // recuperar la guardia y permitir que el enlace se invierta al perderlo.
        if(recuperar)
        {
            bool activo=ciclo==clips["Turno"];
            if(activo!=vuelveATurno) { vuelveATurno=activo; enlazando=true; }
            if(enlazando)
            {
                var enlace=clips["Enlace"];
                if(posicionEnlace!=(activo ? enlace.Count-1 : 0))
                {
                    actual=enlace[Mathf.RoundToInt(posicionEnlace)];
                    return actual.sprite;
                }
                fase=0;
                enlazando=false;
            }
            if(!activo) recuperar=false;
        }
        actual=ciclo[(int)(fase*48%ciclo.Count)];
        return actual.sprite;
    }

    // Compensar la escala no uniforme heredada sin alterar el sentido de la imagen.
    internal static float CorreccionX(Transform imagen)
    {
        float x=imagen.TransformVector(Vector3.right).magnitude;
        float y=imagen.TransformVector(Vector3.up).magnitude;
        return x>1e-6f && y>1e-6f ? y/x : 1f;
    }

    // Altura visible en reposo del Caballero 1, sin perspectiva:
    // rect 30.23 × escala vertical 0.03 × 0.90 × 372/356 ≈ 0.85.
    const float Referencia = .85f;
    float escalaLocal, margenVuelo, proporcionX=1f;
    float escalaImagenReposo;
    void ConfigurarTalla(string id)
    {
        // Tallas revisadas el 2026-12-13 contra los personajes jugables (humano ≈ 85).
        // La escala de raíz es la del prefab medido en el editor. El tablero
        // sigue aplicando su multiplicador y la perspectiva a la unidad completa.
        float porcentaje, raiz;
        int vuelo;
        proporcionX=id=="Miliciano2" ? .82f : 1f;
        switch(id)
        {
            case "GoblinPrueba": porcentaje=60; raiz=0.5f; vuelo=0; break;
            case "Desertor1": porcentaje=89; raiz=0.48664f; vuelo=0; break;
            case "Desertor2": porcentaje=84; raiz=0.48664f; vuelo=0; break;
            case "ManifestacionArcana": porcentaje=94; raiz=0.48664f; vuelo=0; break;
            case "Miliciano1": porcentaje=97; raiz=0.5037221f; vuelo=0; break;
            case "Miliciano2": porcentaje=87; raiz=0.5037221f; vuelo=0; break;
            case "Ladron": porcentaje=80; raiz=0.48664f; vuelo=0; break;
            case "PerroAdiestrado": porcentaje=45; raiz=0.5097067f; vuelo=0; break;
            case "RufianConBallesta": porcentaje=90f*258/252; raiz=0.4982283f; vuelo=0; break; // El cuello mas alto no reduce el cuerpo.
            case "RufianConMazo": porcentaje=96; raiz=0.48664f; vuelo=0; break;
            case "RufianEspadachin": porcentaje=87; raiz=0.48664f; vuelo=0; break;
            case "AlimaniaCorrompida": porcentaje=46; raiz=0.5f; vuelo=0; break;
            case "DevoradorCorrompido": porcentaje=84; raiz=0.5f; vuelo=0; break;
            case "GuerreroCorrompido": porcentaje=87.12f; raiz=0.5f; vuelo=0; break;
            case "PustulaCorrompida": porcentaje=56; raiz=0.5f; vuelo=0; break;
            case "Vagranilo": porcentaje=42; raiz=0.5f; vuelo=18; break;
            case "VagraniloMayor": porcentaje=86; raiz=0.5f; vuelo=0; break;
            case "AlabarderoVengador": porcentaje=88; raiz=0.48664f; vuelo=0; break;
            case "ArqueroVengador": porcentaje=86; raiz=0.48664f; vuelo=0; break;
            case "PredicadorKadryn": porcentaje=100; raiz=0.48664f; vuelo=0; break;
            case "SoldadoVengador": porcentaje=82.65f; raiz=0.48664f; vuelo=0; break;
            case "ArbolLamentos": porcentaje=150; raiz=0.35f; vuelo=0; break;
            case "RaizMaldita": porcentaje=55; raiz=0.5f; vuelo=0; break;
            case "ArbolMaldito": porcentaje=94.76f; raiz=0.5f; vuelo=0; break;
            case "BrujaQuemada": porcentaje=95; raiz=0.5f; vuelo=0; break;
            case "DriadaQuemada": porcentaje=89; raiz=0.5f; vuelo=0; break;
            case "EspectroBosque": porcentaje=94; raiz=0.5f; vuelo=8; esEspectroBosque=true; break;
            case "FuegoFatuo": porcentaje=40; raiz=0.5f; vuelo=17; break;
            case "HadaCeniza": porcentaje=87f * .4f; raiz=0.5f; vuelo=22; break;
            case "LoboAlfaEspectral": porcentaje=62; raiz=0.5f; vuelo=0; break;
            case "LoboEspectral": porcentaje=50; raiz=0.5f; vuelo=0; break;
            case "OsoEspectral": porcentaje=82; raiz=0.48664f; vuelo=0; break;
            case "RaizArdiendo": porcentaje=67; raiz=0.5f; vuelo=0; break;
            case "TreantEspectral": esTreant=true; porcentaje=124; raiz=0.5f; vuelo=0; break;
            case "ZarkilAcechador": porcentaje=83; raiz=0.48664f; vuelo=0; break;
            case "ZarkilAlado": porcentaje=58; raiz=0.5f; vuelo=22; break;
            case "ZarkilComandante": porcentaje=106; raiz=0.48664f; vuelo=0; break;
            case "ZarkilGuerrero": porcentaje=97; raiz=0.48664f; vuelo=0; break;
            case "ZarkilVociferador": porcentaje=92; raiz=0.48664f; vuelo=0; break;
            case "Zarkilever": porcentaje=95; raiz=0.48664f; vuelo=0; break;
            case "GritoEscarcha": porcentaje=88; raiz=0.48664f; vuelo=8; break;
            case "SuspiroEscarcha": porcentaje=47; raiz=0.48664f; vuelo=15; break;
            case "BrujaKaleTav": porcentaje=87; raiz=0.48664f; vuelo=0; break;
            case "CanibalKaleTav": porcentaje=78; raiz=0.48664f; vuelo=0; break;
            case "EfigieAnimada": porcentaje=90; raiz=0.48664f; vuelo=0; break;
            case "GuerreroKaleTav": porcentaje=88; raiz=0.48664f; vuelo=0; break;
            case "GulekGul": porcentaje=140; raiz=0.5625f; vuelo=0; break;
            case "LanceroKaleTav": esLancero=true; porcentaje=102; raiz=0.48664f; vuelo=0; break;
            case "DracoHielo": porcentaje=98; raiz=0.5f; vuelo=8; break;
            case "Faagdan": porcentaje=106; raiz=0.48664f; vuelo=0; break;
            case "PajaroRompehielos": porcentaje=48; raiz=0.5f; vuelo=18; break;
            case "TotemRitualKaleTav": porcentaje=123; raiz=0.48664f; vuelo=0; break;
            default: return;
        }
        if(id=="PerroAdiestrado" && unidad.name.StartsWith("PerroAdiestradoTutorial",System.StringComparison.Ordinal))
            raiz=.48664f;
        var rt=pc.targetImage.rectTransform;
        float local=rt.InverseTransformVector(unidad.transform.TransformVector(Vector3.up)).magnitude;
        if(local<=0 || !float.IsFinite(local)) return;
        if (id=="GuerreroCorrompido" || id=="DevoradorCorrompido" ||
            id=="AlimaniaCorrompida" || id=="PustulaCorrompida")
            escalaImagenReposo=Mathf.Abs(rt.localScale.y);
        float referenciaLocal=local*Referencia/raiz;
        var reposo=clips["Idle"][0];
        escalaLocal=referenciaLocal*porcentaje*.01f/reposo.tam.y;
        margenVuelo=referenciaLocal*vuelo*.01f;

        // La barra y sus estados se desplazan juntos. Usar el máximo de
        // los dos ciclos de reposo evita que la barra siga la respiración.
        var panel=unidad.GetComponentInChildren<UnidadCanvas>(true);
        var barra=panel ? panel.barraVida : null;
        if(!barra) return;
        float alto=0;
        foreach(var nombre in new[]{"Idle","Turno"})
            foreach(var c in clips[nombre]) alto=Mathf.Max(alto,c.offset.y+c.tam.y-reposo.offset.y);
        float y=margenVuelo+alto*escalaLocal+referenciaLocal*(id=="Miliciano2" ? .145f : .075f);
        var pos=rt.InverseTransformPoint(barra.position);
        pos.y=rt.InverseTransformPoint(unidad.transform.position).y+y;
        barra.position=rt.TransformPoint(pos);
    }

    internal float Escala(Rect rect)
    {
        if (escalaLocal<=0) return Mathf.Min(rect.width,rect.height)*.86f/246f;
        // Animacion_Morir fuerza Canvas/Image a 1.4. El atlas ya dibuja la caída.
        // Conservar la escala del tablero, el signo de la pose y el fundido del Animator.
        if (escalaImagenReposo>0 && Muriendo)
        {
            float actualY=Mathf.Abs(pc.targetImage.rectTransform.localScale.y);
            if (actualY>1e-6f) return escalaLocal*escalaImagenReposo/actualY;
        }
        return escalaLocal;
    }

    internal float Apoyo(Rect rect)
    {
        var rt=pc.targetImage.rectTransform;
        var baseY=rt.InverseTransformPoint(unidad.transform.position).y;
        return baseY+margenVuelo*unidad.AlturaVueloVisual-clips["Idle"][0].offset.y*Escala(rect);
    }

    // Usar el apoyo y la altura del dibujo en lugar del alto fijo de una casilla.
    // En tierra el gesto de ataque no debe desplazar el pecho hasta el extremo del equipo.
    // Rufián Espadachín A, primer cuadro sin daga (contacto 33).
    // Coordenadas del atlas relativas al apoyo; rectTransform aporta el reflejo.
    internal Vector3 PuntoSueltaDaga()
    {
        var rt = pc.targetImage.rectTransform;
        Rect rect = rt.rect;
        float s = Escala(rect);
        float horizontal = CorreccionX(rt) * proporcionX;
        return rt.TransformPoint(new Vector3(rect.center.x - 78f * s * horizontal,
            Apoyo(rect) + 179f * s, 0f));
    }

    internal bool DagaLiberada => accion == "Daga" && reloj >= pre &&
        indicePose >= clips["Daga"][0].contacto && indicePose < clips["Daga"].Count && actual == clips["Daga"][indicePose];

    internal Vector3 PuntoIlustrado(float fraccion)
    {
        var rt=pc.targetImage.rectTransform;
        Rect r=rt.rect;
        var modelo=clips["Idle"][0];
        if((unidad.unidadVoladora || margenVuelo>0) && actual!=null) modelo=actual;
        float s=Escala(r);
        float y=Apoyo(r)+(modelo.offset.y+modelo.tam.y*fraccion)*s;
        return rt.TransformPoint(new Vector3(r.center.x,y,0));
    }

    // Los clips de Danio y Esquiva casi no se mueven: se suma un retroceso corto
    // hacia atrás (+x en el dibujo) con los pies fijos. Inmóviles, a menos de la mitad.
    Vector2 Retroceso(Vector2 p)
    {
        return AplicarRetroceso(p,accion,FactorRetroceso());
    }

    float FactorRetroceso()
    {
        if((accion!="Danio" && accion!="Esquiva") || enDash) return -1f;
        float t=Mathf.Clamp01(reloj*48f/Mathf.Max(1,clips[accion].Count));
        if(t>=1f) return -1f;
        float k=t<.22f ? Mathf.SmoothStep(0f,1f,t/.22f) : 1f-Mathf.SmoothStep(0f,1f,(t-.22f)/.78f);
        return unidad.esInmobil ? k*.4f : k;
    }

    Vector2 AplicarRetroceso(Vector2 p,string reaccion,float k)
    {
        if(k<0) return p;
        float suelo=clips["Idle"][0].offset.y;
        float alto=Mathf.Max(0f,p.y-suelo);
        if(reaccion=="Danio") p.x+=k*(5f+alto*.07f);
        else { p.x+=k*(18f+alto*.05f); p.y=suelo+alto*(1f-.035f*k); }
        return p;
    }

    internal void Ajustar(VertexHelper vh,Rect rect,Vector3 desplazamiento)
    {
        if(actual==null) return;
        desplazamiento += AcercamientoHadaEnImagen();
        Vector2 basePies=new Vector2(rect.center.x,Apoyo(rect));
        float s=Escala(rect);
        float horizontal=CorreccionX(pc.targetImage.rectTransform)*proporcionX;
        UIVertex v=default;
        var uv=UnityEngine.Sprites.DataUtility.GetOuterUV(actual.sprite);
        if(esEspectroBosque && (accion=="Caida" || MallaEspectralViva))
        {
            MallaPlanosEspectro(vh,uv,basePies,s,horizontal,desplazamiento);
            return;
        }
        bool salidaLancero=esLancero && (accion=="Estocada" || accion=="Arrojar" || accion=="Trampas" || accion=="Danio" || accion=="Esquiva")
            && indicePose>=clips[accion].Count-6;
        if(!enDash && accion!=null && (salidaLancero || variantes.ContainsKey(accion)))
        {
            MallaGesto(vh,uv,basePies,s,horizontal,desplazamiento);
            return;
        }
        for(int i=0;i<vh.currentVertCount;i++)
        {
            vh.PopulateUIVertex(ref v,i);
            Vector2 xy=new Vector2(Mathf.InverseLerp(uv.x,uv.z,v.uv0.x),Mathf.InverseLerp(uv.y,uv.w,v.uv0.y));
            var punto=Retroceso(actual.offset+Vector2.Scale(actual.tam,xy))*s;
            // Las patas ya van hacia atrás en el clip. Inclinar apenas el tronco sobre el apoyo.
            if(esTreant && impulsoTreant>0f)
                punto.x-=.035f*Mathf.SmoothStep(0f,1f,impulsoTreant)*(punto.y-actual.offset.y*s);
            punto.x*=horizontal;
            Vector3 extra=Vector3.zero;
            // Las copias que agrega Shadow conservan su separación respecto del gráfico original.
            if(vh.currentVertCount>6 && i<vh.currentVertCount-6){
                UIVertex original=default;
                vh.PopulateUIVertex(ref original,vh.currentVertCount-6+i%6);
                if(original.uv0==v.uv0) extra=v.position-original.position;
            }
            v.position=(Vector3)(basePies+punto)+desplazamiento+extra;
            vh.SetUIVertex(v,i);
        }
        if(accion=="Lenguetazo" && !enDash && presa!=null && indicePose>=90 && indicePose<=106)
            ExtenderLengua(vh,uv,(Vector3)basePies+desplazamiento,s,horizontal);
    }

    bool MallaEspectralViva => planoInicializado && !enDash && accion!="Danio" && accion!="Esquiva";

    // Sólo el Espectro del Bosque. Todo vive en la malla de su Image: ni la casilla,
    // ni la barra, ni el hitbox, ni los relojes de ataque/muerte se mueven.
    void MallaPlanosEspectro(VertexHelper vh, Vector4 uv, Vector2 apoyo, float escala, float horizontal, Vector3 desplazamiento)
    {
        if(vh.currentVertCount==0) return;
        bool disolviendo=accion=="Caida";
        float muerte=disolviendo ? Mathf.Clamp01(reloj*48f/clips["Caida"].Count) : 0f;
        float etereo=disolviendo ? etereoDisolucion : 1f-Mathf.SmoothStep(0,1,planoMaterial);
        bool reduce=AccessibilitySettings.ReduceCameraSway;
        int capas=vh.currentVertCount%6==0 ? vh.currentVertCount/6 : 1;
        if(capasGesto.Length<capas) capasGesto=new UIVertex[capas];
        for(int c=0;c<capas;c++) vh.PopulateUIVertex(ref capasGesto[c],6*c);
        vh.Clear();
        if(muerte>=1f) return;
        const int bandas=9;
        for(int c=0;c<capas;c++)
        {
            var semilla=capasGesto[c];
            Vector3 extra=semilla.position-capasGesto[capas-1].position+desplazamiento;
            for(int i=0;i<bandas;i++)
            {
                float centro=(i+.5f)/bandas;
                // La cola se deshilacha primero; pecho y rostro retienen su forma más tiempo.
                float inicio=.33f*centro;
                float desarma=disolviendo ? Mathf.SmoothStep(0,1,Mathf.InverseLerp(inicio,.70f+inicio*.80f,muerte)) : 0;
                float disipa=disolviendo ? 1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(inicio+.10f,.70f+inicio*.80f,muerte)) : 1;
                if(disipa<.002f) continue;
                float deriva=(i%2==0?1f:-1f)*(1f-.50f*centro);
                int baseIndice=vh.currentVertCount;
                for(int y=0;y<2;y++) for(int x=0;x<2;x++)
                {
                    float fy=(i+y)/(float)bandas, fx=x;
                    float cola=1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.10f,.40f,fy));
                    float onda=reduce ? 0 : Mathf.Sin((float)((disolviendo?faseDisolucion:fase)*3.2-fy*6f));
                    Vector2 forma=actual.offset+Vector2.Scale(actual.tam,new Vector2(fx,fy));
                    float eje=actual.offset.x+actual.tam.x*.50f;
                    forma.x=eje+(forma.x-eje)*(1f-.24f*cola*etereo-.18f*desarma);
                    forma.x+=actual.tam.x*(.035f*cola*etereo*onda+.15f*deriva*desarma*(reduce?.45f:1f));
                    forma.y+=actual.tam.y*(.020f*cola*etereo*(.85f+.15f*onda)+.20f*desarma*(reduce?.45f:1f));
                    if(disolviendo && retrocesoDisolucion>=0)
                        forma=AplicarRetroceso(forma,reaccionDisolucion,retrocesoDisolucion*(1f-desarma));
                    var v=semilla;
                    v.position=(Vector3)(apoyo+new Vector2(forma.x*horizontal,forma.y)*escala)+extra;
                    v.uv0=new Vector2(Mathf.Lerp(uv.x,uv.z,fx),Mathf.Lerp(uv.y,uv.w,fy));
                    var color=semilla.color;
                    color.a=(byte)Mathf.RoundToInt(color.a*disipa*(1f-.08f*cola*etereo));
                    v.color=color;
                    vh.AddVert(v);
                }
                vh.AddTriangle(baseIndice,baseIndice+1,baseIndice+3);
                vh.AddTriangle(baseIndice,baseIndice+3,baseIndice+2);
            }
        }
    }

    Unidad presa;
    int indicePose;
    internal void Lenguetazo(Unidad objetivo)
    {
        presa=objetivo;
        Lanzar("Lenguetazo",2f);
    }

    // Altura de la punta desde el borde inferior y tramo libre de garras en el atlas A.
    static readonly int[] puntaY={189,185,180,177,174,171,168,168,170,171,172,174,175,177,180,184,188};
    static readonly int[] tramo={48,70,90,104,114,114,114,114,114,114,108,102,98,92,84,72,60};
    readonly List<UIVertex> capasLengua=new List<UIVertex>();
    void ExtenderLengua(VertexHelper vh,Vector4 uv,Vector3 origen,float s,float horizontal)
    {
        int i=indicePose-90;
        float k=Mathf.SmoothStep(0,1,Mathf.Min(i/6f,(16-i)/8f));
        if(k<=0 || vh.currentVertCount<4) return;
        Vector3 punta=origen+new Vector3(actual.offset.x*horizontal,actual.offset.y+puntaY[i],0)*s;
        Vector3 delta=pc.targetImage.rectTransform.InverseTransformPoint(VfxKit.Pecho(presa,.5f))-punta;
        delta.z=0;
        // No invertir la lengua si la presa está pegada a la mandíbula.
        delta.x=Mathf.Min(delta.x,(tramo[i]-12)*s*horizontal);
        capasLengua.Clear();
        vh.GetUIVertexStream(capasLengua);
        if(capasLengua.Count%6!=0) return;
        vh.Clear();
        for(int c=0;c<capasLengua.Count;c+=6)
        {
            var v=capasLengua[c];
            float u=Mathf.InverseLerp(uv.x,uv.z,v.uv0.x);
            float t=Mathf.InverseLerp(uv.y,uv.w,v.uv0.y);
            float ancho=actual.tam.x*s*horizontal,alto=actual.tam.y*s;
            Vector3 inf=v.position-new Vector3(ancho*u,alto*t,0);
            // Solo se deforma la franja de tejido que sobresale de la silueta.
            for(int j=0;j<=13;j++)
            {
                float f=Mathf.Min(j/12f,1f);
                float x=j==13 ? 1 : f*tramo[i]/actual.tam.x;
                Vector3 p=inf+Vector3.right*(ancho*x)+delta*(k*(1-f));
                int n=vh.currentVertCount;
                v.position=p;
                v.uv0=new Vector2(Mathf.Lerp(uv.x,uv.z,x),uv.y);
                vh.AddVert(v);
                v.position=p+Vector3.up*alto;
                v.uv0.y=uv.w;
                vh.AddVert(v);
                if(j>0){vh.AddTriangle(n-2,n-1,n+1);vh.AddTriangle(n-2,n+1,n);}
            }
        }
    }
}
