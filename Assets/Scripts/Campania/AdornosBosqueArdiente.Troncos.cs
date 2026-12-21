using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class AdornosBosqueArdiente
{
    Material cortezaAncestral;

    enum Forma { Arco, Hendido, Garra, Derribado, Horqueta, Espiral, Vendaval, Aguja, Raiz }

    IEnumerator PlantarTroncosAncestrales()
    {
        var atlas = Resources.Load<Texture2D>("BosqueArdienteLindero");
        var shader = Resources.Load<Shader>(GraphicsQuality.Current.level <= GraphicsQuality.Medium
            ? "BosqueArdienteArbolesLigero" : "BosqueArdienteArboles");
        if (!atlas || !shader || !shader.isSupported) yield break;
        cortezaAncestral = new Material(shader) { name = "Corteza de los troncos ancestrales",
            mainTexture = atlas, hideFlags = HideFlags.DontSave };
        // La silueta la recorta la propia malla, incluso con los mipmaps más pequeños.
        cortezaAncestral.SetFloat("_Cutoff", 0);

        // Incluye líneas con tag Camino y rutas aún inactivas. No tocar la semilla de los adornos.
        var rutas = new List<(Vector3 a, Vector3 b, float radio)>();
        decorador.RecolectarTramosParaFuego(rutas);
        var plantados = new List<Vector3>();
        var ambiente = GetComponent<AmbienteBosqueArdiente>();

        // Banda, posición preferida, escala y giro de cada silueta. Una sola de cada una.
        var sitios = new[] {
            (Forma.Arco,      .245f, .83f, 1f,    -9f),
            (Forma.Hendido,   .43f, .91f, .87f,  17f),
            (Forma.Garra,     .80f, .84f, 1.05f,  9f),
            (Forma.Derribado, .30f, .12f, .91f,  15f),
            (Forma.Horqueta,  .71f, .10f, .84f, -15f),
            (Forma.Espiral,   .56f, .54f, .75f, -17f),
            (Forma.Vendaval,  .12f, 1.14f, .86f,   5f),
            (Forma.Aguja,     .73f, 1.03f, .80f, -11f),
            (Forma.Raiz,      .51f, .17f,  .91f,   6f)
        };
        foreach (var (forma, x, z, escala, angulo) in sitios)
        {
            if (!zona || zona.ID != 1) yield break;
            bool interior = forma == Forma.Espiral;
            bool lejano = forma == Forma.Vendaval || forma == Forma.Aguja;
            if (interior && rutas.Count == 0) continue;
            var azar = new System.Random(decorador.GetReliefSeed() ^ 0x3578ac ^ ((int)forma * 19349663));
            float Desvio() => (float)azar.NextDouble() * 2 - 1;
            var modelo = new Tronco(forma, escala, angulo + Desvio()*7);
            modelo.Reserva(out var desfase, out float radio);
            float separacion = lejano || forma == Forma.Raiz ? 9f : interior ? 10f : 13f;
            for (int i = 0; i < 128; i++)
            {
                // Ampliar la búsqueda lateral antes de renunciar a un ejemplar.
                float ancho = interior ? .36f : i < 32 ? .105f : .182f;
                // La pared de humo retrocede en la cresta izquierda. En el resto
                // del horizonte solo hay una franja estrecha sobre la extensión.
                float u = x + Desvio() * (forma == Forma.Vendaval ? .048f : ancho);
                float v = z + Desvio() * (lejano ? .013f : interior ? .19f : .065f);
                if (u < .07f || u > .93f) continue;
                var p = terreno.min + new Vector3(u * terreno.size.x, terreno.extents.y, v * terreno.size.z);
                var centro = p + desfase;
                if (ValleSalidaBosque.Despejar(zona.SalidaBosque, centro)) continue;
                if (grieta.w > 0 && Mathf.Abs(centro.x-grieta.x) < grieta.z + radio
                    && Mathf.Abs(centro.z-grieta.y) < 2.6f + radio) continue;
                if (!Despejado(centro, radio, interior, separacion)) continue;
                if (ambiente && ambiente.HayLlamaCerca(p, (i < 64 ? 2.25f : 1.55f) * escala)) continue;
                if (!decorador.TrySampleSurface(p, out var pie, out var normal) || normal.y < .91f) continue;
                if (!modelo.ApoyarRaices(decorador, pie)) continue;

                var go = new GameObject("Tronco ancestral " + forma) { layer = raiz.layer };
                go.transform.SetParent(raiz.transform, false);
                go.transform.position = pie;
                var malla = modelo.CrearMalla(go.name);
                go.AddComponent<MeshFilter>().sharedMesh = malla;
                var render = go.AddComponent<MeshRenderer>();
                render.sharedMaterial = cortezaAncestral;
                render.shadowCastingMode = ShadowCastingMode.Off;
                mallas.Add(malla);
                // La misma reserva sirve para despejar cualquier sendero que se abra después.
                adornos.Add(new Adorno { objeto = go, centro = pie + desfase, radio = radio, huella = modelo.Huella(pie) });
                plantados.Add(centro);
                break;
            }
            yield return null;
        }

        bool Despejado(Vector3 centro, float radio, bool interior, float separacion)
        {
            foreach (var otro in plantados)
                if (DistanciaXZ(otro, centro) < separacion) return false;
            foreach (var nodo in nodos)
                if (DistanciaXZ(nodo, centro) < radio + Mathf.Max(1.8f, paso * .35f)) return false;
            float distancia = float.PositiveInfinity;
            foreach (var tramo in rutas)
            {
                float margen = DistanciaSegmento(centro, tramo.a, tramo.b) - radio - tramo.radio;
                if (margen < .55f) return false;
                distancia = Mathf.Min(distancia, margen);
            }
            return !interior || distancia < 3.5f;
        }
    }

    sealed class Tronco
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> indices = new List<int>();
        readonly List<(int inicio, int fin, Vector3 eje, float peso)> apoyos =
            new List<(int, int, Vector3, float)>();
        readonly float[] alturas;
        readonly bool raizTrenzada;
        readonly Quaternion giro;
        readonly float escala;
        float fase;

        public Tronco(Forma forma, float escala, float angulo)
        {
            this.escala = escala;
            raizTrenzada = forma == Forma.Raiz;
            giro = Quaternion.Euler(0, angulo, 0);
            fase = (int)forma * 3.7f;
            switch (forma)
            {
                case Forma.Arco: Arco(); break;
                case Forma.Hendido: Hendido(); break;
                case Forma.Garra: Garra(); break;
                case Forma.Derribado: Derribado(); break;
                case Forma.Horqueta: Horqueta(); break;
                case Forma.Espiral: Espiral(); break;
                case Forma.Vendaval: Vendaval(); break;
                case Forma.Aguja: Aguja(); break;
                case Forma.Raiz: RaizTrenzada(); break;
            }
            alturas = new float[apoyos.Count];
        }

        // Círculo que abarca tanto el volumen en planta como su proyección hacia el fondo
        // con el ángulo más rasante del zoom de campaña (unos 35 grados).
        public void Reserva(out Vector3 centro, out float radio)
        {
            var caja = new Bounds(Vector3.zero, Vector3.zero);
            foreach (var p in vertices)
            {
                caja.Encapsulate(p);
                caja.Encapsulate(p + Vector3.forward * (1.5f * Mathf.Max(0,p.y)));
            }
            centro = caja.center;
            centro.y = 0;
            radio = 0;
            foreach (var p in vertices)
            {
                float dz = p.z - centro.z;
                float atras = dz + 1.5f * Mathf.Max(0,p.y);
                float dx = p.x - centro.x;
                radio = Mathf.Max(radio, dx*dx + Mathf.Max(dz*dz, atras*atras));
            }
            radio = Mathf.Sqrt(radio) + .38f;
        }

        public Bounds Huella(Vector3 pie)
        {
            var huella = new Bounds(pie, new Vector3(1.4f, 0, 1.1f) * escala);
            foreach (var apoyo in apoyos)
                huella.Encapsulate(pie + apoyo.eje);
            return huella;
        }

        public bool ApoyarRaices(MapDecorator suelo, Vector3 pie)
        {
            for (int i = 0; i < apoyos.Count; i++)
            {
                if (!suelo.TrySampleTerrainMesh(pie + apoyos[i].eje, out var p)
                    || Mathf.Abs(p.y - pie.y) > .85f) return false;
                alturas[i] = (p.y - pie.y) * apoyos[i].peso;
            }
            for (int k = 0; k < apoyos.Count; k++)
            {
                var apoyo = apoyos[k];
                var delta = Vector3.up * alturas[k];
                for (int i = apoyo.inicio; i < apoyo.fin; i++) vertices[i] += delta;
            }
            return true;
        }

        public Mesh CrearMalla(string nombre)
        {
            var m = new Mesh { name = nombre, hideFlags = HideFlags.DontSave };
            m.SetVertices(vertices);
            m.SetUVs(0, uv);
            m.SetTriangles(indices, 0);
            m.RecalculateNormals();
            return m;
        }

        // Cada estación define centro y grosor. Se transporta la sección de corteza
        // a lo largo de la curva, acanalándola y retorciéndola hacia la punta.
        // Suavizar los codos con una interpolación cúbica, conservando bifurcaciones y extremos.
        static Vector4[] Curvar(Vector4[] perfil)
        {
            var curva = new Vector4[perfil.Length*2-1];
            for (int i = 0; i < perfil.Length-1; i++)
            {
                var a = perfil[Mathf.Max(0,i-1)];
                var b = perfil[i];
                var c = perfil[i+1];
                var d = perfil[Mathf.Min(perfil.Length-1,i+2)];
                curva[2*i] = b;
                curva[2*i+1] = (9*(b+c)-a-d)/16;
            }
            curva[curva.Length-1] = perfil[perfil.Length-1];
            return curva;
        }

        void Rama(params Vector4[] perfil)
        {
            Tallar(false, perfil);
            // Ramillas secas que quiebran la silueta sin sumar objetos ni materiales.
            int n = perfil.Length;
            if (perfil[n-1].w > .05f) return;
            Vector3 a = perfil[n-2], b = perfil[n-1];
            var eje = (b-a).normalized;
            var lateral = Vector3.Cross(eje, Vector3.forward).normalized;
            if (Mathf.Sin(fase) < 0) lateral = -lateral;
            var punta = a + .31f*lateral + .14f*eje;
            Vector4 Punto(Vector3 p, float r) => new Vector4(p.x,p.y,p.z,r);
            Tallar(false, Punto(a,.044f), Punto(punta,.029f),
                Punto(punta + eje*.23f + Vector3.back*.12f,.017f),
                Punto(punta + eje*.31f + lateral*.18f + Vector3.back*.17f,.005f));
            if (n < 5) return;
            var origen = (Vector3)perfil[n-3];
            var brote = origen - lateral*.36f + Vector3.forward*.22f;
            Tallar(false, Punto(origen,.067f), Punto(brote,.042f),
                Punto(brote + eje*.34f,.023f), Punto(brote + eje*.46f - lateral*.26f,.006f));
        }

        void Tallar(bool raiz, params Vector4[] perfil)
        {
            int lados = perfil[0].w > .54f ? 24 : perfil[0].w > .14f ? 16 : 8;
            if (raizTrenzada || (!raiz && perfil[0].w > .07f)) perfil = Curvar(perfil);
            var lateral = Vector3.right;
            fase += 2.37f;
            float largo = 0;
            for (int j = 0; j < perfil.Length; j++)
            {
                Vector3 eje = perfil[j];
                Vector3 a = perfil[Mathf.Max(0, j-1)], b = perfil[Mathf.Min(perfil.Length-1, j+1)];
                Vector3 direccion = (b-a).normalized;
                if (j == 0 && eje.y < 0) direccion = Vector3.up;
                if (j == 0 && Mathf.Abs(direccion.x) > .8f) lateral = Vector3.forward;
                lateral = Vector3.ProjectOnPlane(lateral, direccion).normalized;
                var fondo = Vector3.Cross(direccion, lateral);
                if (j > 0) largo += (eje-a).magnitude;
                int inicio = vertices.Count;
                bool corte = j == perfil.Length-1 && perfil[j].w > .075f;
                for (int k = 0; k < lados; k++)
                {
                    float t = 2 * Mathf.PI * k / lados;
                    float ang = t + fase + largo * .63f;
                    float relieve = .13f * Mathf.Cos(5*t + fase) + .08f * Mathf.Sin(9*t + largo)
                        + .06f * Mathf.Cos(3*t + largo * 1.8f);
                    var radial = lateral * Mathf.Cos(ang) + fondo * Mathf.Sin(ang);
                    var p = eje + radial * (perfil[j].w * (1 + relieve));
                    if (corte) p += direccion * (perfil[j].w * (.59f * Mathf.Sin(3*t) + .41f * Mathf.Sin(7*t)));
                    vertices.Add(giro * p * escala);
                    // Interior opaco del primer roble de BosqueArdienteLindero. Alternar la
                    // dirección de las vetas alrededor del tronco sin cruzar otras celdas.
                    float u = Mathf.PingPong(k * (lados > 8 ? .25f : .125f), 1);
                    float v = .1f + .8f * Mathf.PingPong(j * .5f, 1) + .09f * Mathf.Sin(t*3 + largo*4f + fase);
                    uv.Add(new Vector2((279 + 62*u)/1254, 1 - (476 - 150*v)/1254));
                    if (j == 0) continue;
                    int actual = inicio+k, sig = inicio+(k+1)%lados;
                    Triangulo(indices,actual-lados,sig-lados,actual);
                    Triangulo(indices,actual,sig-lados,sig);
                }
                // En la raíz exenta cada sección sigue la cota local, incluso en los
                // extremos enterrados y en los cruces de las dos hebras.
                if (raizTrenzada)
                    apoyos.Add((inicio, vertices.Count, giro * eje * escala, 1f));
                else if (raiz && j > 1)
                    apoyos.Add((inicio, vertices.Count, giro * eje * escala, j == 2 ? .55f : 1f));
            }
            int tapa = vertices.Count;
            vertices.Add(giro * (Vector3)perfil[perfil.Length-1] * escala);
            uv.Add(uv[tapa-1]);
            for (int k = 0; k < lados; k++)
                Triangulo(indices,tapa,tapa-lados+k,tapa-lados+(k+1)%lados);
            if (raiz) apoyos.Add((tapa,tapa+1,vertices[tapa],1f));
        }

        void Raices(float x, float z, float grosor, int cantidad)
        {
            float orientacion = fase * .07f;
            for (int i = 0; i < cantidad; i++)
            {
                float t = i * 2 * Mathf.PI / cantidad + orientacion;
                var d = new Vector3(Mathf.Cos(t),0,Mathf.Sin(t)) * grosor;
                var lado = new Vector3(-d.z,0,d.x) * Mathf.Sin(4.3f*i+fase);
                Vector4 Pie(float avance, float curva, float y, float r)
                {
                    var p = d * avance + lado * curva;
                    return new Vector4(x+p.x, y*grosor, z+p.z, r*grosor);
                }
                float largo = 2.9f + .54f * Mathf.Sin(i*17f);
                Tallar(true, Pie(0,0,.53f,.16f), Pie(.41f,0,.83f,.53f), Pie(.94f,.32f,.46f,.43f),
                    Pie(1.42f,.22f,.11f,.33f), Pie(largo*.8f,-.11f,.04f,.17f),
                    Pie(largo,.15f,-.01f,.085f), Pie(largo+.39f,.34f,-.10f,.016f));
            }
        }

        // El brazo del arco vuelve al suelo y deja una ventana entre ambos pies.
        void Arco()
        {
            Rama(new(0,-.46f,0,.94f),new(-.14f,.46f,0,.92f),new(.03f,1.24f,.1f,.74f),
                new(.58f,1.96f,.12f,.67f),new(.68f,2.68f,0,.56f),new(.31f,3.29f,-.13f,.42f),
                new(.39f,3.94f,-.22f,.32f),new(.96f,4.66f,.02f,.23f),new(1.12f,5.32f,.13f,.145f));
            Rama(new(2.61f,-.55f,.4f,.55f),new(2.58f,.39f,.4f,.47f),new(2.37f,1.19f,.49f,.37f),
                new(1.91f,1.85f,.37f,.32f),new(1.34f,2.17f,.12f,.42f),new(.53f,2.61f,-.19f,.43f),
                new(-.16f,2.99f,-.31f,.36f),new(-.69f,3.48f,-.32f,.28f),new(-1.23f,4.46f,-.07f,.18f),
                new(-1.28f,4.98f,.28f,.09f),new(-1.76f,5.55f,.34f,.012f));
            Rama(new(.13f,2.55f,.12f,.41f),new(1.03f,3.13f,.37f,.39f),new(1.91f,3.43f,.36f,.31f),
                new(2.67f,3.91f,.19f,.22f),new(3.36f,3.89f,-.08f,.18f),new(4.06f,3.41f,-.47f,.116f),
                new(4.36f,2.87f,-.61f,.074f),new(4.83f,2.59f,-.58f,.044f),new(5.11f,2.10f,-.79f,.009f));
            Rama(new(3.34f,3.88f,-.09f,.13f),new(3.53f,4.23f,-.07f,.085f),new(3.46f,4.54f,.09f,.056f),
                new(3.66f,4.95f,.19f,.01f));
            Rama(new(4.03f,3.42f,-.45f,.085f),new(4.56f,3.33f,-.43f,.064f),
                new(4.83f,3.48f,-.47f,.041f),new(5.22f,3.38f,-.69f,.009f));
            Rama(new(2.62f,3.9f,.2f,.15f),new(2.73f,3.56f,.49f,.091f),new(3.06f,3.21f,.55f,.059f),
                new(3.11f,2.8f,.51f,.01f));
            Rama(new(-.38f,3.2f,-.29f,.28f),new(-1.27f,3.48f,-.23f,.25f),new(-1.89f,3.29f,-.42f,.184f),
                new(-2.36f,3.36f,-.68f,.121f),new(-2.84f,3.05f,-.89f,.072f),new(-3.44f,2.91f,-.81f,.011f));
            Rama(new(-1.88f,3.32f,-.46f,.117f),new(-2.19f,2.81f,-.4f,.089f),
                new(-2.14f,2.44f,-.39f,.05f),new(-2.39f,2.11f,-.34f,.01f));
            Rama(new(-1.22f,4.46f,-.07f,.141f),new(-1.75f,4.55f,.06f,.093f),
                new(-2.19f,4.99f,.1f,.053f),new(-2.68f,5.12f,.08f,.009f));
            Rama(new(.41f,3.92f,-.21f,.19f),new(-.1f,4.43f,-.56f,.133f),
                new(-.2f,4.99f,-.65f,.071f),new(-.62f,5.43f,-.58f,.016f));
            Rama(new(.94f,4.62f,0,.15f),new(1.61f,4.93f,.24f,.11f),
                new(1.93f,5.54f,.21f,.068f),new(2.5f,5.92f,.15f,.01f));
            Raices(0,0,.87f,8);
            Raices(2.59f,.4f,.47f,5);
        }

        void Hendido()
        {
            Rama(new(0,-.41f,0,.89f),new(.07f,.52f,0,.8f),new(-.13f,1.18f,0,.66f),
                new(-.47f,1.97f,.16f,.52f),new(-.42f,2.91f,.32f,.38f),new(-.76f,3.79f,.56f,.18f));
            Rama(new(.07f,.45f,-.21f,.58f),new(.48f,1.19f,-.32f,.5f),new(1.18f,1.83f,-.22f,.39f),
                new(1.42f,2.44f,-.09f,.32f),new(1.49f,3.19f,.1f,.23f),new(1.91f,4.01f,.4f,.14f));
            Rama(new(-.32f,1.63f,.05f,.35f),new(-1.05f,2.09f,-.19f,.24f),
                new(-1.84f,2.17f,-.1f,.166f),new(-2.36f,2.54f,-.3f,.113f),new(-2.79f,3.31f,-.53f,.022f));
            Rama(new(-1.85f,2.17f,-.1f,.11f),new(-2.5f,2.09f,-.13f,.068f),new(-3.11f,2.29f,.04f,.01f));
            Rama(new(1.33f,2.21f,-.13f,.18f),new(1.9f,2.69f,-.44f,.13f),
                new(2.43f,2.82f,-.39f,.068f),new(2.94f,3.29f,-.45f,.013f));
            Rama(new(-.45f,2.64f,.23f,.22f),new(-.06f,3.33f,.29f,.105f),new(.11f,4.21f,.35f,.01f));
            Raices(0,0,.82f,7);
        }

        void Garra()
        {
            Rama(new(0,-.53f,0,.92f),new(.35f,.56f,.11f,.82f),new(1.26f,1.35f,.14f,.68f),
                new(2.03f,1.83f,-.07f,.57f),new(2.69f,2.66f,-.24f,.45f),new(3.28f,3.57f,-.22f,.26f));
            Rama(new(1.93f,1.95f,-.08f,.36f),new(2.89f,2.52f,-.33f,.27f),
                new(3.58f,2.66f,-.45f,.2f),new(4.62f,3.08f,-.47f,.148f),new(5.34f,3.04f,-.69f,.11f),
                new(5.89f,2.67f,-1.01f,.079f),new(6.02f,2.13f,-1.19f,.04f),new(5.86f,1.84f,-1.24f,.008f));
            Rama(new(1.01f,1.07f,.21f,.38f),new(1.33f,1.85f,.52f,.276f),new(1.89f,2.38f,.63f,.204f),
                new(2.17f,3.16f,.63f,.147f),new(2.57f,3.65f,.68f,.012f));
            Rama(new(3.97f,2.82f,-.44f,.121f),new(4.26f,3.38f,-.24f,.077f),
                new(4.21f,3.75f,-.24f,.04f),new(4.52f,4.08f,-.06f,.01f));
            Rama(new(.52f,.74f,0,.31f),new(-.23f,1.29f,-.09f,.2f),new(-.57f,1.94f,-.06f,.109f),
                new(-1.1f,2.4f,-.21f,.018f));
            Raices(0,0,.89f,8);
        }

        void Derribado()
        {
            Rama(new(0,-.37f,0,.78f),new(-.52f,.57f,-.16f,.68f),new(-1.24f,1.09f,-.18f,.61f),
                new(-2.25f,1.12f,0,.52f),new(-3.04f,1.41f,.23f,.42f),new(-3.62f,2.16f,.4f,.27f));
            Rama(new(-2.72f,1.41f,.15f,.37f),new(-3.71f,1.3f,.44f,.25f),
                new(-4.57f,1.62f,.48f,.18f),new(-5.04f,2.25f,.38f,.12f),new(-5.05f,2.76f,.39f,.06f),
                new(-5.44f,3.13f,.28f,.01f));
            Rama(new(-1.08f,.92f,-.2f,.31f),new(-1.61f,1.64f,-.45f,.22f),
                new(-1.79f,2.35f,-.54f,.151f),new(-1.53f,2.79f,-.48f,.082f),new(-1.78f,3.41f,-.49f,.012f));
            Rama(new(-1.72f,2.18f,-.49f,.116f),new(-2.32f,2.51f,-.43f,.07f),new(-2.66f,2.95f,-.37f,.013f));
            Rama(new(-3.59f,1.34f,.42f,.22f),new(-3.92f,1.02f,-.18f,.14f),
                new(-4.38f,.96f,-.55f,.09f),new(-4.92f,.63f,-.69f,.013f));
            Raices(0,0,.81f,7);
        }

        void Horqueta()
        {
            Rama(new(0,-.41f,0,.79f),new(.16f,.42f,0,.73f),new(.15f,1.16f,.1f,.54f),
                new(-.6f,1.69f,.3f,.41f),new(-1.29f,1.93f,.39f,.32f),new(-1.75f,2.64f,.31f,.21f),
                new(-1.67f,3.11f,.17f,.106f));
            Rama(new(.05f,.83f,-.06f,.47f),new(.9f,1.35f,-.39f,.35f),new(1.75f,1.39f,-.63f,.27f),
                new(2.43f,1.71f,-.74f,.18f),new(2.78f,2.44f,-.55f,.13f),new(3.25f,2.81f,-.38f,.066f),
                new(3.47f,3.28f,-.38f,.011f));
            Rama(new(2.27f,1.62f,-.73f,.146f),new(2.97f,1.65f,-.81f,.101f),
                new(3.52f,1.97f,-.76f,.057f),new(4.1f,2.09f,-.83f,.01f));
            Rama(new(-1.25f,1.94f,.39f,.21f),new(-1.95f,1.79f,.37f,.14f),
                new(-2.49f,2.04f,.53f,.09f),new(-2.82f,2.56f,.68f,.015f));
            Rama(new(.1f,1.1f,.02f,.31f),new(.61f,2.06f,.44f,.21f),
                new(.48f,2.67f,.54f,.153f),new(.68f,3.48f,.8f,.096f));
            Raices(0,0,.78f,8);
        }

        // En la cresta, una copa vencida por el viento y un tronco abierto por arriba.
        void Vendaval()
        {
            Rama(new(0,-.38f,0,.68f),new(-.12f,.58f,0,.59f),new(.32f,1.31f,.12f,.49f),
                new(.37f,2.14f,.18f,.39f),new(-.1f,2.82f,.11f,.37f),new(-.36f,3.63f,0,.32f),
                new(-1.23f,4.33f,.03f,.23f),new(-2.15f,4.67f,.18f,.17f),
                new(-3.21f,4.55f,.3f,.094f),new(-4.05f,4.87f,.19f,.012f));
            Rama(new(-.28f,3.34f,.06f,.24f),new(-.21f,4.12f,-.1f,.22f),new(-.51f,4.97f,-.18f,.16f),
                new(-1.41f,5.41f,-.07f,.11f),new(-2.2f,5.46f,-.16f,.078f),new(-2.94f,5.88f,-.19f,.012f));
            Rama(new(-.51f,4.91f,-.16f,.12f),new(-.58f,5.54f,.29f,.08f),
                new(-1.11f,6.09f,.44f,.048f),new(-1.84f,6.3f,.29f,.009f));
            Rama(new(-.08f,2.91f,0,.31f),new(-.91f,3.17f,-.16f,.24f),new(-1.7f,3.04f,-.41f,.19f),
                new(-2.38f,3.39f,-.47f,.16f),new(-3.22f,3.29f,-.62f,.097f),
                new(-3.97f,3.51f,-.76f,.058f),new(-4.63f,3.38f,-.84f,.009f));
            Rama(new(-2.35f,3.36f,-.44f,.136f),new(-2.87f,3.95f,-.19f,.093f),
                new(-3.41f,4.02f,-.29f,.061f),new(-3.91f,4.26f,-.22f,.015f));
            Rama(new(.34f,1.77f,.12f,.28f),new(.89f,2.58f,.09f,.22f),new(1.3f,2.81f,-.19f,.17f),
                new(1.63f,3.48f,-.28f,.11f),new(1.48f,4.09f,-.35f,.076f));
            Rama(new(1.28f,2.83f,-.19f,.121f),new(1.93f,2.98f,-.38f,.076f),
                new(2.21f,3.41f,-.39f,.049f),new(2.18f,3.94f,-.48f,.01f));
            Raices(0,0,.54f,6);
        }

        void Aguja()
        {
            Rama(new(0,-.44f,0,.74f),new(.19f,.45f,0,.69f),new(.12f,1.59f,-.14f,.53f),
                new(-.36f,2.45f,-.07f,.45f),new(-.56f,3.11f,.06f,.36f),new(-.23f,4.04f,.19f,.26f),
                new(-.27f,4.89f,.04f,.18f),new(-.05f,5.75f,.12f,.105f));
            Rama(new(.29f,.8f,-.17f,.46f),new(.65f,1.65f,-.05f,.32f),new(.51f,2.57f,.21f,.22f),
                new(.8f,3.16f,.19f,.19f),new(.72f,3.97f,.23f,.125f),new(1.16f,4.72f,.17f,.019f));
            Rama(new(-.47f,3.14f,.12f,.23f),new(-1.27f,3.66f,-.13f,.18f),new(-1.81f,3.74f,-.39f,.14f),
                new(-2.29f,4.34f,-.44f,.08f),new(-2.36f,5.02f,-.25f,.014f));
            Rama(new(-1.76f,3.74f,-.36f,.132f),new(-2.38f,3.55f,-.29f,.088f),
                new(-2.95f,3.74f,-.04f,.052f),new(-3.31f,4.03f,-.06f,.012f));
            Rama(new(.6f,2.91f,.14f,.17f),new(1.37f,3.13f,-.13f,.135f),new(1.96f,3.05f,-.31f,.114f),
                new(2.43f,3.32f,-.52f,.076f),new(2.69f,3.98f,-.44f,.012f));
            Raices(0,0,.58f,6);
        }

        void RaizTrenzada()
        {
            // La raíz gruesa reaparece tras un tramo enterrado. El segundo cordón
            // pasa por delante y luego por detrás antes de separarse hacia la cámara.
            Tallar(true, new(-4.7f,-.56f,.34f,.38f),new(-4.15f,.24f,.29f,.43f),
                new(-3.49f,.79f,.08f,.39f),new(-2.68f,.68f,-.19f,.33f),
                new(-1.97f,-.13f,-.28f,.32f),new(-1.53f,-.54f,-.22f,.32f),
                new(-.91f,-.15f,.03f,.39f),new(-.38f,.92f,.12f,.43f),
                new(.38f,1.48f,-.04f,.41f),new(1.22f,1.61f,-.35f,.37f),
                new(2.02f,1.07f,-.47f,.29f),new(2.76f,.58f,-.09f,.24f),
                new(3.55f,.51f,.51f,.19f),new(4.21f,.22f,.66f,.15f),new(4.85f,-.37f,.51f,.07f));
            Tallar(true, new(-1.27f,-.46f,-.36f,.17f),new(-.59f,.18f,-.38f,.21f),
                new(.04f,.62f,-.47f,.24f),new(.51f,1.41f,-.58f,.24f),
                new(1.07f,1.93f,-.24f,.22f),new(1.74f,1.72f,.07f,.21f),
                new(2.05f,1.1f,-.15f,.2f),new(2.18f,.82f,-.94f,.18f),
                new(2.54f,.69f,-1.51f,.14f),new(3.19f,.39f,-1.75f,.106f),
                new(3.5f,.29f,-2.19f,.08f),new(3.3f,-.26f,-2.6f,.041f));
            Tallar(true, new(.24f,1.27f,-.43f,.217f),new(.53f,1.04f,-.97f,.185f),
                new(.59f,.52f,-1.31f,.146f),new(.23f,.33f,-1.68f,.125f),
                new(-.44f,.37f,-1.75f,.092f),new(-.9f,.24f,-2.01f,.063f),new(-1.09f,-.22f,-2.40f,.035f));
            Tallar(true, new(-3.52f,.7f,.1f,.21f),new(-3.18f,.68f,-.45f,.17f),
                new(-3.04f,.29f,-.93f,.13f),new(-2.55f,.18f,-1.33f,.094f),
                new(-2.2f,-.21f,-1.51f,.04f));
            Tallar(true, new(-3.12f,.48f,-.77f,.102f),new(-3.53f,.34f,-1.01f,.084f),
                new(-3.95f,.24f,-1.02f,.068f),new(-4.22f,-.19f,-1.41f,.042f));
            Tallar(true, new(-4.36f,-.31f,-.32f,.15f),new(-3.99f,.49f,-.18f,.18f),
                new(-3.46f,1.12f,.04f,.16f),new(-2.92f,.99f,.24f,.125f),
                new(-2.31f,.58f,.79f,.094f),new(-1.89f,.29f,.79f,.079f),new(-1.36f,-.15f,.57f,.035f));
            Tallar(true, new(2.44f,.72f,-1.39f,.106f),new(2.12f,.43f,-1.86f,.087f),
                new(1.72f,.28f,-2.04f,.073f),new(1.59f,-.18f,-2.46f,.034f));
        }

        void Espiral()
        {
            Rama(new(0,-.38f,0,.72f),new(-.26f,.53f,0,.61f),new(-.23f,1.14f,.1f,.46f),
                new(.54f,1.91f,.06f,.43f),new(.66f,2.52f,-.14f,.32f),
                new(.31f,3.04f,-.31f,.23f),new(.24f,3.76f,-.27f,.145f));
            Rama(new(-.12f,1.16f,.13f,.35f),new(-.62f,1.81f,.14f,.25f),
                new(-1.11f,2.16f,.11f,.21f),new(-1.32f,2.86f,.29f,.149f),
                new(-1.09f,3.52f,.4f,.085f),new(-.61f,3.82f,.29f,.013f));
            Rama(new(.59f,2.54f,-.14f,.25f),new(1.24f,2.96f,-.12f,.18f),
                new(1.81f,3.54f,-.01f,.11f),new(1.8f,4.12f,.26f,.06f),new(2.1f,4.62f,.18f,.009f));
            Rama(new(-1.08f,2.17f,.11f,.129f),new(-1.73f,2.31f,-.09f,.09f),
                new(-2.23f,2.73f,-.11f,.05f),new(-2.61f,2.75f,-.05f,.013f));
            Raices(0,0,.67f,6);
        }
    }
}
