using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class AdornosPasoVientoHelado
{
    readonly List<Vector4> vegetacionExistente = new List<Vector4>();
    readonly List<Vector4> obstaculosTroncos = new List<Vector4>();
    static readonly Vector3[] BordesDetalle = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };

    const float EscalaVestigios = .80f;
    const float TinteVestigios = .93f;
    Material laminas, restos;
    readonly Mesh[] siluetas = new Mesh[8];

    // Cortes en pixeles del atlas de 1254. La copa entra en el hueco bajo la cornamenta.
    // Cada fila define Y, borde izquierdo y borde derecho. El pivote queda al pie del dibujo.
    static readonly Vector3[][] cortes = {
        new[]{new Vector3(0,5,578),new Vector3(175,5,578),new Vector3(240,5,484),
            new Vector3(382,5,484),new Vector3(469,5,484),new Vector3(570,5,570),new Vector3(658,5,570)},
        new[]{new Vector3(77,590,1250),new Vector3(180,590,1250),new Vector3(250,488,1250),
            new Vector3(408,488,1250),new Vector3(487,600,1250),new Vector3(640,600,1250)},
        new[]{new Vector3(668,0,608),new Vector3(803,0,608),new Vector3(975,0,608),new Vector3(1225,0,608)},
        new[]{new Vector3(730,630,1250),new Vector3(1210,630,1250)},
        // Segunda lámina: carreta, piedras votivas, grupo de alerces y osamenta.
        new[]{new Vector3(75,4,610),new Vector3(610,4,610)},
        new[]{new Vector3(4,630,1248),new Vector3(150,630,1248),new Vector3(190,630,1248),
            new Vector3(230,630,1248),new Vector3(270,630,1248),new Vector3(305,630,1248),new Vector3(605,630,1248)},
        new[]{new Vector3(645,2,605),new Vector3(880,2,605),new Vector3(1220,2,605)},
        new[]{new Vector3(670,612,1252),new Vector3(1200,612,1252)}
    };

    void PrepararLaminas()
    {
        var atlas = Resources.Load<Texture2D>("PasoVientoHeladoReliquias");
        if (atlas == null) { Debug.LogWarning("[Paso] No se encontró el atlas de vestigios."); return; }
        laminas = new Material(materialHierba) { name = "Vestigios del Paso", mainTexture = atlas };
        laminas.color = new Color(TinteVestigios, TinteVestigios, TinteVestigios, 1f);
        laminas.SetFloat("_UsarColorVertices",0);
        laminas.SetFloat("_LaminaPaso",1);
        laminas.SetFloat("_Cutoff",.38f);
        var segundo = Resources.Load<Texture2D>("PasoVientoHeladoRestos");
        if (segundo != null)
            restos = new Material(laminas) { name="Restos del Paso", mainTexture=segundo };
    }

    static readonly float[] bases = {620,594,1168,1160,570,563,1167,1160};
    static readonly float[] ejes = {360,989,340,950,344,954,292,922};
    static readonly float[] tamanos = {2.15f,1.90f,1.65f,1.7f,1.82f,2.24f,2.43f,1.92f};

    // En el atlas de restos, la tela libre termina antes del nudo y de la roca inferior.
    // Las filas y columnas fijas impiden que el shader interpole viento sobre la piedra.
    static readonly float[] columnasEstandarte = {630,680,730,780,830,875,1248};

    Mesh Silueta(int tipo)
    {
        if (siluetas[tipo] != null) return siluetas[tipo];
        var filas = cortes[tipo];
        float pie = bases[tipo];
        float eje = ejes[tipo];
        var v = new List<Vector3>();
        var uv = new List<Vector2>();
        var colores = new List<Color>();
        var indices = new List<int>();
        bool estandarte = tipo == 5;
        int columnas = estandarte ? columnasEstandarte.Length : 2;
        foreach (var fila in filas)
        {
            int k = v.Count;
            for(int j=0;j<columnas;j++)
            {
                float x = estandarte ? columnasEstandarte[j] : (j==0 ? fila.y : fila.z);
                float alto = (pie-fila.x)/600f;
                v.Add(new Vector3((x-eje)/600f,alto,alto*.42f));
                uv.Add(new Vector2(x/1254f,1-fila.x/1254f));
                float peso = tipo==1 || tipo==6 ? Mathf.Max(0,alto)*.28f :
                    (tipo==0 || tipo==2) && j==0 ? Mathf.Clamp01(alto*1.8f) : 0;
                if (estandarte && fila.x > 150 && fila.x < 305)
                    peso = Mathf.InverseLerp(875f, 647f, x);
                colores.Add(new Color(1,1,1,peso));
            }
            if (k == 0) continue;
            for (int i=k; i<k+columnas-1; i++)
            {
                Triangulo(indices,i-columnas,i-columnas+1,i);
                Triangulo(indices,i,i-columnas+1,i+1);
            }
        }
        var mesh = new Mesh {name="Lámina del Paso "+tipo,hideFlags=HideFlags.DontSave};
        mesh.SetVertices(v); mesh.SetUVs(0,uv); mesh.SetColors(colores); mesh.SetTriangles(indices,0);
        mesh.RecalculateNormals();
        mallas.Add(mesh);
        return siluetas[tipo]=mesh;
    }

    // La parte alta del dibujo se proyecta hacia el fondo sobre el plano del camino.
    // La franja es conservadora para la cámara oblicua y no depende del zoom al generar.
    static float ProyeccionLamina(float radio,int tipo)
    {
        float alto=(bases[tipo]-cortes[tipo][0].x)/600f;
        return alto*radio*tamanos[tipo]*2.25f;
    }

    bool TapaRecorrido(Vector3 pie,float radio,int tipo)
    {
        float largo=ProyeccionLamina(radio,tipo);
        var extremo=pie+Vector3.forward*largo;
        foreach(var nodo in nodos)
            if(DistanciaSegmentoXZ(nodo,pie,extremo)<radio+paso*.18f) return true;
        var franja=new Adorno {centro=(pie+extremo)*.5f,eje=Vector3.forward,semilargo=largo*.5f};
        foreach(var tramo in caminos)
        {
            float ancho=radio+tramo.margen;
            if(Mathf.Min(tramo.a.x,tramo.b.x)>pie.x+ancho || Mathf.Max(tramo.a.x,tramo.b.x)<pie.x-ancho) continue;
            if(DistanciaTroncoCamino(franja,tramo.a,tramo.b)<ancho) return true;
        }
        return false;
    }

    void ColocarLamina(Vector3 centro,float radio,int tipo)
    {
        var go = new GameObject("Vestigio del Paso "+tipo) {layer=zona.TexturaTerreno.gameObject.layer};
        go.transform.SetParent(raiz.transform,false);
        go.transform.position=centro;
        go.transform.localScale=Vector3.one*radio*tamanos[tipo];
        go.AddComponent<MeshFilter>().sharedMesh=Silueta(tipo);
        var dibujo=go.AddComponent<MeshRenderer>();
        dibujo.sharedMaterial=esculturas!=null && (tipo==0 || tipo==5) ? esculturas : tipo>=4 ? restos : laminas;
        dibujo.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        adornos.Add(new Adorno {objeto=go,centro=centro,radio=radio,proyeccion=ProyeccionLamina(radio,tipo)});
    }


    IEnumerator DistribuirVestigios(int calidad)
    {
        // Repartir por superficie, independientemente de los nodos y la posición de la caravana.
        int columnas=calidad==0 ? 10 : calidad==1 ? 12 : 14, filas=calidad==0 ? 4 : 6;
        var anteriores=new List<Vector3>[8];
        for(int k=0;k<anteriores.Length;k++) anteriores[k]=new List<Vector3>();
        // Se conserva el índice 4 de la carreta en el atlas compartido, fuera del reparto.
        int[] mezcla=restos != null
            ? new[]{5,6,3,0,7,1,6,2,3,6,1,7,5,3,6,0,1,2,6}
            : new[]{0,1,3,2,1,3,1,2,3,1};
        int total=0;
        float escala=Mathf.Clamp(paso,4.5f,5.8f);
        // Alternar franjas evita que todos los hitos de un tipo queden en la misma fila.
        for(int i=0;i<columnas*filas;i++)
        {
            int x=i/filas, z=(i%filas+x*2)%filas;
            for(int j=0;j<28;j++)
            {
                float u=(x+Rango(.05f,.95f))/columnas, v=(z+Rango(.05f,.95f))/filas;
                var p=new Vector3(terreno.min.x+u*terreno.size.x,terreno.center.y,terreno.min.z+v*terreno.size.z);
                float radio=escala*Rango(.155f,.218f)*(j>=18 ? .82f : 1f);
                // Se admite hierba a los pies. Se mantienen los márgenes de caminos, nodos y cornisas.
                if(!LugarNatural(p,radio,paso*.22f,out var centro,true)) continue;
                int tipo=mezcla[total%mezcla.Length];
                bool Libre(int id)
                {
                    float distancia=escala*(id==1 || id==3 || id==6 ? 1.12f : 2.35f);
                    foreach(var otro in anteriores[id])
                        if(DistanciaXZ(otro,centro)<distancia) return false;
                    return true;
                }
                if(!Libre(tipo))
                {
                    if(j<9) continue;
                    tipo=restos!=null && Libre(6) ? 6 : Libre(3) ? 3 : 1;
                    if(!Libre(tipo)) continue;
                }
                // La silueta inclinada puede sobresalir del círculo de apoyo.
                float huella = radio * tamanos[tipo] * .8f;
                if (!decorador.PasaMargenCornisasPaso(centro, huella)) continue;
                if(TapaRecorrido(centro,radio,tipo)) continue;
                // Mantener los claros originales y reducir juntos el dibujo, la sombra y su proyección.
                if (tipo == 3 && esculturas != null)
                {
                    // La pizarra natural del atlas se reemplaza, no se combina con una piedra encima.
                    float ancho = radio * EscalaVestigios * 1.17f;
                    float alto = radio * Mathf.Lerp(.53f,.78f,Mathf.PerlinNoise(centro.x*.37f,centro.z*.41f));
                    if (!PasaHuellaPiedra(centro,ancho,alto)) continue;
                    ColocarPizarraNevada(centro,ancho,alto,calidad);
                }
                else ColocarLamina(centro,radio * EscalaVestigios,tipo);
                anteriores[tipo].Add(centro);
                total++;
                break;
            }
            if(i%5==4) yield return null;
        }
#if UNITY_EDITOR
        Debug.Log($"[Paso] Vestigios colocados {total}, efigies {anteriores[0].Count}, enebros {anteriores[1].Count}, cercos {anteriores[2].Count}, pizarra {anteriores[3].Count}, piedras votivas {anteriores[5].Count}, alerces {anteriores[6].Count}, osamentas {anteriores[7].Count}");
#endif
    }

    IEnumerator GenerarDetallesNaturales(int calidad)
    {
        if (materialHierba == null) yield break;
        vegetacionExistente.Clear();
        obstaculosTroncos.Clear();
        // Respeta el apoyo de árboles, rocas y aldeas ya colocados por el decorador.
        string nombreMaleza = zona.PasoVientoHelado_Maleza1 != null ? zona.PasoVientoHelado_Maleza1.name+"(Clone)" : null;
        foreach (Transform hijo in decorador.transform)
        {
            if (!hijo.gameObject.activeSelf || !hijo.name.EndsWith("(Clone)")) continue;
            var renderer = hijo.GetComponentInChildren<MeshRenderer>();
            float radio = renderer != null ? Mathf.Clamp(Mathf.Min(renderer.bounds.size.x, renderer.bounds.size.z) * .25f, .18f, paso * .4f) : .25f;
            vegetacionExistente.Add(new Vector4(hijo.position.x, 0, hijo.position.z, radio));
            // La hierba menuda y los decals pueden quedar debajo de un tronco; árboles, rocas y aldeas no.
            if (zona.PasoVientoHelado_Maleza1 != null && hijo.name == nombreMaleza) continue;
            if (renderer == null || renderer.bounds.size.y > .55f || radio > .48f)
                obstaculosTroncos.Add(new Vector4(hijo.position.x, 0, hijo.position.z, radio));
        }

        PrepararLaminas();
        if (laminas != null) yield return DistribuirVestigios(calidad);
        // Un puñado de candidatos por manchón favorece los huecos sin crear una grilla visible.
        int cantidad = Mathf.Clamp(Mathf.RoundToInt(terreno.size.x * terreno.size.z / (paso * paso * 1.5f)), 32, 90);
        if (calidad == 0) cantidad = Mathf.RoundToInt(cantidad * .6f);
        else if (calidad == 1) cantidad = Mathf.RoundToInt(cantidad * .8f);
        if (laminas != null) cantidad = (cantidad+2)/3;
        for (int i = 0; i < cantidad; i++)
        {
            float radio = paso * Rango(.13f, .23f), mejor = -1f;
            Vector3 centro = Vector3.zero;
            for (int intento = 0; intento < 16; intento++)
            {
                var candidato = new Vector3(Rango(terreno.min.x + radio, terreno.max.x - radio), terreno.center.y,
                    Rango(terreno.min.z + radio, terreno.max.z - radio));
                if (!LugarNatural(candidato, radio, paso * .22f, out candidato)) continue;
                float espacio = paso * 2;
                foreach (var adorno in adornos) espacio = Mathf.Min(espacio, DistanciaXZ(candidato, adorno.centro) - adorno.radio);
                foreach (var ocupado in vegetacionExistente) espacio = Mathf.Min(espacio, DistanciaXZ(candidato, ocupado) - ocupado.w);
                if (espacio > mejor) { mejor = espacio; centro = candidato; }
            }
            if (mejor >= 0) CrearDetalleNatural(centro,radio,i%4);
            if (i % 4 == 3) yield return null;
        }

        // Detalles laterales en el terreno de los nodos, nunca un aro ni una plataforma.
        // Misma mezcla que en los huecos para que no señalen el tipo ni el estado de un nodo oculto.
        var ordenados = new List<Vector3>(nodos);
        ordenados.Sort((a, b) => a.x == b.x ? a.z.CompareTo(b.z) : a.x.CompareTo(b.x));
        foreach (var nodo in ordenados)
        {
            int colocados = 0, objetivo = calidad == 0 ? 1 : 2;
            for (int intento = 0; intento < 18 && colocados < objetivo; intento++)
            {
                float angulo = Rango(0, Mathf.PI * 2), distancia = paso * Rango(.25f, .46f);
                float radio = paso * Rango(.075f, .12f);
                var centro = nodo + new Vector3(Mathf.Cos(angulo), 0, Mathf.Sin(angulo)) * distancia;
                if (!LugarNatural(centro, radio, paso * .15f, out centro)) continue;
                CrearDetalleNatural(centro, radio, rng.Next(0, 4));
                colocados++;
            }
            yield return null;
        }
        vegetacionExistente.Clear();
        obstaculosTroncos.Clear();
    }

    IEnumerator GenerarTroncosNevados()
    {
        var prefab = Resources.Load<GameObject>("ObjetosMapa/PasoVientoHelado_TroncoCaidoNevado");
        if (prefab == null) yield break;
        int colocados = 0;
        for (int intento = 0; intento < 1200 && colocados < 3; intento++)
        {
            float escala = (intento < 400 ? Rango(.9f, 1.12f) : Rango(.82f, 1f)) * .7f;
            float radio = 3f * escala;
            var giro = Quaternion.Euler(0, Rango(-70, 70), 0);
            var candidato = new Vector3(Rango(terreno.min.x + radio, terreno.max.x - radio), terreno.center.y,
                Rango(terreno.min.z + radio, terreno.max.z - radio));
            if (LugarTronco(candidato, escala, giro, out var centro, out var normal))
            {
                var objeto = Instantiate(prefab, raiz.transform);
                objeto.name = "Tronco ancestral caído nevado";
                objeto.transform.position = centro + normal * .025f;
                objeto.transform.rotation = Quaternion.FromToRotation(Vector3.up, normal) * giro;
                objeto.transform.localScale = Vector3.one * escala;
                // Huella alargada para que revelar un camino cercano no retire un tronco que está a su lado.
                adornos.Add(new Adorno { objeto = objeto, centro = centro, radio = radio,
                    eje = giro * Vector3.right, semilargo = 1.9f * escala, semiancho = 1.05f * escala });
                colocados++;
            }
            if (intento % 8 == 7) yield return null;
        }
    }

    bool LugarTronco(Vector3 punto, float escala, Quaternion giro, out Vector3 centro, out Vector3 normal)
    {
        if (!decorador.TrySampleSurface(punto, out centro, out normal) || normal.y < .97f) return false;
        // Muestrea toda la huella, incluidas raíces y ramas, en vez de exigir un claro circular enorme.
        for (int x = 0; x < 6; x++)
        for (int z = -1; z <= 1; z += 2)
        {
            var offset = giro * new Vector3((x * .9f - 2.25f) * escala, 0, z * .55f * escala);
            if (!LugarNatural(centro + offset, .55f * escala, paso * .16f, out var suelo, true)) return false;
            float alturaPlano = centro.y - (normal.x * offset.x + normal.z * offset.z) / normal.y;
            if (Mathf.Abs(suelo.y - alturaPlano) > .20f) return false;
        }
        return true;
    }

    bool LugarNatural(Vector3 punto, float radio, float margenNodo, out Vector3 centro, bool paraTronco = false)
    {
        centro = punto;
        if (punto.x - radio < terreno.min.x || punto.x + radio > terreno.max.x
            || punto.z - radio < terreno.min.z || punto.z + radio > terreno.max.z
            || !decorador.PasaMargenCornisasPaso(punto, radio)) return false;
        if (!decorador.TrySampleSurface(punto, out centro, out var normal) || normal.y < .86f
            || centro.y < zona.TexturaTerreno.transform.position.y - .65f) return false;
        foreach (var nodo in nodos)
            if (DistanciaXZ(nodo, centro) < radio + margenNodo) return false;
        foreach (var tramo in caminos)
            if (DistanciaSegmentoXZ(centro, tramo.a, tramo.b) < radio + tramo.margen) return false;
        foreach (var ocupado in paraTronco ? obstaculosTroncos : vegetacionExistente)
            if (DistanciaXZ(centro, ocupado) < radio + ocupado.w) return false;
        foreach (var adorno in adornos)
            if (DistanciaXZ(centro, adorno.centro) < radio + adorno.radio + paso * .04f) return false;
        foreach (var direccion in BordesDetalle)
            if (!decorador.TrySampleSurface(centro + direccion * radio, out var borde, out var normalBorde)
                || normalBorde.y < .8f || Mathf.Abs(borde.y - centro.y) > .32f) return false;
        return true;
    }

    void CrearDetalleNatural(Vector3 centro, float radio, int tipo)
    {
        var vertices = new List<Vector3>(); var colores = new List<Color>(); var indices = new List<int>();
        var giro = Quaternion.Euler(0, Rango(0, 360), 0);
        // Una base discontinua de lajas pequeñas integra las matas y la madera con la nieve.
        for (int i = 0; i < (tipo == 2 ? 15 : 7); i++)
        {
            var offset = giro * new Vector3(Rango(-.65f, .65f) * radio, 0, Rango(-.35f, .35f) * radio);
            offset.y = Superficie(centro + offset).y - centro.y;
            float tam = radio * Rango(.065f, tipo == 2 ? .23f : .14f);
            int inicio = colores.Count;
            AgregarPiedra(vertices, colores, indices, offset, tam, tam * Rango(.18f, .4f), false, false);
            for (int j = inicio; j < colores.Count; j++)
            {
                Color color = colores[j] * .62f; color.a = 1;
                colores[j] = color;
            }
            // Líquenes oliva y gris, apagados: sin manchas blancas ni emisión.
            if (i % 3 == 0)
                for (int j = inicio + 6; j < colores.Count; j++) colores[j] = Color.Lerp(colores[j], new Color(.23f, .26f, .16f), .65f);
        }
        int indicesLajas = indices.Count;
        if (tipo == 0 || tipo == 3)
        {
            // Sauce enano / enebro rastrero: silueta ancha y baja, ramas desiguales.
            for (int i = 0; i < (tipo == 0 ? 9 : 6); i++)
            {
                float angulo = Rango(0, Mathf.PI * 2), largo = radio * Rango(.35f, .78f);
                var direccion = new Vector3(Mathf.Cos(angulo), 0, Mathf.Sin(angulo));
                var baseRama = Superficie(centro + direccion * radio * .07f) - centro;
                var medio = Superficie(centro + direccion * largo * .48f) - centro + Vector3.up * radio * Rango(.15f, .30f);
                var punta = Superficie(centro + direccion * largo) - centro + Vector3.up * radio * Rango(.17f, .36f);
                var corteza = new Color(.22f, .21f, .18f);
                AgregarRama(vertices, colores, indices, baseRama, medio, radio * .025f, corteza);
                AgregarRama(vertices, colores, indices, medio, punta, radio * .016f, corteza);
                for (int j = 0; j < 3; j++)
                {
                    float t = .3f + j * .23f;
                    var nacimiento = Vector3.Lerp(medio, punta, t);
                    var lateral = Vector3.Cross(direccion, Vector3.up) * (j % 2 == 0 ? 1 : -1);
                    var extremo = nacimiento + lateral * radio * Rango(.12f, .25f) + Vector3.up * radio * .10f;
                    AgregarRama(vertices, colores, indices, nacimiento, extremo, radio * .009f, corteza);
                    if (tipo == 0) AgregarFollaje(vertices, colores, indices, extremo, direccion, radio * Rango(.08f, .13f));
                }
                if (tipo == 0) AgregarFollaje(vertices, colores, indices, punta, direccion, radio * .11f);
            }
        }
        else if (tipo == 1)
        {
            // Rama caída semienterrada, con bifurcaciones y madera expuesta en el extremo.
            var a = Superficie(centro + giro * Vector3.left * radio * .73f) - centro + Vector3.up * radio * .04f;
            var b = Superficie(centro + giro * Vector3.right * radio * .70f) - centro + Vector3.up * radio * .08f;
            AgregarRama(vertices, colores, indices, a, b, radio * .065f, new Color(.23f, .20f, .17f));
            for (int i = 0; i < 4; i++)
            {
                var inicio = Vector3.Lerp(a, b, .22f + i * .16f);
                var fin = inicio + giro * new Vector3(radio * .16f, radio * .04f, radio * Rango(.22f, .35f) * (i % 2 == 0 ? 1 : -1));
                fin.y = Superficie(centro + fin).y - centro.y + radio * .045f;
                AgregarRama(vertices, colores, indices, inicio, fin, radio * .024f, new Color(.27f, .24f, .20f));
            }
        }
        string nombre = tipo == 0 ? "Enebro rastrero escarchado" : tipo == 1 ? "Rama caída semienterrada"
            : tipo == 2 ? "Lajas de pizarra con líquenes" : "Sauce enano seco";
        var objeto = CrearObjeto(nombre, centro, radio, vertices, colores, indices);
        objeto.GetComponent<MeshRenderer>().sharedMaterial = materialHierba;
        if (materialPiedra == null) return;
        // Las lajas van en su propia submalla para llevar la textura de pizarra sin alcanzar ramas ni follaje.
        var malla = objeto.GetComponent<MeshFilter>().sharedMesh;
        malla.subMeshCount = 2;
        malla.SetTriangles(indices.GetRange(0, indicesLajas), 0);
        malla.SetTriangles(indices.GetRange(indicesLajas, indices.Count - indicesLajas), 1);
        objeto.GetComponent<MeshRenderer>().sharedMaterials = new[] { materialPiedra, materialHierba };
    }

    void AgregarRama(List<Vector3> vertices, List<Color> colores, List<int> indices, Vector3 a, Vector3 b, float grosor, Color color)
    {
        int inicio = vertices.Count;
        var eje = (b - a).normalized;
        var lateral = Vector3.Cross(eje, Vector3.up).normalized;
        if (lateral.sqrMagnitude < .01f) lateral = Vector3.right;
        var arriba = Vector3.Cross(lateral, eje).normalized;
        for (int extremo = 0; extremo < 2; extremo++)
        for (int i = 0; i < 5; i++)
        {
            float angulo = i * Mathf.PI * 2 / 5;
            var normal = lateral * Mathf.Cos(angulo) + arriba * Mathf.Sin(angulo);
            vertices.Add((extremo == 0 ? a : b) + normal * grosor * (extremo == 0 ? 1 : .45f));
            colores.Add(Color.Lerp(color * .78f, new Color(.46f, .49f, .48f), Mathf.Max(0, normal.y) * .55f));
        }
        for (int i = 0; i < 5; i++)
        {
            int j = (i + 1) % 5;
            Triangulo(indices, inicio + i, inicio + j, inicio + i + 5);
            Triangulo(indices, inicio + j, inicio + j + 5, inicio + i + 5);
        }
        Triangulo(indices, inicio + 5, inicio + 7, inicio + 6);
        Triangulo(indices, inicio + 5, inicio + 8, inicio + 7);
        Triangulo(indices, inicio + 5, inicio + 9, inicio + 8);
    }

    void AgregarFollaje(List<Vector3> vertices, List<Color> colores, List<int> indices, Vector3 centro, Vector3 direccion, float tam)
    {
        var lado = Vector3.Cross(direccion, Vector3.up);
        // Racimos de acículas estrechas: evitan hojas grandes o paneles rectangulares al acercar la cámara.
        for (int i = 0; i < 7; i++)
        {
            int inicio = vertices.Count;
            float t = i / 6f, signo = i % 2 == 0 ? 1 : -1;
            var baseHoja = centro + direccion * tam * (t - .6f);
            var punta = baseHoja + (direccion * .6f + lado * signo * .65f + Vector3.up * .32f) * tam;
            var ancho = lado * tam * .09f;
            vertices.Add(baseHoja - ancho); vertices.Add(baseHoja + ancho);
            vertices.Add((baseHoja + punta) * .5f + Vector3.up * tam * .12f); vertices.Add(punta);
            var oscuro = new Color(.14f, .21f, .18f); var claro = new Color(.30f, .37f, .33f);
            colores.Add(oscuro); colores.Add(oscuro); colores.Add(claro); colores.Add(claro);
            Triangulo(indices, inicio, inicio + 2, inicio + 1);
            Triangulo(indices, inicio, inicio + 3, inicio + 2); Triangulo(indices, inicio + 1, inicio + 2, inicio + 3);
        }
    }
}
