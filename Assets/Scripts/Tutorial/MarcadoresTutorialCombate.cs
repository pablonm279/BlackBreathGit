using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class MarcadoresTutorialCombate
{
    internal enum Borde { Arriba, Abajo, Izquierda, Derecha }

    private static readonly Borde[] GrillaIzquierda = { Borde.Arriba, Borde.Abajo, Borde.Izquierda, Borde.Derecha };
    private static readonly Borde[] GrillaDerecha = { Borde.Arriba, Borde.Abajo, Borde.Derecha, Borde.Izquierda };
    private static readonly Borde[] OrdenTurno = { Borde.Derecha, Borde.Izquierda, Borde.Abajo, Borde.Arriba };
    private static readonly float[] Alineaciones = { .5f, .28f, .72f, .1f, .9f };
    private static readonly Color Oro = new Color32(191, 151, 79, 255);

    private readonly RectTransform padre;
    private readonly Canvas canvas;
    private readonly Etiqueta aliada;
    private readonly Etiqueta enemiga;
    private readonly Etiqueta orden;
    private readonly Etiqueta objetivo;
    private Image brilloOrden;
    private Sprite spriteBrilloOrden;

    private void OcultarBrilloOrden()
    {
        if (brilloOrden != null)
            brilloOrden.gameObject.SetActive(false);
    }

    internal RectTransform BarraValentia { get; }

    internal MarcadoresTutorialCombate(RectTransform padre)
    {
        this.padre = padre;
        canvas = padre.GetComponentInParent<Canvas>().rootCanvas;
        BarraValentia = canvas.GetComponentInChildren<UIValourGlobalBar>(true)?.transform as RectTransform;

        var fuente = TipografiaInterfaz.Datos;
        var cuero = new Color32(44, 34, 25, 242);
        var crema = new Color32(235, 207, 139, 255);
        aliada = CrearEtiqueta("Marca de grilla aliada", cuero, crema, fuente);
        enemiga = CrearEtiqueta("Marca de grilla enemiga", cuero, crema, fuente);
        objetivo = CrearEtiqueta("Marca del objetivo", cuero, crema, fuente);
        orden = CrearEtiqueta("Marca del orden de turno", new Color32(226, 189, 106, 255),
            new Color32(47, 33, 18, 255), fuente);
    }

    internal void Ocultar()
    {
        aliada.Raiz.gameObject.SetActive(false);
        enemiga.Raiz.gameObject.SetActive(false);
        orden.Raiz.gameObject.SetActive(false);
        objetivo.Raiz.gameObject.SetActive(false);
        OcultarBrilloOrden();
    }

    internal void Liberar()
    {
        if (brilloOrden != null)
            Object.Destroy(brilloOrden.gameObject);
        if (spriteBrilloOrden != null)
        {
            Object.Destroy(spriteBrilloOrden.texture);
            Object.Destroy(spriteBrilloOrden);
        }
    }

    internal void MostrarGrillas(Rect? grillaAliada, Rect? grillaEnemiga, List<Rect> ocupados)
    {
        orden.Raiz.gameObject.SetActive(false);
        objetivo.Raiz.gameObject.SetActive(false);
        OcultarBrilloOrden();
        if (grillaAliada is Rect limiteAliado) ocupados.Add(limiteAliado);
        if (grillaEnemiga is Rect limiteEnemigo) ocupados.Add(limiteEnemigo);

        Mostrar(aliada, BitacoraTextos.T("Grilla aliada", "Ally grid", "Grade aliada", "友方战区"),
            grillaAliada, GrillaIzquierda, ocupados);
        Mostrar(enemiga, BitacoraTextos.T("Grilla enemiga", "Enemy grid", "Grade inimiga", "敌方战区"),
            grillaEnemiga, GrillaDerecha, ocupados);
    }

    internal void MostrarOrden(Rect? objetivo, List<Rect> ocupados)
    {
        aliada.Raiz.gameObject.SetActive(false);
        enemiga.Raiz.gameObject.SetActive(false);
        this.objetivo.Raiz.gameObject.SetActive(false);
        Mostrar(orden, BitacoraTextos.T("Orden de turno", "Turn order", "Ordem do turno", "行动顺序"),
            objetivo, OrdenTurno, ocupados);
    }

    internal void MostrarObjetivo(string texto, Rect? zona, List<Rect> ocupados)
    {
        aliada.Raiz.gameObject.SetActive(false);
        enemiga.Raiz.gameObject.SetActive(false);
        orden.Raiz.gameObject.SetActive(false);
        OcultarBrilloOrden();
        Mostrar(objetivo, texto, zona, OrdenTurno, ocupados);
    }

    internal void MostrarBrilloOrden(RectTransform barra, Rect? zona)
    {
        if (barra == null || !(barra.parent is RectTransform contenedor) || !zona.HasValue)
        {
            OcultarBrilloOrden();
            return;
        }

        if (brilloOrden == null)
        {
            var rect = NuevoRect(contenedor, "Brillo tutorial - orden de turno");
            rect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            brilloOrden = rect.gameObject.AddComponent<Image>();
            if (spriteBrilloOrden == null)
                spriteBrilloOrden = HUDPizarraBatalla.CrearSpriteResplandorRectangular(out _, segmentado: true);
            brilloOrden.sprite = spriteBrilloOrden;
            brilloOrden.type = Image.Type.Sliced;
            brilloOrden.raycastTarget = false;
            rect.SetSiblingIndex(barra.GetSiblingIndex());
        }
        else if (brilloOrden.transform.parent != contenedor)
        {
            brilloOrden.transform.SetParent(contenedor, false);
            brilloOrden.transform.SetSiblingIndex(barra.GetSiblingIndex());
        }

        var lienzo = contenedor.GetComponentInParent<Canvas>()?.rootCanvas;
        if (lienzo == null)
        {
            OcultarBrilloOrden();
            return;
        }

        Camera camara = lienzo.renderMode == RenderMode.ScreenSpaceOverlay ? null : lienzo.worldCamera;
        float borde = 7f * lienzo.scaleFactor;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(contenedor, zona.Value.min - Vector2.one * borde, camara, out var min) ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(contenedor, zona.Value.max + Vector2.one * borde, camara, out var max))
        {
            OcultarBrilloOrden();
            return;
        }

        brilloOrden.rectTransform.sizeDelta = max - min;
        brilloOrden.rectTransform.localPosition = (max + min) * .5f;
        float alpha = .68f + .13f * Mathf.Sin(Time.unscaledTime * 3f);
        brilloOrden.color = new Color(1f, .82f, .26f, alpha);
        brilloOrden.gameObject.SetActive(true);
    }

    private void Mostrar(Etiqueta etiqueta, string texto, Rect? objetivo, Borde[] bordes, List<Rect> ocupados)
    {
        if (!objetivo.HasValue)
        {
            etiqueta.Raiz.gameObject.SetActive(false);
            return;
        }

        etiqueta.Medir(texto);
        Rect pantalla = canvas.pixelRect;
        float escala = Mathf.Max(.01f, canvas.scaleFactor);
        if (!BuscarUbicacion(objetivo.Value, etiqueta.Tamano * escala, pantalla, escala, bordes, ocupados,
                out Rect destino, out Borde borde))
        {
            etiqueta.Raiz.gameObject.SetActive(false);
            return;
        }

        Camera camara = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(padre, destino.min, camara, out Vector2 minimo) ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(padre, destino.max, camara, out Vector2 maximo))
        {
            etiqueta.Raiz.gameObject.SetActive(false);
            return;
        }

        etiqueta.Raiz.sizeDelta = maximo - minimo;
        etiqueta.Raiz.localPosition = (maximo + minimo) * .5f;
        etiqueta.ColocarPunta(borde);
        etiqueta.Raiz.gameObject.SetActive(true);
        ocupados.Add(destino);
    }

    internal static bool BuscarUbicacion(Rect objetivo, Vector2 tamano, Rect pantalla, float escala,
        IReadOnlyList<Borde> bordes, IReadOnlyList<Rect> ocupados, out Rect destino, out Borde lado)
    {
        destino = default;
        lado = default;
        float margen = 10f * escala;
        float distancia = 13f * escala;
        float holgura = 8f * escala; // Incluye la punta del globo y separa el texto del HUD.
        if (!pantalla.Overlaps(objetivo) || pantalla.width < tamano.x + 2f * margen ||
            pantalla.height < tamano.y + 2f * margen)
            return false;

        Rect visible = Rect.MinMaxRect(Mathf.Max(pantalla.xMin, objetivo.xMin), Mathf.Max(pantalla.yMin, objetivo.yMin),
            Mathf.Min(pantalla.xMax, objetivo.xMax), Mathf.Min(pantalla.yMax, objetivo.yMax));

        foreach (Borde borde in bordes)
        {
            foreach (float alineacion in Alineaciones)
            {
                float x = Mathf.Clamp(Mathf.Lerp(visible.xMin, visible.xMax, alineacion) - tamano.x * .5f,
                    pantalla.xMin + margen, pantalla.xMax - margen - tamano.x);
                float y = Mathf.Clamp(Mathf.Lerp(visible.yMin, visible.yMax, alineacion) - tamano.y * .5f,
                    pantalla.yMin + margen, pantalla.yMax - margen - tamano.y);

                switch (borde)
                {
                    case Borde.Arriba: y = visible.yMax + distancia; break;
                    case Borde.Abajo: y = visible.yMin - distancia - tamano.y; break;
                    case Borde.Izquierda: x = visible.xMin - distancia - tamano.x; break;
                    case Borde.Derecha: x = visible.xMax + distancia; break;
                }

                var candidato = new Rect(x, y, tamano.x, tamano.y);
                if (candidato.xMin < pantalla.xMin + margen || candidato.xMax > pantalla.xMax - margen ||
                    candidato.yMin < pantalla.yMin + margen || candidato.yMax > pantalla.yMax - margen)
                    continue;

                var area = Rect.MinMaxRect(x - holgura, y - holgura, candidato.xMax + holgura, candidato.yMax + holgura);
                bool libre = true;
                foreach (Rect tapado in ocupados)
                {
                    if (!area.Overlaps(tapado))
                        continue;

                    libre = false;
                    break;
                }

                if (libre)
                {
                    destino = candidato;
                    lado = borde;
                    return true;
                }
            }
        }
        return false;
    }

    private Etiqueta CrearEtiqueta(string nombre, Color fondo, Color tinta, TMP_FontAsset fuente)
    {
        var raiz = NuevoRect(padre, nombre);
        raiz.gameObject.SetActive(false);
        var punta = Imagen(raiz, "Punta", Oro);
        punta.sizeDelta = new Vector2(10f, 10f);
        punta.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Estirar(Imagen(raiz, "Borde", Oro), 0f);
        Estirar(Imagen(raiz, "Fondo", fondo), 1f);

        var rotulo = NuevoRect(raiz, "Rótulo").gameObject.AddComponent<TextMeshProUGUI>();
        Estirar(rotulo.rectTransform, 4f);
        rotulo.font = fuente;
        rotulo.fontSize = 21f;
        rotulo.enableAutoSizing = false;
        rotulo.textWrappingMode = TextWrappingModes.NoWrap;
        rotulo.alignment = TextAlignmentOptions.Center;
        rotulo.color = tinta;
        rotulo.raycastTarget = false;
        return new Etiqueta(raiz, punta, rotulo);
    }

    private sealed class Etiqueta
    {
        internal readonly RectTransform Raiz;
        private readonly RectTransform punta;
        private readonly TextMeshProUGUI rotulo;
        internal Vector2 Tamano { get; private set; }

        internal Etiqueta(RectTransform raiz, RectTransform punta, TextMeshProUGUI rotulo)
        {
            Raiz = raiz;
            this.punta = punta;
            this.rotulo = rotulo;
        }

        internal void Medir(string texto)
        {
            if (rotulo.text == texto)
                return;

            Raiz.gameObject.SetActive(true);
            rotulo.text = texto;
            float ancho = rotulo.GetPreferredValues(texto).x;
            Tamano = new Vector2(Mathf.Max(96f, ancho + 26f), 36f);
        }

        internal void ColocarPunta(Borde borde)
        {
            var ancla = borde switch
            {
                Borde.Arriba => new Vector2(.5f, 0f),
                Borde.Abajo => new Vector2(.5f, 1f),
                Borde.Izquierda => new Vector2(1f, .5f),
                _ => new Vector2(0f, .5f)
            };
            punta.anchorMin = punta.anchorMax = ancla;
            punta.anchoredPosition = Vector2.zero;
        }
    }

    private static RectTransform Imagen(RectTransform padre, string nombre, Color color)
    {
        var imagen = NuevoRect(padre, nombre).gameObject.AddComponent<Image>();
        imagen.color = color;
        imagen.raycastTarget = false;
        return imagen.rectTransform;
    }

    private static RectTransform NuevoRect(RectTransform padre, string nombre)
    {
        var objeto = new GameObject(nombre, typeof(RectTransform)) { layer = padre.gameObject.layer };
        var rect = (RectTransform)objeto.transform;
        rect.SetParent(padre, false);
        return rect;
    }

    private static void Estirar(RectTransform rect, float margen)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.one * margen;
        rect.offsetMax = Vector2.one * -margen;
    }
}
