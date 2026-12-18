using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

public sealed partial class SerriaPuerto
{
    // Cada distrito conserva las superficies que se dibujan. No se añaden colliders
    // al mapa ni se modifican las capas seleccionables de las demás regiones.
    sealed class Superficie
    {
        public int distrito;
        public Transform modelo;
        public Renderer borde;
        public Bounds limites;
        public Vector3[] puntos;
        public int[] indices;

        // Descartar grupos completos de caras antes de probar triángulos.
        const int Paso=6*32;
        Bounds[] grupos;
        public Superficie(Transform t,Mesh m,int id,Renderer filete=null)
        {
            modelo=t;distrito=id;borde=filete;
            Actualizar(m);
        }
        public void Actualizar(Mesh m)
        {
            limites=m.bounds;puntos=m.vertices;indices=m.triangles;
            grupos=new Bounds[(indices.Length+Paso-1)/Paso];
            for(int i=0;i<indices.Length;i++){
                if(i%Paso==0)grupos[i/Paso]=new Bounds(puntos[indices[i]],V.zero);
                else grupos[i/Paso].Encapsulate(puntos[indices[i]]);
            }
        }

        public bool Interseca(Ray r, ref float distancia)
        {
            if(!modelo.gameObject.activeInHierarchy)return false;
            float escala=modelo.lossyScale.x;
            var local=new Ray(modelo.InverseTransformPoint(r.origin),modelo.InverseTransformDirection(r.direction));
            if(!limites.IntersectRay(local,out float d) || d*escala>distancia)return false;
            bool acierto=false;
            for(int k=0;k<indices.Length;k+=3){
                if(k%Paso==0&&(!grupos[k/Paso].IntersectRay(local,out float cerca)||cerca*escala>distancia)){
                    k+=Paso-3;
                    continue;
                }
                V a=puntos[indices[k]], b=puntos[indices[k+1]]-a, c=puntos[indices[k+2]]-a;
                V h=V.Cross(local.direction,c);
                float det=V.Dot(b,h);
                if(Mathf.Abs(det)<1e-8f)continue;
                V s=local.origin-a;
                float u=V.Dot(s,h)/det;
                if(u<0||u>1)continue;
                V q=V.Cross(s,b);
                float v=V.Dot(local.direction,q)/det;
                if(v<0||u+v>1)continue;
                float t=V.Dot(c,q)*escala/det;
                if(t<0||t>=distancia)continue;
                acierto=true;distancia=t;
            }
            return acierto;
        }
    }
    readonly List<Superficie> superficies=new(),obstaculos=new();

    // Una casa o un tramo de muralla pueden tapar parte del modelo interactivo.
    void CerrarManzanas()
    {
        foreach(int i in new[]{0,Muro,Teja}){
            if(lotes[i].Total==0)continue;
            var m=lotes[i].Crear();
            obstaculos.Add(new Superficie(Montar("Manzana",m,i),m,-1));
            lotes[i]=new Grupo();
        }
    }
    readonly Material[] marcados=new Material[10];
    readonly Material[][] orlas=new Material[2][];
    int actual=-2;

    void PrepararContornos()
    {
        // Un bit del stencil recorta el interior de la silueta. La prueba de profundidad
        // conserva las oclusiones. El ancho del filete se mide en píxeles.
        var direcciones=new[]{Vector2.up,Vector2.left,Vector2.down,Vector2.right};
        for(int j=0;j<2;j++){
            orlas[j]=new Material[4];
            for(int k=0;k<4;k++){
                Material m=new Material(materiales[Contorno]);
                recursos.Add(m);
                m.renderQueue=3010-j;
                m.SetFloat("_Z",0);
                m.SetFloat("_Marca",32);
                m.SetFloat("_Prueba",(float)CompareFunction.NotEqual);
                m.SetVector("_Delta",direcciones[k]*(j==0?1.04f:2.15f));
                m.SetFloat("_Intensidad",j==0?.28f:.95f);
                orlas[j][k]=m;
            }
        }
    }

    Transform Registrar(Transform t,int id,int material)
    {
        var filtro=t.GetComponent<MeshFilter>();
        var m=filtro.sharedMesh;
        if(!marcados[material]){
            var marcado=new Material(materiales[material]);
            marcado.SetFloat("_Marca",32);
            marcados[material]=marcado;recursos.Add(marcado);
        }
        t.GetComponent<MeshRenderer>().sharedMaterial=marcados[material];
        var borde=new GameObject("Filete",typeof(MeshFilter),typeof(MeshRenderer));
        borde.layer=t.gameObject.layer;
        borde.transform.SetParent(t,false);
        borde.GetComponent<MeshFilter>().sharedMesh=m;
        var r=borde.GetComponent<MeshRenderer>();
        r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        r.sharedMaterials=orlas[actual==id?1:0];
        r.enabled=actual!=-2;
        superficies.Add(new Superficie(t,m,id,r));
        return t;
    }

    // Solo existe la versión visible de cada edificio. El filete usa la misma
    // malla, y el índice de selección se actualiza cuando cambia su geometría.
    readonly int[] construidos={0,-1,-1,-1,-1,-1,-1};
    readonly System.Action<int>[] planos=new System.Action<int>[7];
    readonly Transform[,] piezas=new Transform[7,Rayos+1];
    static readonly int[] fachadas={0,Muro,Teja,Emision,Sombra};
    bool reformando;

    void Distrito(int id,string nombre,System.Action<int> construir)
    {
        planos[id]=grado=>{
            var previos=(Grupo[])lotes.Clone();
            var generador=azar;
            reformando=construidos[id]>=0;
            if(reformando)azar=new System.Random(1439+id);
            try{
                foreach(int i in fachadas)lotes[i]=new Grupo();
                construir(grado);
                foreach(int i in fachadas){
                    var pieza=piezas[id,i];
                    if(lotes[i].Total==0){
                        if(pieza)pieza.gameObject.SetActive(false);
                        continue;
                    }
                    if(!pieza){
                        pieza=piezas[id,i]=Montar(nombre,lotes[i].Crear(),i);
                        if(i!=Sombra)Registrar(pieza,id,i);
                    }else{
                        pieza.gameObject.SetActive(true);
                        Renovar(pieza,lotes[i]);
                    }
                }
            }finally{
                foreach(int i in fachadas)lotes[i]=previos[i];
                reformando=false;
                azar=generador;
            }
        };
        MostrarNivel(id,0);
    }

    void Renovar(Transform pieza,Grupo grupo)
    {
        var m=pieza.GetComponent<MeshFilter>().sharedMesh;
        grupo.Volcar(m);
        foreach(var s in superficies)if(s.modelo==pieza){s.Actualizar(m);break;}
    }

    public void MostrarNivel(int id,int nivel)
    {
        nivel=Mathf.Clamp(nivel,0,3);
        if(construidos[id]==nivel)return;
        if(id==0)RenovarFlota(nivel);
        else planos[id](nivel);
        construidos[id]=nivel;
        cambioSilueta=true;
    }

    public int DistritoEn(Vector2 pantalla)
    {
        var r=camara.ScreenPointToRay(pantalla);
        int resultado=-1;float distancia=camara.farClipPlane;
        foreach(var s in superficies)
            if(s.Interseca(r,ref distancia))resultado=s.distrito;
        // La llama del faro no tiene triángulos. Admitir el halo como parte de la almenara.
        if(resultado<0){
            Vector2 fuego=camara.WorldToScreenPoint(transform.position+hitos[6]);
            if(Vector2.Distance(pantalla,fuego)<Mathf.Max(8f,camara.pixelHeight*.015f))return 6;
        }
        if(resultado>=0)foreach(var s in obstaculos)
            if(s.Interseca(r,ref distancia))return -1;
        return resultado;
    }

    public void Resaltar(int id)
    {
        if(actual==id)return;
        foreach(var s in superficies){
            s.borde.enabled=id!=-2;
            if(s.distrito==id || s.distrito==actual)
                s.borde.sharedMaterials=orlas[s.distrito==id?1:0];
        }
        actual=id;
    }

    // Recursos exclusivos de la escena, reutilizados incluso al encadenar compras.
    // Ni el andamio ni el polvo participan en el índice de selección.
    Renderer andamio, polvoObra;
    Mesh vigasObra, motasObra;
    readonly Grupo motas=new();
    readonly List<Renderer> enObra=new();
    MaterialPropertyBlock realceObra;
    static readonly int Obra=Shader.PropertyToID("_Obra");
    float inicioObra, altoObra, radioObra, separacion;
    V pieObra, ejeObra;

    public void ConstruirMejora(int id,float ahora)
    {
        if(!andamio){
            realceObra=new MaterialPropertyBlock();
            vigasObra=new Mesh();
            motasObra=new Mesh();
            motasObra.MarkDynamic();
            andamio=Montar("Andamio",vigasObra,0,false).GetComponent<Renderer>();
            polvoObra=Montar("Polvo de obra",motasObra,Sombra).GetComponent<Renderer>();
        }
        if(enObra.Count>0)RetirarObra();
        inicioObra=ahora;
        V h=hitos[id];
        // Frente de la obra y semiancho. En el astillero se trabaja en la insignia.
        float frente;
        (radioObra,frente)=id switch {
            0=>(1.74f,.79f), 1=>(2.07f,1.23f), 2=>(1.39f,1.17f),
            3=>(1.19f,1.18f), 4=>(1.21f,1.36f), 5=>(.91f,.56f),
            _=>(.88f,.74f)
        };
        pieObra=id==0?naves[0].origen:id==6?Piso(XFaro,ZFaro):Piso(h.x,h.z);
        separacion=0;
        if(id==5){
            // Las empalizadas se prolongan hacia fuera, dejando libre el portal.
            separacion=2.47f+1.32f*construidos[id];
            pieObra=Piso(X,-.67f);
        }
        altoObra=id==5?1.32f:h.y-pieObra.y;
        // Seguir el eje inclinado de la almenara y compensar la perspectiva en el muelle.
        ejeObra=id==6?U-D*.161f:U;
        pieObra-=F*frente+D*(id==6?.32f:id==0?.39f:0);
        var g=new Grupo();
        ArmarTramo(g,pieObra-D*separacion);
        if(separacion>0)ArmarTramo(g,pieObra+D*separacion);
        g.Volcar(vigasObra);
        andamio.enabled=polvoObra.enabled=true;
        foreach(var s in superficies)
            if(s.distrito==id && s.modelo.gameObject.activeSelf &&
               (id!=0||s.modelo==naves[0].pieza||s.modelo==refuerzosFlota[construidos[0]-1]))
                enObra.Add(s.modelo.GetComponent<Renderer>());
        AnimarObra(ahora);
    }

    void ArmarTramo(Grupo g,V pie)
    {
        int paneles=Mathf.CeilToInt(radioObra*1.48f);
        int pisos=Mathf.CeilToInt(altoObra*.77f);
        V paso=D*(2*radioObra/paneles), piso=ejeObra*(altoObra*.91f/pisos);
        Color roble=Tono(0xb88954);
        V origen=pie-D*radioObra;
        for(int x=0;x<=paneles;x++){
            V a=origen+paso*x;
            Tramo(g,a,a+piso*pisos+U*.14f,.052f,.044f,roble,5);
            for(int y=0;y<pisos;y++){
                V b=a+piso*y-F*.029f;
                if(x<paneles){
                    bool par=(x+y)%2==0;
                    Tramo(g,par?b:b+piso,par?b+paso+piso:b+paso,.034f,.034f,roble,4);
                }
                Tramo(g,b+piso-U*.08f,b+piso+U*.067f,.074f,.074f,laton,5);
            }
        }
        for(int y=1;y<=pisos;y++){
            V a=origen+piso*y;
            Tramo(g,a-D*.14f,a+paso*paneles+D*.14f,.067f,.067f,roble,4);
        }
    }

    void RetirarObra()
    {
        foreach(var r in enObra)r.SetPropertyBlock(null);
        enObra.Clear();
        andamio.SetPropertyBlock(null);
        andamio.enabled=polvoObra.enabled=false;
    }

    void AnimarObra(float ahora)
    {
        if(enObra.Count==0)return;
        float t=ahora-inicioObra;
        if(t>=1.55f){RetirarObra();return;}
        // El andamio sube con los golpes y se desmonta tras el último.
        float cima=t<.53f?Mathf.SmoothStep(0,1.16f,t/.49f):Mathf.SmoothStep(1.16f,0,(t-.53f)/.45f);
        realceObra.SetVector(Obra,new Vector4(pieObra.y+altoObra*cima,0,0,-1));
        andamio.SetPropertyBlock(realceObra);
        andamio.enabled=t<.98f;
        float barrido=Mathf.Clamp01((t-.42f)/.59f)*1.45f-.18f;
        float fuerza=Mathf.SmoothStep(0,1,t/.21f)*Mathf.SmoothStep(1,0,(t-.89f)/.61f);
        realceObra.SetVector(Obra,new Vector4(pieObra.y,1/altoObra,barrido,fuerza));
        foreach(var r in enObra)r.SetPropertyBlock(realceObra);

        motas.Vaciar();
        for(int k=0;k<3;k++){
            float edad=t-(k==0?0:k==1?.234f:.526f);
            if(edad<0||edad>=1)continue;
            V centro=pieObra-F*.13f+ejeObra*(altoObra*(.13f+k*.305f));
            for(int j=0;j<36;j++){
                float a=j*2.4f+k*1.71f;
                float f=edad*(1.16f+.26f*Mathf.Sin(a));
                if(f>=1)continue;
                bool chispa=j>=14;
                float x=radioObra*Mathf.Sin(a*1.78f)*(.91f+.48f*f);
                if(separacion>0)x+=j%2==0?separacion:-separacion;
                V p=centro+D*(x+.34f*f*f)+U*(.23f*Mathf.Cos(a)+f*(chispa?2.15f-1.72f*f:1.03f));
                float tam=chispa?.085f:.48f+.77f*f;
                float opacidad=(1-f)*(chispa?1:.61f);
                Color tono=chispa?new Color(2.7f,1.33f,.35f,opacidad):new Color(.59f,.415f,.235f,opacidad);
                V ancho=D*tam,alto=U*tam*(chispa?1.75f:.91f);
                motas.Cara(p-ancho-alto,p+ancho-alto,p+ancho+alto,p-ancho+alto,tono);
            }
        }
        motas.Volcar(motasObra);
    }
}
