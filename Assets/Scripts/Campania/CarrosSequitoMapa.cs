using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;
using Modelo = ModeloCarroSequito;

// Remolques visuales. No modifican el recorrido de Nodo, el reparto de civiles
// ni las raices logicas. Solo se desplazan modelos en la fila de la caravana.
[DefaultExecutionOrder(850)]
public sealed class CarrosSequitoMapa : MonoBehaviour
{
    // Orden visual estable; nunca determina que sequito se obtiene.
    static readonly int[] OrdenIds = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 };
    readonly Carro[] remolques = new Carro[OrdenIds.Length];
    readonly int[] visibles = new int[OrdenIds.Length], huecos = new int[OrdenIds.Length];
    GeometriaCarrosAprobados geometriaAprobada;
    Mesh ejeCompartido;
    Material materialCompartido;
    ContactoConvoy contacto;
    temblequecaravana[] modelos;
    Transform[] tren;
    V[] origenes;
    Renderer[] guarniciones;
    readonly int[] indices = new int[7];
    readonly V[] centros = new V[7];
    readonly List<V> rastroCola = new(96);
    int totalAnterior;
    Transform colaAnterior;
    MapDecorator terreno;
    MenuSequitos menu;
    Carro elegido;
    EscoltaMiliciaMapa escolta;
    int civilesEnRuta;
    Camera camara;
    V desplazamiento;
    int ultimaSeleccion;
    float pulso;

    internal void Preparar(MapaManager mapa, Transform lider)
    {
        Transform ModeloDe(GameObject raiz) => raiz && raiz.transform.childCount > 0
            ? raiz.transform.GetChild(0) : null;
        tren = new[] { lider, ModeloDe(mapa.goCaravanafollower1), ModeloDe(mapa.goCaravanafollower2),
            ModeloDe(mapa.goCaravanafollower3), ModeloDe(mapa.goCaravanafollower4),
            ModeloDe(mapa.goCaravanafollower5), ModeloDe(mapa.goCaravanafollower6) };
        if (lider && lider.TryGetComponent<temblequecaravana>(out var principal))
            principal.DistinguirCabezaDeCaravana();
        origenes = new V[tren.Length];
        guarniciones = new Renderer[tren.Length];
        modelos = new temblequecaravana[tren.Length];
        contacto ??= new ContactoConvoy(gameObject);
        for (int i = 0; i < tren.Length; i++)
            if (tren[i])
            {
                origenes[i] = tren[i].localPosition;
                modelos[i] = tren[i].GetComponent<temblequecaravana>();
            }
    }

    void LateUpdate()
    {
        var cm = CampaignManager.Instance;
        menu = cm ? cm.scMenuSequito : null;
        int civiles = 0;
        if (tren != null)
        {
            for (int i = 0; i < tren.Length; i++)
                if (tren[i] && tren[i].gameObject.activeInHierarchy)
                {
                    indices[civiles] = i;
                    centros[civiles++] = tren[i].parent.position;
                }
        }

        civilesEnRuta = civiles;
        int cantidad = 0;
        for (int j = 0; j < OrdenIds.Length; ++j)
        {
            int idModelo = OrdenIds[j];
            if (menu && civiles > 0 && menu.TieneSequito(idModelo))
            {
                if (idModelo >= 8) geometriaAprobada ??= GeometriaCarrosAprobados.Cargar();
                if (idModelo < 8 || geometriaAprobada.Tiene(idModelo))
                {
                    visibles[cantidad++] = j;
                    continue;
                }
            }
            remolques[j]?.Ocultar();
        }
        if (civiles > 0)
        {
            if (!terreno && cm && cm.scAtributosZona) terreno = cm.scAtributosZona.GetComponent<MapDecorator>();
            ActualizarRastro(civiles);
            for (int j = 0; j < cantidad; ++j)
                huecos[j] = CivilAnterior(civiles, j + 1, cantidad);
            int siguiente = 0;
            float extra = 0;
            for (int i = 0; i < civiles; ++i)
            {
                int indice = indices[i];
                Transform civil = tren[indice];
                if (i != 0)
                {
                    V local = origenes[indice];
                    if (extra > 0)
                    {
                        V punto = civil.parent.TransformPoint(local) + PuntoAtras(i, civiles, extra) - centros[i];
                        if (Visibilidad(indice) > 0 && terreno &&
                            terreno.TrySampleSurface(punto, out var suelo, out _, .02f))
                            punto.y = suelo.y;
                        local = civil.parent.InverseTransformPoint(punto);
                    }
                    if (civil.localPosition != local) civil.localPosition = local;
                }

                if (siguiente >= cantidad || huecos[siguiente] != i + 1) continue;
                float visibilidad = Visibilidad(indice);
                V escala = civil.lossyScale;
                Transform tractor = modelos[indice] && modelos[indice].Bastidor ? modelos[indice].Bastidor : civil;
                V frente = Horizontal(tractor.forward, V.forward);
                V anclaje = tractor.TransformPoint(new(0, 1.64f, -11.32f));

                while (siguiente < cantidad && huecos[siguiente] == i + 1)
                {
                    int slot = visibles[siguiente++];
                    V rueda = PuntoAtras(i, civiles, extra + 1.06f);
                    V soporte = PuntoAtras(i, civiles, extra + .72f);
                    V trayecto = Horizontal(soporte - rueda, frente);
                    extra += (Modelo.Enganche + Modelo.Trasera) * escala.z;
                    if (visibilidad <= 0)
                    {
                        remolques[slot]?.Ocultar();
                        continue;
                    }
                    if (remolques[slot] == null)
                    {
                        if (!ejeCompartido) ejeCompartido = Modelo.Ruedas();
                        if (!materialCompartido)
                        {
                            materialCompartido = new Material(Resources.Load<Shader>("Caravana/Adornos"));
                            materialCompartido.SetFloat("_Convoy", 1);
                            materialCompartido.SetFloat("_Desgaste", .76f);
                        }
                        remolques[slot] = new Carro(OrdenIds[slot], civil.gameObject.layer,
                            geometriaAprobada, ejeCompartido, materialCompartido);
                    }
                    // El signo es propio del hueco del modelo, no de la seleccion.
                    // Mantener el lado de los seis ya existentes pese a incorporar IDs anteriores.
                    int idDeCarro = OrdenIds[slot];
                    float giro = idDeCarro is 2 or 4 or 6 or 8 or 10 ? 13f : -13f;
                    V orientacion = Quaternion.AngleAxis(giro, V.up) * trayecto;
                    orientacion = V.RotateTowards(frente, orientacion, .52f, 0f);
                    Carro carro = remolques[slot];
                    carro.Seguir(tractor, anclaje, orientacion, escala, terreno, visibilidad);
                    tractor = carro.raiz;
                    anclaje = carro.raiz.TransformPoint(new(0, 1.64f, -Modelo.Trasera));
                    frente = Horizontal(carro.raiz.forward, frente);
                }
            }
            var plantel = cm && cm.milicia != null ? cm.milicia.ObtenerTodos() : null;
            if (escolta != null || (plantel != null && plantel.Count > 0))
            {
                escolta ??= new EscoltaMiliciaMapa(transform, PuntoEscolta);
                float largo = extra + .72f;
                for (int i = 1; i < civiles; ++i) largo += V.Distance(centros[i-1], centros[i]);
                V hacia = Horizontal(tren[indices[0]].forward, V.forward);
                float escala = Mathf.Max(.001f, tren[indices[0]].lossyScale.z * .98f);
                float opacidad = cm && !cm.VistaExploradoresActiva ? Visibilidad(indices[0]) : 0f;
                escolta.Actualizar(plantel, terreno, largo, escala, cm && cm.MoviendoCaravana, opacidad, hacia);
            }
        }
        else escolta?.Ocultar();

        if (contacto != null)
        {
            contacto.Iniciar(terreno);
            for (int i = 0; i < civiles; i++)
            {
                int k = indices[i];
                if (modelos[k] && modelos[k].isActiveAndEnabled)
                    contacto.Civil(modelos[k], k, Visibilidad(k), cm && cm.MoviendoCaravana);
            }
            foreach (var carro in remolques)
                if (carro != null && carro.raiz && carro.raiz.gameObject.activeInHierarchy)
                    contacto.Remolque(carro.raiz, carro.Opacidad);
            contacto.Dibujar();
        }

        int id = menu && menu.isActiveAndEnabled ? menu.SeleccionParaCamara : 0;
        Carro actual = null;
        for (int j = 0; j < cantidad; ++j)
        {
            if (OrdenIds[visibles[j]] != id) continue;
            var posible = remolques[visibles[j]];
            if (posible != null && posible.raiz.gameObject.activeInHierarchy) actual = posible;
            break;
        }
        if (actual != elegido || (actual != null && ultimaSeleccion != menu.NumeroSeleccion))
        {
            elegido = actual;
            ultimaSeleccion = menu ? menu.NumeroSeleccion : 0;
            pulso = Time.unscaledTime;
        }
        ActualizarContorno();
    }

    // Los huecos son deterministas por identidad. Cuando hay mas remolques
    // que civiles, se encadenan en el mismo hueco sin desplazar al primer civil.
    internal static int CivilAnterior(int civiles, int ordinal, int cantidad)
    {
        if (civiles <= 0 || ordinal < 1 || ordinal > cantidad) return 0;
        if (cantidad > civiles)
            return (ordinal * civiles + cantidad - 1) / cantidad;
        return Mathf.Clamp(Mathf.RoundToInt(civiles * ordinal / (float)(cantidad + 1)),
            ordinal, civiles - (cantidad - ordinal));
    }

    static V Horizontal(V frente, V reserva)
    {
        frente.y = 0;
        return frente.sqrMagnitude > 1e-6f ? frente.normalized : reserva;
    }

    float Visibilidad(int indice)
    {
        Renderer r = guarniciones[indice];
        if (!r)
        {
            var adjuntos = tren[indice].Find("Horse/Horse_Rig/Horse_Rig_ROOT/Caravan_Rig_ROOT/Guarniciones");
            if (adjuntos) r = guarniciones[indice] = adjuntos.GetComponent<Renderer>();
        }
        return r && r.enabled && !r.forceRenderingOff ? r.sharedMaterial.GetFloat("_Visibilidad") : 0;
    }

    void ActualizarRastro(int civiles)
    {
        int ultimo = civiles - 1;
        Transform cola = tren[indices[ultimo]];
        V p = centros[ultimo];
        if (cola != colaAnterior || civiles != totalAnterior ||
            (rastroCola.Count > 0 && (rastroCola[^1] - p).sqrMagnitude > 1.1f * 1.1f))
        {
            rastroCola.Clear();
            colaAnterior = cola;
            totalAnterior = civiles;
        }
        if (rastroCola.Count == 0 || (rastroCola[^1] - p).sqrMagnitude > .019f * .019f)
        {
            if (rastroCola.Count >= 96) rastroCola.RemoveAt(0);
            rastroCola.Add(p);
        }
    }

    // El tramo delante de la cola usa las posiciones logicas, que ya siguen
    // el viaje real. Por detras se usa la huella reciente del ultimo civil.
    // En partida cargada / sin huella, se prolonga la tangente de la cola.
    V PuntoAtras(int desde, int civiles, float distancia)
    {
        V p = centros[desde];
        V salida = -Horizontal(tren[indices[civiles - 1]].forward, V.forward);
        bool Consumir(V q)
        {
            V tramo = q - p;
            float longitud = tramo.magnitude;
            if (longitud < .003f) return false;
            salida = tramo / longitud;
            if (distancia <= longitud)
            {
                p += salida * distancia;
                return true;
            }
            distancia -= longitud;
            p = q;
            return false;
        }
        for (int i = desde + 1; i < civiles; i++)
            if (Consumir(centros[i])) return p;
        // Los pasos hacia atras al entrar a un nuevo tramo / encuadrar un
        // nodo pueden seedear una muestra por delante de la cola: ignorarla.
        for (int i = rastroCola.Count - 1; i >= 0; i--)
        {
            V q = rastroCola[i];
            if (V.Dot(q - p, salida) < 0) continue;
            if (Consumir(q)) return p;
        }
        return p + salida * distancia;
    }

    V PuntoEscolta(float distancia)
    {
        if (distancia >= 0) return PuntoAtras(0, civilesEnRuta, distancia);
        return centros[0] - distancia * Horizontal(tren[indices[0]].forward, V.forward);
    }

    internal bool Enfocando => isActiveAndEnabled && elegido != null && menu && menu.isActiveAndEnabled;

    // La base se recalcula en EdgePanCameraZ. No alteramos FOV, giro, paneo ni
    // objetivo de la rueda; la vuelta al cerrar no depende de un valor por defecto.
    internal void Encuadrar(Camera cam)
    {
        if (!cam || !isActiveAndEnabled) return;
        V ajuste = V.zero;
        if (Enfocando)
        {
            camara = cam;
            V punto = elegido.raiz.TransformPoint(new(0, 3.2f, 0));
            float z = cam.WorldToViewportPoint(punto).z;
            if (z > cam.nearClipPlane)
            {
                // Durante la guia el panel del contramaestre ocupa la izquierda.
                var guia = TutorialDirector.Instance;
                float x = (guia && guia.IsRunning) || CampaignManager.Instance.guiaBosque ? .36f : .20f;
                ajuste = punto - cam.ViewportToWorldPoint(new(x, .51f, z / 1.2f));
            }
        }
        if (ajuste == V.zero && desplazamiento == V.zero) return;
        desplazamiento = AccessibilitySettings.ReduceCameraSway ? ajuste :
            V.Lerp(desplazamiento, ajuste, 1f - Mathf.Exp(-8.5f * Time.unscaledDeltaTime));
        if ((desplazamiento - ajuste).sqrMagnitude < 1e-8f) desplazamiento = ajuste;
        cam.transform.position += desplazamiento;
    }

    void OnDisable()
    {
        contacto?.Ocultar();
        foreach (var remolque in remolques) remolque?.Ocultar();
        escolta?.Ocultar();
        if (linea) linea.enabled = false;
        if (tren != null)
            for (int i = 1; i < tren.Length; i++)
                if (tren[i]) tren[i].localPosition = origenes[i];
        rastroCola.Clear();
        elegido = null;
        desplazamiento = V.zero;
    }

    void OnDestroy()
    {
        contacto?.Liberar();
        foreach (var remolque in remolques) remolque?.Liberar();
        if (ejeCompartido) Destroy(ejeCompartido);
        if (materialCompartido) Destroy(materialCompartido);
        escolta?.Dispose();
        if (oro) Destroy(oro);
        if (linea) Destroy(linea.gameObject);
    }

    sealed class Carro
    {
        internal readonly Transform raiz;
        readonly Transform ejeDelantero, ejeTrasero;
        readonly Mesh fijo;
        readonly Renderer[] partes;
        readonly MaterialPropertyBlock propiedades = new();
        float ultimaVisibilidad = -1f;
        internal float Opacidad => ultimaVisibilidad;
        internal readonly float alturaContorno;
        Transform anterior;
        float giro;
        V ultimoAnclaje, ultimoFrente;

        internal Carro(int id, int capa, GeometriaCarrosAprobados geometria, Mesh eje, Material madera)
        {
            fijo = Modelo.Chasis(id, geometria);
            alturaContorno = id is 2 or 3 ? 6.19f : fijo.bounds.max.y;
            // Espacio mundo: la escala no uniforme del padre de la caravana
            // deformaria la lanza al articular una curva.
            Transform Montar(string nombre, Mesh malla)
            {
                var obj = new GameObject(nombre, typeof(MeshFilter), typeof(MeshRenderer));
                obj.layer = capa;
                obj.GetComponent<MeshFilter>().sharedMesh = malla;
                obj.GetComponent<MeshRenderer>().sharedMaterial = madera;
                return obj.transform;
            }
            string nombre = id switch
            {
                1 => "Carro de herreros",
                2 => "Carro de curanderos",
                3 => "Carro de mercaderes",
                4 => "Carro de artistas",
                5 => "Carro de herboristas",
                6 => "Carro de desertores",
                7 => "Carro de cronistas",
                8 => "Carro de refugiados",
                9 => "Carro de nobles",
                10 => "Carro de clerigos",
                11 => "Carro de esclavos",
                _ => "Carro de sequito"
            };
            raiz = Montar(nombre, fijo);
            ejeDelantero = Montar("Eje delantero", eje);
            ejeTrasero = Montar("Eje trasero", eje);
            ejeDelantero.SetParent(raiz, false);
            ejeTrasero.SetParent(raiz, false);
            partes = new[] { raiz.GetComponent<Renderer>(), ejeDelantero.GetComponent<Renderer>(), ejeTrasero.GetComponent<Renderer>() };
        }

        internal void Ocultar()
        {
            if (raiz && raiz.gameObject.activeSelf) raiz.gameObject.SetActive(false);
            anterior = null;
        }

        internal void Seguir(Transform tractor, V anclaje, V frente, V escala, MapDecorator terreno, float visible)
        {
            bool salto = anterior != tractor;
            anterior = tractor;
            float largo = escala.z * Modelo.Enganche;
            float alto = escala.y * 1.64f;
            salto |= (anclaje - raiz.position).sqrMagnitude > largo * largo * 9;
            if (!salto && anclaje == ultimoAnclaje && frente == ultimoFrente && escala == raiz.localScale)
            {
                if (visible != ultimaVisibilidad) ActualizarMaterial(visible);
                return;
            }
            ultimoAnclaje = anclaje;
            ultimoFrente = frente;
            if (!salto)
            {
                V ejePrevio = raiz.TransformPoint(new(0, 0, -Modelo.SeparacionEjes));
                V rumbo = Horizontal(anclaje - ejePrevio, frente);
                frente = V.RotateTowards(Horizontal(tractor.forward, frente), rumbo, 36f * Mathf.Deg2Rad, 0f);
            }
            V posicion = anclaje - frente * largo;
            posicion.y -= alto;
            if (terreno && terreno.TrySampleSurface(posicion, out var suelo, out _, .02f))
                posicion.y = suelo.y;
            // Punto de union real de lanza y enganche. El eje queda apoyado y
            // el cabeceo absorbe desniveles pequenos sin que se estire la lanza.
            float alcance = Mathf.Sqrt(largo * largo + alto * alto);
            float angulo = Mathf.Asin(Mathf.Clamp((anclaje.y - posicion.y) / alcance, -.99f, .99f))
                           - Mathf.Atan2(alto, largo);
            angulo = Mathf.Clamp(angulo, -.25f, .25f);
            float horizontal = largo * Mathf.Cos(angulo) - alto * Mathf.Sin(angulo);
            posicion.x = anclaje.x - frente.x * horizontal;
            posicion.z = anclaje.z - frente.z * horizontal;

            if (!salto)
                giro += V.Dot(posicion - raiz.position, frente) * Mathf.Rad2Deg / (Modelo.Radio * Mathf.Max(.001f, escala.y));
            raiz.localScale = escala;
            raiz.SetPositionAndRotation(posicion, Quaternion.LookRotation(frente * Mathf.Cos(angulo) + V.up * Mathf.Sin(angulo)));
            // Ejes independientes y misma malla. Ajuste visual corto a la altura
            // del terreno para que ni el eje delantero ni el trasero floten.
            void ColocarEje(Transform ejeDeRuedas, float z)
            {
                float centro = Modelo.Radio;
                var pie = raiz.TransformPoint(new(0, 0, z));
                if (terreno && terreno.TrySampleSurface(pie, out var piso, out _, .02f))
                    centro += Mathf.Clamp(raiz.InverseTransformPoint(piso).y, -.42f, .42f);
                ejeDeRuedas.localPosition = new(0, centro, z);
                ejeDeRuedas.localRotation = Quaternion.AngleAxis(giro, V.right);
            }
            ColocarEje(ejeDelantero, Modelo.SeparacionEjes);
            ColocarEje(ejeTrasero, -Modelo.SeparacionEjes);
            ActualizarMaterial(visible);
            if (!raiz.gameObject.activeSelf) raiz.gameObject.SetActive(true);
        }

        void ActualizarMaterial(float visibilidad)
        {
            ultimaVisibilidad = visibilidad;
            propiedades.SetFloat("_Visibilidad", visibilidad);
            propiedades.SetVector("_Altura", raiz.worldToLocalMatrix.GetRow(1));
            foreach (var parte in partes) parte.SetPropertyBlock(propiedades);
        }

        internal void Liberar()
        {
            if (raiz) Destroy(raiz.gameObject);
            Destroy(fijo);
        }
    }

    // Envolvente de la silueta en pantalla. Solo existe durante el pulso y
    // conserva el grosor en pixeles sin postprocesado, stencil ni luces.
    LineRenderer linea;
    Material oro;
    readonly V[] puntos = new V[18], borde = new V[36];

    void ActualizarContorno()
    {
        float t = Time.unscaledTime - pulso;
        if (!Enfocando || !camara || !camara.isActiveAndEnabled || t > 2.15f)
        {
            if (linea) linea.enabled = false;
            return;
        }
        if (!linea)
        {
            var shader = ShaderCache.Find("Sprites/Default");
            if (!shader) return;
            oro = new Material(shader);
            linea = new GameObject("Contorno de sequito", typeof(LineRenderer)).GetComponent<LineRenderer>();
            linea.sharedMaterial = oro;
            linea.loop = true;
            linea.numCornerVertices = 3;
            linea.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            linea.receiveShadows = false;
        }
        var raiz = elegido.raiz;
        linea.gameObject.layer = raiz.gameObject.layer;
        float fondo = float.MaxValue;
        int n = 0;
        void Punto(float x, float y, float z)
        {
            V p = camara.WorldToScreenPoint(raiz.TransformPoint(new(x, y, z)));
            fondo = Mathf.Min(fondo, p.z);
            p.z = 0;
            int j = n++;
            while (j > 0 && puntos[j - 1].x > p.x) { puntos[j] = puntos[j - 1]; j--; }
            puntos[j] = p;
        }
        for (int s = -1; s <= 1; s += 2)
        {
            Punto(0, elegido.alturaContorno, 2.84f * s);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                Punto(lado * 2.47f, Mathf.Min(4.84f, elegido.alturaContorno - .8f), 2.83f * s);
                Punto(lado * 2.13f, 1.54f, 2.88f * s);
                Punto(lado * 2.56f, .11f, .66f * s);
                Punto(lado * 2.56f, .82f, 1.24f * s);
            }
        }
        if (fondo <= camara.nearClipPlane) { linea.enabled = false; return; }
        int k = 0;
        void Extender(V p, int inicio)
        {
            while (k >= inicio + 2 && V.Cross(borde[k - 1] - borde[k - 2], p - borde[k - 1]).z <= 0) k--;
            borde[k++] = p;
        }
        for (int i = 0; i < n; i++) Extender(puntos[i], 0);
        int extremo = k - 1;
        for (int i = n - 2; i >= 0; i--) Extender(puntos[i], extremo);
        linea.positionCount = k - 1;
        V centro = camara.WorldToScreenPoint(raiz.TransformPoint(new(0, 3, 0)));
        centro.z = 0;
        float px = Mathf.Max(1f, camara.pixelHeight / 840f);
        for (int i = 0; i < k - 1; i++)
        {
            V p = borde[i] + (borde[i] - centro).normalized * px;
            p.z = fondo;
            linea.SetPosition(i, camara.ScreenToWorldPoint(p));
        }
        linea.widthMultiplier = px * 2 * fondo * Mathf.Tan(camara.fieldOfView * .5f * Mathf.Deg2Rad) / camara.pixelHeight;
        float alfa = Mathf.SmoothStep(0, 1, t / .28f) * Mathf.SmoothStep(0, 1, (2.15f - t) / 1.03f);
        linea.startColor = linea.endColor = new Color(1, .79f, .39f, alfa * (AccessibilitySettings.ReduceFlashes ? .45f : .84f));
        linea.enabled = true;
    }
}
