using System.Collections.Generic;
using UnityEngine;

internal sealed partial class BarricadaBosque
{
    int revision;
    Vector3 ancla;
    MeshRenderer volumen;
    readonly Vector4[] carros = new Vector4[7];
    MaterialPropertyBlock paso;
    static readonly int Posiciones = Shader.PropertyToID("_PasoCarros");
    static readonly int Cantidad = Shader.PropertyToID("_PasoCantidad");
    bool habiaCarros;
    static readonly int Bruma = Shader.PropertyToID("_OcultoBruma");
    float brumaActual, brumaPrevia;

    // Cada carro conserva su propio fundido. No se modifica el material compartido.
    internal void ActualizarPaso(MapaManager mapa, float dt)
    {
        if (mapa == null) return;
        int activos = 0;
        void Carro(int i, GameObject go)
        {
            bool visible = go && go.activeInHierarchy;
            if (visible)
            {
                var p = go.transform.position;
                var d = p - origen;
                visible = d.x*d.x + d.z*d.z < 2.1f*2.1f;
                if (visible)
                {
                    var t = go.transform;
                    int hijo = i == 0 ? 4 : 0;
                    // El pivote del modelo está al pie del caballo. Centrar en la lanza del carro.
                    if (t.childCount > hijo)
                    {
                        var visual = t.GetChild(hijo);
                        visible = visual.gameObject.activeInHierarchy;
                        p = visual.TransformPoint(0,0,-3.65f);
                    }
                    carros[i].x = p.x;
                    carros[i].y = p.y + .21f;
                    carros[i].z = p.z;
                }
            }
            carros[i].w = Mathf.MoveTowards(carros[i].w, visible ? 1 : 0, dt/.4f);
            if (carros[i].w > 0) activos = i+1;
        }
        Carro(0,mapa.goCaravana);
        Carro(1,mapa.goCaravanafollower1);
        Carro(2,mapa.goCaravanafollower2);
        Carro(3,mapa.goCaravanafollower3);
        Carro(4,mapa.goCaravanafollower4);
        Carro(5,mapa.goCaravanafollower5);
        Carro(6,mapa.goCaravanafollower6);
        if (activos == 0 && !habiaCarros && brumaActual == brumaPrevia) return;
        brumaPrevia = brumaActual;
        habiaCarros = activos > 0;
        paso ??= new MaterialPropertyBlock();
        paso.SetInt(Cantidad,activos);
        paso.SetFloat(Bruma,brumaActual);
        paso.SetVectorArray(Posiciones,carros);
        volumen.SetPropertyBlock(paso);
        bloqueMiradas ??= new MaterialPropertyBlock();
        bloqueMiradas.SetInt(Cantidad,activos);
        bloqueMiradas.SetFloat(Bruma,brumaActual);
        bloqueMiradas.SetVectorArray(Posiciones,carros);
        efectos.SetPropertyBlock(bloqueMiradas);
    }

    // Coordenadas XZ en metros respecto al aro. Sólo se calcula al construir o cambiar las conexiones.
    sealed class Distribucion
    {
        readonly List<(Vector2 a, Vector2 eje, float inversa, float margen)> tramos = new();
        readonly List<Vector3> ocupados = new();
        public Vector2 centro;
        public float escala;

        public Distribucion(Nodo nodo, int codigo, float tam)
        {
            escala = tam;
            var contenedor = nodo.scMapaManager?.scContenedordeNodos;
            if (contenedor == null) return;
            foreach (var otro in contenedor.listTodosNodos)
            {
                if (!otro) continue;
                var lista = otro.ConexionesSalientes;
                for (int i=0; i<lista.Count; i++)
                {
                    var c = lista[i];
                    if (c == null || !c.linea || c.EsAtajoSubterraneo || (otro != nodo && c.destino != nodo)) continue;
                    var lr = c.linea.GetComponent<LineRenderer>();
                    if (!lr) continue;
                    var anterior = Vector2.zero;
                    for (int j=0;j<lr.positionCount;j++)
                    {
                        var p = lr.GetPosition(otro == nodo ? j : lr.positionCount-1-j);
                        if (!lr.useWorldSpace) p = lr.transform.TransformPoint(p);
                        p -= nodo.transform.position;
                        var actual = new Vector2(p.x,p.z);
                        var eje = actual-anterior;
                        if (eje.sqrMagnitude < .0025f) continue;
                        tramos.Add((anterior,eje,1/eje.sqrMagnitude,Mathf.Clamp(c.anchoVisualBase*.5f+.05f,.21f,.34f)));
                        anterior = actual;
                        if (actual.sqrMagnitude > (codigo == CodigoAldea ? 10 : 4)) break;
                    }
                }
            }
            if (tramos.Count == 0 || codigo == CodigoAldea) return;
            // Huellas de los volúmenes principales. El tercer valor es el radio de apoyo.
            Vector3[] baseNodo = codigo switch
            {
                CodigoJefe => new[]{new Vector3(.87f,1.94f,.94f),new Vector3(-.63f,1.79f,.39f),new Vector3(2.13f,1.89f,.35f)},
                CodigoCampamento => new[]{new Vector3(0,1.68f,.16f),new Vector3(0,Modelo.ZFogata,.39f)},
                CodigoEvento => new[]{new Vector3(0,1.13f,.46f),new Vector3(-.96f,1.1f,.25f),new Vector3(.98f,1.11f,.25f)},
                CodigoSalvamento => new[]{new Vector3(-.65f,1.25f,.48f),new Vector3(0,1.25f,.65f),new Vector3(.65f,1.25f,.48f)},
                CodigoRecursos => new[]{new Vector3(-.85f,1.11f,.68f),new Vector3(-1.65f,.92f,.4f)},
                CodigoSantuario => new[]{new Vector3(-1.22f,1.39f,.55f),new Vector3(0,1.39f,.67f),new Vector3(1.22f,1.39f,.55f)},
                CodigoDescanso => new[]{new Vector3(-1.18f,1.34f,.49f),new Vector3(.14f,1.09f,.61f),new Vector3(1.24f,1.03f,.46f)},
                CodigoComercio => new[]{new Vector3(-1,1.09f,.63f),new Vector3(0,1.18f,.61f),new Vector3(1,1.09f,.63f)},
                CodigoEmboscada => new[]{new Vector3(0,.48f,.14f),new Vector3(-1.36f,.69f,.29f),new Vector3(1.36f,.69f,.29f)},
                _ => new[]{new Vector3(-1.43f,.76f,.22f),new Vector3(0,.83f,.19f),new Vector3(1.43f,.76f,.22f)}
            };
            float mejor = float.PositiveInfinity;
            for(int x=-6;x<=6;x++)
            for(int z=0;z<=9;z++)
            {
                var delta=new Vector2(x,z)*(.114f*tam);
                float coste=delta.sqrMagnitude;
                if (coste>=mejor) continue;
                foreach(var h in baseNodo) coste+=Penalidad(delta+(Vector2)h*tam,h.z*tam);
                if (coste>=mejor) continue;
                mejor=coste; centro=delta;
            }
            foreach(var h in baseNodo) ocupados.Add(new Vector3(centro.x+h.x*escala,centro.y+h.y*escala,h.z*escala));
        }

        public Vector2 LateralCueva(float lado,float x)
        {
            float mejor=float.MaxValue;
            Vector2 resultado=default;
            for(int i=-4;i<=5;i++)
            {
                var p=new Vector2(lado*x,.41f+i*.24f);
                float coste=.01f*i*i;
                foreach(var t in tramos)
                {
                    var d=p-t.a;
                    d-=t.eje*Mathf.Clamp01(Vector2.Dot(d,t.eje)*t.inversa);
                    coste+=Mathf.Max(0,.73f+t.margen-d.magnitude);
                }
                if(coste<mejor) { resultado=p; mejor=coste; }
            }
            return resultado;
        }

        float Penalidad(Vector2 p,float radio)
        {
            float invasion = Mathf.Max(0,.31f+radio-p.magnitude);
            float borde = Mathf.Max(0,p.magnitude+radio-1.24f);
            float ruta=0;
            foreach(var t in tramos)
            {
                var d=p-t.a;
                d-=t.eje*Mathf.Clamp01(Vector2.Dot(d,t.eje)*t.inversa);
                ruta=Mathf.Max(ruta,t.margen+radio-d.magnitude);
            }
            return 100*invasion*invasion+22*ruta*ruta+5*borde*borde;
        }

        public bool EnCamino(float x,float z)
        {
            if (tramos.Count==0) return false;
            var p=centro+new Vector2(x,z)*escala;
            if (p.sqrMagnitude<.31f*.31f) return true;
            foreach(var t in tramos)
            {
                var d=p-t.a;
                d-=t.eje*Mathf.Clamp01(Vector2.Dot(d,t.eje)*t.inversa);
                if(d.sqrMagnitude<t.margen*t.margen) return true;
            }
            return false;
        }

        // Las casas se sitúan antes de generar sus cimientos y sus chimeneas.
        public Vector2 Solar(float x,float z,float radio)
        {
            var objetivo = new Vector2(x,z);
            var mejor = objetivo;
            float minimo = float.PositiveInfinity;
            for(int i=-21;i<=21;i++)
            for(int j=-17;j<=21;j++)
            {
                var p=new Vector2(i,j)*.16f;
                if(p.sqrMagnitude>11.68f || (p.y<.2f && Mathf.Abs(p.x)<1.37f)) continue;
                float coste=.04f*(p-objetivo).sqrMagnitude;
                if(coste>=minimo) continue;
                coste+=Penalidad(p*escala,radio*escala);
                foreach(var h in ocupados)
                {
                    float choque=Mathf.Max(0,radio+h.z-(p-(Vector2)h).magnitude);
                    coste+=16*choque*choque;
                }
                if(coste<minimo){mejor=p;minimo=coste;}
            }
            ocupados.Add(new Vector3(mejor.x,mejor.y,radio));
            return mejor;
        }

        public Vector2 Ajustar(Vector2 local,float radio)
        {
            if (tramos.Count==0) return Vector2.zero;
            var inicial=centro+local*escala;
            var mejor=inicial;
            float minimo=float.PositiveInfinity, r=radio*escala;
            for(int i=-6;i<=6;i++)
            for(int j=-9;j<=8;j++)
            {
                var d=new Vector2(i,j)*(.17f*escala);
                var p=inicial+d;
                if (p.x*local.x<0 || d.sqrMagnitude>=minimo) continue;
                float coste=d.sqrMagnitude+Penalidad(p,r);
                foreach(var h in ocupados)
                {
                    float solape=Mathf.Max(0,h.z+r-(p-(Vector2)h).magnitude);
                    coste+=12*solape*solape;
                }
                if(coste<minimo){ minimo=coste; mejor=p; }
            }
            ocupados.Add(new Vector3(mejor.x,mejor.y,r));
            return (mejor-inicial)/escala;
        }
    }

    sealed partial class Modelo
    {
        readonly Distribucion distribucion;
        // Trasladar cada pieza entera, con su sombra y sin alterar la animación local.
        void Adorno(float x,float z,float r,System.Action construir)
        {
            int inicio=puntos.Count, sombraInicio=manchas.Count;
            construir();
            var d=distribucion.Ajustar(new Vector2(x,z),r);
            if (d==Vector2.zero) return;
            var delta=Pie(x+d.x,z+d.y)-Pie(x,z);
            for(int i=inicio;i<puntos.Count;i++) puntos[i]+=delta;
            for(int i=sombraInicio;i<manchas.Count;i++) manchas[i]+=new Vector4(d.x,d.y,0,0);
        }
    }
}
