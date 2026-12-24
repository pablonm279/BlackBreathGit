using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using static LibroUI;
using TEstado = UIEstadoPersonajeCamp.TipoEstadoCampania;
using static BitacoraTextos;

public partial class MenuBatallas
{
    FormacionE formacion;

    void MostrarFormacion()
    {
        if (!isActiveAndEnabled || TutorialClasico || UITerminarBatalla.activeSelf ||
            (!UIEmpezarBatalla.activeSelf && !UIEmpezarBatallaACaravana.activeSelf)) return;
        var canvas = GetComponentInParent<Canvas>();
        if (!canvas) return;
        formacion ??= new FormacionE(this, (RectTransform)canvas.rootCanvas.transform);
        formacion.Dibujar();
    }

    void LateUpdate()
    {
        informe?.Actualizar();
        if (formacion == null) return;
        if (UITerminarBatalla.activeSelf || (!UIEmpezarBatalla.activeSelf && !UIEmpezarBatallaACaravana.activeSelf))
            CerrarFormacion();
        else formacion.Actualizar();
    }

    void CerrarFormacion()
    {
        formacion?.Cerrar();
        formacion = null;
    }
    void OnDisable()
    {
        CerrarFormacion();
        informe?.Cerrar();
        informe = null;
    }

    static void Remates(RectTransform panel,float largo,bool diamante)
    {
        foreach(int sx in new[]{1,-1})foreach(int sy in new[]{1,-1})
        {
            var r=Caja(panel,"Esquina",sx==1?18:1582-largo,sy==1?18:882-largo,largo,largo);
            r.localScale=new Vector3(sx,sy,1);
            Imagen(r,"Oro",0,0,largo,2,null,Oro);
            Imagen(r,"Oro",0,0,2,largo,null,Oro);
            float d=largo*.68f;
            Imagen(r,"Diagonal",d*-.2071f,d/2,d*1.4142f,1.5f,null,Oro).transform.localEulerAngles=Vector3.forward*45;
            if(diamante)Imagen(r,"Rombo",8,8,8,8,null,Oro).transform.localEulerAngles=Vector3.forward*45;
        }
    }

    sealed class FormacionE
    {
        const int PorPagina = 4;
        const TextAlignmentOptions Centro = TextAlignmentOptions.Center;
        const TextAlignmentOptions Derecha = TextAlignmentOptions.MidlineRight;
        static readonly Color Hilo = new Color32(146,105,65,255), Noche = new Color32(21,16,18,255),
            Peligro = new Color32(210,101,89,255), Claro = new Color32(255,224,162,255);
        readonly MenuBatallas menu;
        readonly RectTransform area, fondo, plano;
        const float EscalaContenido = .55125f;
        readonly Image velo;
        readonly Color colorVelo;
        readonly RawImage alarma, paisajePanel;
        readonly bool esInforme;
        bool pasoHelado;
        static readonly Color OroPaso=new Color32(221,164,82,255), BroncePaso=new Color32(202,157,99,255);
        readonly Texture2D degradado, borde;
        readonly Dictionary<Personaje,int> columnas = new();
        readonly List<CanvasGroup> anteriores = new();
        readonly List<RefuerzoAliadoCaravanaOrdenItem> disponibles = new();
        readonly List<Personaje> bajas = new();
        RectTransform pagina;
        TMP_Text ayuda;
        Image fantasma;
        string indicacion, ruta, elegido;
        string focoAlDibujar;
        int indicePagina, idioma;
        float indiceVisibleDisponibles;
        bool Defensa => menu.UIEmpezarBatallaACaravana.activeSelf;
        bool Refuerzos => menu.DebeUsarListaRefuerzosAliados();
        bool Recibida => menu.esEmboscadaEnemiga == 1;
        bool Propia => menu.esEmboscadaEnemiga == 2;
        bool Campamento => Defensa && CampaignManager.Instance.campamentoEnCamino.DefensaEnCurso;
        public bool Visible => fondo && fondo.gameObject.activeInHierarchy;
        public Dictionary<Personaje,int> CopiarColumnas() => new(columnas);

        public RectTransform Plano => plano;

        public FormacionE(MenuBatallas origen, RectTransform raiz, bool resultado=false)
        {
            menu=origen; area=raiz; esInforme=resultado;
            velo=menu.GetComponent<Image>();
            if(velo)
            {
                colorVelo=velo.color;
                velo.color=Color.clear;
            }
            foreach(Transform hijo in menu.transform)
            {
                var grupo=hijo.gameObject.AddComponent<CanvasGroup>();
                grupo.alpha=0; grupo.interactable=false; grupo.blocksRaycasts=false;
                anteriores.Add(grupo);
            }
            fondo=Caja(menu.transform,resultado?"Postbatalla":"Preparación de batalla",0,0,1600,900);
            Cubrir(Imagen(fondo,"Bloqueo de clics",0,0,1600,900,null,Color.clear,true).rectTransform);
            plano=Caja(fondo,resultado?"TerminarBatalla":"Formación",0,0,1600,900);
            var interior=Caja(plano,"Paisaje del panel",18,18,1564,864);
            Imagen(interior,"Base",0,0,1564,864,null,Noche);
            paisajePanel=Capa(interior,"Región",null);
            degradado=Gradiente(false,resultado); borde=Gradiente(true);
            Capa(interior,"Fundido",degradado);
            alarma=Capa(interior,"Emboscada",borde);
            if(resultado){Region();alarma.enabled=false;}
            Ajustar();
        }

        static RawImage Capa(RectTransform padre,string nombre,Texture textura)
        {
            var img=Caja(padre,nombre,0,0,1564,864).gameObject.AddComponent<RawImage>();
            img.texture=textura; img.raycastTarget=false;
            return img;
        }

        static Texture2D Gradiente(bool rojo,bool resultado=false)
        {
            const int w=192,h=108;
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[w*h];
            for(int i=0;i<pixels.Length;i++)
            {
                float x=Mathf.Abs((i%w)*2f/(w-1)-1), y=1-(i/w)/(h-1f);
                if(rojo)
                {
                    float v=Mathf.Abs(2*y-1);
                    float a=.5f*Mathf.Pow(Mathf.Max(x,v),13)+.45f*Mathf.Pow((x*x+v*v)*.5f,2.4f);
                    pixels[i]=new Color(.72f,.045f,.035f,a);
                }
                else
                {
                    float superior=(resultado?.66f:.92f)*Mathf.Clamp01(1-y/(resultado?.28f:.35f));
                    float inferior=Mathf.InverseLerp(resultado?.28f:.35f,resultado?.52f:.63f,y);
                    float a=Mathf.Lerp(.26f,1,Mathf.Max(superior,inferior));
                    float v=Mathf.Abs(2*y-1);
                    float vineta=.68f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.53f,1.05f,Mathf.Max(x,v)+.15f*x*v));
                    var tono=Color.Lerp(new Color32(9,8,12,255),new Color32(23,17,18,255),y);
                    float alfa=a+(1-a)*vineta;
                    tono*=a*(1-vineta)/alfa;
                    tono.a=alfa;
                    pixels[i]=tono;
                }
            }
            tex.SetPixels32(pixels);tex.Apply(false,true);
            return tex;
        }

        public void VinetaDerrota(float intensidad)
        {
            alarma.enabled=true;
            alarma.color=new Color(1,1,1,intensidad);
        }

        public void Ajustar()
        {
            var escala=menu.transform.lossyScale;
            var tam=area.rect.size;
            if(escala.x==0 || escala.y==0)return;
            fondo.localScale=new Vector3(area.lossyScale.x/escala.x,area.lossyScale.y/escala.y,1);
            fondo.sizeDelta=tam;
            fondo.position=area.TransformPoint(area.rect.center);
            // Ambos paneles comparten el plano de 1600x900; el fondo queda a pantalla completa.
            float encaje=Mathf.Min(tam.x/1600f,tam.y/900f);
            float escalaAnterior=Mathf.Min(1.2f*EscalaContenido,encaje);
            float escalaPanel=Mathf.Min(escalaAnterior*1.11f,encaje);
            plano.localScale=Vector3.one*escalaPanel;
            plano.anchoredPosition=new Vector2(tam.x/2,-tam.y/2);
        }

        public void Actualizar()
        {
            Ajustar();
            if(idioma!=menu.idiomaUIBatallaCache)Dibujar();
            if(Recibida)ActualizarPulso();
        }

        public void Cerrar()
        {
            if(velo)velo.color=colorVelo;
            foreach(var g in anteriores)if(g){g.enabled=false;Destroy(g);}
            if(fondo){fondo.gameObject.SetActive(false);Destroy(fondo.gameObject);}
            Destroy(degradado);Destroy(borde);
        }

        void Region()
        {
            var zona=CampaignManager.Instance.scAtributosZona;
            var tipo=zona?zona.GetZoneTypeById(zona.ID):menu.encuentroZonaActual;
            pasoHelado=tipo==EncounterZoneType.PasoVientoHelado;
            var archivo=tipo switch {
                EncounterZoneType.PasoVientoHelado=>"Paso Viento Helado/PasoPanelBatalla",
                EncounterZoneType.Nedukazal=>"Nedukazal/Fondonedukazal1",
                _=>"Bosque Lamentos/Fondo1BosqueArdiente/bosquefondobatalla"
            };
            if(archivo!=ruta)
            {
                var tex=Resources.Load<Texture2D>("Imagenes/Fondos/"+archivo);
                paisajePanel.texture=tex;
                paisajePanel.enabled=tex;
                if(tex)
                {
                    float aspecto=tex.width*864f/(tex.height*1564f);
                    float u=Mathf.Min(1,1/aspecto),v=Mathf.Min(1,aspecto);
                    paisajePanel.uvRect=new Rect((1-u)/2,(1-v)/2,u,v);
                    // El horizonte del Paso queda sobre el fundido opaco de las reservas o del balance.
                    float alto=pasoHelado?(esInforme?540f:620f):864f;
                    Lugar(paisajePanel.rectTransform,0,0,1564,alto);
                }
                ruta=archivo;
            }
            alarma.enabled=Recibida;
            if(Recibida)ActualizarPulso();
        }

        void ActualizarPulso()
        {
            alarma.color=new Color(1,1,1,.24f+.055f*Mathf.Sin(Time.unscaledTime*2.4f));
        }

        static void Linea(Transform p,float x,float y,float ancho,float alto,Color c)
            =>Imagen(p,"Filete",x,y,ancho,alto,null,c);
        static void Marco(RectTransform p,Color c,float m=0)
        {
            float w=p.rect.width-m*2,h=p.rect.height-m*2;
            Linea(p,m,m,w,1,c);Linea(p,m,m+h-1,w,1,c);
            Linea(p,m,m,1,h,c);Linea(p,m+w-1,m,1,h,c);
        }
        static void Rombo(Transform p,float x,float y,float lado,Color c)
            =>Imagen(p,"Rombo",x-lado/2,y-lado/2,lado,lado,null,c).transform.localRotation=Quaternion.Euler(0,0,45);
        void Regla(float y)
        {
            Linea(pagina,70,y,1460,1,Hilo);
            Rombo(pagina,70,y,7,Oro);Rombo(pagina,1530,y,7,Oro);
        }
        static void Rotulo(Transform p,string s,float x,float y,float ancho)
        {
            var txt=Texto(p,s.ToUpperInvariant(),x,y,ancho,25,17,Oro);
            txt.characterSpacing=7;
        }
        void Aviso(string texto) {if(ayuda)ayuda.text=texto??indicacion;}

        BotonFormacion Control(RectTransform r,Action accion,string nota=null)
        {
            var im=r.GetComponent<Image>();
            if(!im){im=r.gameObject.AddComponent<Image>();im.color=Color.clear;}
            im.raycastTarget=true;
            var b=r.gameObject.AddComponent<Button>();
            b.targetGraphic=im;b.transition=Selectable.Transition.None;
            var foco=r.gameObject.AddComponent<BotonFormacion>();
            foco.foco=activo=>{if(activo)Sonar("Roce");if(nota!=null)Aviso(activo?nota:null);};
            b.onClick.AddListener(()=>{if(!menu.bloqueoComenzarBatalla && !foco.arrastrando){Sonar("Pulso");accion();}});
            return foco;
        }

        public void Dibujar()
        {
            idioma=menu.idiomaUIBatallaCache;
            if(!pagina)focoAlDibujar=Slot(0);
            if(pagina){pagina.gameObject.SetActive(false);Destroy(pagina.gameObject);}
            pagina=Caja(plano,"Despliegue",0,0,1600,900);
            Region();
            Marco(pagina,Hilo,18);Marco(pagina,new Color(.65f,.45f,.24f,.45f),23);
            Remates(pagina,40,false);
            Cabecera();
            int titulares=menu.ContarAliadosSeleccionados();
            int max=menu.ObtenerLimiteAliadosVisual();
            Texto(pagina,(Defensa?T("Defensa inicial","Initial defense","Defesa inicial","初始防御"):T("Despliegue inicial","Initial deployment","Formação inicial","初始部署"))
                +"    "+titulares+" / "+max,76,156,400,40,26,pasoHelado?OroPaso:Claro);
            indicacion=T("Columna inicial   ·   1 Fondo    2 Centro    3 Frente","Starting column   ·   1 Rear    2 Middle    3 Front","Coluna inicial   ·   1 Fundo    2 Centro    3 Frente","初始列   ·   1 后排    2 中排    3 前排");
            ayuda=Texto(pagina,indicacion,482,151,1040,48,20,pasoHelado?BroncePaso:Suave,Derecha,false,true);
            if(pasoHelado)ayuda.fontStyle|=FontStyles.Bold;
            for(int i=0;i<max;i++)Titular(i,max,menu.ObtenerPersonajeEnSlot(i));
            Regla(569);
            Reservas();
            Pie(titulares);
            if(elegido!=null)
            {
                indicacion=BuscarPuesto(elegido)>=0?
                    T("Elegí otro puesto para intercambiar o repetí el clic para retirar.","Choose a slot to swap or click again to remove.","Escolha outra posição para trocar ou clique novamente para remover.","选择另一位置交换，或再次点击移除。"):
                    T("Elegí el puesto de destino.","Choose the destination slot.","Escolha a posição de destino.","选择目标位置。");
                Lugar(ayuda.rectTransform,482,151,728,48);
                var cancelar=Caja(pagina,"Cancelar selección",1260,151,264,48);
                Marco(cancelar,Hilo);
                Texto(cancelar,T("Cancelar selección","Cancel selection","Cancelar seleção","取消选择"),4,0,256,48,22,Marfil,Centro);
                Control(cancelar,()=>{
                    focoAlDibujar=elegido;
                    elegido=null;
                    Dibujar();
                });
                AtajoBotonMando.Volver(cancelar);
                Aviso(null);
            }
            focoAlDibujar=null;
        }

        void Cabecera()
        {
            var cm=CampaignManager.Instance;
            var zona=cm.scAtributosZona;
            var region=zona && zona.txtNombreZona?zona.txtNombreZona.text:zona?zona.Nombre:"";
            Papel(pagina,"Cinta",78,18,68,119);
            Papel(pagina,"Carromato",90,49,44,44).preserveAspect=true;
            EstandartesCaravanaUI.DibujarPreparacion(pagina,cm.estadosCaravana);
            Rotulo(pagina,region+"   ·   "+T("Día ","Day ","Dia ","第 ")+cm.numeroTurno,178,43,770);
            string titulo=Recibida?T("Emboscada recibida","Ambushed","Emboscada recebida","遭遇伏击"):
                Propia?T("Emboscaste al enemigo","You ambushed the enemy","Você emboscou o inimigo","你伏击了敌人"):
                Campamento?T("Ataque al campamento","Camp under attack","Ataque ao acampamento","营地遇袭"):
                Defensa?T("Ataque a la caravana","Caravan under attack","Ataque à caravana","商队遇袭"):
                menu.esBatallaFinal?T("Batalla final","Final battle","Batalha final","最终战斗"):
                menu.esBatallaRitualKaleTav?T("Ritual de Kale'Tav","Kale'Tav ritual","Ritual de Kale'Tav","卡莱塔夫仪式"):
                menu.encuentroTipoActual==BattleEncounterType.Elite?T("Batalla de élite","Elite battle","Batalha de elite","精英战斗"):
                T("Preparar batalla","Prepare for battle","Preparar batalha","准备战斗");
            Texto(pagina,titulo,176,66,801,64,49,Recibida?Peligro:Propia?Verde:Marfil);
            var encuentro=menu.encuentroGeneradoActual;
            if(!Recibida)
            {
                Rotulo(pagina,T("Facción enemiga","Enemy faction","Facção inimiga","敌方阵营"),1000,57,255);
                string faccion=encuentro==null?null:menu.ObtenerNombreFaccionTraducido(encuentro.factionId,encuentro.factionName);
                Texto(pagina,string.IsNullOrWhiteSpace(faccion)?T("Desconocida","Unknown","Desconhecida","未知"):faccion,1000,83,270,41,29);
                Linea(pagina,1290,54,1,65,Hilo);
            }
            int clima=cm.intTipoClima;
            bool bajo=encuentro!=null?encuentro.battleType==BattleEncounterType.Subterraneo||encuentro.zoneType==EncounterZoneType.Subterraneo:
                menu.EventoBatallaID>399 && menu.EventoBatallaID<450;
            var cielo=Caja(pagina,"Clima",1327,50,206,76);
            Rotulo(cielo,T("Clima","Weather","Clima","天气"),0,7,196);
            var icono=bajo?NodoVisualRework.ObtenerSpriteMarcadorCampania(Nodo.CodigoMarcadorEntradaSubterranea):
                cm.widgetClima?.sprite ?? ClimaPreparacionBatalla.IconoClima(clima);
            string simbolo=clima switch {0 or 1 or 2=>"Sol",3=>"Lluvia",4=>"Nieve",5=>"Niebla",_=>null};
            if(!bajo && simbolo!=null)icono=Resources.Load<Sprite>("Ascua/"+simbolo)??icono;
            if(icono)Imagen(cielo,"Tiempo",0,35,36,36,icono,Color.white).preserveAspect=true;
            Texto(cielo,ClimaPreparacionBatalla.NombreClima(clima,bajo),43,33,165,42,29);
            var efecto=ClimaPreparacionBatalla.EfectosClima(clima,bajo,zona?zona.ID:0,menu.EventoBatallaID);
            var climaControl=Control(cielo,()=>Aviso(efecto));
            var notaClima=Caja(pagina,"Efectos del clima",1195,131,332,110);
            var descripcion=Texto(notaClima,efecto,18,39,295,62,19,Marfil,TextAlignmentOptions.MidlineLeft,false,true);
            float alto=Mathf.Max(40,Mathf.Ceil(descripcion.GetPreferredValues(efecto,295,Mathf.Infinity).y)+6);
            Lugar(descripcion.rectTransform,18,39,295,alto);
            Lugar(notaClima,1195,131,332,alto+54);
            Imagen(notaClima,"Fondo",0,0,332,alto+54,null,new Color32(27,20,19,252)).transform.SetAsFirstSibling();
            Marco(notaClima,Oro);Marco(notaClima,Hilo,5);
            Texto(notaClima,ClimaPreparacionBatalla.NombreClima(clima,bajo),18,9,295,31,23,Claro);
            notaClima.gameObject.SetActive(false);
            climaControl.foco+=activo=>{
                if(!notaClima)return;
                if(activo)notaClima.SetAsLastSibling();
                notaClima.gameObject.SetActive(activo);
            };
            Regla(143);
        }

        static string Slot(int i)=>"puesto:"+i;
        int Columna(Personaje p)=>columnas.TryGetValue(p,out int n)?n:Mathf.Clamp(p.iPuestoDeseado,1,3);

        void Titular(int i,int total,Personaje p)
        {
            float ancho=1452f/total;
            var r=Caja(pagina,"Puesto "+(i+1),74+ancho*i,198,ancho,355);
            float x=ancho/2;
            if(i>0)Linea(r,0,249,1,96,Hilo);
            var ficha=Caja(r,"Titular",0,0,ancho,310);
            var halo=Papel(ficha,"Astrolabio",x-146,-6,292,292);
            halo.color=Color.clear;
            var soldado=menu.ObtenerMilicianoEnPosicion(i);
            if(!p && soldado==null)
            {
                var mas=Texto(ficha,"+",0,92,ancho,78,62,pasoHelado?OroPaso:Oro,Centro);
                halo.rectTransform.anchoredPosition=mas.rectTransform.anchoredPosition;
                halo.gameObject.AddComponent<GiroAroPuestoLibre>();
                Texto(ficha,T("Puesto libre","Open slot","Vaga livre","空位"),0,189,ancho,43,27,pasoHelado?BroncePaso:Suave,Centro);
                Vincular(ficha,Slot(i),null,halo,null);
                return;
            }
            var foto=p?p.spRetrato:VistaMilicia.Retrato(soldado.Tipo);
            var nombreVisible=p?p.sNombre:MiliciaCaravana.NombreTipo(soldado.Tipo);
            var retrato=Imagen(ficha,"Retrato",x-111,-4,222,297,foto,Color.white);
            retrato.preserveAspect=true;
            retrato.gameObject.AddComponent<FundidoSello>().visible=.93f;
            EspejoRetratoUI.Aplicar(retrato);
            Texto(ficha,nombreVisible,6,211,ancho-12,48,38,Color.black,Centro);
            var nombre=Texto(ficha,nombreVisible,6,208,ancho-12,48,38,Marfil,Centro);
            Linea(ficha,x-92,263,184,9,new Color32(104,69,49,255));
            Linea(ficha,x-91,264,182,7,new Color32(25,16,18,255));
            float vida=p?182*Mathf.Clamp01(p.fVidaActual/Mathf.Max(1,p.fVidaMaxima)):182;
            Linea(ficha,x-91,264,vida,7,new Color32(165,62,49,255));
            Linea(ficha,x-91,264,vida,3,new Color32(228,135,102,255));
            string detalle=p?Estados(p,ficha,x,277,ancho-22,true):VistaMilicia.Detalle(soldado.Tipo);
            Vincular(ficha,Slot(i),foto,halo,detalle,p ? () => QuitarTitularConBotonDerecho(i) : null);
            if(p)FichaPersonajeCampania.AñadirHover(ficha.gameObject,p);
            halo.GetComponent<HaloBatalla>().Vincular(retrato.rectTransform,nombre);
            if(!p)
            {
                int columna=MiliciaBalance.ObtenerColumnaInicial(soldado.Tipo);
                VistaMilicia.Insignia(ficha,x-91,274,37);
                Texto(ficha,T("Milicia","Militia","Milícia","民兵")+"  ·  "+Milicia.ObtenerEstadisticasFinales(soldado.Tipo).vidaMaxima+
                    T(" PV"," HP"," PV"," 生命"),x-47,277,165,32,21,Oro);
                var posicion=columna==3?T("Frente","Front","Frente","前排"):T("Retaguardia","Rear","Retaguarda","后排");
                Texto(r,columna+"  ·  "+posicion,0,317,ancho,32,20,Suave,Centro);
                return;
            }
            // Actualizar solo los tres controles conserva el foco del mando y el hover.
            var botones=new Image[3];
            var numeros=new TMP_Text[3];
            void PintarColumnas()
            {
                int seleccion=Columna(p);
                for(int k=0;k<3;k++)
                {
                    botones[k].color=seleccion==k+1?Oro:Noche;
                    numeros[k].color=seleccion==k+1?Noche:Oro;
                }
            }
            for(int n=1;n<=3;n++)
            {
                int col=n;
                var caja=Caja(r,"Columna "+n,x-54+38*(n-1),317,32,32);
                var luz=caja.gameObject.AddComponent<Image>();
                botones[n-1]=luz;
                Marco(caja,Oro);
                numeros[n-1]=Texto(caja,n.ToString(),0,0,32,32,20,Oro,Centro);
                var texto=n==1?T("Fondo","Rear","Fundo","后排"):n==2?T("Centro","Middle","Centro","中排"):T("Frente","Front","Frente","前排");
                var selector=Control(caja,()=>{columnas[p]=col;PintarColumnas();},p.sNombre+"   ·   "+texto);
                selector.foco+=activo=>luz.color=Columna(p)==col?(activo?Claro:Oro):(activo?Hilo:Noche);
            }
            PintarColumnas();
        }

        string TextoGuardia(Personaje p)
        {
            bool protege=Defensa || menu.scAdministradorEscenas.EsActividadGuardiaBaseOCaballero(p);
            return protege
                ? T("Está de guardia y no puede ser sorprendido.","This character is on guard and cannot be surprised.",
                    "Está de guarda e não pode ser surpreendido.","此角色正在警戒，不会受到突袭。")
                : T("Hace guardia al defender la caravana. Esta actividad no evita la sorpresa en una emboscada.",
                    "Guards the caravan during defense. This activity does not prevent surprise in an ambush.",
                    "Faz guarda na defesa da caravana. Esta atividade não evita a surpresa em uma emboscada.",
                    "防守商队时负责警戒。此活动无法防止伏击时受到突袭。");
        }

        void AyudaEstados(RectTransform padre,float x,float y,float ancho,float alto,string texto)
        {
            var zona=Imagen(padre,"Ayuda de estado",x,y,ancho,alto,null,Color.clear,true);
            zona.gameObject.AddComponent<AyudaGuardiaBatalla>().texto=texto;
        }

        string Estados(Personaje p,RectTransform padre,float centro,float y,float ancho,bool titular,float alto=52)
        {
            var estados=new List<(string nombre,Sprite icono,Color tono)>();
            var explicaciones=new List<string>();
            void Estado(string texto,string recurso,Color color,string ayudaEstado=null)
            {
                estados.Add((texto,recurso==null?null:Resources.Load<Sprite>("Imagenes/"+recurso),color));
                if(!string.IsNullOrEmpty(ayudaEstado))explicaciones.Add(ayudaEstado);
            }
            void Agregar(TEstado tipo,string recurso,bool bueno=false)
            {
                var descripcion=UIEstadoPersonajeCamp.ConstruirTooltip(tipo,p,out var nombre);
                Estado(nombre,recurso,bueno?Verde:Rojo,descripcion);
            }
            if(p.GravedadHerida==GravedadHeridaCampania.Grave)Agregar(TEstado.HeridaGrave,"camp_herida_grave");
            else if(p.Camp_Herido)Agregar(TEstado.Herido,"camp_herida_leve");
            if(p.Camp_Fatigado||BarreraIntemperie.FatigaAlPersonaje(p))Agregar(TEstado.Fatigado,"Estadocamp_fatiga");
            if(p.Camp_Corrupto)Agregar(TEstado.Corrupto,"Estadocamp_corrupto");
            if(p.EstaEnfermo())Agregar(TEstado.Enfermo,"Estadocamp_enfermo");
            if(p.TieneResaca)Agregar(TEstado.Resaca,"Estadocamp_resaca");
            if(p.TieneMoralBaja())Agregar(TEstado.BajaMoral,"Estadocamp_bajamoral");
            if(p.TieneMoralAlta())Agregar(TEstado.AltaMoral,"Estadocamp_altamoral",true);
            if(p.EstaBendecido())Agregar(TEstado.Bendecido,"Estadocamp_bendecido",true);
            if(p.Camp_Avergonzado)Agregar(TEstado.Avergonzado,"Estadocamp_avergonzado");
            if(ObituarioHomenajes.EstaAngustiado(p))Agregar(TEstado.Angustiado,"Estadocamp_angustiado");
            if(KaleTavRituales.EstaMaldito(p)&&KaleTavRituales.EstaEnPasoVientoHelado()&&KaleTavRituales.FuerzaActual>0)
                Agregar(TEstado.MalditoKaleTav,"camp_maldicion_kaletav");
            if(EsGuardiaParaCaravana(p))Estado(T("De guardia","On guard","De guarda","警戒"),"actividad_guardia",Verde,TextoGuardia(p));
            if(Recibida && titular)
            {
                bool inmune=menu.scAdministradorEscenas.EsActividadGuardiaBaseOCaballero(p)||!menu.scAdministradorEscenas.PuedeSerSorprendidoPorEmboscada(p);
                Estado(inmune?T("Alerta","Alert","Alerta","警觉"):T("Sorprendido","Surprised","Surpreendido","措手不及"),inmune?"nivelalerta":"iconoemboscadaataqueacaravananodo",inmune?Verde:Rojo,inmune
                    ? T("Este combatiente evita las penalizaciones de la emboscada.","This fighter avoids the ambush penalties.","Este combatente evita as penalidades da emboscada.","该战士不受伏击惩罚。")
                    : T("Este combatiente sufre las penalizaciones iniciales de la emboscada.","This fighter suffers the opening ambush penalties.","Este combatente sofre as penalidades iniciais da emboscada.","该战士会受到伏击开场惩罚。"));
            }
            if(estados.Count==0)Estado(T("Sin estados","No conditions","Sem estados","无状态"),null,Suave);
            DibujarEstados(padre,centro,y,ancho,titular?32:alto,titular,estados,explicaciones);
            return btnPersonaje.ObtenerNombreClaseTraducido(p)+"   ·   "+Mathf.CeilToInt(p.fVidaActual)+" / "+Mathf.CeilToInt(p.fVidaMaxima)+"   ·   "+string.Join("   ·   ",estados.ConvertAll(e=>e.nombre));
        }

        void DibujarEstados(RectTransform padre,float centro,float y,float ancho,float alto,bool titular,
            List<(string nombre,Sprite icono,Color tono)> estados,List<string> explicaciones)
        {
            // Nombres completos cuando caben; en combinaciones largas cada estado
            // conserva un icono visible. Las reservas tienen espacio para dos filas.
            const float hueco=6;
            int cantidad=estados.Count,maxFilas=titular?1:2,filas=1;
            float altoConTexto=titular?32:Mathf.Min(25,alto/maxFilas);
            float[] anchosFila=new float[maxFilas];
            float[] anchosEstado=new float[cantidad];
            int[] filaEstado=new int[cantidad];
            var etiquetas=new TMP_Text[cantidad];
            bool conNombres=altoConTexto>=22 && cantidad<=4;
            if(conNombres)
            {
                for(int i=0;i<cantidad;i++)
                {
                    var e=estados[i];
                    etiquetas[i]=Texto(padre,e.nombre,0,y,ancho,altoConTexto,titular?21:18,e.tono);
                    float huecoIcono=e.icono?altoConTexto-3:0;
                    float anchoEstado=Mathf.Ceil(etiquetas[i].GetPreferredValues(e.nombre).x)+4+huecoIcono;
                    int fila=filas-1;
                    if(anchosFila[fila]>0 && anchosFila[fila]+hueco+anchoEstado>ancho)
                    {
                        if(filas==maxFilas){conNombres=false;break;}
                        fila=filas++;
                    }
                    if(anchoEstado>ancho){conNombres=false;break;}
                    if(anchosFila[fila]>0)anchosFila[fila]+=hueco;
                    anchosFila[fila]+=anchoEstado;
                    anchosEstado[i]=anchoEstado;filaEstado[i]=fila;
                }
            }
            float altoFila=altoConTexto,lado=altoConTexto-7;
            if(!conNombres)
            {
                foreach(var etiqueta in etiquetas)if(etiqueta)etiqueta.gameObject.SetActive(false);
                Array.Clear(anchosFila,0,maxFilas);
                int caben=Mathf.Max(1,Mathf.FloorToInt((ancho+hueco)/(22+hueco)));
                filas=Mathf.Min(maxFilas,Mathf.CeilToInt((float)cantidad/caben));
                int porFila=Mathf.CeilToInt((float)cantidad/filas);
                altoFila=alto/filas;
                lado=Mathf.Min(26,Mathf.Min(altoFila-4,(ancho+hueco)/porFila-hueco));
                for(int i=0;i<cantidad;i++)
                {
                    int fila=i/porFila;
                    filaEstado[i]=fila;anchosEstado[i]=lado;
                    anchosFila[fila]+=lado+(i%porFila==0?0:hueco);
                }
            }
            var cursores=new float[maxFilas];
            for(int f=0;f<filas;f++)cursores[f]=centro-(titular?anchosFila[f]:ancho)/2;
            for(int i=0;i<cantidad;i++)
            {
                var e=estados[i];
                int f=filaEstado[i];
                float x=cursores[f],tope=y+f*altoFila,centroY=tope+altoFila/2;
                float huecoIcono=e.icono?altoConTexto-3:0;
                if(e.icono)Imagen(padre,"Estado: "+e.nombre,x,centroY-lado/2,lado,lado,e.icono,Color.white).preserveAspect=true;
                else if(!conNombres)
                {
                    Imagen(padre,"Marca: "+e.nombre,x,centroY-lado/2,lado,lado,null,Noche);
                    Texto(padre,e.nombre.Substring(0,Mathf.Min(1,e.nombre.Length)),x,tope,lado,altoFila,16,e.tono,Centro);
                }
                if(conNombres)
                    Lugar(etiquetas[i].rectTransform,x+huecoIcono,tope,anchosEstado[i]-huecoIcono,altoFila);
                else
                    Linea(padre,x+2,centroY+lado/2+1,lado-4,1,e.tono);
                cursores[f]+=anchosEstado[i]+hueco;
            }
            if(explicaciones.Count>0)
                AyudaEstados(padre,centro-ancho/2,y,ancho,altoFila*filas,string.Join("\n\n",explicaciones));
        }

        bool SoloTitular(RefuerzoAliadoCaravanaOrdenItem r)=>Defensa && r.EsPersonaje && EsGuardiaParaCaravana(r.personaje);

        void Reservas()
        {
            disponibles.Clear();bajas.Clear();
            if(Refuerzos)
            {
                foreach(var r in menu.ordenRefuerzosCaravana)if(!SoloTitular(r))disponibles.Add(r);
                foreach(var r in menu.ordenRefuerzosCaravana)if(SoloTitular(r))disponibles.Add(r);
            }
            foreach(var p in CampaignManager.Instance.scMenuPersonajes.listaPersonajes)
            {
                if(!p||p.Camp_Muerto||menu.EstaSeleccionado(p))continue;
                if(p.EstaIncapacitadoPorHeridas() || (Refuerzos&&p.fVidaActual<=1)){bajas.Add(p);continue;}
                if(!Refuerzos)disponibles.Add(menu.CrearRefuerzoCaravanaDesdePersonaje(p));
            }
            if(!Refuerzos && menu.PermiteMilicianosEnFormacion())
                disponibles.AddRange(menu.ObtenerRefuerzosMilicia());
            int cantidad=disponibles.FindAll(r=>!SoloTitular(r)).Count;
            int ultima=Mathf.Max(0,(disponibles.Count-1)/PorPagina);
            indicePagina=Mathf.Clamp(indicePagina,0,ultima);
            string titulo=Refuerzos?T("Refuerzos","Reinforcements","Reforços","援军"):T("Disponibles","Available","Disponíveis","可用角色");
            Texto(pagina,titulo+"    "+cantidad,76,580,345,44,30);
            bool desplazarDisponibles=!Refuerzos && disponibles.Count>PorPagina;
            int maxDesplazamiento=Mathf.Max(0,disponibles.Count-PorPagina);
            if(!Refuerzos)indiceVisibleDisponibles=Mathf.Clamp(indiceVisibleDisponibles,0,maxDesplazamiento);
            ScrollRect desplazamiento=null;
            RectTransform contenedorCartas=pagina, atras=null, adelante=null;
            TMP_Text rango=null;
            var botonesVisibles=desplazarDisponibles?new List<Button>(disponibles.Count):null;
            if(desplazarDisponibles)
                desplazamiento=CrearDesplazamientoDisponibles(disponibles.Count,out contenedorCartas);

            void MoverDisponibles(float indice,bool enfocar=false)
            {
                if(!desplazamiento)return;
                indiceVisibleDisponibles=Mathf.Clamp(indice,0,maxDesplazamiento);
                desplazamiento.horizontalNormalizedPosition=indiceVisibleDisponibles/maxDesplazamiento;
                ActualizarDisponiblesVisibles();
                if(enfocar && botonesVisibles.Count>0)
                    AtajoBotonMando.Enfocar(botonesVisibles[Mathf.RoundToInt(indiceVisibleDisponibles)].transform);
            }

            void ActualizarDisponiblesVisibles()
            {
                int primero=Mathf.FloorToInt(indiceVisibleDisponibles+.001f);
                int fin=Mathf.CeilToInt(indiceVisibleDisponibles+PorPagina-.001f);
                if(rango)rango.text=(primero+1)+"–"+fin+" / "+disponibles.Count;
                if(atras)atras.gameObject.SetActive(indiceVisibleDisponibles>.001f);
                if(adelante)adelante.gameObject.SetActive(indiceVisibleDisponibles<maxDesplazamiento-.001f);
                for(int k=0;k<botonesVisibles.Count;k++)
                    if(botonesVisibles[k])botonesVisibles[k].interactable=k>=primero && k<fin;
            }

            int primeraMilicia=disponibles.FindIndex(r=>r.EsMiliciano);
            if(primeraMilicia>=0 && ultima>0)
            {
                int totalMilicia=disponibles.FindAll(r=>r.EsMiliciano).Count;
                var acceso=Caja(pagina,"Ver milicia",430,582,193,39);
                Marco(acceso,Hilo);
                VistaMilicia.Insignia(acceso,6,1,37);
                Texto(acceso,T("Milicia","Militia","Milícia","民兵")+"   "+totalMilicia+"  ›",43,0,144,39,21,Oro,Centro);
                Control(acceso,()=>{
                    int desde=desplazarDisponibles
                        ? Mathf.FloorToInt(indiceVisibleDisponibles)+PorPagina : (indicePagina+1)*PorPagina;
                    int siguiente=desde<disponibles.Count?disponibles.FindIndex(desde,r=>r.EsMiliciano):-1;
                    int destino=siguiente<0?primeraMilicia:siguiente;
                    if(desplazarDisponibles) MoverDisponibles(destino);
                    else {indicePagina=destino/PorPagina;Dibujar();}
                },T("Ver milicianos disponibles","Show available militia","Ver milicianos disponíveis","查看可用民兵"));
            }
            if(Refuerzos&&cantidad>1)
                Texto(pagina,T("Arrastrá para reordenar","Drag to reorder","Arraste para reordenar","拖动排序").ToUpperInvariant(),856,585,665,33,17,Oro,Derecha);
            if(desplazarDisponibles)
            {
                RectTransform Navegar(int delta)
                {
                    var r=Caja(pagina,"Navegar disponibles",delta<0?686:858,580,54,42);
                    Control(r,()=>MoverDisponibles(Mathf.RoundToInt(indiceVisibleDisponibles)+delta*PorPagina,true),
                        delta<0?T("Anteriores","Previous","Anteriores","上一组"):T("Siguientes","Next","Próximos","下一组"));
                    VincularPagina(r,delta);
                    Texto(r,delta<0?"<":">",0,0,54,42,36,Oro,Centro);
                    return r;
                }
                atras=Navegar(-1);adelante=Navegar(1);
                rango=Texto(pagina,"",744,584,110,36,20,Suave,Centro);
            }
            else if(ultima>0)
            {
                void Paginar(int delta)
                {
                    int nueva=indicePagina+delta;
                    if(nueva<0||nueva>ultima)return;
                    var r=Caja(pagina,"Página",delta<0?686:858,580,54,42);
                    Control(r,()=>{indicePagina=nueva;focoAlDibujar=disponibles[nueva*PorPagina].id;Dibujar();});
                    VincularPagina(r,delta);
                    Texto(r,delta<0?"‹":"›",0,0,54,42,36,Oro,Centro);
                }
                Paginar(-1);Paginar(1);
                Texto(pagina,(indicePagina+1)+" / "+(ultima+1),744,584,110,36,20,Suave,Centro);
            }
            int inicio=Refuerzos?indicePagina*PorPagina:0;
            int total=desplazarDisponibles?disponibles.Count:Mathf.Min(PorPagina,disponibles.Count-inicio);
            if(total==0)Texto(pagina,T("Sin reservas","No reserves","Sem reservas","无后备人员"),76,647,1448,74,24,Suave,Centro);
            for(int j=0;j<total;j++)
            {
                int orden=inicio+j;
                var item=disponibles[orden];
                bool cola=Refuerzos&&!SoloTitular(item);
                int columnasDisponibles=Refuerzos?total:PorPagina;
                float ancho=1448f/columnasDisponibles-32f*(columnasDisponibles-1)/columnasDisponibles;
                var r=Caja(contenedorCartas,"Reserva "+(orden+1),
                    (desplazarDisponibles?0:76)+j*(ancho+32),desplazarDisponibles?0:636,ancho,112);
                var baseCarta=r.gameObject.AddComponent<Image>();
                baseCarta.color=new Color32(32,24,25,248);
                Imagen(r,"Luz de reserva",-2,0,ancho*.72f,112,Resources.Load<Sprite>("Ascua/Luz"),new Color(.69f,.38f,.19f,.16f));
                Marco(r,Hilo);
                Sprite foto=item.retrato;
                var miliciano=item.EsMiliciano?Milicia.ObtenerPorId(item.idMiliciano):null;
                if(miliciano!=null)foto=VistaMilicia.Retrato(miliciano.Tipo);
                else if(item.esIconoMilicia && item.prefabRefuerzo)
                {
                    var prefabs=menu.scAdministradorEscenas.ContenedorPrefabsBatalla;
                    var retrato=Resources.Load<Sprite>("Enemigos48/"+(item.prefabRefuerzo==prefabs.Miliciano2?"Miliciano2":"Miliciano1")+"/A/Retrato");
                    if(retrato)foto=retrato;
                }
                var marco=Caja(r,"Miniatura",29,13,79,85);
                if(miliciano!=null)
                {
                    Imagen(marco,"Escudo",0,0,79,85,VistaMilicia.Escudo,Color.white);
                    var imagen=Imagen(marco,"Retrato",6,6,67,65,foto,Color.white);
                    imagen.preserveAspect=true;
                    EspejoRetratoUI.Aplicar(imagen);
                }
                else
                {
                Imagen(marco,"Sombra",0,0,79,85,null,new Color32(37,23,18,255));
                Imagen(marco,"Reflejo",0,0,79,85,Resources.Load<Sprite>("Ascua/Luz"),new Color(.75f,.49f,.3f,.5f));
                if(foto)
                {
                    marco.gameObject.AddComponent<RectMask2D>();
                    float alto=Mathf.Max(85,79*foto.rect.height/Mathf.Max(1,foto.rect.width));
                    var imagen=Imagen(marco,"Retrato",0,0,79,alto,foto,Color.white);
                    imagen.preserveAspect=true;
                    EspejoRetratoUI.Aplicar(imagen);
                }
                Marco(marco,new Color(.68f,.49f,.31f,.56f));
                }
                if(cola)
                {
                    var medalla=Papel(r,"AscuaOrla",9,5,36,36);
                    Texto(medalla.transform,(orden+1).ToString(),0,0,36,36,20,Claro,Centro);
                    if(j<total-1&&!SoloTitular(disponibles[orden+1]))Texto(r,"›",ancho,32,32,46,31,Oro,Centro);
                    for(int k=0;k<6;k++)Rombo(r,ancho-29+k%2*7,49+k/2*7,3,Oro);
                }
                string nombre=item.EsPersonaje||item.EsMiliciano?item.nombreVisible:VistaCampaniaUI.T(item.nombreVisible);
                Texto(r,nombre,123,20,ancho-161,39,26);
                string nota=null;
                if(SoloTitular(item))
                {
                    string solo=T("De guardia · Solo inicio","On guard · Starter only","De guarda · Só no início","警戒 · 仅首发");
                    Texto(r,solo,123,57,ancho-135,20,16,Oro);
                    AyudaEstados(r,123,57,ancho-135,20,TextoGuardia(item.personaje));
                    nota=solo+"   ·   "+Estados(item.personaje,r,123+(ancho-158)/2,77,ancho-158,false,34);
                }
                else if(miliciano!=null)
                {
                    nota=VistaMilicia.Detalle(miliciano.Tipo);
                    var posicion=MiliciaBalance.ObtenerColumnaInicial(miliciano.Tipo)==3?
                        T("Frente","Front","Frente","前排"):T("Fondo","Rear","Fundo","后排");
                    VistaMilicia.Insignia(r,121,57,33);
                    Texto(r,T("Milicia","Militia","Milícia","民兵")+" · "+posicion,158,58,ancho-191,32,18,Oro);
                }
                else if(item.EsPersonaje)nota=Estados(item.personaje,r,123+(ancho-158)/2,58,ancho-158,false);
                else
                {
                    nota=T("Solo como refuerzo","Reinforcement only","Apenas como reforço","仅限援军");
                    Texto(r,item.esIconoMilicia?T("Milicia","Militia","Milícia","民兵"):nota,123,58,ancho-152,32,18,Suave);
                }
                Vincular(r,item.id,foto,null,nota);
                if(desplazarDisponibles)botonesVisibles.Add(r.GetComponent<Button>());
                if(item.EsPersonaje && item.personaje.IDClase==4)
                    TutorialTarget.Vincular(r,"tut_empezacombate1");
                if(item.EsPersonaje)FichaPersonajeCampania.AñadirHover(r.gameObject,item.personaje);
            }
            if(desplazarDisponibles)
            {
                MoverDisponibles(indiceVisibleDisponibles);
                desplazamiento.onValueChanged.AddListener(posicion=>{
                    if(!desplazamiento || !desplazamiento.isActiveAndEnabled)return;
                    indiceVisibleDisponibles=Mathf.Clamp01(posicion.x)*maxDesplazamiento;
                    ActualizarDisponiblesVisibles();
                });
            }
        }

        ScrollRect CrearDesplazamientoDisponibles(int total,out RectTransform contenido)
        {
            const float anchoFila=1448f, altoFila=112f, paso=370f;
            var vista=Caja(pagina,"Desplazamiento de disponibles",76,636,anchoFila,altoFila);
            vista.gameObject.AddComponent<RectMask2D>();
            contenido=Caja(vista,"Disponibles completos",0,0,total*paso-32f,altoFila);
            contenido.anchorMin=contenido.anchorMax=contenido.pivot=new Vector2(0,1);
            contenido.anchoredPosition=Vector2.zero;
            var scroll=vista.gameObject.AddComponent<ScrollRect>();
            scroll.viewport=vista;
            scroll.content=contenido;
            scroll.horizontal=true;
            scroll.vertical=false;
            scroll.inertia=false;
            scroll.scrollSensitivity=54f;
            scroll.movementType=ScrollRect.MovementType.Clamped;

            var pista=Imagen(pagina,"Barra de disponibles",76,753,anchoFila,20,null,new Color32(32,23,19,245),true);
            Marco(pista.rectTransform,Hilo);
            var zona=Caja(pista.transform,"Área de arrastre",4,2,anchoFila-8,16);
            zona.anchorMin=Vector2.zero;zona.anchorMax=Vector2.one;
            zona.offsetMin=new Vector2(4,2);zona.offsetMax=new Vector2(-4,-2);
            var manija=Imagen(zona,"Manija",0,0,0,0,null,Color.clear,true);
            var tirador=Imagen(manija.transform,"Tirador",0,0,26,4,null,new Color32(185,135,78,255));
            tirador.rectTransform.anchorMin=tirador.rectTransform.anchorMax=tirador.rectTransform.pivot=new Vector2(.5f,.5f);
            tirador.rectTransform.anchoredPosition=Vector2.zero;
            var barra=pista.gameObject.AddComponent<Scrollbar>();
            barra.targetGraphic=tirador;
            barra.handleRect=manija.rectTransform;
            barra.direction=Scrollbar.Direction.LeftToRight;
            barra.size=anchoFila/(total*paso-32f);
            barra.navigation=new Navigation{mode=Navigation.Mode.None};
            barra.interactable=!menu.bloqueoComenzarBatalla;
            scroll.horizontalScrollbar=barra;
            return scroll;
        }

        static void VincularPagina(RectTransform control,int delta)
        {
            AtajoBotonMando.Asignar(control.gameObject,delta<0?GlifoMando.HombroIzq:GlifoMando.HombroDer,
                new Vector2(delta<0?0:1,1));
        }

        void Vincular(RectTransform r,string id,Sprite sprite,Image halo,string detalle,Action quitarConBotonDerecho=null)
        {
            var zona=Control(r,()=>Elegir(id),detalle);
            if(focoAlDibujar==id)AtajoBotonMando.Enfocar(r);
            zona.destino=id;
            zona.quitarConBotonDerecho=quitarConBotonDerecho;
            var fondoCarta=r.GetComponent<Image>();
            Color baseColor=fondoCarta.color;
            var pulso=halo?HaloBatalla.Crear(halo):null;
            var reflejo=halo?null:Imagen(r,"Reflejo",0,0,r.rect.width,r.rect.height,
                Resources.Load<Sprite>("Ascua/Luz"),new Color(1,.68f,.28f));
            if(reflejo)reflejo.canvasRenderer.SetAlpha(0);
            void Iluminar(bool foco)
            {
                bool activo=foco||elegido==id;
                if(pulso)pulso.enFoco=activo;
                else
                {
                    fondoCarta.color=activo?new Color32(90,56,35,255):baseColor;
                    reflejo.CrossFadeAlpha(activo?.21f:0,.16f,true);
                }
            }
            zona.foco+=Iluminar;Iluminar(false);
            zona.mover=e=>{
                if(!sprite||menu.bloqueoComenzarBatalla)return;
                if(!fantasma)
                {
                    Sonar("Pulso");
                    fantasma=Imagen(pagina,"Arrastre",0,0,96,106,sprite,Color.white);
                    fantasma.preserveAspect=true;
                }
                if(RectTransformUtility.ScreenPointToLocalPointInRectangle(pagina,e.position,e.pressEventCamera,out var pos))
                    fantasma.rectTransform.localPosition=pos;
            };
            zona.soltar=otro=>{
                if(fantasma)Destroy(fantasma.gameObject);
                fantasma=null;
                if(otro!=null&&otro!=id&&!menu.bloqueoComenzarBatalla)Intercambiar(id,otro);
            };
        }

        void QuitarTitularConBotonDerecho(int i)
        {
            if(menu.bloqueoComenzarBatalla || !menu.ObtenerPersonajeEnSlot(i))return;
            elegido=null;
            menu.VaciarPosicionFormacion(i);
        }

        int BuscarPuesto(string id)
        {
            for(int i=0;i<menu.ObtenerLimiteAliadosVisual();i++)if(id==Slot(i))return i;
            return -1;
        }
        void Elegir(string id)
        {
            int i=BuscarPuesto(id);
            if(elegido==id)
            {
                elegido=null;
                if(i>=0 && !menu.EsPosicionVacia(i))menu.VaciarPosicionFormacion(i);
                else Dibujar();
                return;
            }
            if(elegido!=null){Intercambiar(elegido,id);return;}
            var item=disponibles.Find(x=>x.id==id);
            int libre=menu.ObtenerIndicePrimerSlotLibre(menu.ObtenerLimiteAliadosVisual());
            if(item!=null && item.EsMiliciano && libre>=0){menu.SeleccionarMiliciano(item.idMiliciano);return;}
            if(item!=null&&item.EsPersonaje&&libre>=0)
            {
                bool guiado=TutorialDirector.Instance && TutorialDirector.Instance.CurrentStepId=="prebatalla2";
                int antes=guiado ? menu.ParticipantesTutorial : 0;
                menu.Seleccionar(item.personaje);
                if(guiado && menu.ParticipantesTutorial>antes)
                    TutorialEvents.Emit("ui.pjpostbat1_presionado",menu.gameObject);
                return;
            }
            elegido=id;focoAlDibujar=id;Dibujar();
        }

        void Intercambiar(string a,string b)
        {
            elegido=null;
            int i=BuscarPuesto(a),j=BuscarPuesto(b);
            if(i<0&&j>=0){Intercambiar(b,a);return;}
            var reservas=menu.ordenRefuerzosCaravana;
            if(i>=0&&j>=0)
            {
                Sonar("Ruta");
                menu.IntercambiarPosicionesFormacion(i,j);
                return;
            }
            else if(i>=0)
            {
                var item=disponibles.Find(x=>x.id==b);
                if(item==null||(!item.EsPersonaje&&!item.EsMiliciano)){Dibujar();Aviso(T("Solo como refuerzo","Reinforcement only","Apenas como reforço","仅限援军"));return;}
                if(item.EsMiliciano && (!menu.PermiteMilicianosEnFormacion() || !Milicia.Existe(item.idMiliciano))){Dibujar();return;}
                // La reserva que sale del despliegue hereda el lugar en la cola del que entra.
                int puesto=Refuerzos?reservas.IndexOf(item):-1;
                if(puesto>=0)
                {
                    var sale=menu.ObtenerPersonajeEnSlot(i);
                    var soldado=menu.ObtenerMilicianoEnPosicion(i);
                    if(sale)reservas[puesto]=menu.CrearRefuerzoCaravanaDesdePersonaje(sale);
                    else if(soldado!=null)reservas[puesto]=menu.CrearReservaMiliciano(soldado);
                }
                if(item.EsMiliciano)
                {
                    Sonar("Ruta");
                    menu.AsignarMilicianoEnPosicion(i,item.idMiliciano);
                    return;
                }
                menu.AsignarPersonajeEnSlot(i,item.personaje);
            }
            else
            {
                if(!Refuerzos){Dibujar();return;}
                int desde=reservas.FindIndex(x=>x.id==a),hasta=reservas.FindIndex(x=>x.id==b);
                if(desde<0||hasta<0||SoloTitular(reservas[desde])||SoloTitular(reservas[hasta])){Dibujar();return;}
                var item=reservas[desde];reservas.RemoveAt(desde);reservas.Insert(hasta,item);
            }
            Sonar("Ruta");
            menu.ActualizarLista();
        }

        void Pie(int titulares)
        {
            Regla(778);
            if(bajas.Count>0)
            {
                var p=bajas[0];
                Imagen(pagina,"Camilla",78,805,48,48,Resources.Load<Sprite>("Imagenes/camp_camilla"),Color.white);
                string estado=p.EstaEnCamilla?T("En camilla","On a stretcher","Na maca","担架上"):
                    p.EstaMoribundo?T("Moribundo","Dying","À beira da morte","濒死"):T("Sin fuerzas","Exhausted","Exausto","力竭");
                Texto(pagina,p.sNombre+" · "+estado+(bajas.Count>1?"  +"+(bajas.Count-1):""),139,794,372,37,23);
                Texto(pagina,T("Fuera de combate","Unavailable","Fora de combate","无法参战"),139,829,370,30,20,Suave);
                string lista=string.Join(" · ",bajas.ConvertAll(x=>x.sNombre));
                Control(Caja(pagina,"Bajas",74,793,440,68),()=>Aviso(lista),lista);
            }
            string aviso="",detalle="";
            if(Recibida)
            {
                aviso=T("Sorprendidos","Surprised","Surpreendidos","受到突袭");
                detalle=T("−3 Iniciativa, −2 AP y −2 Defensa durante una ronda.","−3 Initiative, −2 AP and −2 Defense for one round.","−3 Iniciativa, −2 PA e −2 Defesa por uma rodada.","首轮先攻 −3、行动点 −2、防御 −2。");
            }
            else if(Propia)
            {
                aviso=T("Ventaja inicial","Opening advantage","Vantagem inicial","先手优势");
                detalle=T("Los enemigos empiezan sorprendidos.","Enemies start surprised.","Os inimigos começam surpreendidos.","敌人开局受到突袭。");
            }
            else if(Defensa)
            {
                aviso=T("Si perdés la defensa","If the defense fails","Se perder a defesa","防御失败");
                detalle=Campamento?T("Perdés el campamento.","The camp is lost.","O acampamento será perdido.","营地将丢失。"):
                    T("La caravana será destruida.","The caravan will be destroyed.","A caravana será destruída.","商队将被摧毁。");
            }
            Texto(pagina,aviso,530,793,610,35,24,Propia?Verde:Rojo);
            Texto(pagina,detalle,530,829,610,30,20,Suave);
            var iniciar=Papel(pagina,"SelloContinuar",1184,800,340,67);
            Marco(iniciar.rectTransform,Oro);
            string accion=Campamento?T("Defender el campamento","Defend the camp","Defender o acampamento","保卫营地"):
                Defensa?T("Defender la caravana","Defend the caravan","Defender a caravana","保卫商队"):
                T("Comenzar batalla","Start battle","Começar batalha","开始战斗");
            Texto(iniciar.transform,accion,24,0,292,67,27,Marfil,Centro);
            Rombo(iniciar.transform,20,33,6,Oro);Rombo(iniciar.transform,320,33,6,Oro);
            var toque=Control(iniciar.rectTransform,menu.ComenzarBatalla);
            AtajoBotonMando.Principal(toque);
            TutorialTarget.Vincular(iniciar.rectTransform,"tut_empezacombate2");
            var brillo=Imagen(iniciar.transform,"Brillo",0,0,340,67,null,new Color(1,.73f,.39f));
            brillo.canvasRenderer.SetAlpha(0);
            toque.foco+=activo=>brillo.CrossFadeAlpha(activo?.13f:0,.14f,true);
            if(Defensa && titulares>0 && titulares<menu.ObtenerLimiteAliadosVisual() && disponibles.Exists(r=>r.EsPersonaje))
            {
                indicacion=T("Los puestos vacíos se completan automáticamente. Quienes no estén de guardia pueden quedar sorprendidos.",
                    "Empty slots fill automatically. Heroes off guard may be surprised.",
                    "Vagas são preenchidas automaticamente. Heróis fora da guarda podem ser surpreendidos.",
                    "空位会自动补齐。未警戒的英雄可能受到突袭。");
                Aviso(null);
            }
            if(!menu.PuedeComenzarBatalla()||menu.bloqueoComenzarBatalla)
            {
                toque.GetComponent<Button>().interactable=false;
                iniciar.gameObject.AddComponent<CanvasGroup>().alpha=.46f;
            }
        }
    }
}

// Sólo captura el hover. El clic y el arrastre siguen llegando a la ficha.
internal sealed class AyudaGuardiaBatalla : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler
{
    internal string texto;
    public void OnPointerEnter(PointerEventData e)
    {
        if(e.dragging)return;
        var ficha=GetComponentInParent<HoverVistaCampania>();
        if(ficha){ficha.Suspendido=true;ficha.Ocultar();}
        if(TooltipStats.Instance)TooltipStats.Instance.Mostrar(this,texto,e.position,true);
    }
    public void OnPointerExit(PointerEventData e)
    {
        Ocultar();
        var ficha=GetComponentInParent<HoverVistaCampania>();
        var destino=e.pointerCurrentRaycast.gameObject;
        if(ficha && destino && destino.transform.IsChildOf(ficha.transform))ficha.OnPointerEnter(e);
    }
    void OnDisable()=>Ocultar();
    void Ocultar()
    {
        var ficha=GetComponentInParent<HoverVistaCampania>();
        if(ficha)ficha.Suspendido=false;
        if(TooltipStats.Instance)TooltipStats.Instance.OcultarDe(this);
    }
}

internal sealed class HaloBatalla : MonoBehaviour
{
    Image aro,luz;
    GiroAroPuestoLibre giroFijo;
    float intensidad,giro;
    internal bool enFoco,habilitado=true;
    internal float revelado;
    internal Color tono=new Color(1,.68f,.28f);

    RectTransform retrato;
    TMP_Text nombre;
    Vector2 origen;
    internal void Vincular(RectTransform imagen,TMP_Text etiqueta)
    {
        retrato=imagen;nombre=etiqueta;origen=imagen.anchoredPosition;
    }

    internal static HaloBatalla Crear(Image aro,Image luz=null)
    {
        var efecto=aro.gameObject.AddComponent<HaloBatalla>();
        efecto.aro=aro;
        efecto.giroFijo=aro.GetComponent<GiroAroPuestoLibre>();
        if(!luz)
        {
            luz=Imagen(aro.transform.parent,"Resplandor",0,0,382,382,Resources.Load<Sprite>("Ascua/Luz"),Color.clear);
            luz.rectTransform.anchoredPosition=aro.rectTransform.anchoredPosition;
            luz.transform.SetSiblingIndex(aro.transform.GetSiblingIndex());
        }
        efecto.luz=luz;
        return efecto;
    }

    void LateUpdate()
    {
        bool activo=enFoco && habilitado;
        if(!activo && intensidad==0 && revelado==0 && aro.color.a==0)return;
        intensidad=Mathf.MoveTowards(intensidad,activo?1:0,Time.unscaledDeltaTime/(activo?.18f:.24f));
        giro=Mathf.Repeat(giro+14f*Time.unscaledDeltaTime,360f);
        float foco=Mathf.SmoothStep(0,1,intensidad);
        if(retrato)
        {
            retrato.anchoredPosition=origen+Vector2.up*(8*foco);
            nombre.color=Color.Lerp(LibroUI.Marfil,new Color32(255,222,157,255),foco);
        }
        float brillo=Mathf.Max(revelado*.85f,foco*.8f);
        aro.color=new Color(1,.88f,.65f,brillo);
        if(giroFijo)giroFijo.Angulo(giro);
        else aro.rectTransform.localRotation=Quaternion.Euler(0,0,giro);
        var c=tono;
        c.a=Mathf.Max(.53f*revelado,foco*.19f);
        luz.color=c;
    }
}

internal sealed class GiroAroPuestoLibre : BaseMeshEffect
{
    float angulo;

    internal void Angulo(float grados)
    {
        if(angulo==grados)return;
        angulo=grados;
        graphic.SetVerticesDirty();
    }

    public override void ModifyMesh(VertexHelper vertices)
    {
        if(!IsActive() || angulo==0)return;
        // El astrolabio usa una textura completa. Girar el muestreo, no el cuadro de UI.
        float rad=angulo*Mathf.Deg2Rad;
        float seno=Mathf.Sin(rad),coseno=Mathf.Cos(rad);
        UIVertex vertice=default;
        for(int i=0;i<vertices.currentVertCount;i++)
        {
            vertices.PopulateUIVertex(ref vertice,i);
            var uv=vertice.uv0;
            float x=uv.x-.5f,y=uv.y-.5f;
            vertice.uv0=new Vector4(.5f+coseno*x+seno*y,.5f-seno*x+coseno*y,uv.z,uv.w);
            vertices.SetUIVertex(vertice,i);
        }
    }
}

internal sealed class BotonFormacion : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,
    ISelectHandler,IDeselectHandler,IPointerClickHandler,IBeginDragHandler,IDragHandler,IEndDragHandler
{
    internal string destino;
    internal Action<bool> foco;
    internal Action<PointerEventData> mover;
    internal Action<string> soltar;
    internal Action quitarConBotonDerecho;
    internal bool arrastrando;
    public void OnPointerEnter(PointerEventData e)=>foco?.Invoke(true);
    public void OnPointerExit(PointerEventData e)=>foco?.Invoke(false);
    public void OnSelect(BaseEventData e){if(!(e is PointerEventData))foco?.Invoke(true);}
    public void OnDeselect(BaseEventData e)=>foco?.Invoke(false);
    public void OnPointerClick(PointerEventData e)
    {
        if(!arrastrando && e.button==PointerEventData.InputButton.Right)quitarConBotonDerecho?.Invoke();
    }
    public void OnBeginDrag(PointerEventData e)
    {
        if(mover==null||e.button!=PointerEventData.InputButton.Left)return;
        var ayuda=GetComponentInChildren<AyudaGuardiaBatalla>();
        if(ayuda && TooltipStats.Instance)TooltipStats.Instance.OcultarDe(ayuda);
        arrastrando=true;e.eligibleForClick=false;
    }
    public void OnDrag(PointerEventData e){if(arrastrando)mover(e);}
    public void OnEndDrag(PointerEventData e)
    {
        if(!arrastrando)return;
        arrastrando=false;
        var objeto=e.pointerCurrentRaycast.gameObject;
        soltar?.Invoke(objeto?objeto.GetComponentInParent<BotonFormacion>()?.destino:null);
    }
}

[DisallowMultipleComponent]
internal sealed class EspejoRetratoUI : BaseMeshEffect
{
    private readonly System.Collections.Generic.List<UIVertex> triangulos =
        new System.Collections.Generic.List<UIVertex>(24);

    internal static void Aplicar(Image imagen, bool espejar = true)
    {
        if (!imagen) return;
        if (!imagen.TryGetComponent(out EspejoRetratoUI efecto) && espejar)
            efecto = imagen.gameObject.AddComponent<EspejoRetratoUI>();
        if (efecto) efecto.enabled = espejar;
    }

    public override void ModifyMesh(VertexHelper vertices)
    {
        if (!IsActive() || vertices.currentVertCount == 0) return;
        triangulos.Clear();
        vertices.GetUIVertexStream(triangulos);
        float izquierda = float.PositiveInfinity;
        float derecha = float.NegativeInfinity;
        foreach (UIVertex vertice in triangulos)
        {
            izquierda = Mathf.Min(izquierda, vertice.position.x);
            derecha = Mathf.Max(derecha, vertice.position.x);
        }

        // Espejar la imagen sobre su centro, sin mover el RectTransform ni tocar su sprite.
        for (int i = 0; i < triangulos.Count; i += 3)
        {
            UIVertex a = triangulos[i], b = triangulos[i + 1], c = triangulos[i + 2];
            a.position.x = izquierda + derecha - a.position.x;
            b.position.x = izquierda + derecha - b.position.x;
            c.position.x = izquierda + derecha - c.position.x;
            triangulos[i] = a;
            triangulos[i + 1] = c;
            triangulos[i + 2] = b;
        }
        vertices.Clear();
        vertices.AddUIVertexTriangleStream(triangulos);
    }
}
