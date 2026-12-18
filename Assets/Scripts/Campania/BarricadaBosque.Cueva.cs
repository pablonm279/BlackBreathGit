using System.Collections.Generic;
using UnityEngine;

internal sealed partial class BarricadaBosque
{
    // El sendero y la fachada comparten el mismo marco, incluso al reanudar un viaje.
    internal sealed class Acceso
    {
        public readonly Vector3[] senda = new Vector3[25];
        public readonly Vector3 frente, derecha;
        public Vector3 boca => senda[senda.Length-1];
        public readonly bool salida;
        public readonly int revision;
        public readonly int zona;
        public readonly float longitud;

        public Acceso(Nodo nodo, bool salida, AtributosZona region)
        {
            this.salida = salida;
            revision = nodo.RevisionCaminos;
            zona = region != null ? region.ID : 0;
            var suelo = region != null ? region.GetComponent<MapDecorator>() : null;
            var a = nodo.transform.position;
            float lado = salida ? -1 : 1;
            float x = RadioClaro(nodo.ObtenerEstadoMisterioso() ? 12 : nodo.tipoNodo) + .89f;
            var plan = new Distribucion(nodo,CodigoAldea,1);
            var lateral = plan.LateralCueva(lado,x);
            var b = a + new Vector3(lateral.x,0,lateral.y);
            if (suelo && suelo.TrySampleSurface(b,out var pie,out _)) b.y = pie.y+.08f;
            frente = new Vector3(-lado*.56f,0,-.83f).normalized;
            derecha = Vector3.Cross(frente,Vector3.up);
            // Dejar sitio para la cola completa afuera, sin alejar la roca del nodo.
            var m = nodo.scMapaManager;
            int cola = 0;
            if (salida && m != null)
            {
                if (m.goCaravanafollower1) cola++;
                if (m.goCaravanafollower2) cola++;
                if (m.goCaravanafollower3) cola++;
                if (m.goCaravanafollower4) cola++;
                if (m.goCaravanafollower5) cola++;
                if (m.goCaravanafollower6) cola++;
            }
            for (float curva=.86f; ; curva+=.15f)
            {
                var c = a + new Vector3(lado*.47f,0,-curva);
                var d = b + frente*.72f + Vector3.back*(curva-.55f);
                longitud = 0;
                for(int i=0;i<senda.Length;i++)
                {
                    float t=i/(senda.Length-1f), u=1-t;
                    var p = u*u*u*a + 3*u*u*t*c + 3*u*t*t*d + t*t*t*b;
                    if (i>0 && i<senda.Length-1 && suelo && suelo.TrySampleSurface(p,out var piso,out _))
                        p.y = Mathf.Lerp(p.y,piso.y+.08f,Mathf.Clamp01(8*t*u));
                    senda[i]=p;
                    if (i>0) longitud+=Vector3.Distance(senda[i-1],p);
                }
                if (longitud>=cola*Nodo.gapDist+.54f || curva>4) break;
            }
        }

        internal static Vector3[] Trayecto(Acceso entrada, Acceso fin, Vector3[] camino, out float original)
        {
            var ruta = new List<Vector3>(entrada.senda);
            Vector3 Fondo(Acceso acceso) => acceso.boca +
                (acceso.boca-acceso.senda[acceso.senda.Length-2]).normalized*.41f;
            ruta.Add(Fondo(entrada));
            original=0;
            for(int i=1;i<camino.Length;i++) original+=Vector3.Distance(camino[i-1],camino[i]);
            float s=0;
            for(int i=1;i<camino.Length-1;i++)
            {
                s+=Vector3.Distance(camino[i-1],camino[i]);
                if (s>original*.24f && s<original*.76f) ruta.Add(camino[i]);
            }
            ruta.Add(Fondo(fin));
            for(int i=fin.senda.Length-1;i>=0;i--) ruta.Add(fin.senda[i]);
            return ruta.ToArray();
        }

        // Distancia firmada a la boca más cercana, positiva dentro del túnel.
        internal static float Hundimiento(float metros)
            => Mathf.SmoothStep(0, .39f, Mathf.InverseLerp(-.34f,.29f,metros))
             + Mathf.SmoothStep(0, .81f, Mathf.InverseLerp(.28f,1.12f,metros));
    }

    internal void MostrarAcceso(Acceso acceso,AtributosZona zona)
    {
        var s = transform.parent.lossyScale;
        if (Mathf.Min(s.x,s.y,s.z)<.0001f) return;
        transform.SetPositionAndRotation(acceso.boca,Quaternion.identity);
        transform.localScale = new Vector3(1/s.z,1/s.y,1/s.x);
        if (ultimoAcceso != acceso)
        {
            ultimoAcceso = acceso;
            name = acceso.salida ? "Salida del túnel" : "Bajada al túnel";
            var suelo = zona ? zona.GetComponent<MapDecorator>() : null;
            if (suelo) suelo.DespejarAcceso(acceso);
            var modelo = new Modelo(suelo,acceso.boca,1,acceso.salida?981:412,null);
            modelo.Cueva(acceso,piezas,contactos);
            paso ??= new MaterialPropertyBlock();
            paso.SetFloat(NieveNodo,acceso.zona==2 ? 1 : 0);
            volumen.SetPropertyBlock(paso);
        }
        if (!gameObject.activeSelf) gameObject.SetActive(true);
    }
    Acceso ultimoAcceso;
    static readonly int HoverCueva = Shader.PropertyToID("_HoverCueva");
    float enfasisCueva;

    internal void ResaltarAcceso(bool activo)
    {
        float siguiente = Mathf.MoveTowards(enfasisCueva,activo ? 1 : 0,Time.unscaledDeltaTime*7);
        if (enfasisCueva == siguiente) return;
        enfasisCueva = siguiente;
        paso.SetFloat(HoverCueva,enfasisCueva);
        volumen.SetPropertyBlock(paso);
    }

    internal void DibujarMascaraAcceso(UnityEngine.Rendering.CommandBuffer comandos,Material material)
    {
        comandos.DrawRenderer(volumen,material,0,1);
    }

    sealed partial class Modelo
    {
        internal void Cueva(Acceso acceso,Mesh malla,Mesh sombras)
        {
            var roca = acceso.zona==Nedukazal ? Tono(97,116,129) : Tono(119,108,96);
            Vector3 P(float x,float y,float z) => acceso.derecha*x+acceso.frente*z+Vector3.up*(y-.08f);
            // Galería excavada, con garganta en profundidad y bóveda irregular.
            Vector3[] anterior=null;
            for(int j=0;j<6;j++)
            {
                var arco=new Vector3[13];
                float rx=new[]{.17f,.28f,.32f,.53f,.59f,.43f}[j];
                float ry=new[]{.19f,.42f,.47f,.73f,.67f,.32f}[j];
                float z=new[]{-.47f,-.21f,.01f,-.025f,-.31f,-.61f}[j];
                for(int i=0;i<=12;i++)
                {
                    float a=i*Mathf.PI/12;
                    arco[i]=P(Mathf.Cos(a)*rx*R(.91f,1.07f),Mathf.Sin(a)*ry*R(.93f,1.08f)
                        -(i==0||i==12?.16f:0),z+R(-.045f,.046f));
                    if (i==0) continue;
                    if(j>0) CaraAldea(anterior[i-1],anterior[i],arco[i],arco[i-1],
                        roca*(j==1?.035f:j==2?.22f:R(.59f,1.04f)),3);
                    if(j==0||j==5) CaraAldea(arco[i],arco[i-1],P(0,-.14f,z),P(0,-.14f,z),j==0?Color.black:roca*.6f,3);
                }
                anterior=arco;
            }
            void Piedra(float x,float y,float z,float w,float h,float largo)
            {
                var p=P(x,y,z);
                var giro=Quaternion.AngleAxis(R(-26,26),Vector3.up);
                Vector3 borde=default;
                float ang=R(0,1);
                for(int i=0;i<=6;i++)
                {
                    float a=ang+i*Mathf.PI/3;
                    var v=giro*(acceso.derecha*(Mathf.Cos(a)*w)+acceso.frente*(Mathf.Sin(a)*largo));
                    if(i>0)
                    {
                        var cima=p+Vector3.up*h-acceso.frente*largo*.21f;
                        CaraAldea(p+borde,p+v,p+v*.76f+Vector3.up*h*.68f,p+borde*.76f+Vector3.up*h*.68f,roca*R(.46f,.84f),3);
                        CaraAldea(p+borde*.76f+Vector3.up*h*.68f,p+v*.76f+Vector3.up*h*.68f,cima,cima,roca*R(.72f,1.16f),3);
                    }
                    borde=v;
                }
            }
            for(int lado=-1;lado<=1;lado+=2)
            {
                Piedra(lado*.48f,-.12f,-.19f,.23f,R(.58f,.82f),.29f);
                Piedra(lado*.53f,-.07f,.08f,.18f,.37f,.19f);
                for(int i=0;i<15;i++) Piedra(lado*R(.34f,.72f),-.036f,R(-.35f,.39f),R(.05f,.14f),R(.06f,.19f),.084f);
                var basePoste=P(lado*.305f,0,.051f);
                Tramo(basePoste,P(lado*.277f,.445f,.05f),.036f,.032f,roble,6,true);
                Tramo(P(lado*.30f,.28f,.056f),P(lado*.16f,.44f,.06f),.022f,.023f,corte,5,true);
            }
            Tramo(P(-.396f,.445f,.054f),P(.38f,.46f,.054f),.046f,.042f,roble,7,true);
            // Farol de hierro colgado del dintel.
            float farol=acceso.salida ? -.247f:.247f;
            Tramo(P(farol,.45f,.08f),P(farol,.33f,.152f),.009f,.009f,hierro);
            for(int j=0;j<2;j++)
                Tramo(P(farol,.24f+.09f*j,.152f),P(farol,.257f+.09f*j,.152f),.042f,.035f,carbon);
            int k=puntos.Count;
            Tramo(P(farol,.25f,.152f),P(farol,.335f,.152f),.028f,.028f,Color.white);
            for(int i=k;i<uv.Count;i++) uv[i]=new Vector3(0,0,-1);
            // Sendero de tierra adaptado al relieve, traviesas a ras del umbral.
            Vector3 izq=default,der=default;
            var senda=acceso.senda;
            for(int i=3;i<senda.Length;i++)
            {
                var p=senda[i]-acceso.boca;
                var r=Vector3.Cross(Vector3.up,senda[i]-senda[i-1]).normalized;
                Vector3 Piso(Vector3 v)=>Pie(v.x,v.z)+Vector3.up*.013f;
                var l=Piso(p-r*R(.135f,.18f));
                var d=Piso(p+r*R(.135f,.18f));
                if(i>3)
                {
                    CaraAldea(izq,der,d,l,Tono(91,71,53)*R(.74f,.96f),3);
                    // La tierra del sendero sí recibe niebla de guerra.
                    for(int j=uv.Count-4;j<uv.Count;j++) uv[j]=new Vector3(uv[j].x,uv[j].y,3.25f);
                }
                izq=l;der=d;
            }
            for(int i=0;i<4;i++)
                Tramo(P(-.19f,.018f,.013f+i*.092f),P(.19f,.018f,.013f+i*.092f),.021f,.02f,i==0?carbon:roble,5,true);
            // Dos brazos de bronce encendido. Abajo para bajar, arriba para salir.
            int inicioMarca = puntos.Count;
            var centro = P(0,.96f,-.17f);
            var punta = Vector3.up*(acceso.salida ? .066f : -.066f);
            for(int lado=-1;lado<=1;lado+=2)
                Tramo(centro+punta,centro-punta+Vector3.right*(lado*.133f),.033f,.016f,corte);
            for(int i=inicioMarca;i<uv.Count;i++) uv[i]=new Vector3(0,0,-2);
            Guardar(malla,true);
            // Oscurecer el piso de la galería y fundir el contacto con la roca.
            void ManchaCueva(Vector3 centro,float ancho,float largo,float alfa)
            {
                for(int i=0;i<=24;i++)
                {
                    float a=i*Mathf.PI/12;
                    var v=acceso.derecha*(ancho*Mathf.Cos(a))+acceso.frente*(largo*Mathf.Sin(a));
                    for(int j=0;j<3;j++)
                    {
                        var p=centro+v*(j==0?0:j==1?.54f:1);
                        Punto(Pie(p.x,p.z)+Vector3.up*.017f,new Color(0,0,0,j==2?0:alfa));
                        if(i>0&&j>0)
                        {
                            int k=puntos.Count-1;
                            Tri(k-4,k-3,k);Tri(k-4,k,k-1);
                        }
                    }
                }
            }
            ManchaCueva(P(0,0,-.2f),.93f,.64f,.82f);
            ManchaCueva(P(0,0,-.12f),.39f,.37f,.98f);
            var luz=P(farol,.29f,.163f)+Vector3.back*.03f;
            var dx=Vector3.right*.19f;
            var dy=new Vector3(0,.16f,.10f);
            CaraAldea(luz-dx-dy,luz+dx-dy,luz+dx+dy,luz-dx+dy,Color.white,10);
            Guardar(sombras,false);
        }
    }
}
