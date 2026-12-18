using UnityEngine;

public sealed partial class AmbienteNedukazal
{
    const int ViviendaRota = 4;

    // Después de las reservas originales, sin cambiar el reparto de pilares, faroles ni polvo.
    void DistribuirRuinas(int cantidadNodos, int finReservas, Vector3? entrada)
    {
        var anterior = azar;
        azar = new System.Random(mapa.GetReliefSeed() ^ 43571);
        int primera = grupos.Count;
        for (int variante = 0; variante < 4; variante++)
        {
            bool fondo = variante == 3;
            float escala = fondo ? 1.08f : variante == 1 ? .86f : .94f;
            float radio = 1.58f * escala;
            float mejor = float.PositiveInfinity;
            Vector3 elegido = default;
            // Tres claros de la red y un cuarto solar hacia las galerías del fondo.
            float destino = area.min.x + area.size.x * (fondo ? .53f : .23f + variante * .27f);
            for (int i = 0; i < 240; i++)
            {
                float x = destino + R(-1,1) * area.size.x * (fondo ? .37f : .17f);
                float z = area.center.z + area.extents.z * (fondo ? R(.48f,.85f) : R(-.57f,.49f));
                var p = new Vector3(x,area.center.y,z);
                if (entrada is Vector3 inicio && x < inicio.x + 2 && Mathf.Abs(z-inicio.z) < 2.6f) continue;
                // La parte alta se proyecta hacia el norte con la cámara inclinada.
                var frente = new Vector2(x,z);
                var alto = frente + Vector2.up * (fondo ? 2.2f : 1.55f)*escala;
                bool libre = true;
                for (int j = 0; j < finReservas; j++)
                {
                    var s = sitios[j];
                    float margen = s.z+radio;
                    if (Distancia2(new Vector2(s.x,s.y),frente,alto) < margen*margen) { libre=false; break; }
                }
                if (!libre) continue;
                // Para cascotes y pilares menores basta su huella real más una separación.
                for (int j = 0; j < grupos.Count; j++)
                {
                    var s = grupos[j].sitio;
                    float margen = j < primera ? s.z+radio+.42f : 11f;
                    if ((x-s.x)*(x-s.x)+(z-s.y)*(z-s.y) < margen*margen) { libre=false; break; }
                }
                if (!libre) continue;
                float coste = Mathf.Abs(x-destino)*.16f;
                if (!fondo && cantidadNodos >= 2)
                {
                    // Preferir huecos entre dos nodos, incluidos los ocultos, antes que los bordes vacíos.
                    float d1 = float.PositiveInfinity, d2 = float.PositiveInfinity;
                    for (int j = 0; j < cantidadNodos; j++)
                    {
                        var n = sitios[j];
                        float d = (n.x-x)*(n.x-x)+(n.y-z)*(n.y-z);
                        if (d < d1) { d2=d1; d1=d; }
                        else if (d < d2) d2=d;
                    }
                    coste += Mathf.Sqrt(d2) + .3f*Mathf.Sqrt(d1);
                }
                if (coste >= mejor || !mapa.TrySampleSurface(p,out var suelo,out var normal) || normal.y < .94f) continue;
                elegido = suelo;
                mejor = coste;
            }
            if (float.IsPositiveInfinity(mejor)) continue;
            int desde = vertices.Count;
            CasaDerruida(elegido,escala,variante);
            grupos.Add((new Vector3(elegido.x,elegido.z,radio),desde,vertices.Count));
            tipos.Add(ViviendaRota);
        }
        azar = anterior;
    }

    // Misma cantería ochavada, vanos a inglete y filetes de bronce que CasaNedu.
    // El material de la bóveda deja los huecos a oscuras, sin señales de asentamiento activo.
    void CasaDerruida(Vector3 pie,float escala,int variante)
    {
        const int piedra=0, bronce=1, oscuro=4;
        float angulo = (variante==2 ? -1 : 1)*R(18,37);
        var giro = Quaternion.Euler(0,angulo,0);
        Vector3 P(float x,float y,float z) => pie+giro*(new Vector3(x,y,z)*escala);

        // Bloque tiene el pivote en la base. Las piezas caídas giran alrededor de su centro.
        void Sillar(float x,float y,float z,float ancho,float h,float fondo,int mat=piedra,
            float rotura=0,float inclinacion=0,float rumbo=0)
        {
            int desde = vertices.Count;
            var basePieza = P(x,y,z);
            Bloque(basePieza,ancho*escala,h*escala,fondo*escala,mat,1,0,angulo+rumbo,rotura*escala);
            // Resaltar las caras expuestas de los cortes sin iluminar el interior.
            for (int i=desde;i<vertices.Count;i++)
            {
                var d = datos[i];
                d.y *= mat==oscuro ? 1 : 1.36f;
                datos[i]=d;
            }
            if (inclinacion==0) return;
            var centro = basePieza+Vector3.up*(h*escala*.5f);
            var rot = Quaternion.AngleAxis(inclinacion,Quaternion.Euler(0,angulo+rumbo,0)*Vector3.forward);
            for (int i=desde;i<vertices.Count;i++) vertices[i]=centro+rot*(vertices[i]-centro);
        }

        bool portada = variante!=1;
        int lado = variante==2 ? -1 : 1;
        float altura = variante==3 ? 1.44f : variante==0 ? 1.13f : .93f;
        Sillar(0,-.18f,0,1.48f,.32f,1.31f);
        Sillar(0,.135f,0,1.39f,.044f,1.22f,bronce);
        Sillar(0,.174f,0,1.33f,.026f,1.18f,oscuro);
        for(int j=0;j<3;j++)
            Sillar(0,-.03f+j*.054f,-.79f+j*.066f,.69f-j*.054f,.082f,.3f-j*.053f,piedra,.019f);

        // Los sillares rotos descienden hacia la esquina abierta de la vivienda.
        for (int j=0;j<5;j++)
        {
            float x=(j-2)*.235f*lado;
            float h=altura*(j>=2 ? 1 : j==1 ? .69f : .41f);
            Sillar(x,.17f,.49f,.25f,h-.17f,.208f,piedra,j<2 ? .17f : .012f);
            Sillar(-.56f*lado,.16f,.21f*(j-2),.192f,R(.09f,.28f),.227f,piedra,.084f);
        }
        for (int j=0;j<4;j++)
        {
            float h=variante==2 ? altura*(.43f+j*.18f) : altura;
            Sillar(.565f*lado,.17f,.245f*(j-1.5f),.208f,h-.17f,.25f,piedra,variante==2 ? .12f : 0);
        }
        foreach(int signo in new[]{-1,1})
        {
            float x=lado*.556f,z=signo*.466f;
            float h=signo<0 && variante==2 ? .38f : altura;
            Sillar(x,.11f,z,.215f,h-.11f,.209f);
            Sillar(x,h-.088f,z,.246f,.046f,.242f,bronce);
            Sillar(x,h-.043f,z,.275f,.114f,.268f,piedra,.027f);
        }
        Sillar(.273f*lado,altura,.486f,.82f,.097f,.282f);
        Sillar(.273f*lado,altura+.093f,.486f,.81f,.039f,.285f,bronce);
        if(variante!=2)
        {
            Sillar(.552f*lado,altura,0,.297f,.093f,1.12f);
            Sillar(.552f*lado,altura+.092f,0,.305f,.04f,1.13f,bronce);
            // Ventanas ciegas y alféizares en la pared que aún queda en pie.
            for(int j=-1;j<=1;j+=2)
            {
                float z=j*.19f;
                Sillar(.674f*lado,.436f,z,.024f,.27f,.147f,oscuro);
                Sillar(.679f*lado,.394f,z,.091f,.047f,.216f);
                for(int k=-1;k<=1;k+=2)
                    Tramo(P(.694f*lado,.71f,z+k*.087f),P(.694f*lado,.803f,z),.018f*escala,.018f*escala,bronce);
            }
        }
        for(int signo=-1;signo<=1;signo+=2)
        {
            float x=signo*.233f;
            float h=portada || signo==1 ? .71f : .28f;
            Sillar(x,.114f,-.556f,.136f,h-.114f,.22f,piedra,.026f);
            Sillar(x,h,-.555f,.184f,.057f,.248f,bronce);
            Sillar(x,.11f,-.553f,.184f,.143f,.259f);
            if(!portada) continue;
            Sillar(signo*.123f,.774f,-.553f,.36f,.119f,.219f,piedra,0,-signo*39);
            Sillar(signo*.123f,.88f,-.668f,.356f,.035f,.055f,bronce,0,-signo*39);
        }
        if(portada) Sillar(0,.857f,-.571f,.12f,.132f,.253f,bronce);
        // Fragmento del techo escalonado y losas desprendidas dentro del vano.
        if(variante==3)
        {
            for(int j=0;j<3;j++)
            {
                float y=altura+.132f+j*.104f;
                Sillar(.4f-j*.026f,y,.305f,.57f-j*.132f,.089f,.59f-j*.114f,piedra,.019f);
                Sillar(.4f-j*.026f,y+.086f,.305f,.56f-j*.132f,.026f,.57f-j*.114f,bronce);
            }
        }
        if(variante==0)
        {
            // Sólo sobrevivió el cuarto trasero de la cúpula, con un nervio partido.
            Vector3 Boveda(int i,int j)
            {
                float t = j*Mathf.PI*.1f;
                float r = .22f+.78f*Mathf.Cos(t);
                var v = Perfil[i];
                return P(v.x*1.21f*r,altura+.124f+.5f*Mathf.Sin(t),v.y*1.1f*r);
            }
            for (int i=2;i<5;i++)
            {
                for(int j=0;j<(i==3 ? 4 : 2);j++)
                {
                    int k=vertices.Count;
                    vertices.Add(Boveda(i,j)); vertices.Add(Boveda(i+1,j));
                    vertices.Add(Boveda(i+1,j+1)); vertices.Add(Boveda(i,j+1));
                    for(int v=0;v<4;v++)
                    {
                        uv.Add(Vector2.zero);
                        datos.Add(new Vector4(piedra,1.37f,0,0));
                    }
                    Tri(k,k+3,k+2); Tri(k,k+2,k+1);
                    Tramo(Boveda(i,j),Boveda(i,j+1),.03f*escala,.026f*escala,bronce);
                }
            }
        }
        Sillar(-lado*.35f,.205f,.014f,.7f,.153f,.319f,piedra,.036f,-lado*23,34);
        Sillar(-lado*.76f,.067f,-.37f,.776f,.176f,.239f,piedra,.029f,lado*13,-33);
        Sillar(-lado*.76f,.235f,-.37f,.731f,.044f,.23f,bronce,0,lado*13,-33);

        // Piedra fracturada sobre el piso interior y fragmentos de la cornisa caída.
        for(int j=0;j<12;j++)
        {
            float r=R(.065f,.17f);
            Sillar(R(-.41f,.39f),.174f,R(-.35f,.34f),r*1.7f,r,r,piedra,r*.53f,R(-16,16),R(-70,70));
        }
        Sillar(-lado*.72f,.04f,.28f,.51f,.14f,.23f,piedra,.043f,11,44);
        Sillar(-lado*.72f,.17f,.28f,.47f,.035f,.21f,bronce,0,11,44);
        // Un derrame pequeño hacia la pared vencida, con el paso de entrada despejado.
        for(int i=0;i<30;i++)
        {
            float a=R(-1.03f,1.15f);
            float r=R(.56f,1.33f);
            float t=R(.045f,.193f)*(1.38f-r*.51f);
            var p=Suelo(P(-lado*r*Mathf.Cos(a),0,r*Mathf.Sin(a)));
            Bloque(p-Vector3.up*.032f,t*1.58f,t*R(.7f,1.46f),t,piedra,R(.57f,.94f),t*.27f,R(-90,90),t*.29f);
        }
    }
}
