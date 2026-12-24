using System;
using BlackBreath.Postbatalla;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using static LibroUI;
using static BitacoraTextos;

public partial class MenuBatallas
{
    Parte parte;
    Informe informe;

    // El sistema de milicia ya descontó una unidad por baja única.
    // Llamar después de PrepararHeridasBatalla y antes de MostrarPostbatalla.
    // La vista sólo recibe el saldo ya aplicado, incluso si se repite el informe.
    public void RegistrarBalanceMiliciaPostbatalla(int antes,IEnumerable<string> bajasUnicas,int despues)
    {
        if(parte!=null) parte.milicia=BalanceMilicia.Crear(antes,bajasUnicas,despues);
    }

    public void MostrarPostbatalla()
    {
        var datos=parte;
        parte=null;
        if(datos==null || !isActiveAndEnabled || !UITerminarBatalla.activeSelf)return;
        var canvas=GetComponentInParent<Canvas>();
        if(!canvas)return;
        CerrarFormacion();
        informe?.Cerrar();
        informe=new Informe();
        try { informe.Crear(this,(RectTransform)canvas.rootCanvas.transform,datos); }
        catch(Exception error)
        {
            informe.Cerrar();
            informe=null;
            Debug.LogException(error);
        }
    }

    readonly struct Inicio
    {
        public readonly float vida,exp,nivel;
        public readonly int cicatrices;
        public Inicio(Personaje p)
        {
            vida=p.fVidaActual; exp=p.fExperienciaActual;
            nivel=p.fNivelActual; cicatrices=p.Camp_Cicatrices;
        }
    }

    sealed class Parte
    {
        public readonly List<Personaje> orden;
        public readonly Dictionary<Personaje,Inicio> inicio=new();
        public readonly bool victoria;
        public readonly string faccion,region;
        public readonly int dia,rondas;
        public Item objeto;
        public string sequito;
        public BalanceMilicia milicia;
        // ProcesarFinCombate retira a los caídos antes de entregar sus ids al informe.
        public readonly Dictionary<string,TipoMiliciano> plantel=new();
        public int Bajas(TipoMiliciano tipo)
        {
            if(milicia==null)return 0;
            int cantidad=0;
            foreach(string id in milicia.idsCaidos)
                if(plantel.TryGetValue(id,out var clase) && clase==tipo)cantidad++;
            return cantidad;
        }
        public int Cantidad(TipoMiliciano tipo)
        {
            int total=0;
            foreach(var clase in plantel.Values)if(clase==tipo)total++;
            return total;
        }
        public readonly List<(string nombre,string icono,int antes,Func<int> saldo)> cuentas=new();

        public Parte(MenuBatallas menu,bool victoria)
        {
            this.victoria=victoria;
            var cm=CampaignManager.Instance;
            if(cm.milicia!=null)
                foreach(var soldado in cm.milicia.ObtenerTodos())plantel[soldado.Id]=soldado.Tipo;
            dia=cm.numeroTurno;
            rondas=BattleManager.Instance ? BattleManager.Instance.RondaNro : 0;
            faccion=menu.ObtenerNombreFaccionBitacoraActual();
            var z=cm.scAtributosZona;
            region=z && z.txtNombreZona ? z.txtNombreZona.text : z ? z.Nombre : "";
            orden=menu.ObtenerSeleccionadosEnOrden();
            foreach(var p in orden)inicio[p]=new Inicio(p);
            if(cm.scMenuPersonajes && cm.scMenuPersonajes.listaPersonajes!=null)
                foreach(var p in cm.scMenuPersonajes.listaPersonajes)
                    if(p)inicio[p]=new Inicio(p);

            void Cuenta(string nombre,string icono,Func<int> saldo)
                => cuentas.Add((nombre,icono,saldo(),saldo));
            Cuenta(T("Civiles","Civilians","Civis","平民"),"civiles",()=>Mathf.RoundToInt(cm.GetCivilesActual()));
            Cuenta(T("Bueyes","Oxen","Bois","牛"),"bueyes",()=>cm.GetBueyesActual());
            Cuenta(T("Oro","Gold","Ouro","黄金"),"oro",()=>cm.GetOroActuales());
            Cuenta(T("Materiales","Materials","Materiais","材料"),"materiales",()=>cm.GetMaterialesActuales());
            Cuenta(T("Suministros","Supplies","Suprimentos","补给"),"suministros",()=>cm.GetSuministrosActuales());
            Cuenta(T("Aliento Negro (h)","Black Breath (h)","Sopro Negro (h)","黑息（小时）"),"aliento_negro",()=>Mathf.RoundToInt(cm.GetValorAlientoNegro()));
            Cuenta(T("Esperanza","Hope","Esperança","希望"),"esperanza",()=>cm.GetEsperanzaActual());
        }

        public void Incluir(Personaje p)
        {
            if(!orden.Contains(p))orden.Add(p);
            if(!inicio.ContainsKey(p))inicio[p]=new Inicio(p);
        }
    }

    sealed class Informe
    {
        const TextAlignmentOptions Centro=TextAlignmentOptions.Center, Fin=TextAlignmentOptions.MidlineRight;
        static readonly Color Sol=new Color32(255,219,148,255), Hilo=new Color32(167,124,76,185);
        const float Primero=1.12f, Paso=1.05f;
        readonly List<Action<float>> animaciones=new();
        readonly List<(float en,AudioClip clip,float volumen,float tono)> sonidos=new();
        readonly AudioSource[] voces=new AudioSource[8];
        FormacionE escena;
        RectTransform plano,barra;
        TMP_Text aviso,accion;
        AudioClip bien,mal,ruta,pulso,cierre;
        MenuBatallas menu;
        TutorialTarget objetivo;
        RectTransform original;
        Transform mundo;
        AscuasInforme fuego;
        int voz,siguiente,heridos,criticos,muertos,milicianos;
        float tiempo,duracion,espera;
        bool terminado;
        string resumen;

        static float Curva(float t){float u=1-Mathf.Clamp01(t);return 1-u*u*u;}
        static float Pulso(float t)=>Mathf.Clamp01(t/.17f)*Mathf.Clamp01((1.19f-t)/.67f);
        static CanvasGroup Grupo(RectTransform r)=>r.gameObject.AddComponent<CanvasGroup>();
        static Image Linea(Transform p,float x,float y,float w,float h,Color c)
            =>Imagen(p,"Filete",x,y,w,h,null,c);
        static Image LuzSuave(Transform p,float x,float y,float w,float h)
            =>Imagen(p,"Luz",x,y,w,h,Resources.Load<Sprite>("Ascua/Luz"),Color.clear);
        static void Ancho(RectTransform r,float w)=>r.sizeDelta=new Vector2(w,r.sizeDelta.y);
        static RectTransform Medidor(Transform p,float x,float y,float w,float h,Color c)
        {
            var r=Linea(p,x,y,w,h,c).rectTransform;
            r.pivot=new Vector2(0,.5f);
            r.anchoredPosition=new Vector2(x,-y-h/2);
            return r;
        }

        public void Crear(MenuBatallas origen,RectTransform raiz,Parte datos)
        {
            menu=origen;
            escena=new FormacionE(menu,raiz,true);
            plano=escena.Plano;
            Imagen(plano,"Completar",-4000,-4000,9600,8900,null,Color.clear,true);
            var toque=plano.gameObject.AddComponent<ToqueInforme>();
            toque.click=Completar;
            bien=PanelEventosCampania.ClipSello("Bien");
            mal=PanelEventosCampania.ClipSello("Mal");
            ruta=Resources.Load<AudioClip>("Ascua/Ruta");
            pulso=Resources.Load<AudioClip>("Ascua/Pulso");
            cierre=Resources.Load<AudioClip>("Ascua/Cierre");
            for(int i=0;i<voces.Length;i++)
            {
                var v=voces[i]=plano.gameObject.AddComponent<AudioSource>();
                v.playOnAwake=false;v.ignoreListenerPause=true;v.spatialBlend=0;
            }
            Cabecera(datos);
            datos.orden.RemoveAll(p=>!p);
            int n=datos.orden.Count;
            for(int i=0;i<n;i++)
            {
                var p=datos.orden[i];
                Ficha(p,datos.inicio[p],i,n);
            }
            if(n==0 && datos.plantel.Count>0)n=SoloMilicia(datos);
            Balance(datos,Primero+n*Paso+.18f);
            Pie();
            sonidos.Sort((a,b)=>a.en.CompareTo(b.en));
            Repetir();
        }

        void Cabecera(Parte d)
        {
            bool gana=d.victoria;
            Color tono=gana?Sol:Rojo;
            var ventana=Caja(plano,"Iluminación",18,18,1564,864);
            ventana.gameObject.AddComponent<RectMask2D>();
            var luz=LuzSuave(ventana,-98,-408,1760,1090);
            fuego=Caja(plano,"Ascuas",0,0,1600,900).gameObject.AddComponent<AscuasInforme>();
            fuego.raycastTarget=false;fuego.color=tono;
            for(int i=0;i<2;i++)
            {
                int a=18+5*i;
                var c=i==0?Hilo:new Color(.7f,.51f,.32f,.28f);
                Linea(plano,a,a,1600-2*a,1,c);Linea(plano,a,900-a,1600-2*a,1,c);
                Linea(plano,a,a,1,900-2*a,c);Linea(plano,1600-a,a,1,900-2*a,c);
            }
            Remates(plano,59,true);
            var meta=Caja(plano,"Día y encuentro",0,0,1600,140);
            var entradaMeta=Grupo(meta);
            Texto(meta,T("DÍA ","DAY ","DIA ","第 ")+d.dia,86,59,320,32,18,Oro).characterSpacing=6;
            Texto(meta,d.region,86,88,361,45,29);
            string rondas=d.rondas==1?T("RONDA","ROUND","RODADA","回合"):T("RONDAS","ROUNDS","RODADAS","回合");
            Texto(meta,d.rondas+" "+rondas,1194,59,320,32,18,Oro,Fin).characterSpacing=6;
            Texto(meta,d.faccion,1153,88,361,45,29,Marfil,Fin);
            var titulo=Caja(plano,"Resultado",450,0,700,186);
            var grupo=Grupo(titulo);
            var sol=Caja(titulo,"Sol",69,-68,562,312).gameObject.AddComponent<GrabadoInforme>();
            sol.raycastTarget=false;sol.color=tono;
            for(int i=0;i<2;i++)
            {
                var rama=Papel(titulo,"SelloRama",i==0?12:540,88,148,50);
                rama.transform.localScale=new Vector3(i==0?1:-1,1,1);
                rama.transform.localEulerAngles=Vector3.forward*(i==0?-8:8);
                rama.color=Oro;
            }
            var texto=gana?T("Victoria","Victory","Vitória","胜利"):T("Derrota","Defeat","Derrota","战败");
            Texto(titulo,texto,161,43,380,111,85,Tinta,Centro);
            Texto(titulo,texto,160,39,380,111,85,tono,Centro);
            var lema=gana?T("La caravana sigue en pie","The caravan stands","A caravana resiste","商队屹立不倒"):
                T("Retirada del campo de batalla","Retreat from battle","Retirada do campo de batalha","撤离战场");
            Texto(titulo,lema.ToUpperInvariant(),30,151,640,31,18,Marfil,Centro).characterSpacing=10;
            fuego.Marca(.1f,800,120,gana);
            sonidos.Add((.1f,gana?bien:mal,.24f,1));
            animaciones.Add(t=>{
                entradaMeta.alpha=Mathf.Clamp01(t/.71f);
                grupo.alpha=Mathf.Clamp01(t/.37f);
                sol.Giro=9*(1-Curva(t/.83f));
                titulo.localScale=Vector3.one*Mathf.Lerp(gana?.93f:1.08f,1,Curva(t/.83f));
                if(!gana)escena.VinetaDerrota(.27f+.17f*Pulso(t-.19f));
                luz.color=new Color(1,gana?.67f:.14f,gana?.34f:.08f,.21f+.24f*Mathf.Clamp01(1-Mathf.Abs(t-.36f)/.43f));
            });
        }

        void Ficha(Personaje p,Inicio antes,int i,int cantidad)
        {
            float ancho=1444f/cantidad, x=78+ancho*(i+.5f), en=Primero+Paso*i;
            if(i>0)Linea(plano,x-ancho/2,410,1,151,new Color(.76f,.53f,.36f,.27f));
            var ficha=Caja(plano,p.sNombre,x-180,186,360,397);
            ficha.localScale=Vector3.one*Mathf.Min(ancho/312,1);
            var grupo=Grupo(ficha);
            var halo=LuzSuave(ficha,-52,-102,464,464);
            var sello=Papel(ficha,"Astrolabio",48,-2,264,264);
            var efecto=HaloBatalla.Crear(sello,halo);
            var imagen=Imagen(ficha,"Retrato",67,0,226,297,p.spRetrato,Color.white,true);
            var hover=imagen.gameObject.AddComponent<ToqueInforme>();
            hover.halo=efecto;
            FichaPersonajeCampania.AñadirHover(imagen.gameObject,p);
            hover.click=Completar;
            imagen.preserveAspect=true;
            imagen.gameObject.AddComponent<FundidoSello>().visible=.8f; // deja libre la línea de clase
            EspejoRetratoUI.Aplicar(imagen);
            Texto(ficha,p.sNombre,7,192,348,44,37,Color.black,Centro);
            Texto(ficha,p.sNombre,6,189,348,44,37,Marfil,Centro);
            float exp=p.fExperienciaActual-antes.exp;
            for(float nivel=antes.nivel;nivel<p.fNivelActual;nivel++)exp+=Personaje.ObtenerExperienciaNecesariaParaProximoNivel(nivel);
            int ganada=Mathf.Max(0,Mathf.RoundToInt(exp));
            var clase=btnPersonaje.ObtenerNombreClaseTraducido(p)+" · "+T("Nv. ","Lv. ","Nv. ","等级 ")+p.fNivelActual;
            var nivelTexto=Texto(ficha,clase,7,235,346,30,19,Suave,Centro);
            var rojo=new Color32(192,82,61,255);
            Linea(ficha,70,280,140,9,new Color32(103,67,55,255));
            Linea(ficha,71,281,138,7,new Color32(44,27,27,255));
            var rastro=Medidor(ficha,71,281,138,7,Oro);
            var vida=Medidor(ficha,71,281,138,7,rojo);
            var reflejo=Medidor(ficha,71,281,138,2,new Color32(238,149,115,255));
            var pv=Texto(ficha,"",211,266,85,35,20,Marfil,Fin);
            Linea(ficha,70,295,140,5,new Color32(103,77,40,255));
            Linea(ficha,71,296,138,3,new Color32(47,35,24,255));
            var medidorExp=Medidor(ficha,71,296,0,3,new Color32(237,190,80,255));
            medidorExp.name="Experiencia al próximo nivel";
            float finalExp=p.fExperienciaActual;
            float necesarioExp=Mathf.Max(1f,p.ObtenerExperienciaNecesariaParaProximoNivel());
            // Si subió, la barra muestra el progreso dentro del nuevo nivel.
            float inicialExp=antes.nivel==p.fNivelActual?antes.exp:0f;
            int max=Mathf.Max(1,Mathf.RoundToInt(p.fVidaMaxima));
            int inicial=Mathf.RoundToInt(antes.vida), final=p.Camp_Muerto?0:Mathf.RoundToInt(p.fVidaActual);
            string icono="actividad_guardia",estado=T("Sin heridas","Unhurt","Ileso","未受伤");
            string detalle=final==max?T("Conserva toda su vida","Full health","Vida plena","生命值已满"):
                final<inicial?T("Perdió ","Lost ","Perdeu ","损失 ")+(inicial-final)+T(" PV"," HP"," PV"," 生命值"):"";
            Color color=Verde;
            UIEstadoPersonajeCamp.TipoEstadoCampania? estadoAyuda=null;
            bool muerte=p.Camp_Muerto;
            if(muerte)
            {
                muertos++;icono="Calavera";color=Rojo;
                estado=T("Ha muerto","Fallen","Morreu","阵亡");
                detalle=T("Baja permanente","Permanent loss","Perda permanente","永久损失");
            }
            else if(p.EstaMoribundo)
            {
                estadoAyuda=p.EstaEnCamilla?UIEstadoPersonajeCamp.TipoEstadoCampania.EnCamilla:UIEstadoPersonajeCamp.TipoEstadoCampania.Moribundo;
                criticos++;color=Rojo;icono=p.EstaEnCamilla?"camp_camilla":"camp_moribundo";
                estado=T("Moribundo","Dying","Moribundo","濒死");
                detalle=p.EstaEnCamilla?T("En camilla","On a stretcher","Na maca","担架上"):
                    T("Necesita camilla en ","Needs a stretcher within ","Precisa de maca em ","需要担架 ")+SistemaHeridasCampania.Horas(p.HorasLimiteMoribundo);
            }
            else if(p.Camp_Herido)
            {
                heridos++;
                bool grave=p.GravedadHerida==GravedadHeridaCampania.Grave;
                estadoAyuda=grave?UIEstadoPersonajeCamp.TipoEstadoCampania.HeridaGrave:UIEstadoPersonajeCamp.TipoEstadoCampania.Herido;
                icono=grave?"camp_herida_grave":"camp_herida_leve";color=grave?Rojo:Oro;
                estado=grave?T("Herida grave","Severe wound","Ferida grave","重伤"):T("Herida leve","Minor wound","Ferida leve","轻伤");
                detalle=T("Se recupera en ","Recovery in ","Recupera em ","恢复时间 ")+SistemaHeridasCampania.Horas(SistemaHeridasCampania.HorasRealesRestantesHerida(p));
            }
            else if(p.Camp_Corrupto)
            {
                estadoAyuda=UIEstadoPersonajeCamp.TipoEstadoCampania.Corrupto;
                estado=T("Corrupción","Corruption","Corrupção","腐化");icono="Estadocamp_corrupto";color=Rojo;
            }
            else if(p.Camp_Fatigado)
            {
                estadoAyuda=UIEstadoPersonajeCamp.TipoEstadoCampania.Fatigado;
                estado=T("Fatiga","Fatigue","Fadiga","疲劳");icono="Estadocamp_fatiga";color=Oro;
            }
            else if(p.TieneMoralAlta())
            {
                estadoAyuda=UIEstadoPersonajeCamp.TipoEstadoCampania.AltaMoral;
                estado=T("Moral alta","High morale","Moral alta","士气高涨");icono="Estadocamp_altamoral";
                detalle=T("Duración de ","Duration ","Duração de ","持续时间 ")+SistemaHeridasCampania.Horas(p.ObtenerHorasRestantesMoral());
            }
            int marcas=p.Camp_Cicatrices-antes.cicatrices;
            bool cicatriz=!muerte && marcas>0;
            var resultado=Caja(ficha,"Consecuencias",0,311,360,76);
            var aparicion=Grupo(resultado);
            var etiqueta=Texto(resultado,estado,35,0,318,37,25,color,Centro);
            float largo=Mathf.Min(318,etiqueta.GetPreferredValues(estado).x);
            var insignia=Imagen(resultado,icono,156-largo/2,3,31,31,Resources.Load<Sprite>("Imagenes/"+icono),Color.white);
            insignia.preserveAspect=true;
            var explicacion=Texto(resultado,detalle,4,40,352,32,19,Suave,Centro);
            if(cicatriz)
            {
                string cuenta="+"+marcas+T(" cicatriz"," scar"," cicatriz"," 伤疤");
                var marca=Texto(resultado,cuenta,0,40,100,32,17,new Color32(225,174,133,255));
                float w=Mathf.Min(100,marca.GetPreferredValues(cuenta).x+4);
                float cuerpo=Mathf.Min(352-w-32,explicacion.GetPreferredValues(detalle).x+4);
                float inicio=(360-cuerpo-w-32)/2;
                Lugar(explicacion.rectTransform,inicio,40,cuerpo,32);
                Imagen(resultado,"Cicatriz",inicio+cuerpo+8,46,19,19,Resources.Load<Sprite>("Imagenes/camp_cicatriz"),Color.white).preserveAspect=true;
                Lugar(marca.rectTransform,inicio+cuerpo+32,40,w,32);
            }
            var descripciones=new List<string>();
            bool hayTirada=menu.caidasUltimaBatalla.TryGetValue(p,out var tirada);
            if(hayTirada)descripciones.Add(tirada.Tooltip(p.sNombre));
            // La nueva herida ya desglosa su efecto y cicatriz. Solo sumar el estado
            // anterior si la tirada no provocó una herida (o no hubo tirada).
            if(!hayTirada || tirada.resultado==ResultadoCaidaCampania.Nada)
            {
                if(estadoAyuda.HasValue)
                    descripciones.Add(UIEstadoPersonajeCamp.ConstruirTooltip(estadoAyuda.Value,p,out _));
                else if(muerte)
                    descripciones.Add(detalle);
            }
            if(cicatriz && !hayTirada)
                descripciones.Add(UIEstadoPersonajeCamp.ConstruirTooltip(UIEstadoPersonajeCamp.TipoEstadoCampania.Cicatrices,p,out _));
            if(descripciones.Count>0)
            {
                var zona=Imagen(resultado,"Ayuda de consecuencias",0,0,360,hayTirada||cicatriz?76:37,null,Color.clear,true);
                zona.gameObject.AddComponent<ToqueInforme>().ayuda=string.Join("\n\n",descripciones);
            }
            fuego.Marca(en+.415f,x,498,color==Verde);
            sonidos.Add((en+.18f,ruta,.12f,1+i*.05f));
            sonidos.Add((en+.415f,muerte?mal:color==Verde?pulso:cierre,color==Verde?.18f:.22f,color==Verde?1.04f:.9f));
            int ultimaVida=-1,ultimaExp=-1;
            animaciones.Add(t=>{
                float dt=t-en, luz=Pulso(dt), avance=Curva((dt-.115f)/.6f), pop=Curva((dt-.34f)/.39f);
                grupo.alpha=Curva((t-.32f-i*.094f)/.65f)*(.46f+.54f*Curva(dt/.41f));
                efecto.revelado=luz;
                efecto.tono=new Color(1,color==Rojo?.22f:.65f,.22f);
                efecto.habilitado=dt>=.75f;
                if(muerte)imagen.color=Color.Lerp(Color.white,Color.gray,pop);
                aparicion.alpha=pop;aparicion.blocksRaycasts=pop>.9f;
                resultado.anchoredPosition=new Vector2(180,-349-12*(1-pop));
                resultado.localScale=Vector3.one*(1+.065f*Mathf.Sin(pop*Mathf.PI));
                insignia.transform.localEulerAngles=Vector3.forward*(18*(1-pop));
                insignia.transform.localScale=Vector3.one*(1+.7f*(1-pop));
                float valor=Mathf.Lerp(inicial,final,avance);
                Ancho(vida,138*Mathf.Clamp01(valor/max));
                Ancho(medidorExp,138*Mathf.Clamp01(Mathf.Lerp(inicialExp,finalExp,avance)/necesarioExp));
                Ancho(reflejo,vida.sizeDelta.x);
                Ancho(rastro,138*Mathf.Clamp01(Mathf.Lerp(inicial,final,Curva((dt-.33f)/.64f))/max));
                int puntos=Mathf.RoundToInt(valor), xp=Mathf.RoundToInt(ganada*avance);
                if(puntos!=ultimaVida){pv.text=puntos+" / "+max;ultimaVida=puntos;}
                if(xp!=ultimaExp){nivelTexto.text=clase+(xp>0?"   <color=#ffdb94>+"+xp+" EXP</color>":"");ultimaExp=xp;}
            });
        }

        int SoloMilicia(Parte d)
        {
            VistaMilicia.Insignia(plano,572,193,47);
            Texto(plano,T("MILICIA DE LA CARAVANA","CARAVAN MILITIA","MILÍCIA DA CARAVANA","商队民兵"),400,198,800,42,23,Oro,Centro);
            int cantidad=d.Cantidad(TipoMiliciano.Lancero)>0 && d.Cantidad(TipoMiliciano.Ballestero)>0?2:1;
            int i=0;
            foreach(var tipo in new[]{TipoMiliciano.Lancero,TipoMiliciano.Ballestero})
            {
                int antes=d.Cantidad(tipo),perdidas=d.Bajas(tipo);
                if(antes==0)continue;
                float x=cantidad==1?800:575+450*i;
                float en=Primero+Paso*i++;
                var ficha=Caja(plano,MiliciaCaravana.NombreTipo(tipo),x-200,246,400,322);
                var grupo=Grupo(ficha);
                var aro=Papel(ficha,"Astrolabio",85,-5,230,230);
                Imagen(ficha,"Escudo",98,0,204,204,VistaMilicia.Escudo,Color.white);
                var retrato=Imagen(ficha,"Retrato",118,14,164,159,VistaMilicia.Retrato(tipo),Color.white);
                retrato.preserveAspect=true;
                retrato.gameObject.AddComponent<FundidoSello>();
                EspejoRetratoUI.Aplicar(retrato);
                Texto(ficha,MiliciaCaravana.NombreTipo(tipo),0,157,400,50,36,Color.black,Centro);
                Texto(ficha,MiliciaCaravana.NombreTipo(tipo),0,154,400,50,36,Marfil,Centro);
                var estado=Texto(ficha,perdidas>0?T("Bajas permanentes","Permanent losses","Baixas permanentes","永久损失")+"  −"+perdidas:
                    T("Sin bajas","No losses","Sem baixas","无阵亡"),0,263,400,38,25,perdidas>0?Rojo:Verde,Centro);
                var saldo=Texto(ficha,T("En la caravana","In the caravan","Na caravana","商队人数")+"   "+antes+" → "+(antes-perdidas),0,222,400,36,23,Suave,Centro);
                sonidos.Add((en+.415f,perdidas>0?cierre:pulso,.18f,perdidas>0?.86f:1));
                fuego.Marca(en+.415f,x,513,perdidas==0);
                animaciones.Add(t=>{
                    float dt=t-en;
                    grupo.alpha=Curva((dt+.24f)/.62f);
                    estado.alpha=saldo.alpha=Curva((dt-.34f)/.39f);
                    aro.color=new Color(1,.78f,.38f,.57f*Pulso(dt));
                    aro.transform.localEulerAngles=Vector3.forward*(14f*Mathf.Max(0,dt));
                });
            }
            return i;
        }

        void Balance(Parte d,float en)
        {
            var filas=new List<(string nombre,Sprite icono,int antes,int fin,string nota,bool inverso)>();
            foreach(var c in d.cuentas)
            {
                int actual=c.saldo();
                if(c.antes!=actual)filas.Add((c.nombre,Resources.Load<Sprite>("Imagenes/RecursosSprites/"+c.icono),c.antes,actual,null,c.icono=="aliento_negro"));
            }
            int filaMilicia=-1;
            int lanzas=d.Bajas(TipoMiliciano.Lancero),arcos=d.Bajas(TipoMiliciano.Ballestero);
            if(d.milicia is BalanceMilicia saldo && saldo.antes!=saldo.despues)
            {
                milicianos=Mathf.Max(0,saldo.antes-saldo.despues);
                filaMilicia=filas.Count;
                filas.Add((T("Milicianos","Militia","Milicianos","民兵"),VistaMilicia.Baja,
                    saldo.antes,saldo.despues,null,false));
            }
            if(d.objeto!=null)filas.Add((menu.TraducirNombreVisibleRecompensa(d.objeto),d.objeto.IconoVisible,0,1,
                T("Se añadió al inventario.","Added to inventory.","Adicionado ao inventário.","已放入背包。"),false));
            if(!string.IsNullOrEmpty(d.sequito))filas.Add((d.sequito,Arte("BanderaOrden"),1,0,
                T("Perdiste este séquito.","Retinue lost.","Séquito perdido.","失去随从。"),false));
            var zona=Caja(plano,"Balance",76,583,1448,164);
            var grupo=Grupo(zona);
            Linea(zona,0,42,1448,118,new Color(.49f,.31f,.15f,.11f));
            Raya(zona,0,18,535);Raya(zona,913,18,535);
            for(int j=0;j<2;j++)Linea(zona,572+j*297,14,7,7,Oro).transform.localEulerAngles=Vector3.forward*45;
            Texto(zona,T("BALANCE DE LA CARAVANA","CARAVAN BALANCE","BALANÇO DA CARAVANA","商队收支"),585,0,278,36,18,Oro,Centro).characterSpacing=5;
            if(filas.Count==0)Texto(zona,T("Sin cambios","No changes","Sem alterações","无变化"),0,69,1448,60,25,Suave,Centro);
            animaciones.Add(t=>grupo.alpha=.28f+.72f*Curva((t-en+.4f)/.6f));
            for(int j=0;j<filas.Count;j++)
            {
                var f=filas[j];
                float w=1448f/filas.Count, centro=w*(j+.5f), inicio=en+.2f+j*.36f;
                if(j>0)Linea(zona,w*j,67,1,68,new Color(.7f,.53f,.36f,.25f));
                var fila=Caja(zona,f.nombre,centro-160,43,320,118);
                fila.localScale=Vector3.one*Mathf.Min(1,w/320);
                var g=Grupo(fila);
                int diferencia=f.fin-f.antes;
                bool positivo=f.inverso?diferencia<0:diferencia>0;
                var icono=Imagen(fila,"Icono",17,27,65,65,f.icono,Color.white);
                icono.preserveAspect=true;
                var etiqueta=Texto(fila,f.nombre,98,19,215,45,24,positivo?(f.nota==null?Marfil:Sol):Rojo);
                var nota=Texto(fila,f.nota,98,60,215,37,20,Suave);
                if(j==filaMilicia)
                {
                    var bajas=new List<string>();
                    if(lanzas>0)bajas.Add(lanzas==1?T("1 lancero","1 spearman","1 lanceiro","1 长矛兵"):lanzas+T(" lanceros"," spearmen"," lanceiros"," 长矛兵"));
                    if(arcos>0)bajas.Add(arcos==1?T("1 ballestero","1 crossbowman","1 besteiro","1 弩手"):arcos+T(" ballesteros"," crossbowmen"," besteiros"," 弩手"));
                    Lugar(nota.rectTransform,98,50,215,30);
                    Texto(fila,string.Join(" · ",bajas),8,83,305,30,19,Rojo,Centro);
                    Lugar(icono.rectTransform,12,7,77,77);
                    string detalle=T("Bajas permanentes","Permanent losses","Baixas permanentes","永久损失")+"\n"+string.Join("\n",bajas);
                    var zonaBajas=Imagen(fila,"Bajas de milicia",0,0,320,118,null,Color.clear,true);
                    zonaBajas.gameObject.AddComponent<ToqueInforme>().ayuda=detalle;
                }
                if(f.nota!=null && positivo)
                {
                    var ayuda=Imagen(fila,"Detalle",0,0,320,118,null,Color.clear,true);
                    ayuda.gameObject.AddComponent<ToqueInforme>().objetoRecompensa=d.objeto;
                }
                fuego.Marca(inicio+.09f,centro+76,670,positivo);
                sonidos.Add((inicio+.09f,positivo?(f.nota!=null?bien:pulso):cierre,.19f,j==filaMilicia?.78f:positivo?1+j*.08f:.95f-j*.05f));
                TMP_Text delta=null;
                if(f.nota==null)
                {
                    string total=(diferencia>0?"+":"")+diferencia;
                    delta=Texto(fila,total,0,19,90,45,30,positivo?Verde:Rojo,Centro);
                    float anchoDelta=Mathf.Min(92,delta.GetPreferredValues(total).x+5);
                    float nombre=Mathf.Min(207-anchoDelta,etiqueta.GetPreferredValues(f.nombre).x+5);
                    Lugar(etiqueta.rectTransform,98,19,nombre,45);
                    Lugar(delta.rectTransform,106+nombre,19,anchoDelta,45);
                }
                int ultimo=int.MinValue;
                animaciones.Add(t=>{
                    float dt=t-inicio, a=Curva(dt/.44f);
                    g.alpha=a;g.blocksRaycasts=a>.9f;
                    fila.anchoredPosition=new Vector2(centro,-102-13*(1-a));
                    icono.transform.localScale=Vector3.one*(1+.14f*Pulso(dt));
                    float conteo=Curva((dt-.07f)/.56f);
                    if(delta)delta.transform.localScale=Vector3.one*(1+.23f*Mathf.Sin(Mathf.PI*conteo));
                    int cambio=Mathf.RoundToInt(diferencia*conteo);
                    if(f.nota==null && ultimo!=cambio)
                    {
                        ultimo=cambio;
                        delta.text=(diferencia>0?"+":"−")+Mathf.Abs(cambio);
                        nota.text=f.antes+"   <color=#dbb678>→</color>   <color=#ffeac5>"+(f.antes+cambio)+"</color>";
                    }
                });
            }
            duracion=en+filas.Count*.36f+.76f;
        }

        void Pie()
        {
            var bajas=new List<string>();
            if(heridos>0)bajas.Add(heridos+(heridos==1?T(" herido"," wounded"," ferido"," 受伤"):T(" heridos"," wounded"," feridos"," 受伤")));
            if(criticos>0)bajas.Add(criticos+(criticos==1?T(" moribundo"," dying"," moribundo"," 濒死"):T(" moribundos"," dying"," moribundos"," 濒死")));
            if(muertos>0)bajas.Add(muertos+(muertos==1?T(" héroe caído"," fallen hero"," herói morto"," 阵亡"):T(" héroes caídos"," fallen heroes"," heróis mortos"," 阵亡")));
            if(milicianos>0)bajas.Add(milicianos+(milicianos==1?T(" miliciano caído"," fallen militiaman"," miliciano morto"," 民兵阵亡"):T(" milicianos caídos"," fallen militia"," milicianos mortos"," 民兵阵亡")));
            resumen=bajas.Count==0?T("Sin bajas ni heridas","No losses or wounds","Sem perdas nem feridos","无人伤亡"):string.Join("   ·   ",bajas);
            Raya(plano,76,771,1448);
            barra=Medidor(plano,76,771,0,2,Sol);
            var brillo=Imagen(barra,"Resplandor",0,-3,0,8,null,new Color(1,.75f,.4f,.085f));
            brillo.rectTransform.anchorMax=Vector2.one;
            brillo.rectTransform.sizeDelta=new Vector2(0,6);
            aviso=Texto(plano,"",411,793,778,61,21,Suave,Centro);
            var repetir=Imagen(plano,"Repetir",70,793,182,61,null,Color.clear,true);
            Texto(repetir.transform,T("Repetir","Replay","Repetir","重播"),40,0,130,61,22,Oro);
            var aro=Caja(repetir.transform,"Volver a ver",5,17,27,27).gameObject.AddComponent<GrabadoInforme>();
            aro.repetir=true;aro.color=Oro;aro.raycastTarget=false;
            Control(repetir,Repetir);
            var boton=Papel(plano,"SelloContinuar",1210,793,314,61);
            foreach(float x in new[]{20,290})Linea(boton.transform,x,28,5,5,Oro).transform.localEulerAngles=Vector3.forward*45;
            boton.name="btComenzar";boton.raycastTarget=true;
            accion=Texto(boton.transform,"",14,0,286,61,27,Marfil,Centro);
            Control(boton,()=>{
                if(!terminado){Completar();return;}
                Sonar("Ruta");
                menu.CerrarMenuBatalla();
            });
            AtajoBotonMando.Principal(boton);
            AtajoBotonMando.Enfocar(boton.transform);
            objetivo=TutorialTarget.Find("tut_fincombate1");
            if(objetivo)
            {
                original=objetivo.rectTransform;mundo=objetivo.worldTransform;
                objetivo.rectTransform=boton.rectTransform;objetivo.worldTransform=boton.transform;
            }
        }

        static void Control(Image imagen,Action click)
        {
            var b=imagen.gameObject.AddComponent<Button>();
            b.targetGraphic=imagen;
            var brillo=Linea(imagen.transform,0,0,imagen.rectTransform.rect.width,61,new Color(1,.72f,.38f,0));
            imagen.gameObject.AddComponent<BotonFormacion>().foco=activo=>{
                brillo.color=new Color(1,.72f,.38f,activo?.09f:0);
                if(activo)Sonar("Roce");
            };
            b.onClick.AddListener(()=>click());
        }

        void Reproducir(AudioClip clip,float volumen,float tono)
        {
            if(!clip)return;
            var v=voces[voz++%voces.Length];
            v.Stop();v.pitch=tono;
            AjustesAudio.AplicarVolumenSfx(v,1);
            v.PlayOneShot(clip,volumen);
        }

        void Repetir()
        {
            foreach(var v in voces)v.Stop();
            terminado=false;tiempo=0;siguiente=0;
            accion.text=T("Mostrar todo","Show all","Mostrar tudo","全部显示");
            aviso.text=T("Hacé clic para completar el informe","Click to reveal the full report","Clique para concluir o relatório","点击显示全部结果");
            Dibujar();
        }

        void Completar()
        {
            if(terminado)return;
            foreach(var v in voces)v.Stop();
            siguiente=sonidos.Count;
            tiempo=duracion;
            Dibujar();
            Reproducir(pulso,.14f,1);
        }

        void Dibujar()
        {
            foreach(var animar in animaciones)animar(tiempo);
            Ancho(barra,1448*Mathf.Clamp01(tiempo/duracion));
            fuego.instante=tiempo;
            fuego.SetVerticesDirty();
            if(tiempo>=duracion)
            {
                terminado=true;
                accion.text=T("Continuar","Continue","Continuar","继续");
                aviso.text=resumen;
            }
        }

        public void Actualizar()
        {
            escena.Ajustar();
            if(terminado)
            {
                // Mantener sólo el ambiente en movimiento una vez cerrado el recuento.
                tiempo+=Time.unscaledDeltaTime*.45f;
                if(tiempo-fuego.instante>=.018f)
                {
                    fuego.instante=tiempo;
                    fuego.SetVerticesDirty();
                }
                return;
            }
            var fade=menu.scAdministradorEscenas.fader;
            if(tiempo==0 && fade && fade.alpha>.2f && espera<4){espera+=Time.unscaledDeltaTime;return;}
            tiempo+=Mathf.Min(.1f,Time.unscaledDeltaTime);
            while(siguiente<sonidos.Count && tiempo>=sonidos[siguiente].en)
            {
                var s=sonidos[siguiente++];
                Reproducir(s.clip,s.volumen,s.tono);
            }
            Dibujar();
        }

        public void Cerrar()
        {
            if(objetivo){objetivo.rectTransform=original;objetivo.worldTransform=mundo;}
            escena?.Cerrar();
        }
    }
}

internal sealed class ToqueInforme:MonoBehaviour,IPointerClickHandler,IPointerEnterHandler,IPointerExitHandler
{
    internal Action click;
    internal string ayuda;
    internal Item objetoRecompensa;
    bool fichaRecompensaAbierta;
    internal HaloBatalla halo;
    public void OnPointerClick(PointerEventData e)
    {
        if(e.button==PointerEventData.InputButton.Left)
            (click??transform.parent.GetComponentInParent<ToqueInforme>()?.click)?.Invoke();
    }
    public void OnPointerEnter(PointerEventData e)
    {
        if(halo)halo.enFoco=true;
        if(objetoRecompensa)
        {
            fichaRecompensaAbierta=TooltipItems.Instance
                && TooltipItems.Instance.MostrarRecompensa(objetoRecompensa,EntradaPuntero.Posicion,transform as RectTransform);
            if(!fichaRecompensaAbierta && TooltipStats.Instance)
                TooltipStats.Instance.Mostrar(this,ItemTooltipFormatter.ConstruirTooltip(objetoRecompensa,iconos:false),EntradaPuntero.Posicion,true);
        }
        else if(ayuda!=null && TooltipStats.Instance)TooltipStats.Instance.Mostrar(this,ayuda,EntradaPuntero.Posicion,true);
    }
    public void OnPointerExit(PointerEventData e)=>Ocultar();
    void OnDisable()=>Ocultar();
    void Ocultar()
    {
        if(halo)halo.enFoco=false;
        if(fichaRecompensaAbierta && TooltipItems.Instance)TooltipItems.Instance.HideTooltip();
        fichaRecompensaAbierta=false;
        if((ayuda!=null || objetoRecompensa) && TooltipStats.Instance)TooltipStats.Instance.OcultarDe(this);
    }
}

// Geometría local determinista. Repetir el informe no consume el azar de la campaña.
internal sealed class GrabadoInforme:MaskableGraphic
{
    internal bool repetir;
    float giro;
    internal float Giro
    {
        set { if(giro==value)return; giro=value; SetVerticesDirty(); }
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Vector2 Polar(float a,float r)=>new Vector2(Mathf.Cos(a)*r,Mathf.Sin(a)*r);
        void Trazo(Vector2 a,Vector2 b,float opacidad=1)
        {
            // Corte en el filete superior y fundido debajo del título.
            const float techo=68;
            if(!repetir)
            {
                if(a.y>techo && b.y>techo)return;
                if(a.y>techo)a=Vector2.Lerp(a,b,(techo-a.y)/(b.y-a.y));
                if(b.y>techo)b=Vector2.Lerp(b,a,(techo-b.y)/(a.y-b.y));
            }
            Vector2 normal=Vector2.Perpendicular(b-a).normalized*(repetir?1.1f:.7f);
            Color ca=color,cb=color;
            if(!repetir)
            {
                ca.a=.49f*opacidad*Mathf.InverseLerp(-118,31,a.y);
                cb.a=.49f*opacidad*Mathf.InverseLerp(-118,31,b.y);
            }
            int n=vh.currentVertCount;
            vh.AddVert(a+normal,ca,Vector2.zero);vh.AddVert(b+normal,cb,Vector2.zero);
            vh.AddVert(b-normal,cb,Vector2.zero);vh.AddVert(a-normal,ca,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
        }
        if(repetir)
        {
            for(int i=0;i<40;i++)Trazo(Polar(-2.1f+.12f*i,9),Polar(-2.1f+.12f*(i+1),9));
            Trazo(new Vector2(-9,4),new Vector2(-10,11));
            Trazo(new Vector2(-9,4),new Vector2(-2,4));
            return;
        }
        const float factor=562f/340;
        for(int i=0;i<122;i++)
        {
            float a=i*2*Mathf.PI/122+giro*Mathf.Deg2Rad,b=a+2*Mathf.PI/122;
            float radio=i%6==0?118:i%2==1?67:88;
            Trazo(Polar(a,48*factor),Polar(a,radio*factor),i%6==0?.85f:.49f);
            Trazo(Polar(a,78*factor),Polar(b,78*factor));
            Trazo(Polar(a,46*factor),Polar(b,46*factor));
            Trazo(Polar(a,83*factor),Polar(Mathf.Lerp(a,b,.25f),83*factor));
        }
    }
}

internal sealed class AscuasInforme:MaskableGraphic
{
    internal float instante;
    readonly List<(float t,float x,float y,bool buena)> marcas=new();
    internal void Marca(float t,float x,float y,bool buena)=>marcas.Add((t,x-800,450-y,buena));
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if(AccessibilitySettings.ReduceFlashes)return;
        float densidad=VisualPolishRuntime.ResolveQualityAmountMultiplier(.35f);
        int ambiente=Mathf.RoundToInt(80*densidad), estallido=Mathf.RoundToInt(24*densidad);
        Color c=color;
        void Destello(float x,float y,float r,float alfa)
        {
            int n=vh.currentVertCount;
            c.a=alfa;
            vh.AddVert(new Vector3(x-r,y),c,Vector2.zero);
            vh.AddVert(new Vector3(x,y+r*1.5f),c,Vector2.zero);
            vh.AddVert(new Vector3(x+r,y),c,Vector2.zero);
            vh.AddVert(new Vector3(x,y-r*1.5f),c,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
        }
        for(int i=0;i<ambiente;i++)
        {
            float h=Mathf.Repeat(i*.12497f+instante*.13f*(1+i%5*.1f),1);
            float y=-25+493*h;
            if(y<429)Destello(i*233.73f%1600-800+16*Mathf.Sin(i+h*7),y,.85f+.5f*(i%2),.62f*Mathf.Sin(Mathf.PI*h));
        }
        foreach(var m in marcas)
        {
            float k=(instante-m.t)/.76f;
            if(k<0 || k>=1)continue;
            c=m.buena?new Color32(255,214,127,255):new Color32(255,123,88,255);
            float expansion=1-(1-k)*(1-k)*(1-k);
            for(int i=0;i<estallido;i++)
            {
                float a=i*2.399f,d=(45+i*69f/(estallido-1))*expansion;
                Destello(m.x+Mathf.Cos(a)*d,m.y+39*k+Mathf.Sin(a)*d*.53f,1.5f,.94f*(1-k));
            }
        }
    }
}
