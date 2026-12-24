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

    // Memoria: cada tipo de enemigo carga entre 28 y 72 MB de atlas y Unity no los descarga solo mientras
    // siga la misma escena. Se cuentan los usos y, al volver al mapa, se sueltan los más viejos sin uso.
    sealed class AtlasEnMemoria
    {
        public readonly List<Texture2D> paginas=new List<Texture2D>();
        public long bytes;
        public int usos, ultimoUso;
    }
    static readonly Dictionary<string,AtlasEnMemoria> atlasEnMemoria=new Dictionary<string,AtlasEnMemoria>();
    static int relojAtlas;
    static bool escuchaEscenas;
    AtlasEnMemoria atlasPropio;

    void RegistrarPagina(string ruta,Texture2D tex)
    {
        if(!escuchaEscenas)
        {
            // Al cambiar de escena se suelta todo lo que quedó sin uso, como hacía Unity antes de este registro.
            escuchaEscenas=true;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded+=(escena,modo)=>LiberarAtlasSinUso(true);
        }
        if(atlasPropio==null)
        {
            if(!atlasEnMemoria.TryGetValue(ruta,out atlasPropio)) atlasEnMemoria.Add(ruta,atlasPropio=new AtlasEnMemoria());
            atlasPropio.usos++;
            atlasPropio.ultimoUso=++relojAtlas;
        }
        if(atlasPropio.paginas.Contains(tex)) return;
        atlasPropio.paginas.Add(tex);
        atlasPropio.bytes+=(long)tex.width*tex.height; // BC7: un byte por píxel
    }

    internal static void LiberarAtlasSinUso(bool todos=false)
    {
        bool equipoJusto=GraphicsQuality.IsLow || PlataformaRuntime.EsSteamDeck || SystemInfo.systemMemorySize<=8192;
        long tope=todos ? 0L : (equipoJusto ? 384L : 1024L)*1024L*1024L;
        long total=0;
        foreach(var a in atlasEnMemoria.Values) total+=a.bytes;
        while(total>tope)
        {
            string masViejo=null;
            int uso=int.MaxValue;
            foreach(var par in atlasEnMemoria)
                if(par.Value.usos<=0 && par.Value.ultimoUso<uso) { masViejo=par.Key; uso=par.Value.ultimoUso; }
            if(masViejo==null) return;
            var atlas=atlasEnMemoria[masViejo];
            atlasEnMemoria.Remove(masViejo);
            total-=atlas.bytes;
            foreach(var tex in atlas.paginas) if(tex) Resources.UnloadAsset(tex);
        }
    }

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
        if (EsVagranilo) return GestoVagranilo(p);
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
    bool enDash, esTreant, esLancero, esEspectroBosque, esRaizLamentos;
    bool esSilenciador, guardiaConocida, guardiaDestino, esLoboIgneo;
    string enlaceSilenciador;
    float relojSilenciador;
    const float AltoRaizLamentos = 1.12f;
    static readonly Color32 TinteRaizLamentos = new Color32(158,181,193,255);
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
                  u is EnemigoUnidadSilenciadorKadryn ? "SilenciadorKadryn" :
                  u.GetComponent<GolpeGarroteFanatico>()!=null ? "FanaticoKadryn" :
                  u.GetComponent<IAGolpeMazoKadryn>()!=null ? "SoldadoVengador" :
                  u.GetComponent<AtaqueVaina>()!=null ? "ArbolLamentos" :
                  u.GetComponent<AtaqueRaiz>()!=null ? (u.GetComponent<RaizLamentosVisual>() != null ? RaizLamentosVisual.IdAtlas : "RaizMaldita") :
                  u.GetComponent<IACondenaRaices>()!=null ? "ArbolMaldito" :
                  u.GetComponent<IACondenaFerozBruja>()!=null ? "BrujaQuemada" :
                  u.GetComponent<CariciadelBosque>()!=null ? "DriadaQuemada" :
                  u.GetComponent<GolpeEspectroBosque>()!=null ? "EspectroBosque" :
                  u.GetComponent<GolpeFuegoFatuo>()!=null ? "FuegoFatuo" :
                  u.GetComponent<GolpeFeerico>()!=null ? "HadaCeniza" :
                  u.GetComponent<IAMordiscoArdiente>()!=null ? "LoboAlfaEspectral" :
                  u.GetComponent<IAGarraIgnea>()!=null ? "LoboIgneo" :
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
        bool cargada = sec.Cargar(ruta);
        if (id == RaizLamentosVisual.IdAtlas &&
            (!cargada || !sec.clips.ContainsKey("Brote") || sec.clips["Latigo"][0].contacto != 22))
        {
            Debug.LogWarning("Falta el atlas de la raiz del jefe. Se conserva la visual normal.", u);
            sec.Liberar();
            sec = new SecuenciaNPC(u,pc);
            id = "RaizMaldita";
            ruta = "Enemigos48/" + id + "/A/";
            cargada = sec.Cargar(ruta);
        }
        if (cargada)
        {
            sec.ConfigurarTalla(id);
            if (sec.esRaizLamentos) sec.Lanzar("Brote");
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

    // El brazo izquierdo comparte textura con el cuerpo, pero tiene otro rectángulo
    // y se dibuja primero. Cada cuadro conserva su anclaje a los pies.
    struct BrazoLejano
    {
        public Rect uv;
        public Vector2 offset, tam;
        public bool girado;
    }
    Dictionary<Cuadro,BrazoLejano> brazoLejano;
    List<UIVertex> verticesCuerpo;

    bool Cargar(string ruta)
    {
        var csv=Resources.Load<TextAsset>(ruta+"clips");
        if (csv==null) return false;
        string[] brazos=null;
        int fila=0;
        if(unidad is EnemigoUnidadSilenciadorKadryn)
        {
            var datos=Resources.Load<TextAsset>(ruta+"brazo");
            if(!datos) return false;
            brazos=datos.text.Trim().Split('\n');
            brazoLejano=new Dictionary<Cuadro,BrazoLejano>();
            verticesCuerpo=new List<UIVertex>(48);
        }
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
                RegistrarPagina(ruta,tex);
            }
            float s=tex.width/2048f;
            var sp=Sprite.Create(tex,new Rect(v[1]*s,v[2]*s,v[3]*s,v[4]*s),Vector2.one*.5f,100f*s,0,SpriteMeshType.FullRect);
            if(!sp) return false;
            sp.name=c[0].StartsWith("Aleteo") ? "Rayo" : c[0];
            if(!clips.TryGetValue(c[0],out var lista)) clips.Add(c[0],lista=new List<Cuadro>());
            lista.Add(new Cuadro{sprite=sp,tam=new Vector2(v[3],v[4]),offset=new Vector2(v[5],v[6]),contacto=v[7]});
            if(brazos!=null)
            {
                if(fila>=brazos.Length) return false;
                var campos=brazos[fila++].Split(',');
                if(campos.Length!=7) return false;
                var a=new int[7];
                for(int j=0;j<a.Length;j++) if(!int.TryParse(campos[j],out a[j])) return false;
                bool giro=a[6]==1;
                int w=giro ? a[3] : a[2], h=giro ? a[2] : a[3];
                if(w<=0 || h<=0 || a[0]<0 || a[1]<0 || a[0]+w>2048 || a[1]+h>2048) return false;
                brazoLejano.Add(lista[lista.Count-1],new BrazoLejano {
                    uv=new Rect(a[0]/2048f,a[1]/2048f,w/2048f,h/2048f),
                    offset=new Vector2(a[4],a[5]), tam=new Vector2(a[2],a[3]),girado=giro
                });
            }
        }
        if(brazos!=null && fila!=brazos.Length) return false;
        foreach(var k in new[]{"Idle","Turno","Dash","Esquiva","Danio","Caida"})
            if(!clips.ContainsKey(k)) return false;
        if(unidad is EnemigoUnidadRufianMazo && !(clips.ContainsKey("Mazo") && clips.ContainsKey("Furia") && clips.ContainsKey("Enfurecido"))) return false;
        if(unidad is EnemigoUnidadRufianEspadachin && !(clips.ContainsKey("Tajo") && clips.ContainsKey("Oportunista") && clips.ContainsKey("Daga"))) return false;
        if(unidad.GetComponent<IABallestaRufian>()!=null && !(clips.ContainsKey("Tiro") && clips.ContainsKey("Empujon"))) return false;
        if(unidad.GetComponent<EspadaCortaLadron>()!=null && !(clips.ContainsKey("Acecho") && clips.ContainsKey("Corte") && clips.ContainsKey("Frasco"))) return false;
        // Comprobación de clips
        if(unidad.GetComponent<IAMordidaPerroAdiestrado>()!=null && !(clips.ContainsKey("Mordida"))) return false;
        if(unidad.GetComponent<GolpeGarroteFanatico>()!=null && (!clips.ContainsKey("Mazo") || clips["Mazo"][0].contacto <= 0)) return false;
        if(unidad is EnemigoUnidadSilenciadorKadryn && (!clips.ContainsKey("Golpe") || clips["Golpe"][0].contacto <= 0
            || !clips.ContainsKey("Juramento") || clips["Juramento"][0].contacto <= 0)) return false;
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
        if(unidad.GetComponent<IAGarraIgnea>() && (!clips.ContainsKey("Duelo") || !clips.ContainsKey("Enlace")
            || !clips.ContainsKey("Garra") || clips["Garra"][0].contacto <= 0
            || !clips.ContainsKey("Aullido") || clips["Aullido"][0].contacto <= 0)) return false;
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
        // El ciclo compacto de la raiz del jefe tiene medidas propias. El contrato
        // legado (336 cuadros) sigue intacto para la raiz comun y las demas unidades.
        if (ruta == "Enemigos48/" + RaizLamentosVisual.IdAtlas + "/A/")
            return TieneCuadros("Idle", 120) && TieneCuadros("Turno", 96) &&
                TieneCuadros("Brote", 48) && TieneCuadros("Latigo", 48) &&
                TieneCuadros("Danio", 20) && TieneCuadros("Esquiva", 24) &&
                TieneCuadros("Caida", 46) && TieneCuadros("Dash", 2);
        // Atlas compacto C propio: el contrato legado 336/48 queda intacto.
        if(unidad is EnemigoUnidadSilenciadorKadryn)
            return TieneCuadros("Idle",72) && TieneCuadros("Turno",48) && TieneCuadros("Golpe",43)
                && TieneCuadros("Juramento",47) && TieneCuadros("Esquiva",25) && TieneCuadros("Dash",22)
                && TieneCuadros("Danio",13) && TieneCuadros("Caida",29)
                && TieneCuadros("EntradaGuardia",15) && TieneCuadros("SalidaGuardia",14);
        if (unidad.GetComponent<IAGarraIgnea>())
            return TieneCuadros("Idle",144) && TieneCuadros("Turno",144) && TieneCuadros("Enlace",12)
                && TieneCuadros("Garra",47) && TieneCuadros("Aullido",78) && TieneCuadros("Duelo",52)
                && TieneCuadros("Dash",14) && TieneCuadros("Danio",22) && TieneCuadros("Esquiva",27)
                && TieneCuadros("Caida",52);
        return clips["Idle"].Count == (unidad.GetComponent<GolpeFeerico>() != null ? 48 : 336);
    }

    bool TieneCuadros(string clip, int cantidad) =>
        clips.TryGetValue(clip, out var serie) && serie.Count == cantidad;

    internal void Liberar()
    {
        foreach(var lista in clips.Values) foreach(var q in lista)
            if(Application.isPlaying) Object.Destroy(q.sprite); else Object.DestroyImmediate(q.sprite);
        variantes.Clear();
        clips.Clear();
        if(atlasPropio!=null) { atlasPropio.usos--; atlasPropio=null; }
    }
    internal static SecuenciaNPC De(Unidad u)
    {
        if(!u || !u.TryGetComponent(out UnidadPoseController controlador) || !controlador.targetImage) return null;
        return controlador.targetImage.GetComponent<UnidadAnimacionIlustrada>()?.npc;
    }
    // DelayCombateAsync usa tiempo real sin pausa. La marca queda reservada
    // para el evento, incluso si cambia la velocidad durante el avance.
    int revision;
    // Desarmar la anticipación sin disparar el contacto.
    List<Cuadro> repliegueIgneo;
    int inicioRepliegue;
    void InterrumpirIgneo()
    {
        if (!esLoboIgneo || !pendienteImpacto || accion == null || actual == null) return;
        var serie = Serie(accion);
        int inicio = serie.IndexOf(actual);
        if (inicio < 0) { serie = clips["Enlace"]; inicio = serie.IndexOf(actual); }
        if (inicio <= 0) return;
        repliegueIgneo = serie;
        inicioRepliegue = inicio;
        fase = 0;
        guardiaDestino = false;
    }

    int entradaIgnea;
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
        if (!aplicar)
        {
            InterrumpirIgneo();
            if (repliegueIgneo == null) Reiniciar();
            else { pendienteImpacto = false; accion = null; reloj = 0; }
            return;
        }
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
        if (clip == "Caida") InterrumpirIgneo();
        else repliegueIgneo = null;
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
        if(esSilenciador) { enlaceSilenciador=null; aterrizajeDashSilenciador=-1f; }
        if (vagraniloMayor && (clip=="Mordida" || clip=="Chirrido"))
            mayorDesdeTurno=actual!=null && clips["Turno"].Contains(actual);
        if (esLoboIgneo)
        {
            // Si ya estaba en guardia, invertir unos cuadros del enlace dentro
            // de la preparación. La marca de impacto conserva su tiempo original.
            entradaIgnea = actual == null ? 0 : clips["Turno"].Contains(actual)
                ? clips["Enlace"].Count - 1 : Mathf.Max(0, clips["Enlace"].IndexOf(actual));
        }
        accion=clip;
        reloj=0;
        pre=contacto;
    }
    internal void BrotarRaizLamentos()
    {
        if(esRaizLamentos) Lanzar("Brote");
    }

    internal void Reiniciar(){repliegueIgneo=null;destinoDashSilenciador=null;aterrizajeDashSilenciador=-1f;pendienteImpacto=false;enlazando=recuperar=false;entradaAla=null;accion=null;reloj=0;poseDisolucion=null;guardiaConocida=false;enlaceSilenciador=null;}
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
        if(enlaceSilenciador!=null) relojSilenciador+=delta;
        if(furia && (revisarEstado-=delta)<=0) {
            revisarEstado=.25f;
            furia=unidad.TieneBuffNombre("<b>¡Enfurecido!</b>");
        }
        if(enDash) tiempoDash+=delta;
        if(aterrizajeDashSilenciador>=0f) aterrizajeDashSilenciador+=delta;
        if(esTreant)
            impulsoTreant=Mathf.MoveTowards(impulsoTreant,enDash ? 1f : 0f,delta/(enDash ? .12f : .18f));
        if(enlazando)
            posicionEnlace=Mathf.MoveTowards(posicionEnlace,vuelveATurno ? clips["Enlace"].Count-1 : 0,delta*48f);
        fase+=delta*UnidadAmbientMotionFx.ObtenerFactorRespiracion(unidad);
        if (pendienteImpacto)
            reloj=Mathf.Min(pre-.00001f,reloj+(deltaReal<0 ? delta : deltaReal));
        else reloj+=delta;
    }

    Casilla destinoDashSilenciador;
    Vector3 origenDashSilenciador, vectorDashSilenciador;
    float aterrizajeDashSilenciador = -1f;
    // V8b: impulso y recogida 0..13 durante movimiento; apoyo y guardia 14..21 al llegar.
    const int InicioApoyoDashSilenciador = 14;

    int cuadroMeleeSilenciador;

    // La ida termina en el apoyo y se asienta durante la pausa existente.
    // En la retirada se recoge primero la pierna adelantada y se recupera la guardia.
    internal void AvanzarDashMeleeSilenciador(float avance, bool vuelta)
    {
        aterrizajeDashSilenciador = -1f;
        cuadroMeleeSilenciador = AccessibilitySettings.ReduceCameraSway ? 8
            : Mathf.RoundToInt(vuelta ? (1f-avance)*(clips["Dash"].Count-1) : avance*InicioApoyoDashSilenciador);
    }

    internal void ApoyarDashMeleeSilenciador()
    {
        if (!Muriendo && !pendienteImpacto && accion != "Danio" && accion != "Esquiva" &&
            !AccessibilitySettings.ReduceCameraSway) aterrizajeDashSilenciador = 0f;
    }

    internal void IniciarDashCasillaSilenciador()
    {
        if (!esSilenciador || Muriendo || !unidad.CasillaDeseadaMov ||
            unidad.CasillaDeseadaMov == unidad.CasillaPosicion) return;
        destinoDashSilenciador = unidad.CasillaDeseadaMov;
        origenDashSilenciador = unidad.transform.position;
        vectorDashSilenciador = unidad.ObtenerPosicionVisual(destinoDashSilenciador) - origenDashSilenciador;
        aterrizajeDashSilenciador = -1f;
        enlaceSilenciador = null;
    }

    internal void TerminarDashCasillaSilenciador()
    {
        if (destinoDashSilenciador && unidad.CasillaPosicion == destinoDashSilenciador &&
            !Muriendo && !AccessibilitySettings.ReduceCameraSway)
            aterrizajeDashSilenciador = 0f;
        destinoDashSilenciador = null;
    }

    bool EvaluarDashCasillaSilenciador()
    {
        if (Muriendo || unidad.HP_actual<=0) return false;
        if (destinoDashSilenciador && unidad.CasillaDeseadaMov != destinoDashSilenciador)
            destinoDashSilenciador = null;
        if (!destinoDashSilenciador && aterrizajeDashSilenciador < 0f) return false;
        if (accion=="Danio" || pendienteImpacto || desplazamientoMelee) return false;
        var pasos = Serie("Dash");
        int apoyo = Mathf.Min(InicioApoyoDashSilenciador, pasos.Count-1);
        int indice;
        if (destinoDashSilenciador)
        {
            float avance = Vector3.Dot(unidad.transform.position-origenDashSilenciador,vectorDashSilenciador)
                / Mathf.Max(.000001f,vectorDashSilenciador.sqrMagnitude);
            indice = AccessibilitySettings.ReduceCameraSway ? Mathf.Min(8, apoyo)
                : Mathf.Min(apoyo-1, (int)(Mathf.Clamp01(avance)*apoyo));
            if (accion=="Esquiva") { accion=null; pendienteImpacto=false; }
        }
        else
        {
            indice = apoyo + (int)(aterrizajeDashSilenciador*48);
            if (indice>=pasos.Count || AccessibilitySettings.ReduceCameraSway)
            {
                aterrizajeDashSilenciador=-1f;
                return false;
            }
        }
        enlaceSilenciador=null;
        enDash=true;
        actual=pasos[Mathf.Clamp(indice,0,pasos.Count-1)];
        return true;
    }

    internal Sprite Evaluar(Pose pose,Sprite origen)
    {
        if(esSilenciador && EvaluarDashCasillaSilenciador()) return actual.sprite;
        // Las IA pueden desplazarse sin tener un sprite poseMover asignado.
        // Durante el trayecto manda el movimiento real, incluso con una pose preparada.
        // El avance melee y el regreso son visuales y no cambian de casilla.
        if((unidad.movimientoEnCurso || desplazamientoMelee) && unidad.HP_actual>0 && !Muriendo &&
           !(esSilenciador && accion=="Juramento") &&
           accion!="Explosion" && accion!="Danio" && accion!="Esquiva")
        {
            if(esSilenciador) enlaceSilenciador=null;
            if(!enDash) tiempoDash=0;
            enDash=true;
            var pasos=Serie("Dash");
            int indice = esSilenciador ? Mathf.Min(pasos.Count - 1, (int)(tiempoDash * 48))
                : (int)(tiempoDash * 48 % pasos.Count);
            if (esSilenciador && desplazamientoMelee) indice = cuadroMeleeSilenciador;
            actual=pasos[indice];
            return actual.sprite;
        }
        enDash=false;
        if (repliegueIgneo != null)
        {
            float duracion = Mathf.Clamp(inicioRepliegue * .012f, .06f, .19f);
            if (reloj < duracion)
            {
                int i = Mathf.RoundToInt(inicioRepliegue * (1 - reloj / duracion));
                actual = repliegueIgneo[i];
                return actual.sprite;
            }
            repliegueIgneo = null;
            fase = 0;
            if (Muriendo) reloj -= duracion;
        }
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
            // La voz sale antes de la tirada. Sostener la extensión durante el viaje
            // de la onda y reservar el cuadro de contacto para la resolución real.
            if (EsVagranilo && accion=="Chirrido" && pendienteImpacto)
            {
                float progreso=reloj/pre;
                frame=progreso<VagraniloVfx.Salida
                    ? (golpe-3)*progreso/VagraniloVfx.Salida
                    : Mathf.Lerp(golpe-3,golpe-.001f,Mathf.InverseLerp(VagraniloVfx.Salida,1f,progreso));
            }
            if (esLoboIgneo && pendienteImpacto && entradaIgnea > 0 && pre > 0)
            {
                float entrada = Mathf.Min(pre * .25f, .115f) * entradaIgnea / (clips["Enlace"].Count - 1);
                if (reloj < entrada)
                {
                    actual = clips["Enlace"][Mathf.RoundToInt(entradaIgnea * (1f - reloj / entrada))];
                    return actual.sprite;
                }
                frame = (reloj - entrada) * golpe / (pre - entrada);
            }
            if(frame<serie.Count || Muriendo || accion=="Explosion")
            {
                indicePose=Mathf.Min((int)frame,serie.Count-1);
                if (vagraniloMayor && (accion=="Mordida" || accion=="Chirrido"))
                {
                    bool activo=pc.EsObjetivoHostil || (pc.poseTurnoActivo && origen==pc.poseTurnoActivo) ||
                        (BattleManager.Instance && BattleManager.Instance.unidadActiva==unidad);
                    enlaceMayor=mayorDesdeTurno ? 1f-RampaGesto(0,8,indicePose) : 0f;
                    if (activo) enlaceMayor+=RampaGesto(serie.Count-10,serie.Count-1,indicePose);
                }
                actual=entradaAla!=null && indicePose<entradaAla.Count ? entradaAla[indicePose] : serie[indicePose];
                return actual.sprite;
            }
            if(accion=="Furia" || accion=="Absorber" || accion=="Mordisco") fase=0;
            if(accion=="Duelo") fase=esLoboIgneo ? 0f : variantes["Duelo"].Count/48f;
            if(clips.ContainsKey("Enlace") && (esLoboIgneo || esLancero || (accion!="Danio" && accion!="Esquiva")) && accion!="Dash")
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
            // Los cuatro gestos del Silenciador terminan en guardia, incluso
            // si perdió el turno o dejó de ser objetivo durante la acción.
            if (esSilenciador) guardiaConocida = guardiaDestino = true;
            entradaAla=null;
            accion=null;
        }
        var ciclo=Serie(martilloListo && clips.ContainsKey("Preparado") ? "Preparado" : clips.ContainsKey("Acecho") && unidad.ObtenerEstaEscondido()>0 ? "Acecho" : furia ? "Enfurecido" : (pc.EsObjetivoHostil || !esSilenciador && pc.poseTurnoActivo!=null && origen==pc.poseTurnoActivo || BattleManager.Instance!=null && BattleManager.Instance.unidadActiva==unidad) ? "Turno" : "Idle");
        // Los ataques reconstruidos terminan en Idle 0. Si conserva el turno,
        // recuperar la guardia y permitir que el enlace se invierta al perderlo.
        if(esLoboIgneo && !recuperar)
        {
            bool alerta = ciclo == clips["Turno"];
            if(alerta != guardiaDestino)
            {
                guardiaDestino = vuelveATurno = alerta;
                enlazando = recuperar = true;
                posicionEnlace = alerta ? 0 : clips["Enlace"].Count - 1;
            }
        }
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
            if(esLoboIgneo) { guardiaDestino=activo; recuperar=false; }
            else if(!activo) recuperar=false;
        }
        if(esSilenciador && EvaluarEnlaceSilenciador(ciclo)) return actual.sprite;
        actual=ciclo[(int)(fase*48%ciclo.Count)];
        return actual.sprite;
    }

    // Entrada/salida de guardia del Silenciador: un solo enlace por cambio;
    // queda debajo de ataque, hechizo, dash, daño, esquiva y caída.
    bool EvaluarEnlaceSilenciador(List<Cuadro> ciclo)
    {
        if(!clips.ContainsKey("EntradaGuardia") || !clips.ContainsKey("SalidaGuardia")) return false;
        bool quiereGuardia=ciclo==clips["Turno"];
        if(!guardiaConocida)
        {
            guardiaConocida=true;
            guardiaDestino=quiereGuardia;
            return false;
        }
        if(guardiaDestino!=quiereGuardia)
        {
            float retroceso=0f;
            if(enlaceSilenciador!=null)
                retroceso=1f-Mathf.Clamp01(relojSilenciador*48f/clips[enlaceSilenciador].Count);
            guardiaDestino=quiereGuardia;
            enlaceSilenciador=quiereGuardia ? "EntradaGuardia" : "SalidaGuardia";
            relojSilenciador=retroceso*clips[enlaceSilenciador].Count/48f;
        }
        if(enlaceSilenciador==null) return false;
        if(AccessibilitySettings.ReduceShake || AccessibilitySettings.ReduceCameraSway)
        {
            enlaceSilenciador=null;
            fase=0;
            return false;
        }
        var puente=clips[enlaceSilenciador];
        int indice=(int)(relojSilenciador*48f);
        if(indice>=puente.Count)
        {
            enlaceSilenciador=null;
            fase=0;
            return false;
        }
        actual=puente[indice];
        return actual!=null && actual.sprite;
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
    bool vagraniloMenor, vagraniloMayor;
    bool EsVagranilo => vagraniloMenor || vagraniloMayor;
    float retrasoVagranilo, remateVagranilo;
    int revisionMordida;
    bool mayorDesdeTurno;
    float enlaceMayor;
    float escalaDibujo=1f;
    float escalaImagenReposo;
    void ConfigurarTalla(string id)
    {
        // Tallas revisadas el 2026-12-13 contra los personajes jugables (humano ≈ 85).
        // La escala de raíz es la del prefab medido en el editor. El tablero
        // sigue aplicando su multiplicador y la perspectiva a la unidad completa.
        float porcentaje, raiz;
        int vuelo;
        proporcionX=id=="Miliciano2" ? .82f : 1f;
        escalaDibujo=id=="RufianConBallesta" || id=="RufianConMazo" ? .89f : 1f;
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
            case "DevoradorCorrompido": porcentaje=84f*.93f; raiz=0.5f; vuelo=0; break;
            case "GuerreroCorrompido": porcentaje=87.12f; raiz=0.5f; vuelo=0; break;
            case "PustulaCorrompida": porcentaje=56; raiz=0.5f; vuelo=0; break;
            case "Vagranilo": vagraniloMenor=true; porcentaje=42; raiz=0.5f; vuelo=38; break;
            case "VagraniloMayor": vagraniloMayor=true; porcentaje=86; raiz=0.5f; vuelo=0; break;
            case "AlabarderoVengador": porcentaje=88; raiz=0.48664f; vuelo=0; break;
            case "ArqueroVengador": porcentaje=86; raiz=0.48664f; vuelo=0; break;
            case "PredicadorKadryn": porcentaje=100; raiz=0.48664f; vuelo=0; break;
            case "FanaticoKadryn": porcentaje=84f; raiz=0.48664f; vuelo=0; break;
            case "SilenciadorKadryn": esSilenciador=true; porcentaje=84f; raiz=0.48664f; vuelo=0; break;
            case "SoldadoVengador": porcentaje=82.65f; raiz=0.48664f; vuelo=0; break;
            case "ArbolLamentos": porcentaje=150; raiz=0.35f; vuelo=0; break;
            case RaizLamentosVisual.IdAtlas: esRaizLamentos=true; porcentaje=55; raiz=0.5f; vuelo=0; break;
            case "RaizMaldita": porcentaje=55; raiz=0.5f; vuelo=0; break;
            case "ArbolMaldito": porcentaje=94.76f; raiz=0.5f; vuelo=0; break;
            case "BrujaQuemada": porcentaje=95; raiz=0.5f; vuelo=0; break;
            case "DriadaQuemada": porcentaje=89; raiz=0.5f; vuelo=0; break;
            case "EspectroBosque": porcentaje=94; raiz=0.5f; vuelo=8; esEspectroBosque=true; escalaDibujo=.94f; break;
            case "FuegoFatuo": porcentaje=40; raiz=0.5f; vuelo=17; break;
            case "HadaCeniza": porcentaje=87f * .4f; raiz=0.5f; vuelo=25; break;
            case "LoboIgneo": esLoboIgneo=true; porcentaje=55; raiz=0.5f; vuelo=0; break;
            case "LoboAlfaEspectral": porcentaje=62; raiz=0.5f; vuelo=0; break;
            case "LoboEspectral": porcentaje=50; raiz=0.5f; vuelo=0; break;
            case "OsoEspectral": porcentaje=82f*.88f; raiz=0.48664f; vuelo=0; break;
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
        if (EsVagranilo) retrasoVagranilo=referenciaLocal*(vagraniloMayor ? .115f : .085f);

        // La barra y sus estados se desplazan juntos. Usar el máximo de
        // los dos ciclos de reposo evita que la barra siga la respiración.
        var panel=unidad.GetComponentInChildren<UnidadCanvas>(true);
        var barra=panel ? panel.barraVida : null;
        if(!barra) return;
        float alto=0;
        foreach(var nombre in new[]{"Idle","Turno"})
            foreach(var c in clips[nombre]) alto=Mathf.Max(alto,c.offset.y+c.tam.y-reposo.offset.y);
        float y=margenVuelo+alto*escalaLocal*(esRaizLamentos ? AltoRaizLamentos : 1f)+referenciaLocal*(id=="Miliciano2" ? .145f : id=="HadaCeniza" ? .105f : .075f);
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
        float vuelo=margenVuelo*unidad.AlturaVueloVisual;
        if (vagraniloMenor && Muriendo && actual!=null)
        {
            // La caída termina 45 px por debajo del apoyo del aleteo.
            float caida=RampaGesto(3,clips["Caida"].Count-5,indicePose);
            vuelo=Mathf.Lerp(vuelo,(clips["Idle"][0].offset.y-actual.offset.y)*Escala(rect),caida);
        }
        return baseY+vuelo-clips["Idle"][0].offset.y*Escala(rect);
    }

    // Coordenadas del atlas A. El apoyo, la sombra de suelo y la raíz del tablero
    // no siguen el impulso de las alas ni la flexión de cuello del Mayor.
    internal void ApuntarMordidaVagranilo(Component blanco)
    {
        if (!EsVagranilo || !blanco || accion!="Mordida" || !pendienteImpacto) return;
        var rt=pc.targetImage.rectTransform;
        float horizontal=CorreccionX(rt);
        float distancia=(rt.rect.center.x-rt.InverseTransformPoint(blanco.transform.position).x)/horizontal;
        float s=Escala(rt.rect);
        // Descontar el alcance que ya aporta la pose. Parar en el borde del
        // cuerpo del blanco sin cruzarlo cuando ambos están en diagonal.
        float alcance=(vagraniloMenor ? 189f : 112f)*s;
        float margen=rt.InverseTransformVector(Vector3.right*.11f).magnitude/horizontal;
        remateVagranilo=Mathf.Clamp((distancia+retrasoVagranilo-alcance-margen)/s,
            vagraniloMenor ? -75f : -24f, vagraniloMenor ? 158f : 45f);
        revisionMordida=revision;
    }

    Vector2 GestoVagranilo(Vector2 p)
    {
        var serie=clips[accion];
        int marca=serie[0].contacto;
        float t=indicePose/(float)marca;
        float salida=1f-RampaGesto(marca+2,serie.Count-1,indicePose);
        float tomaAire=RampaGesto(0f,.52f,t)*(1f-RampaGesto(.55f,.92f,t));
        float ataque=RampaGesto(.61f,1f,t)*salida;
        float cuello=RampaGesto(105f,172f,p.y)*RampaGesto(32f,-36f,p.x);
        bool muerde=accion=="Mordida";
        float remate=muerde && revisionMordida==revision ? remateVagranilo*ataque : 0f;
        if (vagraniloMenor)
        {
            p.x-=remate;
            // En picado recoge las alas. Al chillar gana altura, abre el pecho
            // y se mantiene arriba. Un derribo anula la componente de vuelo.
            float ala=RampaGesto(52f,125f,Mathf.Abs(p.x));
            p.x+=16f*tomaAire-(muerde ? 82f : 18f)*ataque-12f*cuello*ataque;
            p.y+=unidad.AlturaVueloVisual*((muerde ? 22f : 32f)*tomaAire+
                (muerde ? -42f+ala*15f : 18f+cuello*8f)*ataque);
        }
        else
        {
            float torso=RampaGesto(26f,154f,p.y);
            p.x+=torso*(10f*tomaAire-(muerde ? 21f : 6f)*ataque);
            p.x-=cuello*(muerde ? 15f : 7f)*ataque;
            p.x-=torso*remate;
            p.y+=torso*((muerde ? -8f : 7f)*tomaAire+(muerde ? -9f : 5f)*ataque);
            p.y+=cuello*(muerde ? -7f : 9f)*ataque;
            // Los dos clips empiezan y acaban en Idle. Mantener la guardia
            // de Turno en los extremos, con la membrana abierta y los pies fijos.
            if (enlaceMayor>0)
            {
                float apoyo=RampaGesto(40,84,p.y)*enlaceMayor;
                float ala=RampaGesto(24,70,p.x);
                float borde=RampaGesto(75,164,p.y);
                float mano=RampaGesto(-26,-60,p.x)*(1f-borde);
                float codo=RampaGesto(0,37,p.x)*(1f-RampaGesto(46,73,p.x))*
                    RampaGesto(90,145,p.y)*(1f-RampaGesto(155,195,p.y));
                float garra=RampaGesto(-12,17,p.x)*(1f-RampaGesto(31,56,p.x))*
                    (1f-RampaGesto(124,153,p.y));
                p.x+=apoyo*(-14f-9f*mano+11f*codo+10f*garra+ala*(5f+15f*borde));
                p.y+=apoyo*(-5f+ala*(11f+16f*borde)+10f*codo+10f*garra);
            }
        }
        return p;
    }

    internal Vector3 BocaIgnea()
    {
        // Belfo en la descarga, al bajar el cuello y al recuperar la postura.
        // Seguir el cuadro mostrado también al cambiar la velocidad de combate.
        var rt = pc.targetImage.rectTransform;
        float s = Escala(rt.rect);
        float cuadro = accion == "Aullido" ? indicePose : 77;
        float baja = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(53, 68, cuadro));
        float recoge = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(67, 77, cuadro));
        float x = -135f + 10f * baja + 5f * recoge;
        float y = 79f - 20f * baja + 3f * recoge;
        return rt.TransformPoint(new Vector3(rt.rect.center.x + x * s * CorreccionX(rt),
            Apoyo(rt.rect) + y * s, 0f));
    }

    internal Vector3 BocaVagranilo()
    {
        if (!EsVagranilo || actual==null || enDash || (accion!="Chirrido" && accion!="Mordida"))
            return PuntoAtlas(.75f);
        // Anclas de mandíbula en reposo, inhalación y extensión, relativas al pivote.
        float t=indicePose/(float)clips[accion][0].contacto;
        Vector2 inicio=vagraniloMenor ? new Vector2(-27,190) : new Vector2(-40,186);
        Vector2 aire=vagraniloMenor ? new Vector2(-7,200) : new Vector2(-26,199);
        Vector2 fin=accion=="Chirrido" ? (vagraniloMenor ? new Vector2(-56,191) : new Vector2(-67,174))
            : (vagraniloMenor ? new Vector2(-95,171) : new Vector2(-76,166));
        var boca=Vector2.Lerp(inicio,aire,RampaGesto(0,.66f,t));
        boca=Vector2.Lerp(boca,fin,RampaGesto(accion=="Chirrido" ? .91f : .56f,1,t));
        boca=GestoVagranilo(Vector2.Lerp(boca,inicio,RampaGesto(1f,1f+20f/clips[accion][0].contacto,t)));
        var rt=pc.targetImage.rectTransform;
        float s=Escala(rt.rect);
        return rt.TransformPoint(new Vector3(rt.rect.center.x+(retrasoVagranilo+boca.x*s)*CorreccionX(rt),
            Apoyo(rt.rect)+boca.y*s,0));
    }

    // Usar el apoyo y la altura del dibujo en lugar del alto fijo de una casilla.
    // En tierra el gesto de ataque no debe desplazar el pecho hasta el extremo del equipo.
    internal Vector3 PuntaBastonBruja()
    {
        if (actual == null) return VfxKit.PuntoSalida(unidad);
        // Extremo del gancho en el recorte del atlas. Al inclinar el bastón
        // aumenta la distancia vertical entre la punta y el borde superior.
        var rt = pc.targetImage.rectTransform;
        Rect r = rt.rect;
        float s = Escala(r);
        float inclinacion = Mathf.InverseLerp(233f, 298f, actual.tam.x);
        float x = (actual.offset.x + 7f) * CorreccionX(rt) * proporcionX;
        float y = actual.offset.y + actual.tam.y - Mathf.Lerp(24f, 33f, inclinacion);
        return rt.TransformPoint(new Vector3(r.center.x + x * s, Apoyo(r) + y * s, 0f));
    }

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
        if (unidad && unidad.bGrande && unidad.TryGetComponent(out LamentosAspecto2D arbol) && arbol.Visible)
            return arbol.PuntoVisual(fraccion);
        return PuntoAtlas(fraccion);
    }

    internal Vector3 PuntoAtlas(float fraccion)
    {
        var rt=pc.targetImage.rectTransform;
        Rect r=rt.rect;
        var modelo=clips["Idle"][0];
        if((unidad.unidadVoladora || margenVuelo>0) && actual!=null) modelo=actual;
        float s=Escala(r);
        float alto=modelo.offset.y+modelo.tam.y*fraccion;
        if(esRaizLamentos)
        {
            float pies=clips["Idle"][0].offset.y;
            alto=pies+(alto-pies)*AltoRaizLamentos;
        }
        float y=Apoyo(r)+alto*s;
        return rt.TransformPoint(new Vector3(r.center.x+retrasoVagranilo*CorreccionX(rt),y,0));
    }

    // Los clips de Danio y Esquiva casi no se mueven: se suma un retroceso corto
    // hacia atrás (+x en el dibujo) con los pies fijos. Inmóviles, a menos de la mitad.
    Vector2 Retroceso(Vector2 p)
    {
        return AplicarRetroceso(p,accion,FactorRetroceso());
    }

    float FactorRetroceso()
    {
        if(esLoboIgneo || esRaizLamentos || (accion!="Danio" && accion!="Esquiva") || enDash) return -1f;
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
        float escalaBase=Escala(rect);
        float s=escalaBase*escalaDibujo;
        // Mantener inmovil el apoyo del primer reposo. Solo escala la malla visible.
        float compensacionPies=clips["Idle"][0].offset.y*(escalaBase-s);
        Vector2 basePies=new Vector2(rect.center.x,Apoyo(rect)+compensacionPies);
        float horizontal=CorreccionX(pc.targetImage.rectTransform)*proporcionX;
        basePies.x+=retrasoVagranilo*horizontal;
        UIVertex v=default;
        var uv=UnityEngine.Sprites.DataUtility.GetOuterUV(actual.sprite);
        if(esEspectroBosque && (accion=="Caida" || MallaEspectralViva))
        {
            MallaPlanosEspectro(vh,uv,basePies,s,horizontal,desplazamiento);
            return;
        }
        bool salidaLancero=esLancero && (accion=="Estocada" || accion=="Arrojar" || accion=="Trampas" || accion=="Danio" || accion=="Esquiva")
            && indicePose>=clips[accion].Count-6;
        if(!enDash && accion!=null && (salidaLancero || variantes.ContainsKey(accion) ||
            (EsVagranilo && (accion=="Mordida" || accion=="Chirrido"))))
        {
            MallaGesto(vh,uv,basePies,s,horizontal,desplazamiento);
            return;
        }
        for(int i=0;i<vh.currentVertCount;i++)
        {
            vh.PopulateUIVertex(ref v,i);
            Vector2 xy=new Vector2(Mathf.InverseLerp(uv.x,uv.z,v.uv0.x),Mathf.InverseLerp(uv.y,uv.w,v.uv0.y));
            var punto=Retroceso(actual.offset+Vector2.Scale(actual.tam,xy))*s;
            if(esRaizLamentos)
            {
                float pies=clips["Idle"][0].offset.y*s;
                punto.y=pies+(punto.y-pies)*AltoRaizLamentos;
                if(vh.currentVertCount<=6 || i>=vh.currentVertCount-6)
                {
                    var color=v.color;
                    v.color=new Color32((byte)(color.r*TinteRaizLamentos.r/255),
                        (byte)(color.g*TinteRaizLamentos.g/255),(byte)(color.b*TinteRaizLamentos.b/255),color.a);
                }
            }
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
        if(brazoLejano!=null && brazoLejano.TryGetValue(actual,out var brazo))
        {
            // Misma tinta, transparencia y desplazamiento de sombra en ambos planos.
            verticesCuerpo.Clear();
            vh.GetUIVertexStream(verticesCuerpo);
            vh.Clear();
            for(int i=0;i<verticesCuerpo.Count;i++)
            {
                v=verticesCuerpo[i];
                var xy=new Vector2(Mathf.InverseLerp(uv.x,uv.z,v.uv0.x),Mathf.InverseLerp(uv.y,uv.w,v.uv0.y));
                var origen=Retroceso(actual.offset+Vector2.Scale(actual.tam,xy));
                var destino=Retroceso(brazo.offset+Vector2.Scale(brazo.tam,xy));
                var delta=(destino-origen)*s;
                v.position+=new Vector3(delta.x*horizontal,delta.y,0);
                if(brazo.girado) xy=new Vector2(1f-xy.y,xy.x);
                v.uv0=brazo.uv.position+Vector2.Scale(brazo.uv.size,xy);
                vh.AddVert(v);
                if(i%3==2) vh.AddTriangle(i-2,i-1,i);
            }
            int inicio=vh.currentVertCount;
            for(int i=0;i<verticesCuerpo.Count;i++)
            {
                vh.AddVert(verticesCuerpo[i]);
                if(i%3==2) vh.AddTriangle(inicio+i-2,inicio+i-1,inicio+i);
            }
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
