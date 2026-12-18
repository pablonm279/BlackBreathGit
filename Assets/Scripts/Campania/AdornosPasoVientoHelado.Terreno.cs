using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class AdornosPasoVientoHelado
{
    readonly Dictionary<MeshRenderer,bool> quadsPiedras = new Dictionary<MeshRenderer,bool>();
    readonly List<GameObject> piedrasReemplazadas = new List<GameObject>();
    readonly Mesh[] variantesPizarra = new Mesh[6];

    void RestaurarPiedrasPlanas()
    {
        foreach (var pieza in piedrasReemplazadas)
            if (pieza != null) { pieza.SetActive(false); Liberar(pieza); }
        piedrasReemplazadas.Clear();
        foreach (var par in quadsPiedras)
            if (par.Key != null) par.Key.forceRenderingOff = par.Value;
        quadsPiedras.Clear();
        System.Array.Clear(variantesPizarra,0,variantesPizarra.Length);
    }

    // El suelo que realmente se pisa conserva su geometría. Además de la huella de base
    // hay reserva para la altura proyectada de la piedra con la cámara oblicua.
    bool PasaHuellaPiedra(Vector3 centro, float ancho, float alto)
    {
        if (!decorador.PasaMargenCornisasPaso(centro,ancho)) return false;
        var extremo = centro+Vector3.forward*(alto*2.7f);
        foreach (var n in nodos)
            if (DistanciaSegmentoXZ(n,centro,extremo)<ancho+paso*.27f) return false;
        var huella = new Adorno { centro=(centro+extremo)*.5f,eje=Vector3.forward,semilargo=alto*1.35f };
        foreach (var camino in caminos)
        {
            float margen=ancho+camino.margen+.18f;
            if (centro.x+margen<Mathf.Min(camino.a.x,camino.b.x) || centro.x-margen>Mathf.Max(camino.a.x,camino.b.x)) continue;
            if (DistanciaTroncoCamino(huella,camino.a,camino.b)<margen) return false;
        }
        return true;
    }

    GameObject ColocarPizarraNevada(Vector3 pie, float ancho, float alto, int calidad)
    {
        int semilla=unchecked(Mathf.RoundToInt(pie.x*47f)*73856093 ^ Mathf.RoundToInt(pie.z*53f)*19349663);
        int id=(semilla & int.MaxValue)%variantesPizarra.Length;
        var mesh=variantesPizarra[id];
        if (mesh==null)
        {
            var modelo=new EsculturaPaso(7142+id*2731);
            modelo.LajaDeLadera(1f,1f,id%2==0,calidad==0,(x,z)=>0f);
            variantesPizarra[id]=mesh=Registrar(modelo,"Pizarra nevada del Paso");
        }
        var pieza=Instalar(mesh,pie-Vector3.up*.045f);
        pieza.transform.localScale=new Vector3(ancho,alto,ancho);
        pieza.transform.localRotation=Quaternion.Euler(0,(semilla&127)*2.8125f,0);
        adornos.Add(new Adorno {objeto=pieza,centro=pie,radio=ancho,proyeccion=alto*2.7f});
        return pieza;
    }

    IEnumerator SustituirPiedrasPlanas(int calidad)
    {
        if (esculturas==null || zona==null) yield break;
        int visitadas=0;
        // Estos cinco prefabs son del Paso. Tienen un Quad con el dibujo y una sombra
        // independiente. No se editan los prefabs, el collider, la sombra ni la posición.
        foreach (Transform piedra in zona.transform)
        {
            if (!piedra.name.StartsWith("PasoVientoHelado - Piedra ",System.StringComparison.Ordinal)
                || !piedra.name.EndsWith("(Clone)",System.StringComparison.Ordinal)) continue;
            var plano=piedra.Find("Quad");
            if (plano==null || !plano.TryGetComponent(out MeshRenderer dibujo) || dibujo.forceRenderingOff) continue;
            quadsPiedras.Add(dibujo,dibujo.forceRenderingOff);
            dibujo.forceRenderingOff=true;
            float ancho=Mathf.Clamp(Mathf.Max(dibujo.bounds.extents.x,dibujo.bounds.extents.z)*1.05f,.47f,1.52f);
            float alto=Mathf.Clamp(dibujo.bounds.size.y*.48f,.25f,.92f);
            Vector3 pie=piedra.position;
            if (decorador.TrySampleTerrainMesh(pie,out var apoyo)) pie=apoyo;
            // Algunas láminas viejas se permitían pegadas al camino. Si aun encogida
            // lo taparía, retirarla es mejor que crear un obstáculo visual.
            for (int intento=0; intento<3 && !PasaHuellaPiedra(pie,ancho,alto); intento++)
            { ancho*=.78f; alto*=.78f; }
            if (ancho>=.39f && PasaHuellaPiedra(pie,ancho,alto))
            {
                var pieza=ColocarPizarraNevada(pie,ancho,alto,calidad);
                pieza.transform.SetParent(piedra,true);
                piedrasReemplazadas.Add(pieza);
            }
            if (++visitadas%9==0) yield return null;
        }
    }

    // Una malla sobre la cara exterior, nunca la superficie usada para movimiento.
    // La inserción bajo nieve es continua; los lóbulos sobresalen sólo hacia el barranco.
    void CrearCornisaVisual(int calidad)
    {
        var borde = Shader.GetGlobalVector("_PasoCornisaFrontal");
        float direccion = borde.y;
        if (Mathf.Abs(direccion) < .5f || borde.x <= terreno.min.z || borde.x >= terreno.max.z) return;
        var suelo = zona.TexturaTerreno.sharedMaterial;
        if (suelo == null || !suelo.HasProperty("_PasoAreaContacto")) return;

        int columnas = Mathf.Clamp(Mathf.CeilToInt(terreno.size.x / (calidad == 0 ? 2.35f : 1.55f)), 16, calidad == 0 ? 76 : 112);
        const int filas = 5;
        var vertices = new List<Vector3>((columnas+1)*filas);
        var uv = new List<Vector2>(vertices.Capacity);
        var indices = new List<int>(columnas*(filas-1)*6);
        float semilla = zona.FASE * .713f + 22.1f;
        bool anterior = false, anteriorTieneMalla = false;
        var origen = terreno.center;
        for (int i = 0; i <= columnas; i++)
        {
            float u = i/(float)columnas;
            float x = Mathf.Lerp(terreno.min.x+.16f, terreno.max.x-.16f, u);
            float o = Mathf.PerlinNoise(x*.126f,semilla);
            float v = Mathf.PerlinNoise(x*.31f+16f,semilla+.31f);
            float perfil = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.24f,.75f,o*.68f+v*.32f));
            var interior = new Vector3(x,origen.y,borde.x-direccion*1.7f);
            var exterior = new Vector3(x,origen.y,borde.x+direccion*(2.95f+1.5f*perfil));
            bool hayInterior=decorador.TrySampleTerrainMesh(interior,out var arriba);
            bool hayExterior=decorador.TrySampleTerrainMesh(exterior,out var abajo);
            float caida = arriba.y-abajo.y;
            bool valida = hayInterior && hayExterior && caida>3.5f;

            // No invadir los huecos de la cascada ni trozos donde un camino realmente cruza.
            float cascada=terreno.min.x+terreno.size.x*.33f+8.42f;
            float recorte = Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.6f,4.8f,Mathf.Abs(x-cascada)));
            for (int j = 0; j < nodos.Count && recorte > 0; j++)
                recorte = Mathf.Min(recorte, Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.2f,2.7f,DistanciaXZ(nodos[j],interior))));
            var puntoBorde=new Vector3(x,arriba.y,borde.x-direccion*.52f);
            for (int j = 0; j < caminos.Count && recorte > 0; j++)
            {
                var camino=caminos[j];
                float margen=camino.margen+1.5f;
                if (x+margen < Mathf.Min(camino.a.x,camino.b.x) || x-margen > Mathf.Max(camino.a.x,camino.b.x)) continue;
                recorte = Mathf.Min(recorte, Mathf.SmoothStep(0,1,Mathf.InverseLerp(camino.margen+.35f,margen,
                    DistanciaSegmentoXZ(puntoBorde,camino.a,camino.b))));
            }
            recorte *= Mathf.SmoothStep(0,1,Mathf.Min(i,columnas-i)/2f);
            valida &= recorte>.03f;
            int inicio=vertices.Count;
            for (int fila = 0; fila < filas; fila++)
            {
                float salida, cota;
                switch (fila)
                {
                    case 0: salida=-1.7f; cota=arriba.y-.10f; break;
                    case 1: salida=Mathf.Lerp(-.58f,.52f,perfil)*recorte; cota=arriba.y-.14f-Mathf.Lerp(.22f,0,perfil)*recorte; break;
                    case 2: salida=Mathf.Lerp(.44f,1.91f,perfil)*recorte; cota=arriba.y-caida*Mathf.Lerp(.43f,.22f,perfil); break;
                    case 3: salida=Mathf.Lerp(.93f,2.88f,perfil)*recorte; cota=arriba.y-caida*Mathf.Lerp(.77f,.62f,v); break;
                    default: salida=Mathf.Abs(exterior.z-borde.x); cota=abajo.y-.30f; break;
                }

                // En los extremos de cada tramo las cuatro filas se entierran en el relieve existente.
                var p=new Vector3(x,cota,borde.x+direccion*salida);
                if ((!valida || recorte<.99f) && fila>0 && fila<filas-1
                    && decorador.TrySampleTerrainMesh(p,out var superficie))
                    p.y=valida ? Mathf.Lerp(superficie.y-.13f,p.y,recorte) : superficie.y-.13f;
                vertices.Add(p-origen);
                uv.Add(new Vector2(p.x,p.z)*.065f);
                if (fila==0 || i==0 || (!valida && !anterior) || !anteriorTieneMalla || !hayInterior || !hayExterior) continue;
                int a=inicio-filas+fila-1,b=a+filas,c=b+1,d=a+1;
                if (direccion<0) { Triangulo(indices,a,b,c); Triangulo(indices,a,c,d); }
                else { Triangulo(indices,a,c,b); Triangulo(indices,a,d,c); }
            }
            // Las columnas sumergidas terminan una cara, pero nunca unen una muestra que cayó fuera de la malla.
            anterior=valida;
            anteriorTieneMalla=hayInterior && hayExterior;
            if (!hayInterior || !hayExterior)
            {
                for (int j=0; j<filas; j++) vertices[inicio+j]=new Vector3(x-origen.x,-.25f,borde.x-origen.z);
            }
        }
        if (indices.Count==0) return;
        var malla=new Mesh { name="Cornisa erosionada del Paso", hideFlags=HideFlags.DontSave };
        malla.SetVertices(vertices); malla.SetUVs(0,uv); malla.SetTriangles(indices,0);
        malla.RecalculateNormals(); malla.RecalculateTangents();
        var pieza=Instalar(malla,origen);
        mallas.Add(malla);
        pieza.GetComponent<MeshRenderer>().sharedMaterial=suelo;
    }

    // Labio bajo el arco y la cresta central. Sólo se apoya del lado del barranco;
    // la cara principal no sustituye el suelo, los nodos ni la malla de colisión.
    void TallarCornisaNorteVisual(int calidad)
    {
        if (esculturas==null) return;
        const int filas=5;
        int columnas=calidad==0 ? 62 : 94;
        var vertices=new List<Vector3>((columnas+1)*filas);
        var datos=new List<Vector4>(vertices.Capacity);
        var colores=new List<Color32>(vertices.Capacity);
        var caras=new List<int>(columnas*(filas-1)*6);
        var origen=terreno.center;
        var pizarra=new Color32(82,94,111,255);
        float semilla=zona.FASE*.431f+19.9f;
        bool anterior=false;
        for (int i=0;i<=columnas;i++)
        {
            float u=i/(float)columnas, x=Mathf.Lerp(terreno.min.x+.22f,terreno.max.x-.22f,u);
            bool valida=decorador.TryObtenerCornisaNorteVisual(x,out float borde,out float exterior);
            var pie=new Vector3(x,origen.y,borde);
            var arriba=pie;
            if (valida) valida=decorador.TrySampleTerrainMesh(pie-Vector3.forward*exterior*.83f,out arriba);
            // Los cortes amplios dividen la cresta en tres cuerpos; el estrato fino
            // saca la recta sin convertirla en una fila de picos idénticos.
            float eros = Mathf.PerlinNoise(x*.195f,semilla), veta = Mathf.PerlinNoise(x*.49f,semilla+31f);
            float relieve = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.26f,.71f,eros*.69f+veta*.31f));
            float hombro = .92f*Mathf.Exp(-Mathf.Pow((u-.145f)/.095f,2))
                +.80f*Mathf.Exp(-Mathf.Pow((u-.45f)/.14f,2))
                +.62f*Mathf.Exp(-Mathf.Pow((u-.71f)/.12f,2));
            float garganta = Mathf.Max(Mathf.Exp(-Mathf.Pow((u-.315f)/.048f,2)),
                .76f*Mathf.Exp(-Mathf.Pow((u-.61f)/.037f,2)));
            float labio = Mathf.Clamp01(hombro*(1f-.86f*garganta)*Mathf.Lerp(.38f,1.15f,relieve));
            if(valida)
            {
                float margen=2.15f+labio*1.5f;
                foreach(var n in nodos)
                    if(DistanciaXZ(n,pie)<margen+paso*.13f) { valida=false; break; }
                foreach(var tramo in caminos)
                {
                    if(!valida) break;
                    if(x+margen<tramo.a.x && x+margen<tramo.b.x || x-margen>tramo.a.x && x-margen>tramo.b.x) continue;
                    if(DistanciaSegmentoXZ(pie,tramo.a,tramo.b)<margen+tramo.margen) {valida=false;break;}
                }
            }
            int ini=vertices.Count;
            for(int fila=0;fila<filas;fila++)
            {
                float fuera=fila==0 ? -.83f : fila==1 ? .12f+labio*.58f :
                    fila==2 ? 1.25f+labio*1.18f : fila==3 ? 2.35f+labio*1.28f : 3.92f+labio*.94f;
                var punto=pie+Vector3.forward*(fuera*exterior);
                float apoyo=arriba.y-6.5f;
                if (valida && decorador.TrySampleTerrainMesh(punto,out var suelo)) apoyo=suelo.y;
                punto.y=fila switch
                {
                    0=> arriba.y-.08f,
                    1=> arriba.y-.16f+labio*1.58f,
                    2=> Mathf.Max(apoyo-.09f,arriba.y-Mathf.Lerp(1.96f,.44f,relieve)*labio-.55f),
                    3=> Mathf.Max(apoyo-.12f,arriba.y-3.35f+labio*.83f),
                    _=> apoyo-.22f
                };
                vertices.Add(punto-origen);
                datos.Add(new Vector4(4,0,1,0)); colores.Add(pizarra);
                if(i==0 || fila==0 || !valida || !anterior) continue;
                int a=ini-filas+fila-1,b=a+filas,c=b+1,d=a+1;
                Triangulo(caras,a,b,c); Triangulo(caras,a,c,d);
            }
            anterior=valida;
        }
        if(caras.Count==0) return;
        var mesh=new Mesh {name="Perfil erosionado del barranco norte",hideFlags=HideFlags.DontSave};
        mesh.SetVertices(vertices); mesh.SetUVs(0,datos); mesh.SetColors(colores); mesh.SetTriangles(caras,0); mesh.RecalculateBounds();
        mallas.Add(mesh);
        Instalar(mesh,origen);
    }

    IEnumerator CrearAfloramientosDeLadera(int calidad)
    {
        if (esculturas == null) yield break;
        var azar=new System.Random(unchecked(decorador.GetReliefSeed() ^ 0x3A7F03));
        float Azar() => (float)azar.NextDouble();
        int grupos=calidad==0 ? 4 : 7;
        for (int tramo=0; tramo<grupos; tramo++)
        {
            // Los primeros planos del recorrido llevan una silueta mayor. Alternar con flancos bajos
            // y reservar huecos evita una hilera ornamental y no delata bifurcaciones por descubrir.
            float u=(tramo+.5f)/grupos;
            float lectura=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.07f,.79f,1-Mathf.Abs(u-.31f)*1.32f));
            bool piezaPrincipal=tramo==0 || tramo%3==1;
            Vector3 mejor=default;
            float mejorPuntaje=-1f, mejorRadio=0f, mejorAltura=0f, mejorFrente=0f;
            for (int intento=0; intento<34; intento++)
            {
                // Las reservas en torno a rutas y nodos son las mismas para todas las variantes.
                float x=terreno.min.x+terreno.size.x*(tramo+.08f+Azar()*.84f)/grupos;
                bool primerPlano=intento<16 ? tramo%3!=2 : ((intento/6+tramo)&1)==0;
                float z=terreno.min.z+terreno.size.z*(primerPlano ? .18f+Azar()*.29f : .58f+Azar()*.25f);
                float escala=intento>=25 ? .77f : 1f;
                float radio=Mathf.Clamp(paso*(.23f+.12f*Azar()+.05f*lectura)*escala,1.10f,2.72f);
                float altura=(piezaPrincipal ? .92f : .63f)*Mathf.Lerp(.73f,1f,lectura)*escala;
                if (calidad==0) altura*=.92f;
                var p=new Vector3(x,terreno.center.y,z);
                if (!LugarNatural(p,radio,paso*.30f,out var pie,true)) continue;
                // Reservar la proyección de la parte alta de las lajas en la cámara oblicua
                // y dejar claramente libre el suelo navegable, incluso cerca de caminos ocultos.
                float frente=altura*2.7f;
                var extremo=pie+Vector3.forward*frente;
                var huella=new Adorno { centro=(pie+extremo)*.5f,eje=Vector3.forward,semilargo=frente*.5f };
                bool libre=true;
                foreach (var n in nodos)
                    if (DistanciaSegmentoXZ(n,pie,extremo)<radio+paso*.34f) { libre=false; break; }
                if (!libre) continue;
                float espacio=paso;
                foreach (var camino in caminos)
                {
                    float margen=radio+camino.margen+.24f;
                    if (pie.x + margen + paso < Mathf.Min(camino.a.x,camino.b.x)
                        || pie.x - margen - paso > Mathf.Max(camino.a.x,camino.b.x)) continue;
                    float d=DistanciaTroncoCamino(huella,camino.a,camino.b)-margen;
                    if (d<0) { libre=false; break; }
                    espacio=Mathf.Min(espacio,d);
                }
                if (!libre) continue;
                // La roca se lee junto a la extensión de nieve pero no sobre su huella.
                float captura=1f-Mathf.Abs(espacio/paso-.34f);
                float puntaje=radio*(piezaPrincipal ? 1.5f : 1f)+.7f*captura
                    +(primerPlano && piezaPrincipal ? .28f : 0f);
                if (puntaje<=mejorPuntaje) continue;
                mejorPuntaje=puntaje; mejor=pie; mejorRadio=radio; mejorAltura=altura; mejorFrente=frente;
            }
            if (mejorPuntaje>=0)
            {
                var modelo=new EsculturaPaso(azar.Next());
                modelo.LajaDeLadera(mejorRadio,mejorAltura,piezaPrincipal,calidad==0,(dx,dz) =>
                    decorador.TrySampleTerrainMesh(mejor+new Vector3(dx,0,dz),out var apoyo) ? apoyo.y-mejor.y : 0);
                var pieza=Instalar(Registrar(modelo,"Lajas semienterradas del Paso"),mejor);
                adornos.Add(new Adorno { objeto=pieza,centro=mejor,radio=mejorRadio,proyeccion=mejorFrente });
            }
            yield return null;
        }
    }
}

internal sealed partial class EsculturaPaso
{
    public void LajaDeLadera(float radio, float altura, bool risco, bool bajo, System.Func<float,float,float> apoyo)
    {
        // Un cuerpo, una laja que se desprende y un pie de material, no piedras sueltas redondas.
        float angulo=R(-41,24);
        float mano=R(0,1)<.5f ? -1 : 1;
        var eje=Quaternion.Euler(0,angulo,0)*X;
        var lateral=Quaternion.Euler(0,angulo,0)*Z;
        int piezas=bajo ? 3 : risco ? 4 : 3;
        for (int i=0; i<piezas; i++)
        {
            float tam=radio*(i==0 ? R(.50f,.61f) : i==1 ? R(.29f,.38f) : R(.12f,.21f));
            float lado=i==0 ? -.13f : i==1 ? .35f : i==2 ? .67f : -.61f;
            var p=eje*(radio*lado*mano)+lateral*(radio*(i==1 ? R(-.09f,-.01f) : R(-.13f,.16f)));
            p.y=apoyo(p.x,p.z);
            Situar(p,angulo+R(-8,8));
            float alto=i==0 ? altura : i==1 ? altura*R(.38f,.57f) : altura*R(.14f,.26f);
            EstratoRoto(tam,tam*R(.49f,.67f),alto,mano,i>=2);
        }
    }

    void EstratoRoto(float ancho,float fondo,float alto,float lado,bool canto)
    {
        // La parte enterrada y la corona comparten contorno, con planos inclinados irregulares
        // y una cara cortada en la base. Mismo material facetado, sin brillo añadido.
        int n=canto ? 5 : 6;
        int ini=puntos.Count;
        float fase=R(-.31f,.21f);
        float altoBase=Mathf.Max(.10f,alto*.34f);
        var direcciones=new Vector3[n];
        for (int i=0; i<n; i++)
        {
            float a=fase+(i+R(-.125f,.125f))*2*Mathf.PI/n;
            direcciones[i]=V(Mathf.Cos(a)*ancho,R(.81f,1.04f),Mathf.Sin(a)*fondo*R(.89f,1.08f));
        }
        for (int i=0;i<n;i++)
        {
            var d=direcciones[i];
            Punto(V(d.x*1.035f,-altoBase,d.z),pizarra,ladera);
            Punto(V(d.x*R(.80f,.99f)+ancho*.13f*lado,
                alto*d.y*(.81f+.17f*lado*d.x/ancho),d.z*R(.77f,.97f)-fondo*.13f),pizarra,ladera);
        }
        int cima=Punto(V(ancho*lado*.17f,alto*.88f,-fondo*.09f),pizarra,ladera);
        for (int i=0;i<n;i++)
        {
            int a=ini+2*i,b=ini+2*((i+1)%n);
            Cara(a,b,a+1); Cara(a+1,b,b+1); Cara(cima,a+1,b+1);
        }
    }
}
