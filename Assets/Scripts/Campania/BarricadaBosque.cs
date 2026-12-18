using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Decoración visual. Las rutas, la selección y la niebla siguen a cargo del nodo.
internal sealed partial class BarricadaBosque : MonoBehaviour
{
    const float RadioMaximo = 2.55f;
    internal const float EscalaConjunto = .6f;
    internal const float FactorAdornos = 1.10f;
    const float EscalaAdornos = .48f * FactorAdornos;
    const float EscalaEstandarte = .56f * FactorAdornos;
    // El asentamiento conserva la escala de las piezas y amplía únicamente el claro.
    internal const float Radio = 1.87f * EscalaAdornos;
    internal static float RadioClaro(int codigo) => codigo == CodigoAldea ? Radio*1.59f : Radio;
    internal const int CodigoElite = 8;
    internal const int CodigoEmboscada = 11;
    static Material madera, sombra;
    Mesh piezas, contactos;
    Vector3 origen;
    float escala;
    int codigoConstruido;
    int zonaConstruida;
    internal static readonly int NieveNodo = Shader.PropertyToID("_NieveNodo");
    internal const int Nedukazal = 3;
    internal static bool ZonaConModelos(int id) => id == 1 || id == 2 || id == Nedukazal;

    internal static bool EmblemaIntegrado(int codigo) => codigo == CodigoEmboscada || codigo == CodigoSantuario
        || codigo == CodigoComercio || codigo == CodigoEvento || codigo == CodigoCampamento
        || codigo == CodigoSalvamento || codigo == CodigoAldea || UsaVegetacion(codigo);
    internal static bool UsaVegetacion(int codigo) => codigo == CodigoDescanso || codigo == CodigoRecursos;
    internal static bool TieneEscenario(int codigo) => codigo == 1 || codigo == CodigoElite || EmblemaIntegrado(codigo);

    internal static bool Corresponde(Nodo nodo, int codigo, AtributosZona zona)
    {
        return zona != null && ZonaConModelos(zona.ID) && TieneEscenario(codigo) && nodo.revelado
            && !nodo.ObtenerEstadoMisterioso();
    }

    internal static BarricadaBosque Crear(Transform padre)
    {
        if (madera == null || sombra == null)
        {
            var cuerpo = Resources.Load<Shader>("BarricadaBosque");
            var suelo = Resources.Load<Shader>("ClaroBarricada");
            if (cuerpo == null || suelo == null || !cuerpo.isSupported || !suelo.isSupported) return null;
            if (madera == null)
            {
                madera = new Material(cuerpo) { hideFlags = HideFlags.HideAndDontSave };
                madera.SetTexture("_Ceniza", Resources.Load<Texture2D>("BosqueArdienteSueloQuemado"));
                madera.SetTexture("_EmblemaCampamento",Resources.Load<Texture2D>("NodosCampania/07-campamento"));
            }
            if (sombra == null)
            {
                sombra = new Material(suelo) { hideFlags = HideFlags.HideAndDontSave };
                sombra.SetTexture("_Ceniza", madera.GetTexture("_Ceniza"));
            }
        }
        var go = new GameObject("Barricada del Bosque Ardiente") { layer = padre.gameObject.layer };
        go.transform.SetParent(padre, false);
        var b = go.AddComponent<BarricadaBosque>();
        b.piezas = CrearMalla(go, madera);
        b.volumen = go.GetComponent<MeshRenderer>();
        var pie = new GameObject("Ceniza y sombras") { layer = go.layer };
        pie.transform.SetParent(go.transform, false);
        b.contactos = CrearMalla(pie, sombra);
        b.efectos = pie.GetComponent<MeshRenderer>();
        return b;
    }

    static Mesh CrearMalla(GameObject go, Material material)
    {
        var malla = new Mesh { name = go.name, hideFlags = HideFlags.DontSave };
        go.AddComponent<MeshFilter>().sharedMesh = malla;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.lightProbeUsage = LightProbeUsage.Off;
        r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        return malla;
    }

    void OnDestroy()
    {
        if (piezas != null) Destroy(piezas);
        if (contactos != null) Destroy(contactos);
    }

    internal static readonly int DestinoDirecto = Shader.PropertyToID("_DestinoDirecto");
    Nodo nodoReliquia;
    float fervorVisual;
    void LateUpdate()
    {
        if (nodoReliquia) ActualizarFervor(false);
    }
    void ActualizarFervor(bool forzar)
    {
        if (!CampaignManager.Instance || paso == null || !volumen) return;
        float valor=CampaignManager.Instance.IntensidadAltar(nodoReliquia)-1f;
        if (!forzar && Mathf.Approximately(valor,fervorVisual)) return;
        fervorVisual=valor;
        paso.SetFloat("_Fervor",valor);
        volumen.SetPropertyBlock(paso);
    }
    bool destinoActivo;
    bool destacadoGuia;
    static readonly int LuzGuia = Shader.PropertyToID("_LuzGuia");
    Vector3 centroGuia;
    internal Vector3 CentroGuia => transform.TransformPoint(centroGuia);

    internal void Mostrar(Nodo nodo, AtributosZona zona, int codigo, bool hover, float ocultamiento, bool destinoDirecto)
    {
        // El mapa rota los contenedores 90 grados y encoge los nodos inaccesibles.
        // La empalizada conserva el tamaño de mundo independientemente de la placa.
        var posicion = nodo.transform.position;
        if (escala == 0 || zonaConstruida != zona.ID || codigoConstruido != codigo || (posicion - origen).sqrMagnitude > .0001f || revision != nodo.RevisionCaminos)
        {
            zonaConstruida = zona.ID;
            bool helado = zona.ID == 2;
            codigoConstruido = codigo;
            efectos.sharedMaterial = codigo == CodigoAldea ? ambienteAldea : sombra;
            GetComponent<MeshRenderer>().sharedMaterial = codigo == CodigoSantuario ? altar :
                codigo == CodigoAldea ? aldea :
                codigo == CodigoSalvamento ? salvamento :
                codigo == CodigoEvento ? evento : codigo == CodigoComercio ? mercado : UsaVegetacion(codigo) ? descanso : madera;
            origen = posicion;
            revision = nodo.RevisionCaminos;
            var plan = new Distribucion(nodo,codigo,Radio/RadioMaximo);
            escala = plan.escala;
            ancla = origen + new Vector3(plan.centro.x,0,plan.centro.y);
            var suelo = zona.GetComponent<MapDecorator>();
            var modelo = new Modelo(suelo, ancla, escala, nodo.posXNodo * 731 + nodo.posYNodo * 57,plan);
            modelo.Construir(piezas, contactos, codigo, zona.ID);
            centroGuia = modelo.CentroGuia;
            paso ??= new MaterialPropertyBlock();
            bloqueMiradas ??= new MaterialPropertyBlock();
            if (codigo == CodigoAldea)
                ConfigurarBoveda(zona.ID == Nedukazal);
            paso.SetFloat(NieveNodo,helado ? 1 : 0);
            bloqueMiradas.SetFloat(NieveNodo,helado ? 1 : 0);
            volumen.SetPropertyBlock(paso);
            efectos.SetPropertyBlock(bloqueMiradas);
        }
        nodoReliquia = codigo == CodigoSantuario ? nodo : null;
        if (nodoReliquia) ActualizarFervor(true);
        var director = TutorialDirector.Instance;
        bool guiado = director && director.IsRunning && director.CurrentStep != null &&
            TutorialTarget.Find(director.CurrentStep.targetId)?.worldTransform == nodo.transform;
        if (destinoDirecto != destinoActivo || destacadoGuia != guiado)
        {
            destacadoGuia = guiado;
            paso.SetFloat(LuzGuia, guiado ? (codigo==CodigoRecursos ? 2.6f : 1f) : 0f);
            destinoActivo = destinoDirecto;
            paso.SetFloat(DestinoDirecto, destinoActivo ? 1f : 0f);
            bloqueMiradas.SetFloat(DestinoDirecto, destinoActivo ? 1f : 0f);
            volumen.SetPropertyBlock(paso);
            efectos.SetPropertyBlock(bloqueMiradas);
        }
        var padre = transform.parent;
        var s = padre.lossyScale;
        if (Mathf.Min(s.x, Mathf.Min(s.y, s.z)) <= .0001f) return;
        transform.SetPositionAndRotation(ancla, Quaternion.identity);
        transform.localScale = new Vector3(escala / s.z, escala / s.y, escala / s.x);
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        if (codigo == CodigoEmboscada) ActualizarMiradas(hover);
        brumaActual = ocultamiento;
        ActualizarPaso(nodo.scMapaManager,Time.unscaledDeltaTime);
    }

    sealed partial class Modelo
    {
        readonly MapDecorator suelo;
        readonly Vector3 origen;
        readonly float escala;
        readonly System.Random azar;
        readonly List<Vector3> puntos = new List<Vector3>();
        readonly List<Vector3> uv = new List<Vector3>();
        readonly List<Color> colores = new List<Color>();
        readonly List<int> caras = new List<int>();
        readonly List<Vector4> manchas = new List<Vector4>();
        static readonly Color corte = Tono(147, 121, 93), cuerda = Tono(145, 124, 97),
            carbon = Tono(53, 47, 43), roble = Tono(94, 76, 62), hierro = Tono(83, 82, 78);

        public Modelo(MapDecorator suelo, Vector3 origen, float escala, int semilla, Distribucion plan)
        {
            distribucion = plan;
            this.suelo = suelo;
            this.origen = origen;
            this.escala = escala;
            azar = new System.Random(semilla);
        }

        static Color Tono(byte r, byte g, byte b) => ((Color)new Color32(r, g, b, 255)).linear;
        float R(float a, float b) => Mathf.Lerp(a, b, (float)azar.NextDouble());
        Vector3 Pie(float x, float z)
        {
            Vector3 local = new Vector3(x, 0, z);
            local.y = suelo != null && suelo.TrySampleSurface(origen + local * escala, out var p, out _)
                ? (p.y - origen.y) / escala : -.08f / escala;
            return local;
        }

        void Punto(Vector3 p, Color c, float u = 0, float v = 0, float tipo = 0)
        {
            puntos.Add(p);
            colores.Add(c);
            uv.Add(new Vector3(u,v,tipo));
        }

        void Tri(int a, int b, int c)
        {
            caras.Add(a); caras.Add(b); caras.Add(c);
        }

        void Guardar(Mesh malla, bool volumen)
        {
            malla.Clear();
            malla.SetVertices(puntos);
            malla.SetColors(colores);
            malla.SetUVs(0, uv);
            malla.SetTriangles(caras, 0);
            if (volumen)
            {
                malla.RecalculateNormals();
                malla.bounds = new Bounds(malla.bounds.center, malla.bounds.size + Vector3.one * .35f);
            }
            puntos.Clear(); colores.Clear(); caras.Clear(); uv.Clear();
        }

        // Tramos de sección poligonal con testa diferenciada y vetas orientadas por cara.
        void Tramo(Vector3 a, Vector3 b, float r, float fin, Color c, int lados = 6, bool madera = false, bool piedra = false)
        {
            var eje = (b-a).normalized;
            var x = Vector3.Cross(eje, Mathf.Abs(eje.y) > .9f ? Vector3.forward : Vector3.up).normalized;
            var y = Vector3.Cross(eje,x);
            int tapa = puntos.Count;
            Color extremo = madera ? corte : c;
            float tipoTapa = madera ? 2f : piedra ? 3f : 0f;
            Punto(b, extremo,0,0,tipoTapa);
            for (int j = 0; j <= lados; j++)
            {
                float t = j * 2 * Mathf.PI / lados;
                var dir = x * Mathf.Cos(t) + y * Mathf.Sin(t);
                Punto(b + dir*fin, extremo,Mathf.Cos(t),Mathf.Sin(t),tipoTapa);
                if (j > 0) Tri(tapa,tapa+j,tapa+j+1);
            }
            for (int j = 0; j < lados; j++)
            {
                float t = j * 2 * Mathf.PI / lados, f = (j+1) * 2 * Mathf.PI / lados;
                var d = x * Mathf.Cos(t) + y * Mathf.Sin(t);
                var e = x * Mathf.Cos(f) + y * Mathf.Sin(f);
                int k = puntos.Count;
                Color veta = c * R(.78f,1.19f);
                float tipo = piedra ? 3f : 0f;
                Punto(a+d*r,veta*.68f,0,0,tipo); Punto(a+e*r,veta*.68f,1,0,tipo);
                Punto(b+e*fin,veta,1,1,tipo); Punto(b+d*fin,veta,0,1,tipo);
                Tri(k,k+1,k+2); Tri(k,k+2,k+3);
            }
        }

        void Atadura(Vector3 p, Vector3 eje, float radio)
        {
            var sesgo = Vector3.Cross(eje, Vector3.forward).normalized;
            for (int j = -1; j <= 1; j++)
            {
                var centro = p + eje * (.022f*j);
                var vuelta = (eje + sesgo*(.13f*j)) * .0105f;
                Tramo(centro-vuelta,centro+vuelta,radio,radio,cuerda*(j==0?.67f:1),8);
            }
        }

        Vector3 Ala(int lado)
        {
            Vector3 inicio = Pie(.35f*lado,.83f);
            Vector3 fin = Pie(1.67f*lado,.72f);
            Vector3 nudo = inicio;
            for (int j = 0; j < 8; j++)
            {
                float t = j/7f;
                Vector3 p = Pie(lado*(.38f+t*1.24f),.83f-.11f*t+R(-.065f,.065f));
                var alto = p + new Vector3(lado*R(-.1f,.16f),R(.42f,.87f)-.14f*t,R(-.1f,.09f));
                float r = R(.081f,.115f);
                if (j == 5) nudo = Vector3.Lerp(p,alto,.85f);
                Tramo(p-Vector3.up*.14f,alto,r,r*.82f,Color.Lerp(carbon,roble,R(.08f,.84f)),6,true);
                if (j%3 != 1) Tramo(alto,alto+new Vector3(lado*.051f,R(.08f,.24f),.032f),r*.85f,.009f,corte*.52f,5);
                manchas.Add(new Vector4(p.x,p.z,.31f,.32f));
            }
            var a = inicio+new Vector3(-lado*.19f,.39f,-.137f);
            var b = fin+new Vector3(lado*.17f,.245f+.074f*lado,-.145f);
            Tramo(a,b,.085f,.065f,roble,7,true);
            Tramo(a-Vector3.up*.187f,b+Vector3.up*.18f,.059f,.052f,roble*.78f,6,true);
            Atadura(Vector3.Lerp(a,b,.22f),(b-a).normalized,.098f);
            Atadura(Vector3.Lerp(a,b,.81f),(b-a).normalized,.082f);
            // Remaches y abrazadera de hierro envejecido junto a la madera partida.
            var abrazadera = Vector3.Lerp(a,b,.93f);
            var eje = (b-a).normalized;
            Tramo(abrazadera-eje*.041f,abrazadera+eje*.041f,.077f,.074f,hierro,7);
            Tramo(abrazadera-Vector3.forward*.06f,abrazadera-Vector3.forward*.089f,.024f,.016f,corte,6);
            var cruce = Vector3.Lerp(a,b,.51f);
            Tramo(cruce-Vector3.forward*.054f,cruce-Vector3.forward*.096f,.031f,.022f,hierro*1.7f,6);
            return nudo;
        }

        bool TieneEstandarte;
        int inicioFoco, finFoco;
        Bounds limitesFoco;

        // UV2 marca exclusivamente la pieza que responde al pulso. UV1 conserva la animación.
        void GuardarConFoco(Mesh malla,int codigo)
        {
            limitesFoco=new Bounds(puntos[inicioFoco],Vector3.zero);
            for(int i=inicioFoco+1;i<finFoco;i++) limitesFoco.Encapsulate(puntos[i]);
            var pivote=limitesFoco.center;
            if(codigo==CodigoRecursos || codigo==CodigoDescanso || codigo==CodigoSalvamento)
                pivote.y=limitesFoco.min.y;
            if(codigo==CodigoEvento) pivote.y=limitesFoco.max.y;
            var marcas=new Vector4[puntos.Count];
            for(int i=inicioFoco;i<finFoco;i++)
            {
                var d=codigo==CodigoSantuario ? Vector3.zero : puntos[i]-pivote;
                marcas[i]=new Vector4(d.x,d.y,d.z,1);
            }
            Guardar(malla,true);
            malla.SetUVs(2,marcas);
        }

        void HaloDestino(int codigo)
        {
            var ext=limitesFoco.extents;
            var centro=limitesFoco.center;
            bool arbol=codigo==CodigoDescanso || codigo==CodigoRecursos;
            if(arbol) { centro.y+=ext.y*.36f; ext.y*=.77f; }
            centro.z+=.14f;
            var tono=arbol ? Tono(235,222,128) : Tono(255,191,91);
            if(arbol) tono.a=.9f;
            int k=puntos.Count;
            for(int j=0;j<4;j++)
            {
                float u=j%2*2-1,v=j/2*2-1;
                var p=centro+new Vector3(u*(ext.x+.59f),v*(ext.y+.56f),v*.18f);
                Punto(p,tono,u,v,-1.5f);
            }
            Tri(k,k+1,k+2);Tri(k+1,k+3,k+2);
        }
        public Vector3 CentroGuia => TieneEstandarte ? centroHalo : limitesFoco.center;
        Vector3 centroHalo;
        Color colorHalo;
        const float EscalaTela = EscalaEstandarte / EscalaAdornos;

        // Un halo detrás de la tela, integrado en la malla de efectos del nodo.
        void HaloEstandarte()
        {
            int k=puntos.Count;
            for(int j=0;j<4;j++)
            {
                float u=j%2*2-1,v=j/2*2-1;
                var p=centroHalo+new Vector3(u*1.084f,v*1.09f,v*.245f)*EscalaTela;
                Punto(p,colorHalo,u,v,-2);
            }
            Tri(k,k+1,k+2);Tri(k+1,k+3,k+2);
        }

        void Estandarte(Vector3 izquierdo, Vector3 derecho, Color tela, bool aviso = false, bool campamento = false)
        {
            // El mástil y la tela se escalan desde el pie. Las sogas siguen atadas a la empalizada.
            const float relativo = EscalaTela;
            int inicio = puntos.Count;
            var pie = campamento ? Pie(0,1.68f) : aviso ? Pie(0,.48f) : Pie(-.04f,.87f);
            var cabeza = pie+new Vector3(aviso ? 0 : -.055f,2.16f,0);
            var centro = cabeza+new Vector3(0,-.165f,-.074f);
            TieneEstandarte=true;
            centroHalo=pie+(centro-pie+new Vector3(0,-.66f,-.125f))*relativo;
            colorHalo=Color.Lerp(tela/tela.maxColorComponent,Tono(255,194,107),.32f);
            Tramo(pie-Vector3.up*.11f,cabeza,.086f,.056f,roble,8,true);
            Tramo(cabeza-Vector3.up*.065f,cabeza+Vector3.up*.012f,.079f,.079f,hierro,8);
            Tramo(centro-Vector3.right*.85f,centro+Vector3.right*.85f,.051f,.044f,roble,8,true);
            Atadura(centro,Vector3.right,.069f);
            // Presillas de cuero entre el travesaño y la costura superior de la tela.
            void Presilla(float x)
            {
                var arriba = centro + new Vector3(x,.018f,-.054f);
                var abajo = centro + new Vector3(x,-.108f,-.094f);
                Tramo(arriba,abajo,.031f,.026f,roble,5);
                Tramo(abajo,abajo-Vector3.forward*.031f,.016f,.012f,cuerda,6);
            }
            Presilla(0);
            foreach(int signo in new[]{-1,1})
            {
                Presilla(signo*.535f);
                Presilla(signo*.25f);
                Atadura(centro+Vector3.right*(signo*.706f),Vector3.right,.059f);
                Atadura(centro+Vector3.right*(signo*.535f),Vector3.right,.069f);
                Atadura(centro+Vector3.right*(signo*.25f),Vector3.right,.069f);
                var p = centro + Vector3.right * (signo*.795f);
                Tramo(p,p+Vector3.right*(signo*.054f),.068f,.064f,hierro,8);
                if (aviso || campamento) continue;
                var nudo = centro + Vector3.right*(signo*.699f);
                var estaca = signo < 0 ? izquierdo : derecho;
                Tramo(nudo,pie+(estaca-pie)/relativo,.013f,.011f,cuerda,4);
            }

            const int nx = 48, ny = 14;
            for (int x=0;x<=nx;x++)
            {
                float u = x/(float)nx;
                float cola = .11f + R(-.045f,.04f) + .095f*Mathf.Sin(12*u+.6f) - .035f*Mathf.Cos(26*u);
                if (x == 6 || x == 21 || x == 40) cola -= .24f;
                if (x == 10 || x == 31 || x == 32 || x == 44) cola -= .114f;
                if (campamento) cola=.43f*cola-.087f;
                float pliegue = .034f*Mathf.Sin(u*18f) + .02f*Mathf.Cos(u*27f);
                for (int y=0;y<=ny;y++)
                {
                    float v = y/(float)ny;
                    float caida = v*1.29f + cola*Mathf.Pow(v,12) + .028f*Mathf.Sin(u*Mathf.PI);
                    float borde = x == 0 || x == nx ? Mathf.Sign(.5f-u)*.013f*v*(1+Mathf.Sin(31*v)) : 0;
                    var p = centro+new Vector3((u-.5f)*1.29f+borde,-caida-.023f,-.052f-.29f*v+v*pliegue);
                    int k = puntos.Count;
                    Punto(p,tela,u,v,campamento ? 7 : aviso ? 5 : 1);
                    if (x==0 || y==0) continue;
                    Tri(k-ny-2,k-1,k); Tri(k-ny-2,k,k-ny-1);
                }
            }
            for (int i = inicio; i < puntos.Count; i++)
                puntos[i] = pie + (puntos[i] - pie) * relativo;
        }

        void Rueda()
        {
            var centro = Pie(1.26f,-.72f)+Vector3.up*.18f;
            var giro = Quaternion.Euler(61, -22, 0);
            var eje = giro*Vector3.forward;
            for (int i=0; i<14; i++)
            {
                if (i==4 || i==5) continue;
                float angulo = i*Mathf.PI/7;
                Vector3 Radio(float t) => giro*new Vector3(Mathf.Cos(t),Mathf.Sin(t),0);
                var a = centro + Radio(angulo)*.353f;
                var b = centro + Radio(angulo+Mathf.PI/7)*.353f;
                Tramo(a,b,.048f,.048f,roble,5);
                Tramo(a+Radio(angulo)*.038f,b+Radio(angulo+Mathf.PI/7)*.038f,.024f,.024f,hierro,5);
                if (i%3==0) Tramo(a-eje*.031f,a-eje*.058f,.021f,.015f,hierro*1.65f,5);
                if (i%2==0) Tramo(centro,a,.024f,.018f,corte*.76f,5);
            }
            Tramo(centro+eje*.04f,centro-eje*.109f,.092f,.073f,roble,8,true);
            Tramo(centro-eje*.109f,centro-eje*.13f,.049f,.039f,hierro,7);
            Tramo(centro-eje*.056f,centro-eje*.087f,.088f,.085f,hierro,10);
            Tramo(centro+giro*new Vector3(-.12f,.32f,0),centro+giro*new Vector3(-.055f,.40f,-.03f),.037f,.009f,corte*.66f,4);
            manchas.Add(new Vector4(centro.x,centro.z,.48f,.48f));
        }

        void Restos()
        {
            for(int i=0;i<6;i++)
            {
                float lado = i%2==0 ? -1:1;
                var p = Pie(lado*R(.88f,1.46f),R(-1.05f,-.65f));
                var q = Pie(p.x+lado*R(.14f,.52f),p.z+R(-.15f,.25f));
                Tramo(p+Vector3.up*.033f,q+Vector3.up*.048f,.047f,.029f,roble,5,true);
                manchas.Add(new Vector4(p.x,p.z,.34f,.2f));
            }
            var ajusteTocon=distribucion.Ajustar(new Vector2(-1.37f,-.86f),.28f);
            var baseTocon = Pie(-1.37f+ajusteTocon.x,-.86f+ajusteTocon.y);
            Tramo(baseTocon-Vector3.up*.12f,baseTocon+Vector3.up*.29f,.245f,.18f,carbon,8,true);
            Tramo(baseTocon+Vector3.up*.11f,baseTocon+new Vector3(-.28f,.37f,.01f),.095f,.044f,roble,5,true);
            manchas.Add(new Vector4(baseTocon.x,baseTocon.z,.56f,.44f));
            for(int i=0;i<42;i++)
            {
                float t = R(0,Mathf.PI*2), r = R(1.16f,1.89f);
                float x = r*Mathf.Cos(t), z = r*Mathf.Sin(t)*.78f;
                if (Mathf.Abs(z)<.27f || (z<0 && Mathf.Abs(x)<.7f) || distribucion.EnCamino(x,z)) continue;
                var p = Pie(x,z);
                float tam = R(.042f,.169f);
                Tramo(p-Vector3.up*tam*.24f,p+new Vector3(.025f,tam*R(.31f,1.03f),.01f),
                    tam,.49f*tam,Color.Lerp(carbon,hierro,R(.1f,.94f)),5,piedra:true);
                manchas.Add(new Vector4(x,z,tam*1.7f,tam*1.5f));
                if (i%3==0)
                {
                    int k = puntos.Count;
                    Punto(p+new Vector3(-.05f,.043f,0),Color.white,0,0,-1);
                    Punto(p+new Vector3(.07f,.033f,.03f),Color.white,0,0,-1);
                    Punto(p+new Vector3(.11f,.039f,-.021f),Color.white,0,0,-1);
                    Tri(k,k+1,k+2);
                }
            }
        }

        void EstacaElite(float x, float z, float altura, float inclinacion)
        {
            var pie = Pie(x,z);
            var punta = pie + new Vector3(inclinacion,altura,.04f);
            var hombro = Vector3.Lerp(pie,punta,.72f+z*.055f);
            var eje = (punta-pie).normalized;
            Tramo(pie-Vector3.up*.12f,hombro,.115f,.087f,carbon,6);
            Tramo(hombro,punta,.092f,.004f,Tono(141,122,99),5);
            Atadura(hombro-eje*.056f,eje,.104f);
            manchas.Add(new Vector4(x,z,.35f,.31f));
        }

        void ConstruirBarricada(bool elite)
        {
            var izquierdo = Ala(-1);
            var derecho = Ala(1);
            Estandarte(izquierdo, derecho, elite ? Tono(132,44,95) : Tono(135,47,40));
            Adorno(1.26f,-.72f,.33f,Rueda);
            Restos();
            // Silueta asimétrica en los flancos. El camino y el frente quedan abiertos.
            if (elite)
            {
                EstacaElite(-1.17f,1.02f,1.70f,-.27f);
                EstacaElite(-1.77f,.66f,1.24f,-.49f);
                EstacaElite(1.46f,.97f,1.89f,.34f);
                EstacaElite(1.82f,.83f,1.01f,.48f);
            }
        }

        public void Construir(Mesh malla, Mesh sueloMalla, int codigo, int zona)
        {
            bool emboscada = codigo == CodigoEmboscada;
            if (codigo == CodigoAldea)
            {
                ConstruirAldea(malla,sueloMalla,zona);
                return;
            }
            if (codigo == CodigoSantuario) ConstruirSantuario();
            else if (codigo == CodigoEvento) ConstruirPoste();
            else if (codigo == CodigoSalvamento) { ConstruirMochila(); finFoco=puntos.Count; }
            else if (codigo == CodigoCampamento) ConstruirCampamento();
            else if (codigo == CodigoComercio) ConstruirPuesto();
            else if (codigo == CodigoDescanso) ConstruirDescanso();
            else if (codigo == CodigoRecursos) ConstruirRecursos();
            else if (emboscada) ConstruirPasoMaldito();
            else ConstruirBarricada(codigo == CodigoElite);
            if(finFoco>inicioFoco)
            {
                // Guardar vacía los buffers, por eso la máscara se calcula antes.
                GuardarConFoco(malla,codigo);
                if(codigo==CodigoDescanso) HaloDestino(codigo);
            }
            else Guardar(malla,true);
            if (codigo == CodigoComercio || codigo == CodigoCampamento) malla.SetUVs(1, movimientoPuesto);
            if (codigo == CodigoEvento || codigo == CodigoSalvamento) malla.SetUVs(1, articulaciones);
            if (codigo == CodigoDescanso)
            {
                Luciernagas();
                Guardar(sueloMalla,false);
                sueloMalla.bounds = new Bounds(sueloMalla.bounds.center,sueloMalla.bounds.size+Vector3.one);
                return;
            }
            // Una sola superficie adaptada al relieve para todas las sombras de contacto.
            const int n=26;
            for (int j=0;j<=n;j++)
            for (int i=0;i<=n;i++)
            {
                float x = (i-n*.5f)*.2f, z = (j-n*.5f)*.17f;
                float opacidad = 0;
                foreach (var m in manchas)
                {
                    float dx=(x-m.x)/m.z, dz=(z-m.y)/m.w;
                    opacidad = Mathf.Max(opacidad,1-dx*dx-dz*dz);
                }
                float ceniza = Mathf.Clamp01(1-(x*x+z*z*1.4f)*.16f)*R(.13f,.27f);
                float luz = .05f*(1-opacidad)*(1-opacidad);
                if (codigo == CodigoEvento)
                {
                    float d = (x-1.29f)*(x-1.29f)+(z-1.04f)*(z-1.04f);
                    float reflejo = Mathf.Exp(-2.16f*d);
                    luz += .34f*reflejo;
                    ceniza = Mathf.Max(ceniza,.47f*reflejo);
                }
                if (codigo == CodigoCampamento)
                {
                    float reflejo = Mathf.Exp(-1.64f*(x*x+(z-ZFogata)*(z-ZFogata)));
                    luz += .54f*reflejo;
                    ceniza = Mathf.Max(ceniza,.63f*reflejo);
                }
                if (codigo == CodigoSantuario)
                {
                    float d = Mathf.Abs(x)-1.14f;
                    luz = .37f*Mathf.Exp(-1.85f*(d*d+(z-.34f)*(z-.34f)));
                    // Desvanecer tanto la sombra como el reflejo antes del borde de la malla.
                    float borde = Mathf.Min(Mathf.Min(i,n-i),Mathf.Min(j,n-j));
                    float fundido = Mathf.SmoothStep(0,1,borde/4f);
                    ceniza = Mathf.Max(luz,opacidad*.88f)*fundido;
                }
                int k = puntos.Count;
                if (codigo == CodigoSantuario || codigo == CodigoCampamento)
                    Punto(Pie(x,z)+Vector3.up*.014f,new Color(luz,luz*.46f,luz*.075f,ceniza),0,0,-1);
                else
                {
                    float alfa=Mathf.Max(ceniza,opacidad*.94f);
                    if(codigo==CodigoComercio || codigo==CodigoRecursos || codigo==CodigoEvento || codigo==CodigoSalvamento)
                        alfa*=Mathf.SmoothStep(0,1,Mathf.Min(Mathf.Min(i,n-i),Mathf.Min(j,n-j))*.5f);
                    Punto(Pie(x,z)+Vector3.up*.014f,new Color(luz,luz*.76f,luz*.58f,alfa));
                }
                if (i==0 || j==0) continue;
                Tri(k-n-2,k-1,k); Tri(k-n-2,k,k-n-1);
            }
            if (emboscada) AgregarBrumaYMiradas();
            if (codigo == CodigoSantuario || codigo == CodigoCampamento) AgregarLlamas();
            if (TieneEstandarte) HaloEstandarte();
            else if(finFoco>inicioFoco) HaloDestino(codigo);
            Guardar(sueloMalla,false);
        }
    }
}
