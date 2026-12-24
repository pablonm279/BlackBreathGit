using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

public class SequitoMercaderes : MonoBehaviour
{
    private const int RarezaMinTienda = 0; // Comun
    private const int RarezaMaxTienda = 3; // Epico: el botin y las tiendas no entregan Legendarios ni Artefactos
    private const int RarezaMinRecompensa = 1; // Infrecuente
    private const int CorrimientoPorFase = 10;
    private static readonly HashSet<string> NombresItemsIniciales = new HashSet<string>
    {
        "mandoble",
        "coraza",
        "arcolargo",
        "armaduradecuero",
        "baculopurificador",
        "espadacorta",
        "armaduradecueroreforzado",
        "estoque",
        "gambeson",
        "guanteletecanalizador"
    };

    [Header("Fuente de Items")]
    [SerializeField] ItemDatabase itemDatabase;
    [SerializeField] bool usarItemDatabase = true;

    [SerializeField] List<Arma> ArmasAVender = new List<Arma>();
    [SerializeField] List<Armadura> ArmadurasAVender = new List<Armadura>();
    [SerializeField] List<Accesorio> AccesoriosAVender = new List<Accesorio>();
    [SerializeField] List<Consumible> ConsumiblesAVender = new List<Consumible>();



    [SerializeField] TextMeshProUGUI txtTierTiendas;
    [SerializeField] TextMeshProUGUI txtCostoMejoraTiendas;
    [SerializeField] GameObject btnMejorarTiendas;

    public GameObject prefabBtnItemVendido;
    public Sprite Pin;
    public List<Item> ItemsVendidos = new List<Item>();
    bool restauradoDesdeSave;

    public int intItemsaVender = 5;

    private Item itemPineado;
    private string itemPineadoId = string.Empty;


    public Transform listaItemsVenta;

    void Start()
    {
        AsegurarReferenciaDatabase();
        SanitizarItemsVendidos();
        if (!restauradoDesdeSave && (ItemsVendidos == null || ItemsVendidos.Count == 0))
        {
            GenerarItemsVendidos(false);
        }
        else
        {
            MostrarInventarioVenta();
        }

    }

    public void MarcarRestauradoDesdeSave()
    {
        restauradoDesdeSave = true;
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (itemDatabase == null)
        {
            itemDatabase = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemDatabase>("Assets/Data/ItemDatabase.asset");
        }
    }
#endif

    void AsegurarReferenciaDatabase()
    {
        if (!usarItemDatabase || itemDatabase != null)
        {
            return;
        }

#if UNITY_EDITOR
        itemDatabase = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemDatabase>("Assets/Data/ItemDatabase.asset");
#endif

        if (itemDatabase == null)
        {
            Debug.LogWarning("[Items] SequitoMercaderes no tiene ItemDatabase asignada. Se usaran listas legacy.");
        }
    }

    public ItemDatabase GetItemDatabase()
    {
        AsegurarReferenciaDatabase();
        return itemDatabase;
    }

    // ------------------------------------------------------------------ Interfaz nueva, compra y venta

    private MercaderesVentana ventanaUI;

    // El panel "Contenido" es el abuelo de la lista vieja de items (listaItemsVenta/TiendaCont/Contenido).
    private bool AsegurarVentana()
    {
        if (ventanaUI != null) { return true; }
        if (listaItemsVenta == null || listaItemsVenta.parent == null || listaItemsVenta.parent.parent == null) { return false; }

        RectTransform contenedor = listaItemsVenta.parent.parent as RectTransform;
        ventanaUI = MercaderesVentana.Asegurar(this, contenedor);
        return ventanaUI != null;
    }

    private int NivelTiendas()
    {
        return Mathf.Clamp(CampaignManager.Instance != null ? CampaignManager.Instance.sequitoMercaderesTier : 0, 0, 3);
    }

    // Los mercaderes pagan la mitad del valor del item, +10% por cada nivel de tiendas (50% / 60% / 70% / 80%).
    public float PorcentajeVenta()
    {
        return 0.5f + 0.1f * NivelTiendas();
    }

    public int PrecioVenta(Item item)
    {
        if (item == null || item.iPrecio <= 0) { return 0; }
        return Mathf.Max(1, Mathf.RoundToInt(item.iPrecio * PorcentajeVenta()));
    }

    public int CostoMejoraTiendas() => CostoMejoraTiendas(NivelTiendas());

    internal static int CostoMejoraTiendas(int nivel) => 30 + nivel * 12;

    public bool IntentarComprar(Item item)
    {
        CampaignManager cm = CampaignManager.Instance;
        if (item == null || cm == null || ItemsVendidos == null || !ItemsVendidos.Contains(item)) { return false; }

        int costo = cm.ObtenerCostoCompraConPresagios(item.iPrecio);
        if (cm.GetOroActuales() < costo) { return false; }
        Equipo equipo = cm.scMenuPersonajes != null ? cm.scMenuPersonajes.scEquipo : null;
        if (equipo == null || equipo.listInventario == null || !equipo.HayEspacioInventario()
            || equipo.listInventario.Contains(item.gameObject)) { return false; }

        DespinearItem(item);
        cm.scMenuPersonajes.scEquipo.listInventario.Add(item.gameObject);
        ItemsVendidos.Remove(item);
        cm.CambiarOroActual(-costo);
        RuntimeAnalytics.TrackResourceSink("gold", costo, "merchant_item", RuntimeAnalytics.ItemToken(item));
        RuntimeAnalytics.TrackDesign("merchant", "buy", RuntimeAnalytics.ItemToken(item));
        RuntimeAnalytics.TrackItemAcquired(item, "merchant");
        MostrarInventarioVenta();
        cm.scMenuPersonajes.scEquipo.RefrescarInventarioSiAbierto();
        return true;
    }

    // Vende un item del inventario (no equipado). El oro entra de inmediato y el item sale del juego.
    public bool IntentarVender(Item item)
    {
        CampaignManager cm = CampaignManager.Instance;
        if (item == null || cm == null) { return false; }

        Equipo equipo = cm.scMenuPersonajes != null ? cm.scMenuPersonajes.scEquipo : null;
        if (equipo == null || !equipo.listInventario.Contains(item.gameObject)) { return false; }

        int precio = PrecioVenta(item);
        if (precio <= 0) { return false; }

        string nombre = !string.IsNullOrWhiteSpace(item.sNombreItem) ? item.sNombreItem.Trim() : "item";
        string token = RuntimeAnalytics.ItemToken(item);
        equipo.listInventario.Remove(item.gameObject);
        cm.CambiarOroActual(precio);
        RuntimeAnalytics.TrackResourceSource("gold", precio, "merchant_sale", token);
        RuntimeAnalytics.TrackDesign("merchant", "sell", token);
        string nombreVisible = TRADU.i.Traducir(nombre);
        int idioma = CatalogoModificadoresArma.IdiomaActual();
        cm.EscribirLog(idioma == 1
            ? TextosEquipoZh.Z("-You sold " + nombreVisible + " to the Merchants for " + precio + " gold.", "-你以 " + precio + " 金币将" + nombreVisible + "卖给了商人。")
            : idioma == 2
                ? "-Você vendeu " + nombreVisible + " aos Mercadores por " + precio + " de ouro."
                : "-Vendiste " + nombreVisible + " a los Mercaderes por " + precio + " de oro.");
        Destroy(item.gameObject);
        equipo.RefrescarInventarioSiAbierto();
        MostrarInventarioVenta();
        return true;
    }

    public void Actualizar()
    {
        if (ventanaUI != null || AsegurarVentana()) { ventanaUI.Refrescar(); }

    }

    public void MejorarTiendas()
    {
        var cm = CampaignManager.Instance;
        if (!cm) return;
        if (!LibroUI.TutorialClasico)
        {
            cm.AlternarMejoraSequito(CampaignManager.MejoraMercaderes);
            Actualizar();
            return;
        }
        int costo = CostoMejoraTiendas();
        if (CampaignManager.Instance.GetMaterialesActuales() >= costo && CampaignManager.Instance.sequitoMercaderesTier < 3)
        {
            CampaignManager.Instance.CambiarMaterialesActuales(-costo);
            CampaignManager.Instance.sequitoMercaderesTier++;
            Actualizar();
        }
    }

    public void GenerarItemsVendidos(bool escribirLog = true)
    {
        intItemsaVender = 6 + (3 * CampaignManager.Instance.sequitoMercaderesTier);
        Item itemPineadoActual = itemPineado;
        string itemPineadoIdActual = itemPineadoId;
        bool hayItemPineado = itemPineadoActual != null && itemPineadoActual.gameObject != null;

        if (hayItemPineado)
        {
            ItemsVendidos.Remove(itemPineadoActual);
        }
        // Destruir todas las instancias previas de ItemsVendidos
        foreach (Item item in ItemsVendidos)
        {
            if (item != null)
            {
                Destroy(item.gameObject); // Destruir el GameObject asociado al item
            }
        }

        // Limpiar la lista de ItemsVendidos antes de agregar nuevos elementos
        ItemsVendidos.Clear();

        // Arma pools desde DB (activos y no excluidos de tiendas), con fallback a listas legacy.
        List<Arma> armasDisponibles;
        List<Armadura> armadurasDisponibles;
        List<Accesorio> accesoriosDisponibles;
        List<Consumible> consumiblesDisponibles;

        bool loadedFromDatabase = TryBuildPoolsFromDatabase(
            out armasDisponibles,
            out armadurasDisponibles,
            out accesoriosDisponibles,
            out consumiblesDisponibles);

        if (!loadedFromDatabase)
        {
            armasDisponibles = new List<Arma>(ArmasAVender);
            armadurasDisponibles = new List<Armadura>(ArmadurasAVender);
            accesoriosDisponibles = new List<Accesorio>(AccesoriosAVender);
            consumiblesDisponibles = new List<Consumible>(ConsumiblesAVender);
            RemoverItemsInicialesDeClase(armasDisponibles);
            RemoverItemsInicialesDeClase(armadurasDisponibles);
            RemoverItemsInicialesDeClase(accesoriosDisponibles);
            RemoverItemsInicialesDeClase(consumiblesDisponibles);
        }

        // Determinar cuántos items agregar de cada lista
        if (hayItemPineado)
        {
            EliminarItemPineadoDePools(armasDisponibles, itemPineadoActual, itemPineadoIdActual);
            EliminarItemPineadoDePools(armadurasDisponibles, itemPineadoActual, itemPineadoIdActual);
            EliminarItemPineadoDePools(accesoriosDisponibles, itemPineadoActual, itemPineadoIdActual);
            EliminarItemPineadoDePools(consumiblesDisponibles, itemPineadoActual, itemPineadoIdActual);
        }

        int cantidadObjetivo = intItemsaVender - (hayItemPineado ? 1 : 0);
        int cantidadPorLista = cantidadObjetivo / 4;
        int restante = cantidadObjetivo % 4; // Resto en caso de que no sea divisible exactamente

        // Crear una instancia de Random para seleccionar aleatoriamente
        System.Random random = new System.Random();

        // Agregar elementos al azar de cada lista (armas, armaduras, accesorios, consumibles)
        AgregarItemsAlAzar(armasDisponibles, cantidadPorLista, random);
        AgregarItemsAlAzar(armadurasDisponibles, cantidadPorLista, random);
        AgregarItemsAlAzar(accesoriosDisponibles, cantidadPorLista, random);
        AgregarItemsAlAzar(consumiblesDisponibles, cantidadPorLista, random);

        // Manejar el resto
        for (int i = 0; i < restante; i++)
        {
            int listaAleatoria = random.Next(4); // Ahora son 4 listas
            if (listaAleatoria == 0 && armasDisponibles.Count > 0)
            {
                AgregarItemsAlAzar(armasDisponibles, 1, random);
            }
            else if (listaAleatoria == 1 && armadurasDisponibles.Count > 0)
            {
                AgregarItemsAlAzar(armadurasDisponibles, 1, random);
            }
            else if (listaAleatoria == 2 && accesoriosDisponibles.Count > 0)
            {
                AgregarItemsAlAzar(accesoriosDisponibles, 1, random);
            }
            else if (listaAleatoria == 3 && consumiblesDisponibles.Count > 0)
            {
                AgregarItemsAlAzar(consumiblesDisponibles, 1, random);
            }
        }

        if (escribirLog)
        {
            CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-El Séquito de Mercaderes ha actualizado su oferta."));
        }
        CompletarSlotsRestantesConPools(
            armasDisponibles,
            armadurasDisponibles,
            accesoriosDisponibles,
            consumiblesDisponibles,
            random, cantidadObjetivo);
        ReemplazarArmasPorProcedurales(random, hayItemPineado ? itemPineadoActual : null);
        AplicarModificadoresProceduralesAArmaduras(random);
        if (hayItemPineado)
        {
            ItemsVendidos.Add(itemPineadoActual);
        }
        MostrarInventarioVenta();
    }

    // ------------------------------------------------------------------ Items especiales
    // Mercaderes y Herreria nunca venden los items con los que arrancan las clases (estoque, gambeson...) ni sus versiones
    // "peladas": toda arma, armadura o accesorio a la venta lleva al menos un modificador (la Mejora +N sola no cuenta).

    private static bool TieneModificadorReal(ArmaProceduralData data)
    {
        if (data == null || data.positivos == null) { return false; }
        for (int i = 0; i < data.positivos.Count; i++)
        {
            ModificadorArmaDefinicion def = CatalogoModificadoresArma.Obtener(data.positivos[i].id);
            if (def != null && !def.esMejora) { return true; }
        }
        return false;
    }

    public static bool EsItemEspecial(Item item)
    {
        Arma arma = item as Arma;
        if (arma != null) { return TieneModificadorReal(arma.procedural) || (arma.modificadoresEquipo != null && arma.modificadoresEquipo.Count > 0); }
        Armadura armadura = item as Armadura;
        if (armadura != null) { return TieneModificadorReal(armadura.procedural) || (armadura.modificadoresEquipo != null && armadura.modificadoresEquipo.Count > 0); }
        Accesorio accesorio = item as Accesorio;
        if (accesorio != null) { return TieneModificadorReal(accesorio.procedural); }
        return true; // consumibles y demas
    }

    private const int IntentosItemEspecial = 40;

    // Arma procedural del grupo con al menos un modificador (se vuelve a tirar hasta conseguirla).
    private Arma GenerarArmaEspecial(ItemDatabase db, System.Random rng, IList<Item> yaOfrecidos)
    {
        if (db == null) { return null; }
        for (int i = 0; i < IntentosItemEspecial; i++)
        {
            Arma generada = GeneradorArmasProcedurales.GenerarParaGrupo(db, rng, yaOfrecidos);
            if (generada == null) { return null; }
            if (EsItemEspecial(generada)) { return generada; }
            Destroy(generada.gameObject);
        }
        return null;
    }

    // Armadura o accesorio del pool (por rareza) con al menos un modificador. Quita del pool el elegido.
    private T GenerarEspecialDePool<T>(List<T> pool, ItemDatabase db, System.Random rng) where T : Item
    {
        if (pool == null || db == null) { return null; }
        for (int i = 0; i < IntentosItemEspecial; i++)
        {
            T elegido = SeleccionarItemPorRareza(FiltrarItemsValidos(pool), rng);
            if (elegido == null) { return null; }

            T copia = Instantiate(elegido);
            if (copia is Armadura armadura) { GeneradorArmadurasProcedurales.TryAplicarAArmaduraObtenida(armadura, db, rng, true); }
            else if (copia is Accesorio accesorio) { GeneradorAccesoriosProcedurales.TryAplicarAAccesorioObtenido(accesorio, db, rng); }

            if (EsItemEspecial(copia))
            {
                pool.Remove(elegido);
                return copia;
            }

            Destroy(copia.gameObject);
        }

        return null;
    }

    // Armaduras procedurales: las armaduras que la tienda ya ofrece reciben modificadores segun SU rareza
    // (Poco comun 1, Raro 2, Epico 4 puntos). No cambia que armaduras salen, su rareza, precio ni sprite.
    // Poner en false para volver a las armaduras sin modificadores.
    private const bool UsarModificadoresDeArmaduras = true;

    private void AplicarModificadoresProceduralesAArmaduras(System.Random rng)
    {
        if (!UsarModificadoresDeArmaduras)
        {
            return;
        }

        ItemDatabase db = GetItemDatabase();
        if (db == null)
        {
            return;
        }

        for (int i = 0; i < ItemsVendidos.Count; i++)
        {
            if (ItemsVendidos[i] is Armadura armadura)
            {
                GeneradorArmadurasProcedurales.TryAplicarAArmaduraObtenida(armadura, db, rng, true);
            }
            else if (ItemsVendidos[i] is Accesorio accesorio)
            {
                GeneradorAccesoriosProcedurales.TryAplicarAAccesorioObtenido(accesorio, db, rng);
            }
        }

        // Las armaduras y accesorios que quedaron sin modificadores se cambian por otros que si los tengan.
        List<Arma> armasPool; List<Armadura> armadurasPool; List<Accesorio> accesoriosPool; List<Consumible> consumiblesPool;
        TryBuildPoolsFromDatabase(out armasPool, out armadurasPool, out accesoriosPool, out consumiblesPool);
        for (int i = ItemsVendidos.Count - 1; i >= 0; i--)
        {
            Item actual = ItemsVendidos[i];
            if (actual == null || EsItemEspecial(actual)) { continue; }

            Item reemplazo = null;
            if (actual is Armadura) { reemplazo = GenerarEspecialDePool(armadurasPool, db, rng); }
            else if (actual is Accesorio) { reemplazo = GenerarEspecialDePool(accesoriosPool, db, rng); }

            Destroy(actual.gameObject);
            if (reemplazo != null) { ItemsVendidos[i] = reemplazo; }
            else { ItemsVendidos.RemoveAt(i); }
        }
    }

    // Armas procedurales: cada slot de arma de la tienda se genera con modificadores (rareza segun la fase de campaña).
    // Poner en false para volver al comportamiento anterior (armas hechas a mano desde la ItemDatabase).
    private const bool UsarArmasProcedurales = true;

    private void ReemplazarArmasPorProcedurales(System.Random rng, Item reservado)
    {
        if (!UsarArmasProcedurales)
        {
            return;
        }

        ItemDatabase db = GetItemDatabase();
        if (db == null)
        {
            return;
        }

        // No contar las armas a reemplazar: solo las definitivas y la reservada.
        var ofrecidos = new List<Item>();
        if (reservado is Arma) ofrecidos.Add(reservado);
        for (int i = 0; i < ItemsVendidos.Count; i++)
        {
            if (!(ItemsVendidos[i] is Arma))
            {
                continue;
            }

            Arma generada = GenerarArmaEspecial(db, rng, ofrecidos);
            Destroy(ItemsVendidos[i].gameObject);
            if (generada == null)
            {
                ItemsVendidos.RemoveAt(i);
                i--;
                continue;
            }

            ItemsVendidos[i] = generada;
            ofrecidos.Add(generada);
        }
    }

    // Método auxiliar para agregar items al azar
    private void AgregarItemsAlAzar<T>(List<T> itemsDisponibles, int cantidad, System.Random random) where T : Item
    {
        for (int i = 0; i < cantidad; i++)
        {
            if (itemsDisponibles.Count > 0)
            {
                // Filtrar solo los items que pueden ser usados por algún personaje
                List<T> itemsValidos = new List<T>();
                foreach (T item in itemsDisponibles)
                {
                    if (TienePersonajedeLaClasedelItem(item))
                    {
                        itemsValidos.Add(item);
                    }
                }

                if (itemsValidos.Count == 0)
                    break;

                T itemElegido = SeleccionarItemPorRareza(itemsValidos, random);
                if (itemElegido == null)
                {
                    break;
                }

                ItemsVendidos.Add(Instantiate(itemElegido));
                itemsDisponibles.Remove(itemElegido);
            }
        }
    }

    private void CompletarSlotsRestantesConPools(
        List<Arma> armasDisponibles,
        List<Armadura> armadurasDisponibles,
        List<Accesorio> accesoriosDisponibles,
        List<Consumible> consumiblesDisponibles,
        System.Random random, int cantidadObjetivo)
    {
        if (random == null)
        {
            random = new System.Random();
        }

        while (ItemsVendidos.Count < cantidadObjetivo)
        {
            List<Item> candidatos = new List<Item>();
            candidatos.AddRange(FiltrarItemsValidos(armasDisponibles));
            candidatos.AddRange(FiltrarItemsValidos(armadurasDisponibles));
            candidatos.AddRange(FiltrarItemsValidos(accesoriosDisponibles));
            candidatos.AddRange(FiltrarItemsValidos(consumiblesDisponibles));

            if (candidatos.Count == 0)
            {
                break;
            }

            Item elegido = SeleccionarItemPorRareza(candidatos, random);
            if (elegido == null)
            {
                break;
            }

            ItemsVendidos.Add(Instantiate(elegido));

            if (elegido is Arma arma)
            {
                armasDisponibles.Remove(arma);
            }
            else if (elegido is Armadura armadura)
            {
                armadurasDisponibles.Remove(armadura);
            }
            else if (elegido is Accesorio accesorio)
            {
                accesoriosDisponibles.Remove(accesorio);
            }
            else if (elegido is Consumible consumible)
            {
                consumiblesDisponibles.Remove(consumible);
            }
        }
    }

    private List<T> FiltrarItemsValidos<T>(List<T> source) where T : Item
    {
        List<T> result = new List<T>();
        if (source == null)
        {
            return result;
        }

        for (int i = 0; i < source.Count; i++)
        {
            T item = source[i];
            if (item != null && TienePersonajedeLaClasedelItem(item))
            {
                result.Add(item);
            }
        }

        return result;
    }

    private T SeleccionarItemPorRareza<T>(List<T> candidatos, System.Random random) where T : Item
    {
        if (candidatos == null || candidatos.Count == 0 || random == null)
        {
            return null;
        }

        List<T> elegibles = new List<T>();
        for (int i = 0; i < candidatos.Count; i++)
        {
            T item = candidatos[i];
            if (item == null)
            {
                continue;
            }

            if (EsItemValidoParaOfertaMercaderes(item))
            {
                elegibles.Add(item);
            }
        }

        if (elegibles.Count == 0)
        {
            return null; // 0% mitico/artefacto en tienda
        }

        int rarezaObjetivo = TirarRarezaObjetivoMercaderes(random);

        for (int rareza = rarezaObjetivo; rareza >= RarezaMinTienda; rareza--)
        {
            T item = ElegirAleatorioPorRareza(elegibles, rareza, random);
            if (item != null)
            {
                return item;
            }
        }

        for (int rareza = rarezaObjetivo + 1; rareza <= RarezaMaxTienda; rareza++)
        {
            T item = ElegirAleatorioPorRareza(elegibles, rareza, random);
            if (item != null)
            {
                return item;
            }
        }

        return elegibles[random.Next(elegibles.Count)];
    }

    private bool EsItemValidoParaOfertaMercaderes(Item item)
    {
        if (item == null || item.iRareza > RarezaMaxTienda)
        {
            return false;
        }

        if (!EsItemPermitidoParaFaseActual(item))
        {
            return false;
        }

        if (item is Arma || item is Armadura)
        {
            return item.iRareza >= RarezaMinRecompensa;
        }

        return item.iRareza >= RarezaMinTienda;
    }

    private T ElegirAleatorioPorRareza<T>(List<T> candidatos, int rareza, System.Random random) where T : Item
    {
        List<T> pool = new List<T>();
        for (int i = 0; i < candidatos.Count; i++)
        {
            T item = candidatos[i];
            if (item != null && item.iRareza == rareza)
            {
                pool.Add(item);
            }
        }

        if (pool.Count == 0)
        {
            return null;
        }

        return pool[random.Next(pool.Count)];
    }

    private int TirarRarezaObjetivoMercaderes(System.Random random)
    {
        int fase = ObtenerFaseActualMapa();
        int corrimiento = Mathf.Clamp(fase - 1, 0, 2) * CorrimientoPorFase; // fase 2: +10, fase 3: +20
        int tiradaBase = random.Next(1, 101);
        int tiradaAjustada = Mathf.Clamp(tiradaBase + corrimiento, 1, 100);

        if (tiradaAjustada <= 35) return 0; // Comun 35%
        if (tiradaAjustada <= 65) return 1; // Infrecuente 30%
        if (tiradaAjustada <= 85) return 2; // Raro 20%
        if (tiradaAjustada <= 95) return 3; // Epico 10%
        return 4; // Legendario 5%
    }

    private int ObtenerFaseActualMapa()
    {
        if (CampaignManager.Instance == null || CampaignManager.Instance.scAtributosZona == null)
        {
            return 1;
        }

        return Mathf.Max(1, CampaignManager.Instance.scAtributosZona.FASE);
    }

    private bool EsItemPermitidoParaFaseActual(Item item)
    {
        if (item == null || ObtenerFaseActualMapa() != 1)
        {
            return item != null;
        }

        // La primera fase no entrega picos de poder que pertenecen al progreso avanzado.
        return item.iRareza < 4 && item.nivelMejora < 3;
    }

    bool TienePersonajedeLaClasedelItem(Item item)
    {
        if (item == null)
        {
            return false;
        }

        // Si no tiene clases configuradas o incluye -1, cualquier clase puede usarlo.
        if (item.UsaTodasLasClases())
        {
            return true;
        }

        // Evita ofrecer items que ninguna clase actual del grupo pueda equipar/usar.
        if (CampaignManager.Instance == null || CampaignManager.Instance.scMenuPersonajes == null || CampaignManager.Instance.scMenuPersonajes.listaPersonajes == null)
        {
            return false;
        }

        foreach (Personaje personaje in CampaignManager.Instance.scMenuPersonajes.listaPersonajes)
        {
            if (personaje == null)
            {
                continue;
            }

            if (item.PuedeUsarClase(personaje.IDClase))
            {
                return true;
            }
        }

        return false;

    }

    public void MostrarInventarioVenta()
    {
        SanitizarItemsVendidos();

        if (AsegurarVentana())
        {
            ventanaUI.Refrescar();
            return;
        }

        foreach (Transform transform in listaItemsVenta)//Esto remueve los botones anteriores antes de recalcular que botones corresponden
        {
            Destroy(transform.gameObject);
        }


        foreach (Item goItem in ItemsVendidos)
        {

            GameObject btnItem = Instantiate(prefabBtnItemVendido, listaItemsVenta);
            btnItemEnVenta scBtnItem = btnItem.GetComponent<btnItemEnVenta>();

            scBtnItem.ConfigurarSequito(this);
            scBtnItem.imageMuestraItem.sprite = goItem.GetComponent<Item>().IconoVisible;
            scBtnItem.itemRepresentado = goItem.GetComponent<Item>();
            scBtnItem.ConfigurarPin(Pin, EsItemPineado(goItem.GetComponent<Item>()));



        }



    }

    public bool IntentarPinearItem(Item item)
    {
        if (item == null)
        {
            return false;
        }

        if (EsItemPineado(item))
        {
            DespinearItem(item);
            MostrarInventarioVenta();
            return false;
        }

        itemPineado = item;
        itemPineadoId = ObtenerIdItem(item);
        MostrarInventarioVenta();
        return true;
    }

    public void DespinearItem(Item item)
    {
        if (item == null)
        {
            return;
        }

        if (!EsItemPineado(item))
        {
            return;
        }

        itemPineado = null;
        itemPineadoId = string.Empty;
    }

    internal bool EsInstanciaPineada(Item item)
    {
        return item != null && item == itemPineado;
    }

    internal void RestaurarItemPineado(Item item)
    {
        itemPineado = item;
        itemPineadoId = ObtenerIdItem(item);
    }

    public bool EsItemPineado(Item item)
    {
        if (item == null || itemPineado == null)
        {
            return false;
        }

        if (item == itemPineado)
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(itemPineadoId))
        {
            string currentId = ObtenerIdItem(item);
            if (!string.IsNullOrWhiteSpace(currentId) && currentId == itemPineadoId)
            {
                return true;
            }
        }

        return ItemsSonEquivalentes(item, itemPineado);
    }

    private string ObtenerIdItem(Item item)
    {
        if (item == null)
        {
            return string.Empty;
        }

        ItemDatabase database = GetItemDatabase();
        string id = ItemSaveCatalog.ResolveItemId(item, database);
        return id ?? string.Empty;
    }

    private void EliminarItemPineadoDePools<T>(List<T> pool, Item itemPineadoActual, string itemPineadoIdActual) where T : Item
    {
        if (pool == null || itemPineadoActual == null)
        {
            return;
        }

        for (int i = pool.Count - 1; i >= 0; i--)
        {
            T candidato = pool[i];
            if (candidato == null)
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(itemPineadoIdActual))
            {
                string candidatoId = ObtenerIdItem(candidato);
                if (!string.IsNullOrWhiteSpace(candidatoId) && candidatoId == itemPineadoIdActual)
                {
                    pool.RemoveAt(i);
                    continue;
                }
            }

            if (ItemsSonEquivalentes(candidato, itemPineadoActual))
            {
                pool.RemoveAt(i);
            }
        }
    }

    private bool ItemsSonEquivalentes(Item a, Item b)
    {
        if (a == null || b == null)
        {
            return false;
        }

        return a.GetType() == b.GetType()
            && a.sNombreItem == b.sNombreItem
            && a.iPrecio == b.iPrecio
            && a.iRareza == b.iRareza
            && a.nivelMejora == b.nivelMejora
            && a.IDEfectoEspecial == b.IDEfectoEspecial;
    }

    private bool EsItemInicialDeClase(Item item)
    {
        if (item == null)
        {
            return false;
        }

        // Las armas procedurales (incluso las Comunes sin modificadores) nunca son el item inicial de clase.
        if (item is Arma armaProcedural && armaProcedural.procedural != null)
        {
            return false;
        }

        if (CampaignManager.Instance != null && CampaignManager.Instance.scContprefab != null)
        {
            ContenedorPrefabsCamp contenedor = CampaignManager.Instance.scContprefab;
            if (item == contenedor.armaMandoble
                || item == contenedor.Coraza
                || item == contenedor.armaArcoLargo
                || item == contenedor.ArmaduraCuero
                || item == contenedor.armaBaculoPurificador
                || item == contenedor.armaEspadaCorta
                || item == contenedor.ArmaduraCueroReforzado
                || item == contenedor.armaEstoque
                || item == contenedor.ArmaduraGambeson)
            {
                return true;
            }
        }

        if (item.nivelMejora > 0)
        {
            return false;
        }

        string nombreNormalizado = NormalizarNombreItem(item.sNombreItem);
        return NombresItemsIniciales.Contains(nombreNormalizado);
    }

    private void RemoverItemsInicialesDeClase<T>(List<T> items) where T : Item
    {
        if (items == null)
        {
            return;
        }

        items.RemoveAll(item => EsItemInicialDeClase(item));
    }

    private void SanitizarItemsVendidos()
    {
        if (ItemsVendidos == null)
        {
            return;
        }

        for (int i = ItemsVendidos.Count - 1; i >= 0; i--)
        {
            Item item = ItemsVendidos[i];
            if (!EsItemInicialDeClase(item) && EsItemEspecial(item))
            {
                continue;
            }

            if (itemPineado == item)
            {
                itemPineado = null;
                itemPineadoId = string.Empty;
            }

            ItemsVendidos.RemoveAt(i);
            if (item != null)
            {
                Destroy(item.gameObject);
            }
        }
    }

    private string NormalizarNombreItem(string nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre))
        {
            return string.Empty;
        }

        string normalized = nombre.Trim().Normalize(NormalizationForm.FormD);
        StringBuilder builder = new StringBuilder(normalized.Length);

        for (int i = 0; i < normalized.Length; i++)
        {
            char current = normalized[i];
            UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(current);
            if (category == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(current))
            {
                builder.Append(char.ToLowerInvariant(current));
            }
        }

        return builder.ToString();
    }

    bool TryBuildPoolsFromDatabase(
        out List<Arma> armas,
        out List<Armadura> armaduras,
        out List<Accesorio> accesorios,
        out List<Consumible> consumibles)
    {
        armas = new List<Arma>();
        armaduras = new List<Armadura>();
        accesorios = new List<Accesorio>();
        consumibles = new List<Consumible>();

        if (!usarItemDatabase || itemDatabase == null || itemDatabase.items == null)
        {
            return false;
        }

        HashSet<Item> uniqueItems = new HashSet<Item>();
        for (int i = 0; i < itemDatabase.items.Count; i++)
        {
            ItemDatabaseEntry entry = itemDatabase.items[i];
            if (!EsEntradaValidaParaTiendas(entry))
            {
                continue;
            }

            Item prefab = entry.prefab;
            if (prefab == null || EsItemInicialDeClase(prefab) || !uniqueItems.Add(prefab))
            {
                continue;
            }

            if (prefab is Arma arma)
            {
                armas.Add(arma);
            }
            else if (prefab is Armadura armadura)
            {
                armaduras.Add(armadura);
            }
            else if (prefab is Accesorio accesorio)
            {
                accesorios.Add(accesorio);
            }
            else if (prefab is Consumible consumible)
            {
                consumibles.Add(consumible);
            }
        }

        return armas.Count + armaduras.Count + accesorios.Count + consumibles.Count > 0;
    }

    List<Item> BuildItemsListFromDatabase()
    {
        List<Item> result = new List<Item>();
        if (!usarItemDatabase || itemDatabase == null || itemDatabase.items == null)
        {
            return result;
        }

        HashSet<Item> uniqueItems = new HashSet<Item>();
        for (int i = 0; i < itemDatabase.items.Count; i++)
        {
            ItemDatabaseEntry entry = itemDatabase.items[i];
            if (!EsEntradaValidaParaTiendas(entry))
            {
                continue;
            }

            if (EsItemValidoParaRecompensa(entry.prefab) && uniqueItems.Add(entry.prefab))
            {
                result.Add(entry.prefab);
            }
        }

        return result;
    }

    bool EsItemValidoParaRecompensa(Item item)
    {
        if (item == null || EsItemInicialDeClase(item) || item.iRareza > RarezaMaxTienda)
        {
            return false;
        }

        if (!EsItemPermitidoParaFaseActual(item))
        {
            return false;
        }

        if (item is Arma || item is Armadura)
        {
            return item.iRareza >= RarezaMinRecompensa;
        }

        return true;
    }

    bool EsEntradaValidaParaTiendas(ItemDatabaseEntry entry)
    {
        return entry != null
            && entry.prefab != null
            && entry.activo
            && !entry.excluirDeTiendas;
    }

    // Oferta de la Herreria: armas, armaduras y accesorios procedurales utilizables por el grupo (mismas reglas de rareza y fase que la tienda).
    public List<Item> GenerarOfertaHerreria(int cantArmas, int cantArmaduras, int cantAccesorios)
    {
        List<Item> oferta = new List<Item>();
        AsegurarReferenciaDatabase();

        List<Arma> armasDisponibles;
        List<Armadura> armadurasDisponibles;
        List<Accesorio> accesoriosDisponibles;
        List<Consumible> consumiblesDisponibles;
        if (!TryBuildPoolsFromDatabase(out armasDisponibles, out armadurasDisponibles, out accesoriosDisponibles, out consumiblesDisponibles))
        {
            armadurasDisponibles = new List<Armadura>(ArmadurasAVender);
            accesoriosDisponibles = new List<Accesorio>(AccesoriosAVender);
            RemoverItemsInicialesDeClase(armadurasDisponibles);
            RemoverItemsInicialesDeClase(accesoriosDisponibles);
        }

        System.Random random = new System.Random();
        ItemDatabase database = GetItemDatabase();

        // Todo lo que vende la herreria lleva al menos un modificador (nunca los items iniciales de las clases).
        for (int i = 0; i < cantArmaduras; i++)
        {
            Armadura copia = GenerarEspecialDePool(armadurasDisponibles, database, random);
            if (copia == null) { break; }
            oferta.Add(copia);
        }

        for (int i = 0; i < cantAccesorios; i++)
        {
            Accesorio copia = GenerarEspecialDePool(accesoriosDisponibles, database, random);
            if (copia == null) { break; }
            oferta.Add(copia);
        }

        for (int i = 0; i < cantArmas; i++)
        {
            Arma generada = GenerarArmaEspecial(database, random, oferta);
            if (generada == null) { break; }
            oferta.Add(generada);
        }

        // Armas primero, luego armaduras y accesorios.
        oferta.Sort((a, b) => OrdenTipoHerreria(a).CompareTo(OrdenTipoHerreria(b)));
        return oferta;
    }

    private static int OrdenTipoHerreria(Item item)
    {
        return item is Arma ? 0 : item is Armadura ? 1 : 2;
    }

    public Item ObtenerItemAlAzar()
    {
        // Usa DB cuando existe: activos y no excluidos de tiendas.
        List<Item> todosLosItems = BuildItemsListFromDatabase();

        // Fallback legacy
        if (todosLosItems.Count == 0)
        {
            todosLosItems.AddRange(ArmasAVender);
            todosLosItems.AddRange(ArmadurasAVender);
            todosLosItems.AddRange(AccesoriosAVender);
            todosLosItems.AddRange(ConsumiblesAVender);
            todosLosItems.RemoveAll(item => !EsItemValidoParaRecompensa(item));
        }

        todosLosItems.RemoveAll(item => !TienePersonajedeLaClasedelItem(item));

        if (todosLosItems.Count == 0)
            return null;

        System.Random random = new System.Random();
        int index = random.Next(todosLosItems.Count);
        Item itemSeleccionado = todosLosItems[index];
        if (itemSeleccionado == null)
        {
            return null;
        }

        if (UsarArmasProcedurales && itemSeleccionado is Arma)
        {
            Arma procedural = GeneradorArmasProcedurales.GenerarParaGrupo(GetItemDatabase(), random, RarezaMinRecompensa);
            if (procedural != null)
            {
                return procedural;
            }
        }

        Item recompensa = Instantiate(itemSeleccionado);
        ItemDatabase database = GetItemDatabase();
        if (database != null)
        {
            ItemSaveCatalog.ResolveItemId(recompensa, database);

            if (UsarModificadoresDeArmaduras && recompensa is Armadura armaduraRecompensa)
            {
                GeneradorArmadurasProcedurales.TryAplicarAArmaduraObtenida(armaduraRecompensa, database, random);
            }
            else if (UsarModificadoresDeArmaduras && recompensa is Accesorio accesorioRecompensa)
            {
                GeneradorAccesoriosProcedurales.TryAplicarAAccesorioObtenido(accesorioRecompensa, database, random);
            }
        }

        return recompensa;
    }
   
}



