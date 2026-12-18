using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public sealed partial class MargenAscua
{
    readonly List<Action> sincronizar=new();
    const TextAlignmentOptions Izq=TextAlignmentOptions.Left;
    int indiceFila;
    float y;
    void DibujarSeccion()
    {
        Quitar(ref desplegable);Quitar(ref contenido);Quitar(ref ayuda);
        medidas.RemoveAll(m=>!m.texto || !m.texto.gameObject.activeInHierarchy);
        filas.Clear();sincronizar.Clear();indiceFila=0;ayudaActual=null;
        contenido=Caja(marco,"Sección",800,450,1600,900);
        Texto(contenido,T(Secciones[seccion]),635,164,398,60,42,Marfil,true,Izq);
        Arte(contenido,"Linea",953,164,242,1,C(0xba915b,.57f));
        restablecer.gameObject.SetActive(seccion!=6 && seccion!=5);
        if(ui.PartidasMargen && seccion!=6)ui.PartidasMargen.gameObject.SetActive(false);
        Listas();
        y=217;
        switch(seccion)
        {
            case 0:
                Sub("La campaña|Campaign|Campanha|战役");
                Opciones("dif","viaje","bat","ene");
                y+=13;Sub("Interfaz y preferencias|Interface and preferences|Interface e preferências|界面与偏好");
                Opciones("dialogos","tele");
                Explicar("bat");
                break;
            case 1:
                Partes("Pantalla|Display|Tela|显示","Detalles|Details|Detalhes|细节");
                if(parte==0)
                {
                    Opcion("modo");
                    if(listas.TryGetValue("res",out var res)&&res.Length>0)Opcion("res");
                    Opciones("sync","fps","preset","brillo","post");
                    Explicar("brillo");
                }
                else{Opciones("aa","sombras","texturas","particulas","bloom","ao","dof");Explicar("aa");}
                break;
            case 2:
                Sub("Mezcla|Mixer|Mixagem|混音");Opciones("master","music","fx");
                y+=16;Sub("Reproducción|Playback|Reprodução|播放");Opcion("fondo");Explicar("master");break;
            case 3:Controles();break;
            case 4:
                Sub("Lectura y color|Reading and color|Leitura e cor|阅读与色彩");
                Opciones("letra","interfaz","contraste","filtro");
                y+=9;Sub("Movimiento y ayudas|Motion and hints|Movimento e dicas|动态与提示");
                Opciones("temblor","flash","vaiven","borde","tips");Explicar("letra");break;
            case 5:Idiomas();break;
            case 6:Partidas();break;
        }
        Sincronizar();
    }
    void Sub(string titulo)
    {
        Arte(contenido,"Destello",443,y+17,14,14,Claro);
        var t=Texto(contenido,T(titulo).ToUpperInvariant(),662,y+17,393,33,18,Oro,true,Izq);
        t.characterSpacing=8;
        Arte(contenido,"Linea",965,y+17,216,1,C(0xba915b,.48f));
        y+=44;
    }
    void Partes(params string[] opciones)
    {
        float w=opciones.Length==2?138:132;
        for(int i=0;i<opciones.Length;i++)
        {
            int n=i;
            var b=Boton(contenido,"Grupo "+i,436+(i+.5f)*w,y+21,w-5,42,()=>{
                parte=n;pagina=0;DibujarSeccion();
            });
            Texto(b.transform,T(opciones[i]),(w-5)/2,19,w-12,36,21,i==parte?Claro:Tenue,true);
            if(i==parte)Arte(b.transform,null,(w-5)/2,41,w-20,1.6f,Oro);
        }
        y+=62;
    }
    void Opciones(params string[] ids){foreach(string id in ids)Opcion(id);}
    string Motivo(string id)
    {
        if(id=="ene"&&!Si("bat"))return T("Elegí Rápida o Muy rápida en Velocidad de combate.|Choose Fast or Very fast for combat speed.|Escolha Rápida ou Muito rápida no combate.|请将战斗速度设为快速或极快。");
        if(!Si("post")&&(id is "aa" or "bloom" or "ao" or "dof" or "contraste" or "filtro"))
            return T("Activá Postprocesado en Gráficos.|Enable post-processing in Graphics.|Ative o pós-processamento em Gráficos.|请在图像中启用后期处理。");
        return null;
    }
    void Explicar(string id)
    {
        var c=Catalogo[id];
        Mostrar(id,T(c.nombre),T(c.ayuda),c.icono,Motivo(id));
    }
    void Mostrar(string id,string titulo,string mensaje,string icono,string aviso=null)
    {
        if(ayudaActual==id||modal||desplegable)return;
        ayudaActual=id;
        if(!ayuda)
        {
            ayuda=Caja(marco,"Ayuda",1339,439,387,338);
            Arte(ayuda,"Luz",193,169,572,552,C(0x090804,.96f));
            Arte(ayuda,null,193,169,387,338,C(0x100d09,.88f));
            foreach(int i in new[]{0,338})
            {
                Arte(ayuda,null,193,i,387,1,C(0xba915b,.65f));
                Arte(ayuda,"Destello",193,i,27,27,Claro);
            }
            medallon=Arte(ayuda,null,193,66,94,94,Oro);
            nombre=Texto(ayuda,"",193,153,359,72,25,Claro,true,TextAlignmentOptions.Center,true);
            Arte(ayuda,"Separador",193,194,200,16,Claro);
            detalle=Texto(ayuda,"",193,262,344,112,21,Marfil,false,TextAlignmentOptions.Center,true);
        }
        medallon.sprite=Pieza("Margen/Medallon_"+icono);
        nombre.text=titulo;
        detalle.text=mensaje+(string.IsNullOrEmpty(aviso)?"":"\n<color=#dfb474>"+aviso+"</color>");
        tiempoAyuda=Time.unscaledTime;
    }
    RectTransform Fila(string id,string etiqueta,float h,Action mostrar,Action clic=null,float ancho=339)
    {
        var b=Boton(contenido,id,755,y+h/2,638,h,clic,mostrar);
        var r=(RectTransform)b.transform;
        if(clic==null)b.GetComponent<FocoMargen>().pulsar=null;
        var tinta=Arte(r,"Pincel",319,h/2,666,h-2,Color.clear);
        Arte(r,null,319,h-.5f,638,1,C(0xdfb474,.13f));
        var t=Texto(r,etiqueta,ancho/2,h/2,ancho-3,h-4,23,Marfil,false,Izq,true);
        float f=0;
        filas.Add(dt=>{
            float fin=ayudaActual==id?1:0;
            f=Reducir?fin:Mathf.MoveTowards(f,fin,dt*5);
            tinta.color=C(0xffffff,.21f*f);
            t.color=Color.Lerp(b.interactable?Marfil:Tenue,Claro,f);
            t.rectTransform.anchoredPosition=new Vector2(ancho/2+7*Curva(f),-h/2);
        });
        Animar(r,indiceFila++*.026f,filas);
        y+=h;
        return r;
    }
    void Opcion(string id)
    {
        bool lista=listas.ContainsKey(id);
        bool barra=Rangos.TryGetValue(id,out var rango);
        float alto=seccion==4?48:56;
        float pos=y;
        var r=Fila(id,T(Catalogo[id].nombre),alto,()=>Explicar(id),()=>{
            if(Motivo(id)!=null||barra)return;
            Explicar(id);
            if(lista)ElegirLista(id,pos);
            else Elegir(id,Si(id)?0:1);
        },barra?343:lista?385:438);
        var mando=Caja(r,"Control",498,alto/2,280,48);
        var estado=Grupo(mando);
        var boton=r.GetComponent<Button>();
        sincronizar.Add(()=>{
            boton.interactable=Motivo(id)==null;
            estado.alpha=boton.interactable?1:.45f;
        });
        if(lista)
        {
            Arte(mando,"Margen/Campo",165,24,230,38,Color.white);
            var t=Texto(mando,"",160,24,178,34,21,Claro,false,Izq);
            sincronizar.Add(()=>t.text=listas[id][Mathf.Clamp(Valor(id),0,listas[id].Length-1)]);
            var flecha=Caja(mando,"Desplegar",257,24,20,20);
            foreach(int lado in new[]{-1,1})
                Arte(flecha,null,10+4*lado,10,12,1.7f,Oro).rectTransform.localRotation=Quaternion.Euler(0,0,45*lado);
            float giro=0;
            filas.Add(dt=>{
                float destino=desplegable&&listaAbierta==id?1:0;
                giro=Reducir?destino:Mathf.MoveTowards(giro,destino,dt*5);
                flecha.localRotation=Quaternion.Euler(0,0,180*Curva(giro));
            });
        }
        else if(barra)
        {
            var t=Texto(mando,"",250,24,64,41,21,Claro,false,TextAlignmentOptions.Right);
            TipografiaInterfaz.Asignar(t,TipografiaInterfaz.Detalle);
            var area=Caja(mando,"Deslizador",109,24,222,42);
            var slider=area.gameObject.AddComponent<Slider>();
            slider.minValue=rango.min;slider.maxValue=rango.max;slider.wholeNumbers=true;
            slider.transition=Selectable.Transition.None;
            Arte(area,null,111,21,222,42,Color.clear,true);
            Arte(area,null,111,21,194,4,C(0x524839));
            var carril=Caja(area,"Recorrido",111,21,194,4);
            var relleno=Arte(carril,null,97,2,194,4,Oro).rectTransform;
            relleno.offsetMin=relleno.offsetMax=Vector2.zero;
            slider.fillRect=relleno;
            var asa=Arte(carril,"Foco",0,2,31,31,Claro);
            asa.rectTransform.anchoredPosition=Vector2.zero;
            slider.handleRect=asa.rectTransform;slider.targetGraphic=asa;
            slider.SetValueWithoutNotify(Valor(id));t.text=Valor(id)+" %";
            slider.onValueChanged.AddListener(x=>{
                actual[id]=Mathf.RoundToInt(x);t.text=Valor(id)+" %";Explicar(id);
                Previsualizar(id);
                EstadoAplicar();
            });
            var evento=area.gameObject.AddComponent<FinMargen>();
            evento.fin=()=>Sonar("Pulso");
            evento.foco=()=>Explicar(id);
        }
        else
        {
            var t=Texto(mando,"",138,24,92,40,21,Claro,false,TextAlignmentOptions.Right);
            var pista=Arte(mando,"Margen/Interruptor",239,24,72,18,Oro);
            var halo=Arte(mando,"Luz",0,24,64,61,Color.clear);
            var asa=Arte(mando,"Rombo",0,24,33,33,Color.white);
            float valor=Valor(id);
            sincronizar.Add(()=>t.text=Si(id)?T("Sí|On|Sim|开"):T("No|Off|Não|关"));
            filas.Add(dt=>{
                valor=Reducir?Valor(id):Mathf.MoveTowards(valor,Valor(id),dt*4.4f);
                float a=Curva(valor);
                t.color=Color.Lerp(Tenue,Claro,a);pista.color=Color.Lerp(C(0x524a40),C(0xc87a39),a);
                asa.rectTransform.anchoredPosition=halo.rectTransform.anchoredPosition=new Vector2(213+a*52,-24);
                halo.color=C(0xf69f35,.74f*a);
                asa.color=Color.Lerp(C(0xb1aba0),Color.white,a);
            });
        }
    }
    void PrevisualizarTexto()
    {
        foreach(var m in medidas)if(m.texto)AjustarTexto(m.texto,m.tamano);
    }
    void AjustarTexto(TMP_Text texto,float baseActual)
    {
        float maximo=baseActual*Valor("letra")/Mathf.Max(1,inicio["letra"]);
        texto.fontSizeMin=maximo*.72f;
        texto.fontSize=texto.fontSizeMax=maximo;
    }
    string listaAbierta;
    void ElegirLista(string id,float pos,int desde=0)
    {
        Quitar(ref desplegable);
        medidas.RemoveAll(m=>!m.texto || !m.texto.gameObject.activeInHierarchy);
        listaAbierta=id;
        var opciones=listas[id];
        int n=opciones.Length;
        int cantidad=Mathf.Min(n-desde,8);
        bool larga=n>8;
        float alto=18+cantidad*43+(larga?43:0);
        desplegable=Caja(marco,"Selector",800,450,1600,900);
        var cancelar=Boton(desplegable,"Cerrar",800,450,12000,8000,()=>Quitar(ref desplegable),null,"Cierre");
        cancelar.navigation=new Navigation{mode=Navigation.Mode.None};
        float altoFila=seccion==4?48:56;
        float debajo=pos+altoFila+4;
        float arriba=debajo+alto<=775 || pos-alto-4<16 ? Mathf.Min(debajo,884-alto) : pos-alto-4;
        var caja=Arte(desplegable,null,947,arriba+alto/2,254,alto,C(0x14110d,.997f),true).rectTransform;
        Arte(caja,null,127,0,254,1,Oro);Arte(caja,null,127,alto,254,1,Oro);
        for(int i=0;i<cantidad;i++)
        {
            int j=i+desde;
            var b=Boton(caja,"Valor "+j,127,30+i*43,236,42,()=>{Quitar(ref desplegable);Elegir(id,j);});
            bool marca=Valor(id)==j;
            if(marca)Arte(b.transform,"Foco",17,21,25,25,Claro);
            Texto(b.transform,opciones[j],130,21,192,39,21,marca?Claro:Marfil,false,Izq);
            b.interactable=id!="preset"||j!=5;
            if(!b.interactable)Grupo(b.transform).alpha=.55f;
        }
        if(larga)
        {
            var siguiente=Boton(caja,"Más",127,alto-26,232,40,()=>ElegirLista(id,pos,desde+8>=n?0:desde+8));
            Texto(siguiente.transform,(desde/8+1)+" / "+((n+7)/8)+"    ›",116,20,192,39,21,Oro);
        }
        Animar(caja,0,filas);
    }
    void Sincronizar()
    {
        bool personalizado=Distinto("aa")||Distinto("sombras")||Distinto("texturas")||Distinto("particulas")||
            Distinto("bloom")||Distinto("ao")||Distinto("dof");
        actual["preset"]=personalizado?5:perfil>=0?perfil:inicio["preset"];
        foreach(var f in sincronizar)f();
        EstadoAplicar();
        if(ayudaActual!=null&&Catalogo.ContainsKey(ayudaActual))
        {
            string id=ayudaActual;ayudaActual=null;Explicar(id);
        }
    }
    void EstadoAplicar()
    {
        aplicar.interactable=Pendientes();
        Grupo(aplicar.transform).alpha=aplicar.interactable?1:.57f;
    }
}
internal sealed class FinMargen:MonoBehaviour,IPointerUpHandler,ISelectHandler
{
    internal Action fin,foco;
    public void OnPointerUp(PointerEventData e)=>fin?.Invoke();
    public void OnSelect(BaseEventData e)=>foco?.Invoke();
}
