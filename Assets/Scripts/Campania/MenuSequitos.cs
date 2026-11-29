using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MenuSequitos : MonoBehaviour
{
   [Header("Prefabs")]
   public GameObject Sequito001Herreros;
   public GameObject Sequito002Curanderos;
   public GameObject Sequito003Mercaderes;
   public GameObject Sequito004Artistas;
   public GameObject Sequito005Herboristas;
   public GameObject Sequito006Desertores;
   public GameObject Sequito007Cronistas;
   public GameObject Sequito008Refugiados;
   public GameObject Sequito009Nobles;
   public GameObject Sequito010Clerigos;
   public GameObject Sequito011Esclavos;

   [Header("Referencias UI")]
   [SerializeField] Transform placeholderContenido;
   [SerializeField] Transform contenedorInstancias;

   public List<int> lstSequitos = new List<int>();

   readonly Dictionary<int, Sequito> secuenciasActivasPorId = new Dictionary<int, Sequito>();
   Sequito contenidoActivo;

   // ------------------------------------------------------------------ Disposicion del menu
   // Los marcadores serializados del tutorial conservan su posicion relativa al menu original.
   static readonly Vector2 CentroMarco = new Vector2(56f, 9.84f);
   static readonly Vector2 MarcoOriginal = new Vector2(1200f, 808f);
   static readonly Vector2 MarcoNuevo = new Vector2(1330f, 986f);
   static readonly Vector2 CentroMarcoLista = new Vector2(-326f, -36f);
   static readonly Vector2 CentroMarcoContenido = new Vector2(326f, -36f);
   static readonly Vector2 InteriorLista = new Vector2(550f, 800f);
   const float AltoMaximoEntrada = 120f;
   const float AltoMinimoEntrada = 42f;
   static readonly Color TextoBronce = new Color(0.93f, 0.79f, 0.54f);
   bool disposicionAplicada;

   Vector2 EscalaMarco
   {
      get { return new Vector2(MarcoNuevo.x / MarcoOriginal.x, MarcoNuevo.y / MarcoOriginal.y); }
   }

   Vector2 RemapearAlMarco(Vector2 punto)
   {
      Vector2 k = EscalaMarco;
      return CentroMarco + new Vector2((punto.x - CentroMarco.x) * k.x, (punto.y - CentroMarco.y) * k.y);
   }

   // Posicion local (respecto del centro del padre) de un elemento con anclas puntuales.
   static Vector2 PosicionLocal(RectTransform rt)
   {
      RectTransform padre = rt.parent as RectTransform;
      Vector2 tam = padre != null ? padre.rect.size : Vector2.zero;
      return rt.anchoredPosition + new Vector2((rt.anchorMin.x - 0.5f) * tam.x, (rt.anchorMin.y - 0.5f) * tam.y);
   }

   static void AsignarPosicionLocal(RectTransform rt, Vector2 local)
   {
      RectTransform padre = rt.parent as RectTransform;
      Vector2 tam = padre != null ? padre.rect.size : Vector2.zero;
      rt.anchoredPosition = local - new Vector2((rt.anchorMin.x - 0.5f) * tam.x, (rt.anchorMin.y - 0.5f) * tam.y);
   }

   void ReubicarEnMarco(Transform hijo)
   {
      RectTransform rt = hijo as RectTransform;
      if (rt == null) { return; }
      AsignarPosicionLocal(rt, RemapearAlMarco(PosicionLocal(rt)));
   }

   public Vector2 CentroContenido
   {
      get { return CentroMarco + CentroMarcoContenido; }
   }

   public void AsegurarDisposicion()
   {
      if (disposicionAplicada) { return; }
      disposicionAplicada = true;

      RectTransform fondo = transform.Find("ImageFondo") as RectTransform;
      if (fondo != null)
      {
         fondo.sizeDelta = MarcoNuevo;
         Image imagen = fondo.GetComponent<Image>();
         if (imagen != null)
         {
            imagen.sprite = Resources.Load<Sprite>("MarcoMenuSequitos");
            imagen.type = Image.Type.Simple;
            imagen.preserveAspect = false;
            imagen.color = imagen.sprite != null ? Color.white : new Color(0.04f, 0.05f, 0.047f);
         }

         CrearInterior(fondo, "ZonaLista", CentroMarcoLista.x, 576f);
         CrearInterior(fondo, "ZonaContenido", CentroMarcoContenido.x, 616f);
         SequitoPanelVisual.CrearSeparador(fondo, "SeparadorCabecera", 0f, 86f, 1212f, 20f);
      }

      string[] nombresReubicados = { "marcaTuto (1)", "marcaTuto (2)" };
      for (int i = 0; i < nombresReubicados.Length; i++)
      {
         ReubicarEnMarco(transform.Find(nombresReubicados[i]));
      }

      RectTransform titulo = transform.Find("txtTITULOSequitos") as RectTransform;
      if (titulo != null)
      {
         titulo.pivot = new Vector2(0.5f, 0.5f);
         AsignarPosicionLocal(titulo, CentroMarco + new Vector2(0f, MarcoNuevo.y * 0.5f - 56f));
         titulo.sizeDelta = new Vector2(440f, 39f);
         TextMeshProUGUI texto = titulo.GetComponent<TextMeshProUGUI>();
         texto.alignment = TextAlignmentOptions.Center;
         texto.margin = Vector4.zero;
         texto.color = TextoBronce;
         texto.fontSize = 30f;
         texto.characterSpacing = 2f;
      }

      RectTransform hotkey = transform.Find("Hotkey") as RectTransform;
      if (hotkey != null)
      {
         AsignarPosicionLocal(hotkey, CentroMarco + new Vector2(-MarcoNuevo.x * 0.5f + 54f, MarcoNuevo.y * 0.5f - 56f));
         hotkey.pivot = new Vector2(0f, 0.5f);
         hotkey.localScale = Vector3.one;
         TextMeshProUGUI texto = hotkey.GetComponent<TextMeshProUGUI>();
         texto.alignment = TextAlignmentOptions.MidlineLeft;
         texto.margin = Vector4.zero;
         texto.color = new Color(0.72f, 0.67f, 0.57f);
      }

      // Con el marco agrandado la X queda en la franja de la barra superior, que se dibuja despues y se llevaba el clic.
      // La imagen decorativa de la barra (TopBarImagen, 206 px de alto a todo el ancho) deja de capturar raycasts.
      Canvas canvasRaiz = GetComponentInParent<Canvas>();
      Transform topBar = canvasRaiz != null ? canvasRaiz.transform.Find("V2-BarraSuperior/TopBarImagen") : null;
      Image imgTopBar = topBar != null ? topBar.GetComponent<Image>() : null;
      if (imgTopBar != null) { imgTopBar.raycastTarget = false; }

      RectTransform cerrar = transform.Find("Cerrar") as RectTransform;
      if (cerrar != null)
      {
         AsignarPosicionLocal(cerrar, CentroMarco + MarcoNuevo * 0.5f - new Vector2(45f, 42f));
         cerrar.sizeDelta = new Vector2(42f, 36f);
         cerrar.localScale = Vector3.one;
         SequitoPanelVisual.AplicarArteBoton(cerrar.GetComponent<Image>());
         TextMeshProUGUI texto = cerrar.GetComponentInChildren<TextMeshProUGUI>(true);
         if (texto != null)
         {
            InventarioVentana.Estirar(texto.rectTransform);
            texto.alignment = TextAlignmentOptions.Center;
            texto.margin = Vector4.zero;
            texto.fontSize = 20f;
            texto.color = TextoBronce;
            texto.raycastTarget = false;
         }
      }
      if (cerrar != null && cerrar.GetComponent<Canvas>() == null)
      {
         Canvas padreCanvas = GetComponentInParent<Canvas>();
         Canvas canvasCerrar = cerrar.gameObject.AddComponent<Canvas>();
         canvasCerrar.overrideSorting = true;
         canvasCerrar.sortingOrder = (padreCanvas != null ? padreCanvas.sortingOrder : 0) + 1;
         if (cerrar.GetComponent<GraphicRaycaster>() == null) { cerrar.gameObject.AddComponent<GraphicRaycaster>(); }
      }

      if (placeholderContenido != null)
      {
         RectTransform ph = placeholderContenido as RectTransform;
         if (ph != null)
         {
            ph.anchorMin = new Vector2(0.5f, 0.5f);
            ph.anchorMax = new Vector2(0.5f, 0.5f);
            AsignarPosicionLocal(ph, CentroContenido);
         }
      }

      if (contenedorInstancias != null)
      {
         RectTransform ci = contenedorInstancias as RectTransform;
         if (ci != null)
         {
            ci.anchorMin = new Vector2(0.5f, 0.5f);
            ci.anchorMax = new Vector2(0.5f, 0.5f);
            ci.pivot = new Vector2(0.5f, 0.5f);
            ci.sizeDelta = InteriorLista;
            AsignarPosicionLocal(ci, CentroMarco + CentroMarcoLista);

            GridLayoutGroup grid = ci.GetComponent<GridLayoutGroup>();
            if (grid != null)
            {
               grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
               grid.constraintCount = 1;
               grid.childAlignment = TextAnchor.UpperCenter;
               grid.spacing = new Vector2(0f, 8f);
            }
         }
      }

      ActualizarListaSequitos();
   }

   static void CrearInterior(RectTransform fondo, string nombre, float x, float ancho)
   {
      RectTransform interior = InventarioVentana.Rect(nombre, fondo, 0f, 0f, ancho, 824f);
      SequitoPanelVisual.Colocar(interior, x, 117f, ancho, 824f);
      Image imagen = interior.gameObject.AddComponent<Image>();
      imagen.color = new Color(0.012f, 0.018f, 0.018f, 0.44f);
      imagen.raycastTarget = false;
   }

   // Una sola columna: el alto de cada entrada se achica cuando hay muchos sequitos para que entren todos en el marco.
   public void ActualizarListaSequitos()
   {
      if (contenedorInstancias == null) { return; }
      GridLayoutGroup grid = contenedorInstancias.GetComponent<GridLayoutGroup>();
      if (grid == null) { return; }

      int cantidad = 0;
      foreach (Transform entrada in contenedorInstancias)
      {
         if (entrada.gameObject.activeSelf) { cantidad++; }
      }
      float separacion = grid.spacing.y;
      int filas = Mathf.Max(1, cantidad);
      float altoDisponible = InteriorLista.y - grid.padding.vertical - separacion * (filas - 1);
      float alto = Mathf.Clamp(altoDisponible / filas, AltoMinimoEntrada, AltoMaximoEntrada);
      grid.cellSize = new Vector2(480f, alto);
      AjustarEntradas(alto);
   }

   void AjustarEntradas(float altoCelda)
   {
      for (int i = 0; i < contenedorInstancias.childCount; i++)
      {
         Transform entrada = contenedorInstancias.GetChild(i);
         Image arte = entrada.GetComponent<Image>();
         Transform nombre = entrada.Find("Nombre");
         if (arte == null || nombre == null) { continue; }

         TMPro.TextMeshProUGUI texto = nombre.GetComponent<TMPro.TextMeshProUGUI>();
         RectTransform rt = nombre as RectTransform;
         if (texto == null || rt == null) { continue; }

         SequitoPanelVisual.AplicarArteBoton(arte);
         arte.color = contenidoActivo != null && entrada == contenidoActivo.transform
            ? new Color(1f, 0.91f, 0.70f) : new Color(0.78f, 0.77f, 0.70f);
         InventarioVentana.Estirar(rt);
         rt.offsetMin = new Vector2(24f, 4f);
         rt.offsetMax = new Vector2(-24f, -4f);
         rt.localScale = Vector3.one;
         texto.enableAutoSizing = true;
         texto.fontSizeMax = altoCelda < 60f ? 19f : 22f;
         texto.fontSizeMin = 13f;
         texto.textWrappingMode = TextWrappingModes.NoWrap;
         texto.overflowMode = TextOverflowModes.Ellipsis;
         texto.margin = Vector4.zero;
         texto.alignment = TextAlignmentOptions.Center;
         texto.color = TextoBronce;
         texto.raycastTarget = false;
      }
   }

   void Awake()
   {
      AsegurarDisposicion();
   }

   public Transform ObtenerPlaceholderContenido()
   {
      return placeholderContenido;
   }

   public Transform ObtenerContenedorInstancias()
   {
      return contenedorInstancias;
   }

   public void RegistrarInstancia(Sequito sequito)
   {
      if (sequito == null)
      {
         return;
      }

      AsegurarDisposicion();
      secuenciasActivasPorId[sequito.ID] = sequito;
      sequito.PrepararContenido(placeholderContenido);
   }

   public void DesregistrarInstancia(Sequito sequito)
   {
      if (sequito == null)
      {
         return;
      }

      if (secuenciasActivasPorId.TryGetValue(sequito.ID, out Sequito actual) && actual == sequito)
      {
         secuenciasActivasPorId.Remove(sequito.ID);
      }

      if (contenidoActivo == sequito)
      {
         contenidoActivo = null;
      }
   }

   public void MostrarContenido(Sequito sequito)
   {
      if (sequito == null)
      {
         return;
      }

      RegistrarInstancia(sequito);

      if (contenidoActivo != null && contenidoActivo != sequito)
      {
         contenidoActivo.OcultarContenido();
      }

      contenidoActivo = sequito;
      contenidoActivo.MostrarContenido();
      ActualizarListaSequitos();
   }

   public void OcultarContenidosInstancias()
   {
      foreach (Sequito sequito in secuenciasActivasPorId.Values)
      {
         if (sequito != null)
         {
            sequito.OcultarContenido();
         }
      }

      contenidoActivo = null;
      ActualizarListaSequitos();
   }

   public void MostrarContenidoSequitoTutorial(string stepId)
   {
      int idSequito = stepId switch
      {
         "Sequitos2Herreros" => 1,
         "Sequitos3Curanderos" => 2,
         "Sequitos4Mercaderes" => 3,
         _ => 0
      };

      if (idSequito == 0)
      {
         return;
      }

      Sequito sequito = ObtenerInstanciaSequito(idSequito);
      if (sequito != null)
      {
         OcultarContenidosInstancias();
         sequito.clickRepresentar();
      }
   }

   Sequito ObtenerInstanciaSequito(int idSequito)
   {
      if (secuenciasActivasPorId.TryGetValue(idSequito, out Sequito sequito) && sequito != null)
      {
         return sequito;
      }

      Transform raizBusqueda = contenedorInstancias != null ? contenedorInstancias : transform;
      Sequito[] instancias = raizBusqueda.GetComponentsInChildren<Sequito>(true);
      for (int i = 0; i < instancias.Length; i++)
      {
         Sequito instancia = instancias[i];
         if (instancia != null && instancia.ID == idSequito)
         {
            RegistrarInstancia(instancia);
            return instancia;
         }
      }

      return null;
   }

   public void LimpiarInstanciasParaCarga()
   {
      OcultarContenidosInstancias();

      List<Sequito> instancias = new List<Sequito>(secuenciasActivasPorId.Values);
      foreach (Sequito sequito in instancias)
      {
         if (sequito != null)
         {
            sequito.gameObject.SetActive(false);
            Destroy(sequito.gameObject);
         }
      }

      secuenciasActivasPorId.Clear();
      contenidoActivo = null;
      lstSequitos.Clear();
      ActualizarListaSequitos();
   }

   public SequitoCuranderos ObtenerSequitoCuranderosActivo()
   {
      if (secuenciasActivasPorId.TryGetValue(2, out Sequito sequito) && sequito != null)
      {
         return sequito.GetComponent<SequitoCuranderos>();
      }

      return null;
   }

   public bool TieneSequito(int ID)
   {
      return lstSequitos.Contains(ID);
   }

   public void AgregarSequito(int ID, bool aplicarEfectosEntrada = true)
   {
      if (TieneSequito(ID))
      {
         return;
      }

      switch (ID)
      {
         case 1:
            CrearInstanciaSequito(ID, Sequito001Herreros, "Séquito de Herreros");

            if (aplicarEfectosEntrada)
            {
               CampaignManager.Instance.CambiarCivilesActuales(10);
            }
            break;
         case 2:
            CrearInstanciaSequito(ID, Sequito002Curanderos, "Séquito de Curanderos");
            break;
         case 3:
         {
            GameObject goSequito = CrearInstanciaSequito(ID, Sequito003Mercaderes, "Séquito de Mercaderes");
            CampaignManager.Instance.scSequitoMercaderes = goSequito != null ? goSequito.GetComponent<SequitoMercaderes>() : null;
            break;
         }
         case 4:
         {
            GameObject goSequito = CrearInstanciaSequito(ID, Sequito004Artistas, "Séquito de Artistas");
            CampaignManager.Instance.scSequitoArtistas = goSequito != null ? goSequito.GetComponent<SequitoArtistas>() : null;

            if (aplicarEfectosEntrada)
            {
               CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Se ha unido el Séquito de Artistas a la caravana. +25 Civiles"));
               CampaignManager.Instance.CambiarCivilesActuales(25);
               CampaignManager.Instance.CambiarEsperanzaActual(15);
            }
            break;
         }
         case 5:
         {
            GameObject goSequito = CrearInstanciaSequito(ID, Sequito005Herboristas, "Séquito de Herboristas");
            CampaignManager.Instance.scSequitoHerboristas = goSequito != null ? goSequito.GetComponent<SequitoHerboristas>() : null;

            if (aplicarEfectosEntrada)
            {
               CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Se ha unido el Séquito de Herboristas a la caravana. +10 Civiles"));
               CampaignManager.Instance.CambiarCivilesActuales(10);
            }
            break;
         }
         case 6:
         {
            GameObject goSequito = CrearInstanciaSequito(ID, Sequito006Desertores, "Séquito de Desertores");
            CampaignManager.Instance.scSequitoDesertores = goSequito != null ? goSequito.GetComponent<SequitoDesertores>() : null;

            if (aplicarEfectosEntrada)
            {
               CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Los Desertores se han unido a la Caravana. +15 Civiles -8 Esperanza"));
               CampaignManager.Instance.CambiarCivilesActuales(15);
               CampaignManager.Instance.CambiarEsperanzaActual(-8);
            }
            break;
         }
         case 7:
         {
            GameObject goSequito = CrearInstanciaSequito(ID, Sequito007Cronistas, "Séquito de Cronistas");
            CampaignManager.Instance.scSequitoCronistas = goSequito != null ? goSequito.GetComponent<SequitoCronistas>() : null;

            if (aplicarEfectosEntrada)
            {
               CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Los Cronistas se han unido a la Caravana. +10 Civiles"));
               CampaignManager.Instance.CambiarCivilesActuales(10);
            }
            break;
         }
         case 8:
         {
            GameObject goSequito = CrearInstanciaSequito(ID, Sequito008Refugiados, "Séquito de Refugiados");
            CampaignManager.Instance.scSequitoRefugiados = goSequito != null ? goSequito.GetComponent<SequitoRefugiados>() : null;

            if (aplicarEfectosEntrada)
            {
               CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Los Refugiados se han unido a la Caravana. +35 Civiles  +30 Esperanza"));
               CampaignManager.Instance.CambiarCivilesActuales(35);
               CampaignManager.Instance.CambiarEsperanzaActual(30);
            }
            break;
         }
         case 9:
         {
            GameObject goSequito = CrearInstanciaSequito(ID, Sequito009Nobles, "Séquito de Nobles");
            CampaignManager.Instance.scSequitoNobles = goSequito != null ? goSequito.GetComponent<SequitoNobles>() : null;

            if (aplicarEfectosEntrada)
            {
               CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Los Nobles se han unido a la Caravana. +25 Civiles"));
               CampaignManager.Instance.CambiarCivilesActuales(25);
            }
            break;
         }
         case 10:
         {
            GameObject goSequito = CrearInstanciaSequito(ID, Sequito010Clerigos, "Séquito de Clérigos");
            CampaignManager.Instance.scSequitoClerigos = goSequito != null ? goSequito.GetComponent<SequitoClerigos>() : null;

            if (aplicarEfectosEntrada)
            {
               CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Los Clérigos del Sol Purificador se han unido a la Caravana. +20 Civiles +15 Esperanza"));
               CampaignManager.Instance.CambiarCivilesActuales(20);
               CampaignManager.Instance.CambiarEsperanzaActual(15);
            }
            break;
         }
         case 11:
         {
            GameObject goSequito = CrearInstanciaSequito(ID, Sequito011Esclavos, "Séquito de Esclavos");
            CampaignManager.Instance.scSequitoEsclavos = goSequito != null ? goSequito.GetComponent<SequitoEsclavos>() : null;

            if (aplicarEfectosEntrada)
            {
               CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Los Esclavos se han unido a la Caravana. +30 Civiles"));
               CampaignManager.Instance.CambiarCivilesActuales(30);
               CampaignManager.Instance.CambiarBueyesActuales(0);
            }
            break;
         }
      }
   }

   GameObject CrearInstanciaSequito(int id, GameObject prefab, string nombreTraducible)
   {
      if (prefab == null)
      {
         Debug.LogWarning($"[MenuSequitos] Falta prefab para el séquito {id}.", this);
         return null;
      }

      if (contenedorInstancias == null)
      {
         Debug.LogWarning("[MenuSequitos] Falta asignar contenedorInstancias.", this);
         return null;
      }

      GameObject goSequito = Instantiate(prefab, contenedorInstancias);
      Sequito scSequito = goSequito.GetComponent<Sequito>();
      if (scSequito != null)
      {
         scSequito.txtNombre.text = TRADU.i.Traducir(nombreTraducible);
         RegistrarInstancia(scSequito);
      }

      lstSequitos.Add(id);
      ActualizarListaSequitos();
      return goSequito;
   }

   public void RemoverSequito(int ID)
   {
      if (ID == 1)
      {
         lstSequitos.Remove(1);
         CampaignManager.Instance.CambiarCivilesActuales(-10);
      }
      if (ID == 2)
      {
         lstSequitos.Remove(2);
      }
      if (ID == 3)
      {
         lstSequitos.Remove(3);
      }

      if (ID == 4)
      {
         lstSequitos.Remove(4);
         CampaignManager.Instance.scSequitoArtistas = null;
         CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-El Séquito de Artistas ha abandonado la caravana. -25 Civiles -15 Esperanza"));
         CampaignManager.Instance.CambiarCivilesActuales(-25);
         CampaignManager.Instance.CambiarEsperanzaActual(-15);
      }
      if (ID == 5)
      {
         lstSequitos.Remove(5);
         CampaignManager.Instance.scSequitoHerboristas = null;
         CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-El Séquito de Herboristas ha abandonado la caravana. -10 Civiles"));
         CampaignManager.Instance.CambiarCivilesActuales(-10);
      }
      if (ID == 6)
      {
         lstSequitos.Remove(6);
         CampaignManager.Instance.scSequitoDesertores = null;
         CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Los Desertores han abandonado la Caravana. -15 Civiles"));
         CampaignManager.Instance.CambiarCivilesActuales(-15);
      }
      if (ID == 7)
      {
         lstSequitos.Remove(7);
         CampaignManager.Instance.scSequitoCronistas = null;
         CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Los Cronistas han abandonado la Caravana. -10 Civiles"));
         CampaignManager.Instance.CambiarCivilesActuales(-10);
      }
      if (ID == 8)
      {
         lstSequitos.Remove(8);
         CampaignManager.Instance.scSequitoRefugiados = null;
         CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Los Refugiados han abandonado la Caravana. -35 Civiles -40 Esperanza"));
         CampaignManager.Instance.CambiarCivilesActuales(-35);
         CampaignManager.Instance.CambiarEsperanzaActual(-40);
      }
      if (ID == 9)
      {
         lstSequitos.Remove(9);
         CampaignManager.Instance.scSequitoNobles = null;
         CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Los Nobles han abandonado la Caravana. -25 Civiles"));
         CampaignManager.Instance.CambiarCivilesActuales(-25);
      }
      if (ID == 10)
      {
         lstSequitos.Remove(10);
         CampaignManager.Instance.scSequitoClerigos = null;
         CampaignManager.Instance.CambiarCivilesActuales(-20);
         CampaignManager.Instance.CambiarEsperanzaActual(-20);
      }
      if (ID == 11)
      {
         lstSequitos.Remove(11);
         CampaignManager.Instance.scSequitoEsclavos = null;
         CampaignManager.Instance.CambiarCivilesActuales(-30);
         CampaignManager.Instance.CambiarBueyesActuales(0);
      }

      if (secuenciasActivasPorId.TryGetValue(ID, out Sequito sequitoActivo) && sequitoActivo != null)
      {
         secuenciasActivasPorId.Remove(ID);
         sequitoActivo.gameObject.SetActive(false);
         Destroy(sequitoActivo.gameObject);
      }
      else
      {
         secuenciasActivasPorId.Remove(ID);
      }

      ActualizarListaSequitos();
   }

   public bool SequitoAlAzarPerdido(out string nombre)
   {
      nombre = "";
      List<Sequito> sequitosValidos = new List<Sequito>();

      foreach (Sequito sc in secuenciasActivasPorId.Values)
      {
         if (sc != null && sc.intRepresentacionciviles > -1)
         {
            sequitosValidos.Add(sc);
         }
      }

      print(sequitosValidos.Count + " seqval");
      if (sequitosValidos.Count <= 0)
      {
         return false;
      }

      int idx = UnityEngine.Random.Range(0, sequitosValidos.Count);
      Sequito sequitoAEliminar = sequitosValidos[idx];
      int id = sequitoAEliminar.ID;
      nombre = sequitoAEliminar.txtNombre.text;
      RemoverSequito(id);
      return true;
   }
}
