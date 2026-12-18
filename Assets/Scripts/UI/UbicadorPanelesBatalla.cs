using System.Collections.Generic;
using UnityEngine;

// Elige donde poner los paneles de batalla (descripcion de habilidad y ficha de unidad) para que no tapen
// a los actores. Los paneles van siempre pegados a un costado; se prueban los dos lados a distintas alturas
// y gana el lugar que menos molesta. Cuanto importa no tapar a cada uno:
//   quien usa la habilidad / unidad mostrada > objetivos posibles > resto de unidades > casillas y obstaculos.
// Los controles (botonera, paso del tutorial, el otro panel) no se tapan salvo que no quede otra.
// Todo en pixeles de pantalla, con origen abajo a la izquierda.
public static class UbicadorPanelesBatalla
{
    public struct Lugar
    {
        public bool derecha;
        public float bajada; // pixeles por debajo de la altura habitual
    }

    private const float PesoControl = 40f;
    private const float PesoProtagonista = 10f;
    private const float PesoObjetivo = 6f;
    private const float PesoUnidad = 2f;
    private const float PesoObstaculo = 0.6f;
    private const float PesoCasilla = 0.4f;
    private const float PesoLog = 1.5f;

    private const float CostoLado = 4f;      // ir al lado que no corresponde
    private const float CostoBajada = 5f;   // bajar hasta el fondo
    private const float CostoMudanza = 0.3f;   // cambiar de lugar respecto del anterior
    private const int Alturas = 14;

    private static readonly List<(Rect rect, float peso)> estorbos = new List<(Rect, float)>();
    private static readonly Vector3[] esquinas = new Vector3[4];

    // habilidad != null mientras solo se mira el boton: todavia no hay objetivos calculados, se estiman por bando.
    public static void PrepararParaHabilidad(BattleManager batalla, Habilidad habilidad)
    {
        Preparar(batalla, habilidad, null);
    }

    public static void PrepararParaFicha(BattleManager batalla, Unidad mostrada, bool fijada)
    {
        Preparar(batalla, batalla.SeleccionandoObjetivo ? batalla.HabilidadActiva : null, mostrada);

        GameObject panelHabilidad = batalla.PanelDescripcionHabilidadActual;
        if (panelHabilidad != null)
            Agregar(panelHabilidad.transform as RectTransform, PesoControl);

        // Si la ficha aparece bajo el puntero, le corta el hover a la unidad y parpadea.
        if (!fijada)
        {
            Vector2 puntero = EntradaPuntero.Posicion;
            estorbos.Add((new Rect(puntero - Vector2.one * 12f, Vector2.one * 24f), PesoControl));
        }
    }

    public static Lugar Elegir(Vector2 tamano, float margenLateral, float margenSuperior, float margenInferior,
        bool ladoDerechoHabitual, Lugar? anterior)
    {
        float recorrido = Mathf.Max(0f, Screen.height - margenSuperior - margenInferior - tamano.y);
        Lugar mejor = new Lugar { derecha = ladoDerechoHabitual };
        float menorCosto = float.MaxValue;

        for (int lado = 0; lado < 2; lado++)
        {
            bool derecha = lado == 0 ? ladoDerechoHabitual : !ladoDerechoHabitual;
            for (int i = 0; i <= Alturas; i++)
            {
                float bajada = recorrido * i / Alturas;
                var rect = new Rect(derecha ? Screen.width - margenLateral - tamano.x : margenLateral,
                    Screen.height - margenSuperior - bajada - tamano.y, tamano.x, tamano.y);

                // Priorizar la esquina del bando. Mantener la salida si el puntero,
                // la otra ficha o un protagonista requieren espacio.
                float costo = (i == 0 ? 0f : 2f) + (derecha != ladoDerechoHabitual ? CostoLado : 0f) + CostoBajada * i / Alturas;
                if (anterior.HasValue && (anterior.Value.derecha != derecha
                    || Mathf.Abs(anterior.Value.bajada - bajada) > recorrido * 0.5f / Alturas + 1f))
                    costo += CostoMudanza;
                foreach (var (estorbo, peso) in estorbos)
                    costo += peso * Mathf.Sqrt(FraccionTapada(estorbo, rect));

                if (costo < menorCosto - 0.001f)
                {
                    menorCosto = costo;
                    mejor = new Lugar { derecha = derecha, bajada = bajada };
                }
                if (recorrido <= 0f)
                    break;
            }
        }
        return mejor;
    }

    public static bool TryRectPantalla(RectTransform rect, out Rect pantalla)
    {
        pantalla = default;
        if (rect == null || !rect.gameObject.activeInHierarchy)
            return false;
        pantalla = Proyectar(rect);
        return pantalla.width >= 1f && pantalla.height >= 1f;
    }

    // ------------------------------------------------------------------ que hay en pantalla

    private static void Preparar(BattleManager batalla, Habilidad habilidad, Unidad mostrada)
    {
        estorbos.Clear();
        Unidad activa = batalla.unidadActiva;
        bool hayObjetivos = habilidad != null && batalla.SeleccionandoObjetivo && batalla.HabilidadActiva == habilidad;

        if (batalla.lUnidadesTotal != null)
        {
            foreach (Unidad unidad in batalla.lUnidadesTotal)
            {
                // A los enemigos escondidos no se los esquiva: delataria donde estan.
                if (unidad == null || unidad.uImage == null || !unidad.gameObject.activeInHierarchy
                    || unidad.EstaOcultoVisualmenteParaJugador())
                    continue;

                float peso = PesoUnidad;
                if (unidad == activa || unidad == mostrada)
                    peso = PesoProtagonista;
                else if (hayObjetivos ? batalla.lUnidadesPosiblesHabilidadActiva.Contains(unidad)
                    : habilidad != null && EsRival(activa, unidad) == habilidad.esHostil)
                    peso = PesoObjetivo;
                estorbos.Add((RectUnidad(unidad), peso));
            }
        }

        AgregarCasillas(batalla, hayObjetivos);

        Agregar(batalla.UICanvasTurnoJugador != null ? batalla.UICanvasTurnoJugador.transform as RectTransform : null, PesoControl);
        Agregar(batalla.scUIContadorAP != null ? batalla.scUIContadorAP.transform as RectTransform : null, PesoControl);
        Agregar(batalla.scTutorialCombate != null ? batalla.scTutorialCombate.PanelPasoVisible : null, PesoControl);
        Agregar(batalla.AnclaLogCombate, PesoLog);
    }

    private static void AgregarCasillas(BattleManager batalla, bool hayObjetivos)
    {
        Camera camara = Camera.main;
        if (camara == null || batalla.lCasillasTotal == null)
            return;

        foreach (Casilla casilla in batalla.lCasillasTotal)
        {
            if (casilla == null || !casilla.TryGetComponent(out MeshRenderer malla))
                continue;

            Obstaculo obstaculo = casilla.Presente != null ? casilla.Presente.GetComponent<Obstaculo>() : null;
            // Hijos 0 y 1: resaltado de casilla elegible (azul / rojo).
            bool elegible = hayObjetivos && casilla.transform.childCount > 1
                && (casilla.transform.GetChild(0).gameObject.activeSelf || casilla.transform.GetChild(1).gameObject.activeSelf);
            if ((!elegible && obstaculo == null) || !TryProyectar(camara, malla.bounds, out Rect rect))
                continue;

            if (elegible)
                estorbos.Add((rect, PesoCasilla));
            if (obstaculo != null)
            {
                bool esObjetivo = hayObjetivos && batalla.lObstaculosPosiblesHabilidadActiva.Contains(obstaculo);
                rect.height += rect.width; // el obstaculo se levanta sobre su casilla
                estorbos.Add((rect, esObjetivo ? PesoObjetivo * 0.5f : PesoObstaculo));
            }
        }
    }

    private static bool EsRival(Unidad activa, Unidad otra)
    {
        return activa != null && activa.CasillaPosicion != null && otra.CasillaPosicion != null
            && activa.CasillaPosicion.lado != otra.CasillaPosicion.lado;
    }

    // Cuerpo visible: la imagen trae aire a los costados, asi que se recorta; arriba se suman la barra de vida y los estados.
    private static Rect RectUnidad(Unidad unidad)
    {
        Rect imagen = Proyectar(unidad.uImage.rectTransform);
        float aire = imagen.width * 0.18f;
        Rect cuerpo = Rect.MinMaxRect(imagen.xMin + aire, imagen.yMin, imagen.xMax - aire, imagen.yMax);

        UnidadCanvas visual = unidad.ObtenerUnidadCanvas();
        if (visual != null && visual.barraVida != null)
        {
            Rect barra = Proyectar(visual.barraVida);
            if (barra.Overlaps(imagen) || Mathf.Abs(barra.yMin - imagen.yMax) < imagen.height * 0.5f)
                cuerpo = Rect.MinMaxRect(Mathf.Min(cuerpo.xMin, barra.xMin), cuerpo.yMin,
                    Mathf.Max(cuerpo.xMax, barra.xMax), Mathf.Max(cuerpo.yMax, barra.yMax + barra.height * 2f));
        }
        return cuerpo;
    }

    private static void Agregar(RectTransform rect, float peso)
    {
        if (TryRectPantalla(rect, out Rect pantalla))
            estorbos.Add((pantalla, peso));
    }

    private static Rect Proyectar(RectTransform rect)
    {
        Canvas canvas = rect.GetComponentInParent<Canvas>(true);
        Camera camara = null;
        if (canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            camara = canvas.rootCanvas.worldCamera != null ? canvas.rootCanvas.worldCamera : Camera.main;

        rect.GetWorldCorners(esquinas);
        Vector2 min = Vector2.positiveInfinity;
        Vector2 max = Vector2.negativeInfinity;
        foreach (Vector3 esquina in esquinas)
        {
            Vector2 punto = RectTransformUtility.WorldToScreenPoint(camara, esquina);
            min = Vector2.Min(min, punto);
            max = Vector2.Max(max, punto);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private static bool TryProyectar(Camera camara, Bounds bounds, out Rect rect)
    {
        rect = default;
        Vector2 min = Vector2.positiveInfinity;
        Vector2 max = Vector2.negativeInfinity;
        for (int i = 0; i < 8; i++)
        {
            Vector3 signo = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
            Vector3 punto = camara.WorldToScreenPoint(bounds.center + Vector3.Scale(bounds.extents, signo));
            if (punto.z <= 0f)
                return false;
            min = Vector2.Min(min, punto);
            max = Vector2.Max(max, punto);
        }
        rect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        return rect.width >= 1f && rect.height >= 1f;
    }

    private static float FraccionTapada(Rect estorbo, Rect panel)
    {
        float ancho = Mathf.Min(estorbo.xMax, panel.xMax) - Mathf.Max(estorbo.xMin, panel.xMin);
        float alto = Mathf.Min(estorbo.yMax, panel.yMax) - Mathf.Max(estorbo.yMin, panel.yMin);
        if (ancho <= 0f || alto <= 0f)
            return 0f;
        return ancho * alto / Mathf.Max(1f, estorbo.width * estorbo.height);
    }
}
