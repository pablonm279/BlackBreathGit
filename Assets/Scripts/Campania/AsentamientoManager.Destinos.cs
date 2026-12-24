using System;
using System.Linq;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using V=SequitoPanelVisual;
using A=TMPro.TextAlignmentOptions;

public partial class AsentamientoManager
{
    string Nivel(Personaje p)=>T("level")+" "+(int)p.fNivelActual;
    void Servicios(RectTransform r)
    {
        bool pos=destino==AccionAsentamiento.Posada;
        Caja(r,696,65,1,298,Borde);
        if(visita.resultado==2)
        {
            K(r,T("dice")+" "+visita.dado+" · "+T("target")+" "+visita.objetivo+" %",61,46,599);
            L(r,T("tier"+Grado),61,79,590,57,42,Grado<2?Verde:Rojo,true);
            L(r,T("out"+Grado+SufijoPaquetePlaza),61,143,594,98,24,Marfil,true);
            int n=visita.civiles;
            string[] keys={"civiles","suministros","materiales"};
            for(int i=0;i<3;i++)
            {
                var caja=V.Rect(r,"Recompensa",61+i*194,256,186,76);
                Recurso(caja,keys[i],0,13,44);
                var texto=L(caja,"+0",50,0,136,37,32,Verde,true);
                L(caja,T(keys[i]),50,36,135,30,18,Claro);
                StartCoroutine(Aparecer(caja,.4f,.16f*i));
                StartCoroutine(Contar(texto,i==1?2*n:n,.16f*i));
            }
            L(r,string.Format(T("now"),(int)C.GetCivilesActual()),61,342,600,44,19,Claro);
            K(r,T("done"),746,97,389);
            L(r,accionesRestantes>0?string.Format(T("penalty"),20*visita.discursos):T("none"),746,139,389,99,25,Marfil,true);
            Boton(r,T("select"),746,263,389,62,()=>{visita.resultado=0;ActualizarInterfaz();},accionesRestantes>0,1,"BtnVisitarAsentamiento");
            return;
        }
        bool completo=visita.resultado==1;
        L(r,completo?T("rested"):Lugar,61,59,590,61,43,Marfil,true);
        L(r,T(completo?"slept":pos?"innLead":"marketLead"),61,124,591,75,25,Marfil,true);
        void Beneficio(string icon,string txt,int i)
        {
            Arte(r,icon,61,211+i*36,24,24,Verde);
            var texto = L(r,txt,96,205+i*36,578,36,20);
            EnlacesEstadoEvento.VincularFueraDeEvento(texto);
        }
        if(pos)
        {
            Beneficio("heart",completo?(visita.salud>0?string.Format(T("healed"),visita.salud)
                :Grupo.Any(p=>p.EstaMoribundo)?Loc("Los moribundos no recuperan vida al descansar.","The dying do not recover health by resting.","Os moribundos não recuperam vida ao descansar.","濒死者无法通过休息恢复生命值。"):T("healthy")):T("heal"),0);
            Beneficio("moon",T(completo?"reset":"fatigue"),1);
            var tipo = completo && visita.bendicion >= 0 && visita.bendicion < EstadosCaravanaPosada.Length
                ? EstadosCaravanaPosada[visita.bendicion] : TipoEstadoCaravana.Presteza;
            string estado = EnlacesEstadoEvento.TextoEstado(tipo);
            string premio = Loc("1 carga de ", "1 stack of ", "1 acúmulo de ", "1层") + estado;
            if (completo && visita.prestezaRedujoAletargados)
                premio = estado + Loc(" reduce ", " reduces ", " reduz ", "抵消") + EnlacesEstadoEvento.TextoEstado(TipoEstadoCaravana.Aletargados);
            Beneficio("star", premio, 2);
        }
        else
        {
            Beneficio("scale",T("goods"),0);Beneficio("hammer",T("gear"),1);
        }
        string notaServicio = T(completo ? "resume" : pos ? "pause" : "switch");
        if (pos && completo && (visita.obrasPosadaCompletadas > 0 || visita.obrasPosadaPendientes > 0))
            notaServicio += "\n" + string.Format(Loc(
                "Mejoras completadas: {0} · Pendientes: {1}",
                "Upgrades completed: {0} · Pending: {1}",
                "Melhorias concluídas: {0} · Pendentes: {1}",
                "已完成的升级：{0} · 待完成：{1}"),
                visita.obrasPosadaCompletadas, visita.obrasPosadaPendientes);
        else if (pos && !completo && C.CantidadEncargosPendientes > 0)
            notaServicio += "\n" + Loc("Las mejoras se cobran y terminan si alcanzan los materiales.",
                "Upgrades finish and cost materials if you have enough.",
                "As melhorias são concluídas e cobradas se houver materiais.",
                "材料充足时，将扣除材料并完成升级。");
        L(r,notaServicio,61,pos?324:293,598,50,19,Claro);
        int costo=pos?ObtenerCostoServicio(CostoPosadaBase):0;
        bool alcanza=Oro>=costo;
        K(r,T("confirm"),746,75,389);
        Arte(r,"time",746,126,24,24,OroUI);
        Recurso(r,"oro",743,181);
        L(r,T("duration"),783,111,170,54,22);
        L(r,T("cost"),783,171,170,54,22);
        L(r,pos?"8 h":"5 h",949,111,186,54,25,Marfil,true,A.MidlineRight);
        L(r,pos?Dinero(costo):T("noCost"),949,171,186,54,25,Marfil,true,A.MidlineRight);
        Caja(r,746,168,389,1,Borde);Caja(r,746,228,389,1,Borde);
        Arte(r,alcanza?"ok":"x",746,244,22,22,alcanza?Verde:Rojo);
        L(r,pos?(alcanza?T("enough"):string.Format(T("missing"),costo-Oro)):T("noGold"),777,233,360,44,19,alcanza?Verde:Rojo);
        Boton(r,accionesRestantes==0?T("none"):!alcanza?T("poor"):T(pos?"rest":"trade"),746,282,389,62,
            ()=>IntentarEjecutarAccion(destino),accionesRestantes>0&&alcanza,1,"BtnVisitarAsentamiento");
    }
    IEnumerator Contar(TMP_Text l,int n,float espera)
    {
        if(AccessibilitySettings.ReduceFlashes||AccessibilitySettings.ReduceCameraSway){
            if(l)l.text="+"+n;
            yield break;
        }
        yield return new WaitForSecondsRealtime(espera);
        for(float t=0;l&&t<.78f;t+=Time.unscaledDeltaTime)
        {
            l.text="+"+Mathf.RoundToInt(n*(1-Mathf.Pow(1-t/.78f,3)));
            yield return null;
        }
        if(l) l.text="+"+n;
    }
    string Taberna(RectTransform r)
    {
        for(int i=0;i<2;i++)Viajero(r,i);
        int n=visita.rondas;
        string bloqueo=BloqueoRonda();
        L(r,Lugar,852,25,291,53,36,Marfil,true);
        K(r,T("round")+" "+(n+1)+" · "+T(n%2==0?"new":"included"),852,80,291);
        L(r,T("intro"+Math.Min(2,n)),852,111,291,64,18,Claro);
        L(r,"2 h",852,174,81,36);
        L(r,Dinero(PrecioRonda),932,174,211,36,22,Oro>=PrecioRonda?OroUI:Rojo,true,A.MidlineRight);
        Boton(r,bloqueo==""?T("invite"):bloqueo,852,215,291,50,()=>IntentarEjecutarAccion(destino),bloqueo=="",1,"BtnVisitarAsentamiento");
        L(r,T("morale12"),852,271,291,47,17,Claro);
        var ayuda=Caja(r,852,319,291,36,Color.clear,true).rectTransform;
        L(ayuda,T("fort")+" "+(10+2*n)+" · "+T("hang")+" 24 h",0,0,291,36,17,OroUI);
        Ayuda(ayuda,T("hang"),T("risk"),424,342,410,205);
        if(Libres<=0&&C.mejoraCaravanaTiendas<5&&C.scMenuCaravana)
        {
            var menu=C.scMenuCaravana;
            menu.ActualizarMejoras();
            int id=MenuCaravana.ObraTiendas;
            int costo=menu.Costes[id];
            bool pendiente=C.ObraEnCurso(id); // mejora inmediata (pedido de Pablo 2026-12-20): una orden sin empezar no bloquea
            Boton(r,pendiente?T("freeTent"):T("upgrade")+" · "+costo+" "+T("mat"),852,362,291,42,()=>{
                Dialogo(T("noRoom"),string.Format(T("tent"),costo,Mat),T(Mat<costo?"needMat":"upgrade"),()=>{
                    menu.ActualizarMejoras();
                    bool mejorada=menu.Costes[id]==costo&&Libres<=0&&MenuCaravana.MejorarTiendasAlInstante(C,costo);
                    aviso=mejorada?T("tentDue"):"";
                    ActualizarInterfaz();GuardarDecision();
                },true,null,Mat>=costo);
            },!pendiente,0,"EncargoTiendasVilla");
        }
        else L(r,Libres+" "+T(Libres==1?"one":"rooms"),852,362,291,38,19,Claro);
        return T(n==0?"two":"limits");
    }
    void Viajero(RectTransform r,int i)
    {
        var v=visita.mesa[i];
        var c=V.Rect(r,"Viajero",54+i*398,28,378,372);
        Caja(c,0,0,378,372,new Color(.5f,.32f,.16f,.05f));
        Filete(c,378,372);
        float lado=i==0?448:40;
        var p=v.personaje;
        if(visita.rondas==0||!p)
        {
            var a=Caja(c,104,44,170,161,Color.clear,true).rectTransform;
            Arte(a,"anon",5,0,160,160);
            L(c,T("unknown"),10,209,358,51,31,Marfil,true,A.Center);
            L(c,T("traveller"),10,260,358,36,18,Claro,false,A.Center);
            Ayuda(a,T("unknown"),T("learn"),lado,250);
            return;
        }
        var ficha=Caja(c,17,10,344,105,Color.clear,true).rectTransform;
        Icono(ficha,p.spRetrato,0,0,100);
        L(ficha,p.sNombre,114,0,225,36,27,Marfil,true);
        Icono(ficha,LibroUI.Arte("AscuaRol"+v.clase),114,37,23);
        L(ficha,Clase(v.clase),143,32,199,31,19);
        L(ficha,Nivel(p),114,62,224,24,17,OroUI);
        if(!Grupo.Any(g=>g.IDClase==v.clase))L(ficha,T("newClass"),114,84,224,22,16,Verde);
        if(visita.rondas<2)Ayuda(ficha,T("unknown"),T("next"),lado,232);
        else
        {
            string[] valores={p.fVidaMaxima.ToString("0"),""+p.iFuerza,""+p.iAgi,""+p.iPoder,""+p.IniciativaCampania,p.ObtenerDefensaTotalConAgilidad().ToString("0")};
            string info=Clase(v.clase)+" · "+Nivel(p)+"\n";
            for(int j=0;j<6;j++)info+=(j%2==0?"\n":"<pos=52%>")+T("stat"+j)+"  <color=#E8BC76>"+valores[j]+"</color>";
            info+="\n\n<color=#E8BC76>"+T("skills").ToUpperInvariant()+"</color>";
            foreach(var h in p.GetComponents<Habilidad>()
                .Where(h=>h.NIVEL!=0 && h.agregaDesdeArmaUI==null && !(h is AtaqueBasico) && !(h is RetrasarTurno) && !string.IsNullOrEmpty(h.nombre))
                .OrderBy(h=>h.IDenClase<=0?int.MaxValue:h.IDenClase))
            {
                string nombre=LibroFicha.VistaHabilidad(h.DescripcionSegunModo(),h.nombre).titulo;
                info+="\n"+nombre+"<pos=80%>"+T("lv")+" "+Mathf.Max(1,h.NIVEL);
            }
            Ayuda(ficha,p.sNombre,info,lado,125,408,454);
        }
        int n=Aceptacion(v);
        L(c,T("score"),19,118,223,27,18);
        L(c,n+" / 100",230,118,128,27,19,OroUI,false,A.MidlineRight);
        Caja(c,19,151,340,6,Borde);
        var barra=Caja(c,19,151,340*n/100f,6,OroUI).rectTransform;
        StartCoroutine(Barra(barra,i,n));
        bool afin=Afin(v.clase);
        string id="aff"+(v.clase-1);
        var bono=Caja(c,19,159,340,34,Color.clear,true).rectTransform;
        L(bono,T(id+"0")+(afin?" · +20":""),0,0,340,34,17,afin?Verde:Claro);
        string estadoAfinidad = afin ? "<color=#E8BC76>+20</color>" : "<color=#FF987D>" + T("notMet") + "</color>";
        Ayuda(bono,T(id+"0"),T(id+"2")+"\n<color=#E8BC76>"+T(id+"1")+" · </color>"+estadoAfinidad,lado,249,401,244);
        if(v.unido)
        {
            L(c,T("joined"),18,222,342,52,23,Verde,true,A.Center);
            if (v.compromisoPorReclutamiento)
            {
                var premio = L(c,Loc("1 carga de ", "1 stack of ", "1 acúmulo de ", "1层")
                    + EnlacesEstadoEvento.TextoEstado(TipoEstadoCaravana.Compromiso),18,276,342,38,19,Verde,false,A.Center);
                EnlacesEstadoEvento.VincularFueraDeEvento(premio);
            }
            return;
        }
        bool listo=n==100;
        Boton(c,T(visita.charla?"used":"chat"),19,199,145,40,()=>Contacto(v,1),!visita.charla&&!listo);
        string soborno=T(v.pago?"paid":"bribe")+(v.pago||v.clase==3?"":" +"+(v.clase==4?30:20)+" · "+Dinero(30));
        var b=Boton(c,soborno,171,199,188,40,()=>Contacto(v,2),v.clase!=3&&!v.pago&&!listo&&Oro>=30);
        if(v.clase==3)Ayuda((RectTransform)b.transform,T("bribe"),T("refuse"),lado,275);
        Boton(c,v.apelo?T("tried"):T("appeal")+" · "+Apelar(v.clase)+" %",19,246,340,40,()=>Contacto(v,3),!v.apelo&&!listo);
        Boton(c,T(listo&&Libres<=0?"noRoom":"recruit"),19,296,340,54,()=>Contacto(v,0),listo&&Libres>0,1);
    }
    readonly int[] anteriores=new int[2];
    IEnumerator Barra(RectTransform barra,int i,int n)
    {
        int anterior=anteriores[i];anteriores[i]=n;
        for(float t=0;barra && t<.4f;t+=Time.unscaledDeltaTime)
        {
            float ancho=3.4f*Mathf.SmoothStep(anterior,n,t/.4f);
            LibroUI.Lugar(barra,19,151,ancho,6);
            yield return null;
        }
        if(barra)LibroUI.Lugar(barra,19,151,3.4f*n,6);
    }
    string Plaza(RectTransform r)
    {
        var lista=Grupo;
        // Un moribundo está inconsciente: no puede hablar ante la multitud.
        if(visita.fase==0 && lista.Count>0 && Orador.EstaMoribundo)visita.orador=lista.FindIndex(q=>!q.EstaMoribundo);
        if(lista.Count==0 || visita.orador<0){L(r,T("noSpeaker"),54,120,1090,130,28,Claro,true,A.Center);return "";}
        var p=Orador;
        string clave="speech"+IndiceDiscursoPlaza(p.IDClase,visita.versiones[p.IDClase-1])+"_";
        string titulo=T(clave+"0"), texto=(idioma==0?"«":"“")+T(clave+"1")+"\n\n"+T(clave+"2")+(idioma==0?"»":"”");
        if(visita.fase==0)
        {
            float alto=Mathf.Min(56,367f/lista.Count), y=224-alto*lista.Count/2;
            K(r,T("choose"),54,y-31,365);
            for(int j=0;j<lista.Count;j++)
            {
                int indice=j;
                var q=lista[j];
                if(p==q)
                {
                    Caja(r,54,y,355,alto,new Color(.85f,.5f,.1f,.10f));Caja(r,54,y,2,alto,OroUI);
                }
                var orador=Boton(r,"",54,y,356,alto,()=>{visita.orador=indice;ActualizarInterfaz();},!q.EstaMoribundo,2);
                FichaPersonajeCampania.AñadirHover(orador.gameObject,q);
                Icono(r,q.spRetrato,62,y+4,alto-8);
                L(r,q.sNombre+" · "+(q.EstaMoribundo?Loc("Moribundo","Dying","Moribundo","濒死"):Clase(q.IDClase)),116,y,229,alto,18,p==q?OroUI:q.EstaMoribundo?Marfil*new Color(1,1,1,.45f):Marfil);
                L(r,T("lv")+" "+(int)q.fNivelActual,348,y,54,alto,16,OroUI);
                Caja(r,54,y+alto-1,356,1,Borde);y+=alto;
            }
            K(r,T("speech")+" · "+p.sNombre,458,23,676);
            L(r,titulo,458,54,684,50,34,Marfil,true);
            Caja(r,458,117,2,205,OroUI);
            L(r,texto,480,111,662,221,22,Marfil,true);
            Boton(r,accionesRestantes>0?string.Format(T("speaker"),p.sNombre)+" · 5 h":T("none"),458,348,684,51,()=>{
                visita.fase=1;
                ElegirObjecionPlaza();
                ActualizarInterfaz();GuardarDecision();
            },accionesRestantes>0,1,"BtnVisitarAsentamiento");
            return T("story");
        }
        int baseVisible=Prob(true);
        string est=Limite(baseVisible)+(visita.conocido?"":"–"+Limite(baseVisible+15))+" %";
        if(visita.fase==1)
        {
            K(r,p.sNombre+" · "+Clase(p.IDClase),54,35,653);
            L(r,titulo,54,67,652,59,36,Marfil,true);
            L(r,texto,54,130,650,256,23,Marfil,true);
            Caja(r,731,34,1,360,Borde);
            K(r,T("affinity"),762,30,381);
            string ColorRasgo(int a)=>"<color="+(a==visita.a||visita.conocido&&a==visita.b?"#BBD294":"#EBBD7C")+">"+Rasgo(a)+"</color>";
            L(r,ColorRasgo(Par[0])+" · "+ColorRasgo(Par[1]),762,62,381,38,21);
            bool convincente=BonusConvincente>0;
            int salto=convincente&&visita.discursos>0?27:33;
            int altoFactor=salto==27?26:30;
            void Factor(string nombre,int valor,int i,bool traducir=true)
            {
                L(r,traducir?T(nombre):nombre,762,112+i*salto,274,altoFactor,18,Claro);
                L(r,(valor>0?"+":"")+valor+" %",1035,112+i*salto,108,altoFactor,19,OroUI,false,A.MidlineRight);
            }
            Factor("base",ProbabilidadBaseDiscurso,0);Factor("speakerLv",5*(int)p.fNivelActual,1);Factor("morale",Moral,2);
            Factor(visita.conocido?"match":"known",Bonus(true),3);
            if(convincente && PersonajeTraitCatalog.TryGet(PersonajeTraitCatalog.TraitConvincente,out var rasgo))
                Factor(rasgo.ObtenerNombre(PersonajeTraitCatalog.ObtenerIdiomaActual()),BonusConvincente,4,false);
            if(visita.discursos>0)Factor("previous",-20*visita.discursos,convincente?5:4);
            L(r,T(visita.conocido?"before":"estimate"),762,284,211,47,18);
            L(r,est,975,284,168,47,28,OroUI,true,A.MidlineRight);
            Boton(r,T("listen")+" →",762,343,381,54,()=>{
                visita.fase=2;
                if(visita.objecion==visita.b) Descubrir();
                ActualizarInterfaz();
            },true,1,"BtnVisitarAsentamiento");
            return T(visita.conocido?"matchTip":"estimateTip");
        }
        int o=visita.objecion;
        K(r,Rasgo(o)+" · "+T("crowd"),54,31,700);
        L(r,T(visita.conocido?"chance":"estimate")+" "+est,756,27,387,36,20,OroUI,false,A.MidlineRight);
        var partes=T("q"+o+visita.variante).Split('|');
        L(r,partes[0],54,79,1090,43,21,Claro);
        L(r,"—"+partes[1],54,124,1090,94,29,Marfil,true);
        for(int j=0;j<2;j++)
        {
            int i=j;var resp=Respuesta(j);
            string a=T((o==4&&j==1&&resp.extra==0?"fallback":"answer"+o+j)+SufijoPaquetePlaza);
            var b=Boton(r,"",54+j*555,245,535,139,()=>Contestar(i),resp.disponible,0,"RespuestaVilla"+i);
            var z=(RectTransform)b.transform;
            L(z,"«"+a+"»",16,6,503,91,21,Marfil,true);
            L(z,resp.requisito+"  ·  +"+resp.extra+" %",16,99,503,33,18,OroUI);
        }
        return T("pick");
    }
}
