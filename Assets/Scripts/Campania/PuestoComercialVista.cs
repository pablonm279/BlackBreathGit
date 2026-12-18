using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using static LibroUI;
using static BitacoraTextos;

public sealed class PuestoComercialVista : MonoBehaviour
{
    enum Seccion { Mejorar, Compra, Recursos }
    Seccion pagina;
    CampaignManager cm;
    Equipo Inventario => cm.scMenuPersonajes.scEquipo;
    RectTransform lienzo, panel, cab, cuerpo, detalle, aviso, ayuda, lista;
    CanvasGroup apertura, entrada, mensaje;
    TextMeshProUGUI tituloPanel, etiquetaOro, etiquetaPeso, etiquetaSalida, oro, peso, pie, noticia, explicacion;
    Image marco, barra;
    AudioSource voz;
    AudioClip forja;
    readonly float[] precios=new float[3];
    readonly RectTransform[] destellos=new RectTransform[14];
    readonly List<(Item pieza,string origen)> objetos=new();
    readonly List<Image> filas=new();
    Item elegido;
    int saldo, carga, limite;
    float inicio, cambio, ultimo=-10, destello=-10;
    bool usandoFicha, operando;
    const TextAlignmentOptions C=TextAlignmentOptions.Center, D=TextAlignmentOptions.MidlineRight, I=TextAlignmentOptions.MidlineLeft;
    static readonly Color marfil=Color32(0xf5e6ca), oroClaro=Color32(0xf4c988), suave=Color32(0xc6b199),
        verde=Color32(0xbad7a1), rojo=Color32(0xf38965), linea=new Color(.94f,.76f,.52f,.19f);
    static Color Color32(int n)=>new UnityEngine.Color32((byte)(n>>16),(byte)(n>>8),(byte)n,255);
    static string Salir=>T("Salir","Leave","Sair","离开");
    static string Recursos=>T("Recursos","Resources","Recursos","资源");
    static string Comprar=>T("Comprar","Buy","Comprar","购买");
    static string Vender=>T("Vender","Sell","Vender","出售");
    static string SinOro=>T("Oro insuficiente","Not enough gold","Ouro insuficiente","金币不足");
    static string Lleno=>T("Alforjas llenas","Inventory full","Alforjes cheios","背包已满");
    static string Maximo=>T("Máximo alcanzado","Maximum reached","Máximo atingido","已达上限");

    internal static PuestoComercialVista Crear(CampaignManager cm,TextMeshProUGUI oro)
    {
        var raiz=cm.goUIComercioNodo;
        var v=raiz.AddComponent<PuestoComercialVista>();
        v.cm=cm;
        if(raiz.TryGetComponent<Image>(out var fondo)) fondo.enabled=false;
        foreach(Transform t in raiz.transform)t.gameObject.SetActive(false);
        v.Construir();
        return v;
    }

    static TextMeshProUGUI Letra(Transform p,string s,float x,float y,float w,float h,float z,Color color,
        TextAlignmentOptions al=I,bool dato=false,bool varias=false)
    {
        var t=Texto(p,s,x,y,w,h,z,color,al,false,varias);
        TipografiaInterfaz.Asignar(t,dato?TipografiaInterfaz.Datos:TipografiaInterfaz.Nombre);
        return t;
    }
    static Image ArteNuevo(Transform p,string id,float x,float y,float w,float h)=>
        Imagen(p,id,x,y,w,h,Arte("Taller"+id),Color.white);
    static void Separar(Transform p,float x,float y,float w)=>Imagen(p,"Filete",x,y,w,1,null,linea);

    void Construir()
    {
        lienzo=(RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
        panel=Caja(transform,"El taller",0,0,1090,699);
        panel.anchorMin=panel.anchorMax=panel.pivot=Vector2.one*.5f;
        apertura=panel.gameObject.AddComponent<CanvasGroup>();
        marco=ArteNuevo(panel,"Marco",-40,-40,1170,779);
        Imagen(panel,"Superficie",0,0,1090,699,null,Color.clear,true);
        cab=Caja(panel,"PuestoCabecera",0,0,1090,699);
        var titulo=Letra(cab,"",118,27,492,61,34,marfil);
        tituloPanel=titulo;
        TipografiaInterfaz.Asignar(titulo,TipografiaInterfaz.Rotulo);
        titulo.fontStyle=FontStyles.SmallCaps|FontStyles.Bold;
        etiquetaOro=Letra(cab,"",689,32,65,17,14,suave,I,true);
        etiquetaOro.characterSpacing=9;
        oro=Letra(cab,"",689,48,61,31,26,oroClaro);
        etiquetaPeso=Letra(cab,"",797,35,73,31,19,marfil,I,true);
        peso=Letra(cab,"",870,35,113,31,19,marfil,D,true);
        Imagen(cab,"Capacidad",797,71,186,8,null,Color32(0x0b0806));
        barra=Imagen(cab,"Carga",797,71,0,7,null,oroClaro);
        Zona(cab,"Saldo",632,21,116,67,()=>T("Oro disponible","Available gold","Ouro disponível","可用金币")+" · "+saldo+"\n"+cm.txtDescripcionPuestoComercial.text);
        Zona(cab,"Peso",750,21,240,67,()=>carga+" / "+limite+"\n"+NotaPeso());
        var cerrar=Boton(cab,"btnSalir",996,32,50,50,Cerrar,()=>Salir);
        ArteNuevo(cerrar,"Cierre",7,7,36,36);
        var salir=Boton(cab,"SalirTaller",906,627,126,44,Cerrar);
        ArteNuevo(salir,"Salir",0,0,126,44);
        etiquetaSalida=Letra(salir,Salir,0,0,126,44,22,marfil,C);
        pie=Letra(panel,"",58,617,825,62,18,suave,I,true,true);
        cuerpo=Caja(panel,"Contenido",0,0,1090,699);
        for(int i=0;i<destellos.Length;i++)
        {
            var luz=Imagen(panel,"Ascua",0,0,3+i%3,3+i%3,null,oroClaro);
            destellos[i]=luz.rectTransform;
            luz.transform.localRotation=Quaternion.Euler(0,0,45);
        }
        aviso=Caja(panel,"Recibo",287,-48,516,43);
        mensaje=aviso.gameObject.AddComponent<CanvasGroup>();
        Imagen(aviso,"Tinta",0,0,516,43,null,Color32(0x190e0b));
        noticia=Letra(aviso,"",10,0,496,43,20,oroClaro,C,true);
        ayuda=Caja(panel,"Ayuda",0,0,384,150);
        Imagen(ayuda,"Borde",0,0,384,150,null,Color32(0x916641));
        Imagen(ayuda,"Interior",1,1,382,148,null,Color32(0x1e1512));
        explicacion=Letra(ayuda,"",17,8,350,134,19,marfil,I,true,true);
        ayuda.gameObject.SetActive(false);
        voz=panel.gameObject.AddComponent<AudioSource>();
        voz.playOnAwake=false;voz.ignoreListenerPause=true;
        var datos=Resources.Load<TextAsset>("Sonidos/TallerForja");
        if(datos){
            var bytes=datos.bytes;
            var muestras=new float[bytes.Length/2];
            for(int i=0;i<muestras.Length;i++)muestras[i]=BitConverter.ToInt16(bytes,i*2)/32768f;
            forja=AudioClip.Create("Taller Forja",muestras.Length,1,44100,false);
            forja.SetData(muestras,0);
        }
        OnEnable();
    }
    void OnDestroy(){if(forja)Destroy(forja);}
    void Cerrar()=>cm.cerrarPuestoComercial();
    void OnEnable(){inicio=Time.unscaledTime;pagina=Seccion.Mejorar;elegido=null;ultimo=destello=-10;}
    void OnDisable()=>Ocultar();
    void Ocultar(){
        if(ayuda)ayuda.gameObject.SetActive(false);
        if(usandoFicha)TooltipItems.Instance?.HideTooltip();
        usandoFicha=false;
    }
    void LateUpdate()
    {
        if(!panel||!lienzo)return;
        var s=lienzo.lossyScale;
        var p=transform.lossyScale;
        if(Mathf.Abs(p.x*p.y)<1e-9f)return;
        float ahora=Time.unscaledTime;
        float k=EscalaInterfazCanvas.AjustarPanel(lienzo.rect,1090,774)*.89f;
        bool reducir=AccessibilitySettings.ReduceCameraSway||AccessibilitySettings.ReduceFlashes;
        float t=reducir?1:1-Mathf.Pow(1-Mathf.Clamp01((ahora-inicio)/.34f),3);
        apertura.alpha=t;
        panel.position=lienzo.TransformPoint(lienzo.rect.center+Vector2.up*(24-12*(1-t))*k);
        panel.localScale=new Vector3(s.x/p.x,s.y/p.y,1)*(k*Mathf.Lerp(.991f,1,t));
        if(entrada){
            float a=reducir?1:Mathf.Clamp01((ahora-cambio)/.16f);
            entrada.alpha=.2f+.8f*a;
            ((RectTransform)entrada.transform).anchoredPosition=new Vector2(545,-349.5f-5*(1-a));
        }
        float u=ahora-ultimo;
        mensaje.alpha=Mathf.Clamp01(Mathf.Min(u/.22f,(2.2f-u)/.38f));
        oro.color=AccessibilitySettings.ReduceFlashes?oroClaro:Color.Lerp(oroClaro,Color.white,Mathf.Clamp01(1-Mathf.Abs(u-.1f)*4));
        float f=(ahora-destello)/.68f;
        for(int i=0;i<destellos.Length;i++){
            var r=destellos[i];
            if(reducir||f>=1){if(r.gameObject.activeSelf)r.gameObject.SetActive(false);continue;}
            if(!r.gameObject.activeSelf)r.gameObject.SetActive(true);
            r.anchoredPosition=new Vector2(840+Mathf.Sin(i*4.3f)*f*104,-179+f*(74+i*5)-62*f*f);
            r.GetComponent<Image>().color=new Color(1,.76f,.37f,Mathf.Min(f*8,1-f));
        }
    }
    void Recibo(string texto,bool chispa=false){
        ultimo=Time.unscaledTime;
        noticia.text=texto;
        if(chispa&&!AccessibilitySettings.ReduceFlashes)destello=ultimo;

    }

    RectTransform Zona(Transform padre,string nombre,float x,float y,float w,float h,Func<string> tip,Item item=null)
    {
        var r=Imagen(padre,nombre,x,y,w,h,null,Color.clear,true).rectTransform;
        var eventos=r.gameObject.AddComponent<SobreTaller>();
        eventos.entrar=()=>{
            Ocultar();
            if(!r.TryGetComponent<Button>(out _))SonidoInterfaz.Pedir("Roce");
            eventos.Brillo(true);
            if(item && TooltipItems.Instance){
                usandoFicha=true;
                Personaje titular=null;
                var actual=Compra?cm.scMenuPersonajes.ObtenerItemEquipadoQueReemplazaria(item,out titular):null;
                string ficha=ItemTooltipFormatter.ConstruirTooltip(item,true,null,actual);
                if(actual)TooltipItems.Instance.ShowTooltipComparado(ficha,ItemTooltipFormatter.ConstruirTooltip(actual),
                    EntradaPuntero.Posicion,item,actual,titular,r);
                else TooltipItems.Instance.ShowTooltip(ficha,EntradaPuntero.Posicion,item,origen:r);
            }else if(tip!=null){
                explicacion.text=tip();
                float alto=Mathf.Clamp(explicacion.GetPreferredValues(explicacion.text,350,600).y+30,65,330);
                Lugar(explicacion.rectTransform,17,8,350,alto-16);
                Lugar((RectTransform)ayuda.GetChild(0),0,0,384,alto);
                Lugar((RectTransform)ayuda.GetChild(1),1,1,382,alto-2);
                var pos=panel.InverseTransformPoint(r.TransformPoint(r.rect.center));
                float izq=pos.x+545;
                float arriba=349.5f-pos.y;
                // La ayuda queda fuera de las filas y no intercepta la navegación.
                var inicioPanel=panel.InverseTransformPoint(lienzo.TransformPoint(lienzo.rect.min));
                var finPanel=panel.InverseTransformPoint(lienzo.TransformPoint(lienzo.rect.max));
                float margen=finPanel.x-545;
                if(margen>=412)
                    Lugar(ayuda,izq<545?-400:1106,Mathf.Clamp(arriba-alto/2,0,699-alto),384,alto);
                else{
                    float xAyuda=Mathf.Clamp(izq-192,8,698);
                    float yAyuda=finPanel.y>=alto+378?-alto-16:
                        -inicioPanel.y>=alto+378?715:arriba>348?arriba-h/2-alto-9:arriba+h/2+9;
                    Lugar(ayuda,xAyuda,yAyuda,384,alto);
                }
                ayuda.gameObject.SetActive(true);
            }
        };
        eventos.salir=()=>{Ocultar();eventos.Brillo(false);};
        return r;
    }
    RectTransform Boton(Transform padre,string nombre,float x,float y,float w,float h,Action accion,Func<string> tip=null,Item item=null)
    {
        var r=Zona(padre,nombre,x,y,w,h,tip,item);
        var b=r.gameObject.AddComponent<Button>();
        b.transition=Selectable.Transition.None;
        b.targetGraphic=r.GetComponent<Image>();
        b.interactable=accion!=null;
        RespuestaSonoraUI.Vincular(b,nombre=="SalirTaller"||nombre=="btnSalir"?"Cierre":"Pulso");
        if(accion!=null)b.onClick.AddListener(()=>{Ocultar();accion();});
        return r;
    }

    static void Vaciar(Transform p){
        for(int i=p.childCount-1;i>=0;i--){
            var hijo=p.GetChild(i).gameObject;
            hijo.SetActive(false);
            if(Application.isPlaying)Destroy(hijo);else DestroyImmediate(hijo);
        }
    }
    internal void Refrescar(float precioSum,float precioMat,float precioBuey)
    {
        precios[0]=precioSum;precios[1]=precioMat;precios[2]=precioBuey;
        if(!operando)Actualizar();
    }
    void Ir(Seccion s){
        if(s==pagina)return;
        pagina=s;elegido=null;
        Actualizar();
    }
    void Actualizar()
    {
        Ocultar();
        tituloPanel.text=T("Puesto comercial","Trading post","Posto comercial","贸易站");
        etiquetaOro.text=T("ORO","GOLD","OURO","金币");
        etiquetaPeso.text=T("Carga","Load","Carga","负重");
        etiquetaSalida.text=Salir;
        saldo=cm.GetOroActuales();
        carga=cm.GetCargaLlevadaActual(out limite);
        oro.text=saldo.ToString();
        peso.text=carga+" / "+limite;
        barra.color=peso.color=carga>limite?rojo:oroClaro;
        Lugar(barra.rectTransform,797,71,186*Mathf.Clamp01((float)carga/Mathf.Max(limite,1)),7);
        bool abasto=pagina==Seccion.Recursos;
        marco.sprite=Arte(abasto?"TallerMercado":"TallerMarco");
        float scroll=lista && elegido?lista.anchoredPosition.y:0;
        lista=null;
        Vaciar(cuerpo);
        var nav=Caja(cuerpo,"PuestoCabecera",0,0,1090,699);
        void Acceso(bool mercado,float y,string nombre,string id,string texto)
        {
            bool activo=mercado==abasto;
            var r=Boton(nav,nombre,32,y,131,137,()=>Ir(mercado?Seccion.Recursos:Seccion.Mejorar),
                ()=>mercado?cm.txtDescripcionPuestoComercial.text:T("Comprá equipo o mejorá el que ya tenés.","Buy equipment or upgrade your gear.","Compre ou melhore equipamentos.","购买或强化装备。"));
            if(activo)ArteNuevo(r,"Aro",-4, -19,140,140);
            ArteNuevo(r,id,36,22,60,60);
            Letra(r,texto,3,activo?95:81,125,35,21,activo?oroClaro:suave,C);
        }
        Acceso(true,216,"PuestoRecursos","Tienda",Recursos);
        Acceso(false,361,"PuestoHerreria","Yunque",T("Herrería","Blacksmith","Ferraria","铁匠铺"));
        if(abasto)Mercado();else Herreria(scroll);
    }
    string NotaPeso()
    {
        int n=25+Mathf.Max(0,cm.mejoraCaravanaAlforjas-1);
        return T($"Cada buey añade {n} de capacidad. Cada material pesa 3 y cada suministro pesa 1.",
        $"Each ox adds {n} capacity. Materials weigh 3 each and supplies weigh 1 each.",
        $"Cada boi adiciona {n} de capacidade. Cada material pesa 3 e cada suprimento pesa 1.",
        $"每头牛增加 {n} 负重。每份材料重 3，每份补给重 1。");
    }
    string Balance(int variacion)
    {
        int final=saldo+variacion;
        if(final<0)return T($"Faltan {-final} de oro",$"{-final} more gold needed",$"Faltam {-final} de ouro",$"还差 {-final} 金币");
        return etiquetaOro.text+"    "+saldo+" → "+final;
    }
    void Mercado()
    {
        pie.text=NotaPeso();
        ArteNuevo(cuerpo,"Tienda",186,128,43,43);
        Letra(cuerpo,Recursos,242,123,350,58,27,marfil);
        Letra(cuerpo,T("Precios en oro por lote","Gold per lot","Ouro por lote","每批金币价格"),620,124,425,56,18,suave,D,true);
        string[] rotulos={T("Mercancía","Goods","Mercadorias","货物"),T("Puesto","Post","Posto","商站"),
            T("Caravana","Caravan","Caravana","商队"),Comprar,Vender};
        int[] centros={188,519,650,804,968};
        for(int i=0;i<5;i++)
            Letra(cuerpo,rotulos[i].ToUpperInvariant(),centros[i]-(i==0?0:75),187,150,41,16,suave,i==0?I:C,true).characterSpacing=6;
        Separar(cuerpo,188,236,856);
        Fila(0,"Caja",T("Suministros","Supplies","Suprimentos","补给"),cm.pComercialSuministrosDisp,cm.GetSuministrosActuales(),cm.ComprarSum,cm.VenderSum);
        Fila(1,"Lena",T("Materiales","Materials","Materiais","材料"),cm.pComercialMaterialesDisp,cm.GetMaterialesActuales(),cm.ComprarMat,cm.VenderMat);
        Fila(2,"Buey",T("Bueyes","Oxen","Bois","牛"),cm.pComercialBueyesDisp,cm.GetBueyesActual(),cm.ComprarBuey,cm.VenderBuey);
    }
    void Fila(int i,string id,string nombre,int stock,int cantidad,Action comprar,Action vender)
    {
        int y=236+i*114,lote=i==0?10:1;
        var r=Caja(cuerpo,id,188,y,856,114);
        ArteNuevo(r,id,-3,20,74,74);
        Letra(r,nombre,87,25,173,37,24,marfil);
        Letra(r,T("LOTE DE ","LOT OF ","LOTE DE ","每批 ")+lote,87,61,166,28,15,suave,I,true).characterSpacing=7;
        Letra(r,stock.ToString(),275,29,110,56,23,marfil,C);
        Letra(r,cantidad.ToString(),406,29,110,56,23,verde,C);
        Separar(r,0,113,856);
        void Oferta(bool compra,Action ejecutar)
        {
            int precio=compra?cm.ObtenerCostoPuestoComercialConPresagios(precios[i]):CampaignManager.PrecioVentaPuesto(precios[i]);
            string incompleto=T("Lote incompleto","Incomplete lot","Lote incompleto","不足一批");
            string falta=compra?(stock<=0?T("Agotado","Sold out","Esgotado","售罄"):stock<lote?incompleto:saldo<precio?SinOro:null):
                cantidad<=0?T("Sin reservas","None to sell","Sem reservas","无库存"):cantidad<lote?incompleto:null;
            int delta=compra?lote:-lote;
            int nuevo=carga+delta*(i==0?1:i==1?3:0);
            int max=limite+(i==2?delta*(25+Mathf.Max(0,cm.mejoraCaravanaAlforjas-1)):0);
            string accion=compra?Comprar:Vender;
            string texto=accion+" · "+nombre+" × "+lote;
            string razon=falta??(nombre+"    "+cantidad+" → "+Mathf.Max(0,cantidad+delta)+"\n"+
                T("Carga","Load","Carga","负重")+"    "+nuevo+" / "+max+(nuevo>max?T(" · Sobrecarga"," · Overloaded"," · Sobrecarga"," · 超载"):""));
            void Hacer(){
                int quedan=i==0?cm.pComercialSuministrosDisp:i==1?cm.pComercialMaterialesDisp:cm.pComercialBueyesDisp;
                int actuales=i==0?cm.GetSuministrosActuales():i==1?cm.GetMaterialesActuales():cm.GetBueyesActual();
                if(compra ? quedan<lote || cm.GetOroActuales()<precio : actuales<lote){Actualizar();return;}
                operando=true;
                try{ejecutar();}finally{operando=false;}
                Actualizar();
                Recibo(texto+"   "+(compra?"−":"+")+precio);
            }
            var b=Boton(r,accion,compra?538:702,33,154,48,falta==null?(Action)Hacer:null,
                ()=>texto+"\n"+razon+"\n"+Balance(compra?-precio:precio));
            ArteNuevo(b,compra?"Comprar":"Vender",0,0,154,48);
            Letra(b,accion+"  "+precio,6,0,121,48,19,falta==null?marfil:Color32(0xffc5a0),C);
            ArteNuevo(b,"Moneda",121,12,24,24);
            if(falta!=null){
                b.GetChild(0).GetComponent<Image>().color=Color.gray;
                Letra(r,falta==SinOro?Balance(-precio):falta,compra?538:702,82,154,25,15,rojo,C,true);
            }
        }
        Oferta(true,comprar);Oferta(false,vender);
    }
    bool Compra=>pagina==Seccion.Compra;
    int Precio(Item it)=>Compra?HerreriaServicio.PrecioCompra(it):HerreriaMejoras.Costo(it);
    string Bolsas=>T("En alforjas","In saddlebags","Nos alforjes","鞍袋中");
    static string Clase(Item it)
    {
        if(it.UsaTodasLasClases())return T("Todas","All","Todas","全部");
        var clases=new List<string>();
        for(int id=1;id<=7;id++)if(it.PuedeUsarClase(id))clases.Add(BitacoraTextos.NombreClase(id));
        return string.Join(" / ",clases);
    }
    void Herreria(float desplazamiento)
    {
        pie.text=Compra?T("El equipo se renueva al llegar a otro puesto o asentamiento. Pasá el cursor para ver los detalles.",
            "Equipment refreshes at the next post or settlement. Hover for details.",
            "O estoque muda no próximo posto ou povoado. Passe o cursor para ver detalhes.","到达下一处商站或聚落后更新装备。悬停查看详情。"):
            T("La mejora conserva la rareza del objeto. Máximo dos mejoras por pieza y nivel +3.",
            "Upgrading preserves rarity. Up to two upgrades per item and level +3.",
            "A melhoria preserva a raridade. Máximo de duas melhorias por peça e nível +3.","强化保留稀有度。每件最多强化两次，最高 +3。");
        void Tab(bool compra,string texto,float x)
        {
            var r=Boton(cuerpo,compra?"PuestoComprar":"PuestoMejorar",x,128,205,48,()=>Ir(compra?Seccion.Compra:Seccion.Mejorar));
            if(compra==Compra)ArteNuevo(r,"Activa",0,0,205,48);
            Letra(r,texto,5,0,195,48,20,compra==Compra?oroClaro:suave,C);
        }
        Tab(true,T("Comprar equipo","Buy equipment","Comprar equipamento","购买装备"),188);
        Tab(false,T("Mejorar","Upgrade","Melhorar","强化"),393);
        objetos.Clear();filas.Clear();
        if(Compra){
            cm.AsegurarStockHerreria();
            foreach(var it in cm.herreriaStock)if(it)objetos.Add((it,""));
        }else{
            void Agregar(Item it,string origen){
                if(!it||!HerreriaMejoras.Admite(it))return;
                int orden=objetos.FindIndex(o=>HerreriaMejoras.PuedeMejorar(o.pieza)!=HerreriaMejoras.PuedeMejorar(it)
                    ?HerreriaMejoras.PuedeMejorar(it):o.pieza.iRareza<it.iRareza);
                objetos.Insert(orden<0?objetos.Count:orden,(it,origen));
            }
            if(Inventario && Inventario.listInventario!=null)
                foreach(var go in Inventario.listInventario)if(go)Agregar(go.GetComponent<Item>(),Bolsas);
            foreach(var p in cm.scMenuPersonajes.listaPersonajes)if(p){
                Agregar(p.itemArma,p.sNombre);Agregar(p.itemArmadura,p.sNombre);
            }
        }
        var visor=Imagen(cuerpo,"Existencias",188,183,410,392,null,Color.clear,true).rectTransform;
        visor.gameObject.AddComponent<RectMask2D>();
        lista=Caja(visor,"Piezas",0,0,410,Mathf.Max(392,98*objetos.Count));
        lista.pivot=Vector2.up;lista.anchoredPosition=Vector2.zero;
        if(objetos.Count>4){
            var sc=visor.gameObject.AddComponent<ScrollRect>();
            sc.horizontal=false;sc.viewport=visor;sc.content=lista;sc.scrollSensitivity=65;sc.movementType=ScrollRect.MovementType.Clamped;
            lista.anchoredPosition=Vector2.up*Mathf.Clamp(desplazamiento,0,lista.rect.height-392);
            var canal=Imagen(cuerpo,"Canal",600,183,6,392,null,linea,true);
            var asa=Imagen(canal.transform,"Indicador",0,0,0,0,null,oroClaro,true);
            Cubrir(asa.rectTransform);
            var sb=canal.gameObject.AddComponent<Scrollbar>();
            sb.direction=Scrollbar.Direction.BottomToTop;sb.handleRect=asa.rectTransform;sb.targetGraphic=asa;sc.verticalScrollbar=sb;
        }
        detalle=Caja(cuerpo,"Detalle",0,0,1090,699);
        for(int i=0;i<objetos.Count;i++){
            var it=objetos[i].pieza;
            var r=Boton(lista,"Oferta"+i,0,i*98,410,98,()=>Seleccionar(it),null,it);
            filas.Add(ArteNuevo(r,"Elegida",0,0,410,98));
            Imagen(r,"Pieza",6,12,74,74,it.IconoVisible,it.IconoVisible?Color.white:Color.clear).preserveAspect=true;
            var info=ItemTooltipFormatter.ConstruirTextoInventario(it);
            Letra(r,info.NombreFila,87,3,233,59,23,marfil,I,false,true);
            Letra(r,Compra?info.meta:objetos[i].origen,87,61,233,31,18,suave,I,true);
            bool activo=Compra||HerreriaMejoras.PuedeMejorar(it);
            Letra(r,activo?Precio(it).ToString():"—",324,25,51,48,21,activo&&Precio(it)>saldo?rojo:oroClaro,D);
            if(activo)ArteNuevo(r,"Moneda",379,37,24,24);
            Separar(r,0,97,410);
        }
        Seleccionar(elegido&&objetos.Exists(o=>o.pieza==elegido)?elegido:objetos.Count>0?objetos[0].pieza:null);
    }

    void Seleccionar(Item it)
    {
        elegido=it;
        for(int i=0;i<filas.Count;i++){
            bool activa=objetos[i].pieza==it;
            filas[i].enabled=activa;
            if(activa && lista && objetos.Count>4)
                lista.anchoredPosition=Vector2.up*Mathf.Clamp(lista.anchoredPosition.y,Mathf.Max(0,(i-3)*98),i*98);
        }
        Vaciar(detalle);
        entrada=detalle.GetComponent<CanvasGroup>()??detalle.gameObject.AddComponent<CanvasGroup>();
        cambio=Time.unscaledTime;
        var r=Caja(detalle,"Tasación",653,119,374,476);
        if(!it){
            ArteNuevo(r,"Yunque",145,110,84,84);
            Letra(r,Compra?T("Sin existencias","Sold out","Esgotado","售罄"):T("Sin equipo para mejorar","No gear to upgrade","Sem equipamento para melhorar","没有可强化的装备"),0,201,374,74,25,marfil,C);
            var alternar=Boton(r,"Alternar",0,406,374,50,()=>Ir(Compra?Seccion.Mejorar:Seccion.Compra));
            ArteNuevo(alternar,"Aceptar",0,0,374,50);
            Letra(alternar,Compra?T("Ver mejoras","View upgrades","Ver melhorias","查看强化"):T("Ver equipo en venta","View equipment for sale","Ver equipamento à venda","查看在售装备"),0,0,374,50,21,marfil,C);
            return;
        }
        bool tope=!Compra&&!HerreriaMejoras.PuedeMejorar(it);
        int costo=Precio(it),nivel=it.nivelMejora+(Compra||tope?0:1);
        string motivo=tope?Maximo:saldo<costo?SinOro:Compra&&(!Inventario||!Inventario.HayEspacioInventario())?Lleno:null;
        var icono=Zona(r,"Inspeccionar",144,7,86,85,null,it);
        if(Compra)Imagen(icono,"Artículo",8,9,70,70,it.IconoVisible,it.IconoVisible?Color.white:Color.clear).preserveAspect=true;
        else ArteNuevo(icono,"Yunque",3,4,80,80);
        Letra(r,Compra?T("OFERTA DEL HERRERO","SMITH'S OFFER","OFERTA DO FERREIRO","铁匠的商品"):T("FORJA DE MEJORAS","UPGRADE FORGE","FORJA DE MELHORIAS","锻造强化"),0,89,374,28,16,suave,C,true).characterSpacing=7;
        var oferta=Compra?ItemTooltipFormatter.ConstruirTextoInventario(it):null;
        string nombre=Compra?oferta.NombreFila:HerreriaMejoras.NombreSinMejora(it)+(nivel>0?" +"+nivel:"");
        var titulo=Letra(r,nombre,0,114,374,58,nombre.Length>14?24:31,marfil,C,false,true);
        if(!Compra&&nombre.Length<=14){TipografiaInterfaz.Asignar(titulo,TipografiaInterfaz.Rotulo);titulo.fontStyle=FontStyles.SmallCaps|FontStyles.Bold;}
        string clase=Clase(it);
        string origen=objetos.Find(o=>o.pieza==it).origen;
        Letra(r,Compra?T("Recargo del herrero · 10%","Smith's markup · 10%","Acréscimo do ferreiro · 10%","铁匠加价 · 10%"):clase+"    ·    "+origen,0,170,374,29,18,suave,C,true);
        Separar(r,0,211,374);
        Imagen(r,"Remache",184,209,6,6,null,oroClaro).transform.localRotation=Quaternion.Euler(0,0,45);
        void Valor(int y,string titulo,string valor,Color color){
            Letra(r,titulo,0,y,204,34,19,marfil,I,true);
            Letra(r,valor,202,y,172,34,22,valor=="+0"?suave:color,D);
        }
        if(Compra){
            Letra(r,oferta.resumen,0,219,374,67,23,verde,C,false,true);
            Valor(296,T("Espacios ocupados","Slots used","Espaços ocupados","已用空间"),(Inventario?Inventario.listInventario.Count:0)+" / "+Equipo.CapacidadInventario,oroClaro);
        }else{
            bool arm=it is Armadura;
            // Bonificaciones de mejora acumuladas, no las estadísticas totales del personaje.
            int actual=it.nivelMejora;
            string Cambio(int antes,int despues,string sufijo="") => tope || antes==despues
                ? "+"+despues+sufijo
                : "+"+antes+sufijo+" → +"+despues+sufijo;
            Valor(228,arm?T("Armadura","Armor","Armadura","护甲"):T("Ataque","Attack","Ataque","攻击"),
                arm?Cambio(CatalogoModificadoresArma.ArmaduraPorMejora(actual),CatalogoModificadoresArma.ArmaduraPorMejora(nivel)):Cambio(actual,nivel),verde);
            Valor(262,arm?T("Defensa","Defense","Defesa","防御"):T("Daño","Damage","Dano","伤害"),
                arm?Cambio(CatalogoModificadoresArma.DefensaPorMejora(actual),CatalogoModificadoresArma.DefensaPorMejora(nivel)):Cambio(actual*5,nivel*5,"%"),verde);
            Valor(296,T("Mejoras del herrero","Smith upgrades","Melhorias do ferreiro","铁匠强化"),(it.mejorasHerrero+(tope?0:1))+" / "+HerreriaMejoras.MaxMejorasPorItem,oroClaro);
        }
        Separar(r,0,343,374);
        Valor(353,!tope&&saldo<costo?T("Falta de oro","Gold shortfall","Ouro em falta","还缺金币"):T("Oro restante","Gold left","Ouro restante","剩余金币"),
            tope?saldo.ToString():saldo<costo?(costo-saldo).ToString():saldo+"    →    "+(saldo-costo),!tope&&saldo<costo?rojo:oroClaro);
        string accion=Compra?Comprar:T("Confirmar mejora","Confirm upgrade","Confirmar melhoria","确认强化");
        var b=Boton(r,"ConfirmarTaller",0,406,374,50,motivo==null?(Action)(()=>Confirmar(it,costo)):null,
            ()=>nombre+"\n"+(motivo??(Compra?clase:HerreriaMejoras.TextoVistaPrevia(it)))+(tope?"":"\n"+Balance(-costo)));
        ArteNuevo(b,"Aceptar",0,0,374,50);
        var etiqueta=Letra(b,motivo??(accion+"    "+costo),8,0,motivo==null?330:358,50,21,marfil,C);
        if(motivo==null)ArteNuevo(b,"Moneda",Mathf.Min(340,177+etiqueta.preferredWidth*.5f),12,26,26);
        if(motivo!=null)b.GetChild(0).GetComponent<Image>().color=Color.gray;
    }
    void Confirmar(Item it,int precio)
    {
        if(Time.unscaledTime-ultimo<.44f)return;
        if(operando||!it||it!=elegido||Precio(it)!=precio){Actualizar();return;}
        ResultadoHerreria resultado;
        operando=true;
        try{resultado=Compra?HerreriaServicio.Comprar(it):HerreriaServicio.Mejorar(it);}
        finally{operando=false;}
        Actualizar();
        if(resultado==ResultadoHerreria.Ok){
            if(!Compra && forja && voz && voz.isActiveAndEnabled){
                AjustesAudio.AplicarVolumenSfx(voz);
                voz.PlayOneShot(forja,.48f);
            }
            Recibo(ItemTooltipFormatter.ConstruirTextoInventario(it).NombreFila+"    ·    −"+precio+" "+T("oro","gold","ouro","金币"),!Compra);
        }else Recibo(resultado==ResultadoHerreria.SinOro?SinOro:resultado==ResultadoHerreria.SinEspacio?Lleno:T("No disponible","Unavailable","Indisponível","不可用"));
    }
}

// Solo observa entrada y salida. La rueda y el arrastre pertenecen al ScrollRect.
internal sealed class SobreTaller:MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    internal Action entrar, salir;
    Image velo;
    float objetivo;
    internal void Brillo(bool activo)
    {
        if(!velo){
            var r=(RectTransform)transform;
            velo=LibroUI.Imagen(r,"Reflejo",0,0,r.rect.width,r.rect.height,null,Color.clear);
        }
        velo.transform.SetAsLastSibling();
        objetivo=activo?.115f:0;
        enabled=true;
    }
    void Update(){
        if(!velo||velo.color.a==objetivo)return;
        float a=Mathf.MoveTowards(velo.color.a,objetivo,Time.unscaledDeltaTime);
        velo.color=new Color(1,.76f,.36f,a);

    }
    public void OnPointerEnter(PointerEventData e)=>entrar?.Invoke();
    public void OnPointerExit(PointerEventData e)=>salir?.Invoke();
}
