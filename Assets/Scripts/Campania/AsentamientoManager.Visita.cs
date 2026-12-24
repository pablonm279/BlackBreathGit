using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using R = UnityEngine.Random;

[Serializable]
public sealed class VisitaVilla
{
    public int destino, a, b, rondas, fase, orador, objecion, variante, discursos;
    public int objetivo, dado, civiles, resultado, bendicion, salud;
    public int obrasPosadaCompletadas, obrasPosadaPendientes;
    public bool charla, conocido, minimizada, prestezaRedujoAletargados;
    public int[] versiones = new int[7];
    public Viajero[] mesa = new Viajero[2];

    [Serializable]
    public sealed class Viajero
    {
        public int clase, nivel, puntos;
        public bool pago, apelo, unido, compromisoPorReclutamiento;
        public CharacterSaveData datos;
        [NonSerialized] public Personaje personaje;
    }
}

public partial class CampaignManager
{
    internal int victoriasRegion, derrotasRegion;
    internal CharacterSaveData GuardarViajero(Personaje p) =>
        ConstruirCharacterSaveData(p, ItemSaveCatalog.GetRuntimeItemDatabase(this));
    internal Personaje CargarViajero(CharacterSaveData p) =>
        CrearPersonajeDesdeSave(p, ItemSaveCatalog.GetRuntimeItemDatabase(this), SaveFileData.CurrentVersion);
}

public partial class AsentamientoManager
{
    VisitaVilla visita;
    bool bloqueado;
    string aviso = "";
    CampaignManager C => CampaignManager.Instance;
    List<Personaje> Grupo => C.scMenuPersonajes.listaPersonajes
        .Where(p => p && !p.Camp_Muerto && p.IDClase >= 1 && p.IDClase <= 7).ToList();
    int SaludGrupo() => Mathf.RoundToInt(Grupo.Sum(p => p.fVidaActual));
    int Oro => C.GetOroActuales();
    int Mat => C.GetMaterialesActuales();
    int Libres => C.ObtenerCapacidadMaximaPersonajes() - C.CuantosPersonajesActivos();
    int PrecioRonda => ObtenerCostoServicio(CostoTavernaBase);

    internal VisitaVilla GuardarVisita()
    {
        if (visita == null || asentamientoArrasadoPorAliento) return null;
        visita.destino = (int)destino;
        foreach (var v in visita.mesa)
            if (v.personaje && (v.datos == null || v.datos.idClase == 0)) v.datos = C.GuardarViajero(v.personaje);
        return visita;
    }

    void GuardarDecision()
    {
        if (PuedeGuardarVisita) C.TryAutosaveCampania("asentamiento",out _);
    }

    void LiberarVisita()
    {
        if (visita != null && C)
            foreach (var v in visita.mesa)
                if (v != null && !v.unido && v.personaje) C.DescartarPersonajeCandidato(v.personaje);
        anteriores[0]=anteriores[1]=0;
        brilloHasta=0;
        visita = null;
        bloqueado = false;
        aviso = "";
    }

    void NuevaVisita(VisitaVilla previa)
    {
        if (asentamientoArrasadoPorAliento) return;
        visita = previa ?? new VisitaVilla();
        if (previa != null)
        {
            destino = (AccionAsentamiento)Mathf.Clamp(visita.destino, 1, 4);
            foreach (var v in visita.mesa)
            {
                if (v.unido) v.personaje = Grupo.Find(p => p.IDClase == v.clase && p.sNombre == v.datos?.nombre);
                else if (visita.rondas>0 && v.datos != null && v.datos.idClase>0) v.personaje = C.CargarViajero(v.datos);
            }
            return;
        }
        visita.a = R.Range(0,8);
        visita.b = (visita.a + R.Range(1,8)) % 8;
        for (int i=0;i<7;i++) visita.versiones[i] = R.Range(0,VariantesDiscursoPorClase);
        var todas = Enumerable.Range(1,7).ToList();
        var faltan = todas.Where(id => !Grupo.Any(p => p.IDClase == id)).ToList();
        int primera = faltan.Count > 0 ? faltan[R.Range(0,faltan.Count)] : R.Range(1,8);
        todas.Remove(primera);
        for (int i=0;i<2;i++)
        {
            int n = R.Range(0,100), nivel = n < 15 ? 3 : n < 45 ? 2 : 1;
            visita.mesa[i] = new VisitaVilla.Viajero {
                clase = i==0 ? primera : todas[R.Range(0,todas.Count)],
                nivel = nivel, puntos = R.Range(30,61) - 10*nivel };
        }
    }

    void Descubrir()
    {
        if (visita.conocido) return;
        visita.conocido = true;
        aviso = T(destino == AccionAsentamiento.Posada ? "innReveal" :
            destino == AccionAsentamiento.Taverna ? "barReveal" : "crowdReveal") + " · " + Rasgo(visita.b);
        brilloHasta = Time.unscaledTime + 2;
        Sonar("Roce");
    }

    bool Afin(int clase) => clase switch {
        1 => C.derrotasRegion == 0,
        2 => C.GetSuministrosActuales() >= 2 * (int)C.ObtenerConsumoDiarioSuministros(),
        3 => C.GetCivilesActual() > 100,
        4 => Oro > 200,
        5 => C.GetDistanciaAlientoACaravana() < 24,
        6 => C.GetEsperanzaActual() > 70,
        _ => C.GetDistanciaAlientoACaravana() > 24
    };
    // Solo los cambios permanentes van a puntos. La afinidad se recalcula también al volver del puesto.
    int Aceptacion(VisitaVilla.Viajero v) => v.unido ? 100 : Mathf.Clamp(v.puntos + (Afin(v.clase)?20:0),0,100);
    string BloqueoRonda() => visita.mesa.All(v=>v.unido) ? T("full") :
        accionesRestantes==0 && visita.rondas%2==0 ? T("none") : Oro<PrecioRonda ? T("poor") : "";

    void EjecutarResultadoTaverna()
    {
        C.CambiarOroActual(-PrecioRonda);
        visita.rondas++;
        visita.charla = false;
        foreach (var v in visita.mesa)
            if (!v.unido && !v.personaje) v.personaje = C.CrearPersonajeCandidato(v.clase,v.nivel);
        Descubrir();
        var afectados = new List<string>();
        int dificultad = 10 + 2*(visita.rondas-1);
        var equipo = C.scMenuPersonajes.scEquipo;
        foreach (var p in Grupo)
        {
            if (p.IDClase == 3 || p.EstaMoribundo) continue;
            p.AplicarMoralAltaHoras(12+(p.TieneMoralAlta()?p.ObtenerHorasRestantesMoral():0), DiarioPersonal.Taberna);
            if (equipo) equipo.ActualizarEquipo(p);
            int dado = R.Range(1,21);
            float fortaleza = p.iTSFortaleza + (equipo ? equipo.BuffTOTALEQUIPOTSFortaleza : 0);
            bool falla = dado + fortaleza < dificultad;
            if (falla)
            {
                p.horasResaca = 24;
                afectados.Add(p.sNombre);
            }
            // Flotante: solo quien queda con Resaca (la bitácora conserva la tirada).
            C.EscribirLog(p.sNombre+" · "+T("fort")+" "+dado+" + "+fortaleza+" / "+dificultad+" · "+T(falla?"hang":"win"),
                textoFlotante: falla ? "-"+p.sNombre+" · "+T("hang")+" 24 h" : "");
        }
        if (afectados.Count>0) aviso += "   "+T("hang")+" · "+string.Join(", ", afectados);
        C.EscribirLog(T("bar")+" · "+T("round")+" "+visita.rondas+" · -"+PrecioRonda+" "+T("gold")+" · "+T("morale12"));
    }

    void Contacto(VisitaVilla.Viajero v, int tipo)
    {
        if (v.unido || !v.personaje || visita.rondas==0) return;
        if (tipo==0)
        {
            if (Aceptacion(v)<100 || Libres<=0 || !C.IncorporarPersonajeCandidato(v.personaje)) return;
            v.unido = true;
            v.compromisoPorReclutamiento = true;
            aviso = v.personaje.sNombre+" · "+T("joined");
        }
        else if (Aceptacion(v)>=100) return;
        else if (tipo==1 && !visita.charla)
        {
            visita.charla = true;
            v.puntos += 20;
            aviso = v.personaje.sNombre+" · "+T("chatOk");
        }
        else if (tipo==2 && !v.pago && v.clase!=3 && Oro>=30)
        {
            int n = v.clase==4 ? 30 : 20;
            v.pago = true;
            C.CambiarOroActual(-30);
            v.puntos += n;
            aviso = v.personaje.sNombre+" · "+T("bribeOk")+" +"+n;
        }
        else if (tipo==3 && !v.apelo)
        {
            int chance = Apelar(v.clase), premio = v.clase==3 ? 20 : 30;
            Dialogo(T("appeal"),T("plea")+"\n"+chance+" %  +"+premio+"    ·    "+(100-chance)+" %  −10",T("ask"),()=>{
                v.apelo=true;
                StartCoroutine(Tirada(chance,R.Range(1,101),d=>{
                    bool gana = d<=chance;
                    v.puntos = Mathf.Max(0,v.puntos+(gana?premio:-10));
                    aviso = v.personaje.sNombre+" · "+T("score")+" "+(gana?"+"+premio:"−10");
                    ActualizarInterfaz();
                    GuardarDecision();
                    DialogoRespuestaTaverna(v.personaje,T(gana?"win":"fail")+" · "+d+" / "+chance,
                        T("reply"+(v.clase-1)+(gana?"0":"1")),T("score")+" "+(gana?"+"+premio:"−10"));
                }));
            });
            return;
        }
        ActualizarInterfaz();
        GuardarDecision();
    }
    int Apelar(int id) => id==3 ? 80 : id==4 ? 50 : 60;

    static readonly int[][] Pares = {new[]{4,0},new[]{3,4},new[]{2,6},new[]{1,7},new[]{1,0},new[]{6,5},new[]{7,5}};
    int[] Par => Pares[Orador.IDClase-1];
    Personaje Orador => Grupo[Mathf.Clamp(visita.orador,0,Grupo.Count-1)];
    int Moral => Orador.TieneMoralAlta()?10:Orador.TieneMoralBaja()?-10:0;
    int Bonus(bool ocultar) => 15*((Par.Contains(visita.a)?1:0)+((!ocultar||visita.conocido)&&Par.Contains(visita.b)?1:0));
    const int ProbabilidadBaseDiscurso = 25;
    const int VariantesDiscursoPorClase = 4, VariantesObjecionPorPaquete = 3;
    static int IndiceDiscursoPlaza(int clase, int variante) =>
        2*(clase-1)+(variante%2)+(variante>=2 ? 14 : 0); // Los IDs clásicos no se renumeran.
    string SufijoPaquetePlaza => visita.variante>=VariantesObjecionPorPaquete ? "_1" : "";
    void ElegirObjecionPlaza()
    {
        int anterior=visita.objecion;
        visita.objecion=R.Range(0,2)==0 ? visita.a : visita.b;
        // Si vuelve a hablar el mismo grupo, excluir solo su intervención inmediatamente anterior.
        int excluida=visita.discursos>0&&anterior==visita.objecion ? visita.variante : -1;
        int n=R.Range(0,2*VariantesObjecionPorPaquete-(excluida>=0 ? 1 : 0));
        visita.variante=excluida>=0&&n>=excluida ? n+1 : n;
    }
    int BonusConvincente => Orador.TieneRasgo(PersonajeTraitCatalog.TraitConvincente) ? 10 : 0;
    int Prob(bool ocultar) => ProbabilidadBaseDiscurso+5*(int)Orador.fNivelActual+Bonus(ocultar)+Moral+BonusConvincente-20*visita.discursos;
    int Limite(int n) => Mathf.Clamp(n,10,95);

    (int extra,string requisito,bool disponible,int gasto) Respuesta(int i)
    {
        int o=visita.objecion;
        bool milicia=C.ObtenerCantidadMilicianos()>=25;
        if (i==1)
        {
            if(o==1) return (Mathf.Min(15,(int)C.GetCivilesActual()/10),T("req8"),true,0);
            if(o==4) return !milicia && Mat<10 ? (0,T("empty"),true,0) : (15,T("req9"),Mat>=10,10);
            return (o==2||o==7?10:5,T("free"),true,0);
        }
        bool ok = o switch {
            0=>Grupo.Count>=4, 1=>C.scMenuSequito && C.scMenuSequito.TieneSequito(7),
            2=>Grupo.Any(p=>p.IDClase==3) || (C.scMenuSequito && C.scMenuSequito.TieneSequito(10)),
            3=>C.GetSuministrosActuales()>=30, 4=>milicia, 5=>Mat>=15,
            6=>C.GetEsperanzaActual()>60, _=>C.victoriasRegion>=3
        };
        return (o==1||o==3||o==5?25:20,T("req"+o),ok,o==3?30:o==5?15:0);
    }
    void Contestar(int i)
    {
        var r=Respuesta(i);
        if (!r.disponible || accionesRestantes<1 || visita.fase!=2) return;
        if (r.gasto>0)
        {
            if(visita.objecion==3) C.CambiarSuministrosActuales(-r.gasto);
            else C.CambiarMaterialesActuales(-r.gasto);
        }
        visita.objetivo=Limite(Prob(false)+r.extra);
        IntentarEjecutarAccion(AccionAsentamiento.PlazaPrincipal);
    }
    int Grado => visita.dado<=5 ? 0 : visita.dado<=visita.objetivo ? 1 : visita.dado>95 ? 3 : 2;
    int ResolverDiscurso()
    {
        int clase=Orador.IDClase-1;
        visita.versiones[clase]=(visita.versiones[clase]+1)%VariantesDiscursoPorClase;
        visita.discursos++;
        visita.fase=0;
        visita.dado=R.Range(1,101);
        return Grado switch {0=>R.Range(30,41),1=>R.Range(18,30),2=>R.Range(6,13),_=>R.Range(0,6)};
    }
}
