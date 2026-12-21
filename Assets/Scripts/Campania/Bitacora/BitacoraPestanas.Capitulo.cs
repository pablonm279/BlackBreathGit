using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class BitacoraPestanas
{
    private sealed class DiaViaje
    {
        public int numero;
        public int inicio;
        public int fin;
        public int entradas;
    }

    private static readonly Regex AdornoEncabezadoManual = new Regex(@"(?m)^(\s*<b>)?-{2,}[ \t]*(?=\S)");
    private readonly List<DiaViaje> dias = new List<DiaViaje>();
    private readonly List<BestiarioRegistroSaveData> enemigos = new List<BestiarioRegistroSaveData>();
    private int diaSeleccionado;
    private int temaSeleccionado = 1;
    private string enemigoSeleccionado;
    private ObituarioRegistroSaveData caidoSeleccionado;
    private HandbookManager manualCampania, manualCombate;

    private void RefrescarViaje()
    {
        string[] etiquetas = { BitacoraTextos.FiltroTodo, BitacoraTextos.FiltroCamino,
            BitacoraTextos.FiltroBatallas, BitacoraTextos.FiltroEventos };
        for (int i = 0; i < etiquetas.Length; i++)
        {
            bool activo = (int)log.FiltroActual == i;
            textosFiltro[i].font = TipografiaInterfaz.Rotulo;
            textosFiltro[i].text = etiquetas[i];
            textosFiltro[i].color = activo ? Bordo : Tinta;
            rayasFiltro[i].gameObject.SetActive(activo);
        }

        dias.Clear();
        DiaViaje actual = null;
        int cantidad = log.CantidadEntradasViaje;
        for (int i = 0; i < cantidad; i++)
        {
            bool cabecera = log.TryObtenerNumeroDiaViaje(i, out int dia);
            if (!cabecera && actual != null)
            {
                if (log.EsEntradaNarrativaViaje(i)) actual.entradas++;
                continue;
            }
            // Conserva prólogo/filas antiguas aunque haya un encabezado repetido del mismo día.
            if (cabecera && actual?.numero == dia) continue;
            if (actual != null)
                actual.fin = i;
            actual = new DiaViaje { numero = cabecera ? dia : 1, inicio = cabecera ? i + 1 : i,
                entradas = !cabecera && log.EsEntradaNarrativaViaje(i) ? 1 : 0 };
            dias.Add(actual);
        }

        if (actual == null)
        {
            Parrafo(lista, BitacoraTextos.T("No hay entradas para este filtro.", "No entries match this filter.",
                "Não há registros para este filtro.", "此筛选条件下没有记录。"), 26, FontStyles.Italic);
            return;
        }

        actual.fin = cantidad;
        dias.Reverse();
        for (int i = 0; i < dias.Count; i++)
        {
            int indice = i;
            CrearFila(Dia(dias[i].numero) + "  ·  " + dias[i].entradas, () => SeleccionarDia(indice));
        }
        SeleccionarDia(Mathf.Max(0, dias.FindIndex(dia => dia.numero == diaSeleccionado)));
    }

    // ---- Pestaña "Batalla" (en combate reemplaza a Viaje): registro de la batalla actual, agrupado por ronda.
    private readonly List<int> rondasBatalla = new List<int>();
    private int rondaSeleccionada = -1;
    private int ultimaRondaVista = -1;

    private void RefrescarBatalla()
    {
        subtitulo.text = BitacoraTextos.T("Registro del combate", "Combat log", "Registro do combate", "战斗记录");
        rondasBatalla.Clear();
        int cantidad = log.CantidadEntradasBatalla;
        for (int i = 0; i < cantidad; i++)
        {
            if (log.TryObtenerEntradaBatalla(i, out int ronda, out _) && !rondasBatalla.Contains(ronda))
                rondasBatalla.Add(ronda);
        }

        if (rondasBatalla.Count == 0)
        {
            Parrafo(lista, BitacoraTextos.RegistroBatallaVacio, 26, FontStyles.Italic);
            return;
        }

        rondasBatalla.Sort();
        rondasBatalla.Reverse(); // la ronda en curso arriba
        int rondaActual = rondasBatalla[0];
        // Si empezó una ronda nueva mientras se miraba la última, se sigue a la nueva.
        if (rondaSeleccionada < 0 || rondaSeleccionada == ultimaRondaVista)
            rondaSeleccionada = rondaActual;
        ultimaRondaVista = rondaActual;

        for (int i = 0; i < rondasBatalla.Count; i++)
        {
            int indice = i;
            CrearFila(BitacoraTextos.Ronda + " " + rondasBatalla[i], () => SeleccionarRonda(indice));
        }
        SeleccionarRonda(Mathf.Max(0, rondasBatalla.IndexOf(rondaSeleccionada)));
    }

    private void SeleccionarRonda(int indice)
    {
        int ronda = rondasBatalla[indice];
        rondaSeleccionada = ronda;
        AbrirDetalle(indice, BitacoraTextos.Ronda + " " + ronda);
        int cantidad = log.CantidadEntradasBatalla;
        for (int i = 0; i < cantidad; i++)
        {
            if (!log.TryObtenerEntradaBatalla(i, out int r, out string texto) || r != ronda)
                continue;
            var entrada = Parrafo(detalle, texto, 23);
            entrada.spriteAsset = log.SpriteAssetCombate;
            entrada.overrideColorTags = true;
            Separador(detalle, 4);
        }
    }

    private void SeleccionarDia(int indice)
    {
        DiaViaje dia = dias[indice];
        diaSeleccionado = dia.numero;
        AbrirDetalle(indice, Dia(dia.numero));
        for (int i = dia.inicio; i < dia.fin; i++)
        {
            if (log.TryObtenerNumeroDiaViaje(i, out _)) continue;
            string texto = log.ObtenerTextoViaje(i, out bool recursos, out bool batalla, out string hora);
            if (recursos)
            {
                Parrafo(detalle, BitacoraTextos.T("Recursos al inicio", "Starting resources", "Recursos iniciais", "当日初始资源"),
                    19, FontStyles.Bold, Bordo);
                var saldo = Parrafo(detalle, texto.Replace(" | ", "    ·    "), 22, FontStyles.Normal, Tinta);
                saldo.spriteAsset = log.SpriteAssetRecursos;
            }
            else
            {
                RectTransform renglon = string.IsNullOrEmpty(hora) ? detalle : Rect("Hora y suceso", detalle);
                if (renglon != detalle)
                {
                    var columnas = renglon.gameObject.AddComponent<HorizontalLayoutGroup>();
                    columnas.spacing = 10;
                    columnas.childAlignment = TextAnchor.UpperLeft;
                    columnas.childControlWidth = columnas.childControlHeight = true;
                    columnas.childForceExpandWidth = columnas.childForceExpandHeight = false;
                    var reloj = Parrafo(renglon, hora, 19, FontStyles.Normal, Tenue);
                    reloj.font = TipografiaInterfaz.Datos;
                    reloj.enableWordWrapping = false;
                    var medida = reloj.gameObject.AddComponent<LayoutElement>();
                    medida.minWidth = medida.preferredWidth = Mathf.Max(59, reloj.preferredWidth + 5);
                }
                var entrada = Parrafo(renglon, texto, 24, batalla ? FontStyles.Bold : FontStyles.Normal, Tinta);
                if (renglon != detalle)
                {
                    var ancho = entrada.gameObject.AddComponent<LayoutElement>();
                    ancho.minWidth = ancho.preferredWidth = 0;
                    ancho.flexibleWidth = 1;
                }
                entrada.spriteAsset = log.SpriteAssetRecursos;
                entrada.overrideColorTags = true;
            }
            Separador(detalle, 4);
        }
    }

    private void NavegarDias()
    {
        int indice = dias.FindIndex(dia => dia.numero == diaSeleccionado);
        if (indice < 0 || EntradaTextoUI.BloquearAtajos)
            return;
        int siguiente = indice;
        if ((Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.PageUp) || EntradaMando.PaginaAnteriorDown()) && indice + 1 < dias.Count)
            siguiente++;
        else if ((Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.PageDown) || EntradaMando.PaginaSiguienteDown()) && indice > 0)
            siguiente--;

        if (siguiente != indice)
        {
            PasarPagina();
            SeleccionarDia(siguiente);
        }
    }

    private void RefrescarBestiario()
    {
        subtitulo.text = BitacoraTextos.T("Enemigos descubiertos", "Discovered enemies", "Inimigos descobertos", "已发现的敌人");
        enemigos.Clear();
        BestiarioCatalogo catalogo = BestiarioCatalogo.Cargar();
        foreach (BestiarioRegistroSaveData registro in BitacoraArchivo.Bestiario.Values)
        {
            if (registro.encuentros > 0 || registro.muertes > 0)
                enemigos.Add(registro);
        }
        if (BestiarioReglas.DebugTodosAl100 && catalogo != null)
            AplicarDebugTodosAl100(catalogo);
        enemigos.Sort((a, b) =>
        {
            var fichaA = catalogo?.Buscar(a.id);
            var fichaB = catalogo?.Buscar(b.id);
            int orden = OrdenCategoria(fichaA).CompareTo(OrdenCategoria(fichaB));
            return orden != 0 ? orden : string.Compare(NombreEnemigo(a, fichaA), NombreEnemigo(b, fichaB), StringComparison.CurrentCulture);
        });

        if (enemigos.Count == 0)
        {
            Parrafo(lista, BitacoraTextos.BestiarioVacio, 26, FontStyles.Italic);
            return;
        }

        string ultimaCategoria = null;
        for (int i = 0; i < enemigos.Count; i++)
        {
            int indice = i;
            var ficha = catalogo?.Buscar(enemigos[i].id);
            string categoria = ficha?.categoria ?? BestiarioCategorias.Otros;
            if (categoria != ultimaCategoria)
            {
                Parrafo(lista, BestiarioCategorias.Nombre(categoria), 25, FontStyles.Bold | FontStyles.SmallCaps, Bordo);
                ultimaCategoria = categoria;
            }
            CrearFila(NombreEnemigo(enemigos[i], ficha), () => SeleccionarEnemigo(indice));
        }
        SeleccionarEnemigo(Mathf.Max(0, enemigos.FindIndex(registro => registro.id == enemigoSeleccionado)));
    }

    // DEBUG: reemplaza/agrega en la lista (copias, sin tocar el guardado) a todo el catalogo con conocimiento maximo.
    private void AplicarDebugTodosAl100(BestiarioCatalogo catalogo)
    {
        int muertesMax = BestiarioReglas.UmbralesMuertes[BestiarioReglas.NivelMaximo];
        foreach (BestiarioCatalogo.Entrada ficha in catalogo.entradas)
        {
            if (ficha == null)
                continue;
            int existente = enemigos.FindIndex(r => r.id == ficha.id);
            BestiarioRegistroSaveData real = existente >= 0 ? enemigos[existente] : null;
            var copia = new BestiarioRegistroSaveData
            {
                id = ficha.id,
                nombre = ficha.nombre,
                encuentros = Mathf.Max(1, real != null ? real.encuentros : 0),
                muertes = Mathf.Max(muertesMax, real != null ? real.muertes : 0),
                primerDia = real != null ? real.primerDia : 1
            };
            if (existente >= 0)
                enemigos[existente] = copia;
            else
                enemigos.Add(copia);
        }
    }

    private static int OrdenCategoria(BestiarioCatalogo.Entrada ficha)
    {
        int indice = Array.IndexOf(BestiarioCategorias.Orden, ficha?.categoria ?? BestiarioCategorias.Otros);
        return indice >= 0 ? indice : BestiarioCategorias.Orden.Length;
    }

    private static string NombreEnemigo(BestiarioRegistroSaveData registro, BestiarioCatalogo.Entrada ficha)
    {
        string nombre = !string.IsNullOrEmpty(ficha?.nombre) ? ficha.nombre : registro.nombre;
        return BitacoraTextos.Existente(string.IsNullOrEmpty(nombre) ? registro.id : nombre);
    }

    private void SeleccionarEnemigo(int indice)
    {
        var registro = enemigos[indice];
        enemigoSeleccionado = registro.id;
        var ficha = BestiarioCatalogo.Cargar()?.Buscar(registro.id);
        int nivel = BestiarioReglas.ObtenerNivel(registro.muertes);
        AbrirDetalle(indice, NombreEnemigo(registro, ficha));
        Parrafo(detalle, BestiarioCategorias.Nombre(ficha?.categoria ?? BestiarioCategorias.Otros), 27, FontStyles.Italic, Tenue);
        string flavour = FlavourEnemigo(ficha?.nombre);
        if (!string.IsNullOrEmpty(flavour))
            Parrafo(detalle, "“" + flavour + "”", 24, FontStyles.Italic);
        var datos = DatosConIlustracion(BestiarioCatalogo.IlustracionVigente(ficha), 216, 266, true);
        // Nivel 1: vida e iniciativa.
        if (ficha != null && ficha.vida > 0)
            Dato(datos, BitacoraTextos.Vida, Cifra(ficha.vida));
        if (ficha != null)
            Dato(datos, BitacoraTextos.Iniciativa, Cifra(ficha.iniciativa));
        Dato(datos, BitacoraTextos.Encuentros, registro.encuentros.ToString());
        Dato(datos, BitacoraTextos.Derrotados, registro.muertes.ToString());
        Dato(datos, BitacoraTextos.PrimerEncuentro, Dia(Mathf.Max(1, registro.primerDia)));

        string estudio = nivel >= BestiarioReglas.NivelMaximo
            ? BitacoraTextos.Completo
            : BitacoraTextos.NivelConocimiento(nivel, BestiarioReglas.NivelMaximo);
        Estudio(BitacoraTextos.Conocimiento, estudio, nivel);
        if (nivel < BestiarioReglas.NivelMaximo)
            Parrafo(detalle, BitacoraTextos.ProximoNivel(BestiarioReglas.MuertesParaSiguienteNivel(registro.muertes), nivel + 1),
                23, FontStyles.Italic, Tenue);
        if (ficha?.tags != null && ficha.tags.Count > 0)
            Dato(detalle, BitacoraTextos.Etiquetas, string.Join(", ", ficha.tags.ConvertAll(BitacoraTextos.Existente)));
        if (ficha == null)
            return;

        // Nivel 2: defensa, puntos de accion y tiradas de salvacion.
        if (SeccionBestiario(BitacoraTextos.SeccionDefensas, BestiarioReglas.NivelDefensas, nivel))
        {
            Dato(detalle, BitacoraTextos.Defensa, Cifra(ficha.defensa));
            Dato(detalle, BitacoraTextos.PuntosAccion, Cifra(ficha.puntosAccion));
            Dato(detalle, BitacoraTextos.Fortaleza, Cifra(ficha.tsFortaleza));
            Dato(detalle, BitacoraTextos.Reflejos, Cifra(ficha.tsReflejos));
            Dato(detalle, BitacoraTextos.Mental, Cifra(ficha.tsMental));
        }

        // Nivel 3: armadura, resistencias elementales, resistencias especiales y rasgos.
        if (SeccionBestiario(BitacoraTextos.SeccionResistencias, BestiarioReglas.NivelResistencias, nivel))
        {
            Dato(detalle, BitacoraTextos.Armadura, Cifra(ficha.armadura));
            float[] elementales = { ficha.resFuego, ficha.resHielo, ficha.resRayo, ficha.resAcido, ficha.resArcano, ficha.resNecro, ficha.resDivino };
            for (int i = 0; i < elementales.Length; i++)
                Dato(detalle, BitacoraTextos.ResElemental(i), Cifra(elementales[i]));
            Dato(detalle, BitacoraTextos.ResMagica, ficha.resMagicaPct + "%");
            Dato(detalle, BitacoraTextos.ResEstados, ficha.resEstadosPct + "%");
            var rasgos = new List<string>();
            if (ficha.volador) rasgos.Add(BitacoraTextos.RasgoVolador);
            if (ficha.etereo) rasgos.Add(BitacoraTextos.RasgoEtereo);
            if (ficha.inmuneCeguera) rasgos.Add(BitacoraTextos.RasgoInmuneCeguera);
            if (ficha.inmuneOscuridad) rasgos.Add(BitacoraTextos.RasgoInmuneOscuridad);
            if (ficha.inmuneTrampas) rasgos.Add(BitacoraTextos.RasgoInmuneTrampas);
            Dato(detalle, BitacoraTextos.Rasgos, rasgos.Count > 0 ? string.Join(", ", rasgos) : BitacoraTextos.Ninguno);
        }

        // Nivel 4: habilidades (nombre + panel al pasar el mouse) y bonus de dano.
        if (SeccionBestiario(BitacoraTextos.SeccionHabilidades, BestiarioReglas.NivelHabilidades, nivel))
        {
            IReadOnlyList<BestiarioHabilidadInfo> habilidades = BestiarioHabilidades.Obtener(registro.id);
            if (habilidades == null || habilidades.Count == 0)
                Parrafo(detalle, BitacoraTextos.HabilidadesSinCatalogar, 23, FontStyles.Italic, Tenue);
            else
                for (int i = 0; i < habilidades.Count; i++)
                    FilaHabilidad(habilidades[i], ficha);
            Separador(detalle, 6);
            Parrafo(detalle, BitacoraTextos.BonusEstudioCompleto(BestiarioReglas.BonusDanioConocidoPct), 24, FontStyles.Bold, Bordo);
        }
    }

    // Flavour del enemigo: el mismo texto en cursiva que muestra InfoChar en combate (ya traducido).
    private static string FlavourEnemigo(string nombreUnidad)
    {
        if (string.IsNullOrEmpty(nombreUnidad))
            return null;
        string desc = UIInfoChar.DescripcionEnemigo(nombreUnidad);
        if (string.IsNullOrEmpty(desc))
            return null;
        int ini = desc.IndexOf("<i>", StringComparison.Ordinal);
        if (ini < 0)
            return null;
        ini += 3;
        int fin = desc.IndexOf("</i>", ini, StringComparison.Ordinal);
        if (fin < 0)
            fin = desc.IndexOf("\n", ini, StringComparison.Ordinal);
        if (fin < 0)
            fin = desc.Length;
        string texto = System.Text.RegularExpressions.Regex.Replace(desc.Substring(ini, fin - ini), "<[^>]+>", "");
        return texto.Trim();
    }

    private static string Cifra(float valor)
    {
        return Mathf.RoundToInt(valor).ToString();
    }

    // Encabezado de una seccion de la ficha; devuelve true si el nivel actual ya la revela.
    private bool SeccionBestiario(string titulo, int nivelRequerido, int nivelActual)
    {
        Separador(detalle, 8);
        Parrafo(detalle, titulo, 25, FontStyles.Bold | FontStyles.SmallCaps, Bordo);
        if (nivelActual >= nivelRequerido)
            return true;
        Parrafo(detalle, BitacoraTextos.BloqueadoHastaNivel(nivelRequerido), 22, FontStyles.Italic, Tenue);
        return false;
    }

    public void MostrarTributoPendiente(MenuDescanso descanso)
    {
        if (descanso == null || ObituarioHomenajes.DescansoAbierto != descanso)
            return;

        var archivo = BitacoraArchivo.Obituario;
        ObituarioRegistroSaveData pendiente = null;
        for (int i = archivo.Count - 1; i >= 0; i--)
        {
            var registro = archivo[i];
            if (registro == null || registro.homenajeRealizado)
                continue;
            pendiente ??= registro;
            if (!ObituarioHomenajes.EstaProgramado(registro))
            {
                pendiente = registro;
                break;
            }
        }

        if (pendiente == null)
            return;

        caidoSeleccionado = pendiente;
        Mostrar(Pestana.Obituario, descanso);
    }

    public void SalirDeTributos(MenuDescanso descanso)
    {
        if (descansoDeTributos == descanso)
            descansoDeTributos = null;
    }

    private void RefrescarObituario()
    {
        int pendientes = ObituarioHomenajes.CantidadPendientes;
        subtitulo.text = pendientes switch
        {
            0 => BitacoraTextos.T("No hay tributos pendientes", "There are no Tributes pending",
                "Não há tributos pendentes", "没有待举行的悼念"),
            1 => BitacoraTextos.T("Hay 1 tributo pendiente", "There is 1 tribute pending",
                "Há 1 tributo pendente", "有 1 场悼念待举行"),
            _ => BitacoraTextos.T($"Hay {pendientes} tributos pendientes", $"There are {pendientes} tributes pending",
                $"Há {pendientes} tributos pendentes", $"有 {pendientes} 场悼念待举行")
        };
        IReadOnlyList<ObituarioRegistroSaveData> archivo = BitacoraArchivo.Obituario;
        int seleccionado = 0;
        for (int i = archivo.Count - 1; i >= 0; i--)
        {
            var registro = archivo[i];
            int indice = archivo.Count - 1 - i;
            if (registro == caidoSeleccionado)
                seleccionado = indice;
            CrearFila(registro.nombre, () => SeleccionarCaido(indice, registro),
                BitacoraTextos.NombreClase(registro.idClase) + " · " + Dia(registro.dia) + " · " + EstadoHomenajeCorto(registro));
        }

        if (archivo.Count == 0)
            Parrafo(lista, BitacoraTextos.ObituarioVacio, 26, FontStyles.Italic);
        else
            SeleccionarCaido(seleccionado, archivo[archivo.Count - seleccionado - 1]);
    }

    private void SeleccionarCaido(int indice, ObituarioRegistroSaveData registro)
    {
        caidoSeleccionado = registro;
        AbrirDetalle(indice, registro.nombre);
        Parrafo(detalle, BitacoraTextos.NombreClase(registro.idClase) + " · " + BitacoraTextos.Nivel + " " + registro.nivel,
            27, FontStyles.Italic, Tenue);
        string frente = BitacoraTextos.CaidoFrente(registro.causa);
        string caida = string.IsNullOrEmpty(frente)
            ? BitacoraTextos.CaidoEnDia(registro.dia)
            : Dia(registro.dia) + " · " + frente;
        Parrafo(detalle, caida, 26, FontStyles.Italic);
        if (registro.muerteDiferida)
        {
            Parrafo(detalle, registro.muerteEnCamilla
                ? BitacoraTextos.T("Murió en una camilla de los Curanderos, por sus heridas.",
                    "Died on one of the Healers' stretchers, of their wounds.",
                    "Morreu em uma maca dos Curandeiros, por seus ferimentos.", "因伤势过重，死在了医者的担架上。")
                : BitacoraTextos.T("Murió por sus heridas, sin que nadie llegara a atenderlo.",
                    "Died of their wounds before anyone could tend to them.",
                    "Morreu por seus ferimentos, sem que ninguém chegasse a atendê-lo.", "因伤势过重而死，没有人来得及救治他。"),
                24, FontStyles.Italic, Tenue);
        }
        string ultimasPalabras = UltimasPalabras.DelRegistro(registro);
        if (!string.IsNullOrEmpty(ultimasPalabras))
        {
            Separador(detalle, 6);
            var cita = Parrafo(detalle, BitacoraTextos.T("«", "\u201C", "«", "“") + ultimasPalabras + BitacoraTextos.T("»", "\u201D", "»", "”"),
                27, FontStyles.Italic, Bordo);
            cita.horizontalAlignment = HorizontalAlignmentOptions.Center;
            var firma = Parrafo(detalle, BitacoraTextos.T("Sus últimas palabras", "Their last words", "Suas últimas palavras", "遗言"),
                21, FontStyles.SmallCaps, Tenue);
            firma.horizontalAlignment = HorizontalAlignmentOptions.Center;
            Separador(detalle, 6);
        }
        // Epitafio: click para escribirlo o corregirlo (reabre la pantalla de muerte, ver AvisoMuerteUI).
        bool tieneEpitafio = !string.IsNullOrEmpty(registro.epitafio);
        var epitafio = Parrafo(detalle, tieneEpitafio
                ? BitacoraTextos.T("Epitafio: ", "Epitaph: ", "Epitáfio: ", "墓志铭：") + registro.epitafio
                : BitacoraTextos.T("Escribir epitafio…", "Write an epitaph…", "Escrever epitáfio…", "撰写墓志铭……"),
            24, FontStyles.Italic, tieneEpitafio ? Tinta : Tenue);
        epitafio.horizontalAlignment = HorizontalAlignmentOptions.Center;
        epitafio.raycastTarget = true;
        var botonEpitafio = epitafio.gameObject.AddComponent<Button>();
        accesoEpitafio = botonEpitafio;
        botonEpitafio.targetGraphic = epitafio;
        var coloresEpitafio = botonEpitafio.colors;
        coloresEpitafio.highlightedColor = new Color(1f, 0.82f, 0.7f, 1f);
        botonEpitafio.colors = coloresEpitafio;
        Sprite retratoCaido = campania.ObtenerRetratoObituario(registro);
        RespuestaSonoraUI.Vincular(botonEpitafio,"Pulso");
        botonEpitafio.onClick.AddListener(() => AvisoMuerteUI.EditarEpitafio(registro, retratoCaido));
        Separador(detalle, 6);
        var datos = DatosConIlustracion(campania.ObtenerRetratoObituario(registro), 190, 220);
        Dato(datos, BitacoraTextos.DiasViajados, registro.diasViajados.ToString());
        Dato(datos, BitacoraTextos.EnemigosEliminados, registro.enemigosEliminados.ToString());
        Dato(datos, BitacoraTextos.VecesDerribado, registro.vecesDerribado.ToString());
        Dato(detalle, BitacoraTextos.DanioHecho, registro.danioHecho.ToString());
        Dato(detalle, BitacoraTextos.DanioRecibido, registro.danioRecibido.ToString());
        MostrarHomenaje(registro);
        if (!string.IsNullOrEmpty(registro.origenPersonal))
        {
            Separador(detalle, 8);
            Parrafo(detalle, BitacoraTextos.T("Diario personal", "Personal journal", "Diário pessoal", "个人日记"), 26, FontStyles.Italic, Bordo);
            Parrafo(detalle, registro.origenPersonal, 24, FontStyles.Normal);
            if (registro.diarioPersonal != null)
                foreach (string nota in registro.diarioPersonal)
                    Parrafo(detalle, nota, 24, FontStyles.Normal);
        }
    }

    private static string EstadoHomenajeCorto(ObituarioRegistroSaveData registro)
    {
        if (registro.homenajeRealizado)
            return BitacoraTextos.T("Honrado", "Honoured", "Homenageado", "已悼念");
        if (ObituarioHomenajes.EstaProgramado(registro))
            return BitacoraTextos.T("Homenaje en este descanso", "Tribute this rest", "Homenagem neste descanso", "本次休整悼念");
        return BitacoraTextos.T("Sin homenaje", "No tribute yet", "Sem homenagem", "尚未悼念");
    }

    // Seccion de duelo/homenaje de la ficha del caido (ver ObituarioHomenajes).
    private void MostrarHomenaje(ObituarioRegistroSaveData registro)
    {
        Separador(detalle, 8);
        bool mostrarAccion = !registro.homenajeRealizado && descansoDeTributos != null
            && ObituarioHomenajes.DescansoAbierto == descansoDeTributos && !campania.DebeUsarConfiguracionTutorial();
        RectTransform encabezado = Rect("EncabezadoHomenaje", detalle);
        encabezado.gameObject.AddComponent<LayoutElement>().minHeight = mostrarAccion ? 44 : 34;
        var titulo = Texto(encabezado, BitacoraTextos.T("Homenaje", "Tribute", "Homenagem", "悼念"),
            25, FontStyles.Bold | FontStyles.SmallCaps, color: Bordo);
        Interior(titulo.rectTransform, derecha: mostrarAccion ? 190 : 0);
        string faccion = ObituarioHomenajes.NombreFaccion(registro.factionId);

        if (registro.homenajeRealizado)
        {
            var honrado = Parrafo(detalle, BitacoraTextos.T("Honrado el día ", "Honoured on day ", "Homenageado no dia ", "悼念于第")
                + registro.diaHomenaje + (BitacoraTextos.Idioma == TRADU.IdiomaChinoSimplificado ? "天" : string.Empty),
                31, FontStyles.Bold | FontStyles.SmallCaps, Bordo);
            honrado.horizontalAlignment = HorizontalAlignmentOptions.Center;
            honrado.characterSpacing = 1.4f;
            Separador(detalle, 5);
            var velas = Parrafo(detalle, BitacoraTextos.T("Sus compañeros encendieron velas en su memoria.",
                "Their companions lit candles in their memory.", "Seus companheiros acenderam velas em sua memória.",
                "同伴们为其点起了烛火。"), 23, FontStyles.Italic, Tenue);
            velas.horizontalAlignment = HorizontalAlignmentOptions.Center;
            if (registro.consolados != null && registro.consolados.Count > 0)
            {
                Parrafo(detalle, BitacoraTextos.T("Encontraron consuelo: ", "Found solace: ", "Encontraram consolo: ", "得到慰藉：")
                    + string.Join(", ", registro.consolados), 23, FontStyles.Italic);
                if (!string.IsNullOrEmpty(faccion) && ObituarioHomenajes.RasgoOdioDeFaccion(registro.factionId) > 0)
                    Parrafo(detalle, BitacoraTextos.T("Y juraron odio a ", "And swore hatred against ", "E juraram ódio a ", "并发誓憎恨")
                        + faccion + ".", 23, FontStyles.Italic, Bordo);
            }
            return;
        }

        Parrafo(detalle, BitacoraTextos.T("Aún no se le ha rendido homenaje.", "No tribute has been paid yet.",
            "Ainda não recebeu homenagem.", "尚未举行悼念。"), 25, FontStyles.Italic, Tenue);
        if (mostrarAccion)
        {
            bool programado = ObituarioHomenajes.EstaProgramado(registro);
            string motivo = string.Empty;
            bool disponible = programado || ObituarioHomenajes.PuedeProgramar(registro, out motivo);
            string textoBoton = programado
                ? BitacoraTextos.T("Cancelar tributo", "Cancel tribute", "Cancelar tributo", "取消悼念")
                : BitacoraTextos.T("Rendir homenaje", "Pay tribute", "Prestar homenagem", "举行悼念");
            BotonHomenaje(encabezado, textoBoton, programado, disponible, () => ObituarioHomenajes.AlternarProgramado(registro));
            if (!string.IsNullOrEmpty(motivo))
                Parrafo(detalle, motivo, 23, FontStyles.Italic, Tenue);
        }

        List<string> angustiados = ObituarioHomenajes.NombresAngustiados(registro);
        Parrafo(detalle, angustiados.Count > 0
            ? BitacoraTextos.T("Angustiados por su muerte: ", "Grieving their death: ", "Angustiados por sua morte: ", "为其死亡而悲恸：")
                + string.Join(", ", angustiados)
            : BitacoraTextos.T("Nadie quedó angustiado por su muerte.", "No one is grieving their death.",
                "Ninguém ficou angustiado por sua morte.", "无人因其死亡而悲恸。"), 23, FontStyles.Italic);

        string odio = !string.IsNullOrEmpty(faccion) && ObituarioHomenajes.RasgoOdioDeFaccion(registro.factionId) > 0
            ? BitacoraTextos.T(" (que pasan a odiar a ", " (who come to hate ", " (que passam a odiar ", "（转而憎恨") + faccion
                + BitacoraTextos.T(")", ")", ")", "）")
            : string.Empty;
        Parrafo(detalle, BitacoraTextos.T(
                "Rendirle homenaje durante un descanso cuesta " + ObituarioHomenajes.CostoOro + " de oro y " + ObituarioHomenajes.CostoSuministros
                    + " suministros, y suma +" + ObituarioHomenajes.ChanceEmboscadaPorHomenaje + "% de emboscada. Cura a los angustiados" + odio
                    + " y da Alta Moral por 4 días al resto de la caravana.",
                "A tribute during a rest costs " + ObituarioHomenajes.CostoOro + " gold and " + ObituarioHomenajes.CostoSuministros
                    + " supplies, and adds +" + ObituarioHomenajes.ChanceEmboscadaPorHomenaje + "% ambush chance. It cures those grieving" + odio
                    + " and grants High Morale for 4 days to the rest of the caravan.",
                "Prestar homenagem durante um descanso custa " + ObituarioHomenajes.CostoOro + " de ouro e " + ObituarioHomenajes.CostoSuministros
                    + " suprimentos, e soma +" + ObituarioHomenajes.ChanceEmboscadaPorHomenaje + "% de emboscada. Cura os angustiados" + odio
                    + " e concede Moral Alta por 4 dias ao resto da caravana.",
                "在休整时举行悼念需花费 " + ObituarioHomenajes.CostoOro + " 金币和 " + ObituarioHomenajes.CostoSuministros
                    + " 补给，并使伏击几率 +" + ObituarioHomenajes.ChanceEmboscadaPorHomenaje + "%。可消除悲恸" + odio
                    + "，并使车队其余成员获得 4 天士气高涨。"),
            22, FontStyles.Italic, Tenue);

    }

    private void BotonHomenaje(RectTransform encabezado, string texto, bool activo, bool disponible, Action accion)
    {
        Image marco = Imagen("BotonHomenaje", encabezado, activo ? Tinta : Tenue);
        RectTransform rect = marco.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(1, 0.5f);
        rect.pivot = new Vector2(1, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(182, 38);
        Image fondo = Imagen("Fondo", rect, ViajeOscuro ? (activo ? new Color32(100,47,33,255) : new Color32(55,32,22,255)) : disponible ? (activo ? Tinta : Bordo) : Papel);
        Interior(fondo.rectTransform, 1, 1, 1, 1);
        Button boton = Boton(fondo, accion);
        ColorBlock colores = boton.colors;
        colores.highlightedColor = new Color(Papel.r, Papel.g, Papel.b, 0.22f);
        colores.disabledColor = Color.clear;
        boton.colors = colores;
        boton.interactable = disponible;
        var etiqueta = Texto(fondo.rectTransform, texto, 21, FontStyles.Bold | FontStyles.SmallCaps,
            HorizontalAlignmentOptions.Center, disponible ? Papel : Tenue);
        etiqueta.enableAutoSizing = true;
        etiqueta.fontSizeMin = 14;
        etiqueta.fontSizeMax = 21;
        Interior(etiqueta.rectTransform, 5, 3, 5, 3);
    }

    private void RefrescarManual()
    {
        subtitulo.text = BitacoraTextos.T("Índice", "Contents", "Índice", "目录");
        AlinearSeccionManualConEscena();
        if (manualCampania == null && administrador != null && administrador.HandbookCampania != null)
        {
            foreach (HandbookManager manual in administrador.HandbookCampania.GetComponentsInChildren<HandbookManager>(true))
            {
                if (manual.esdeBatalla)
                    manualCombate = manual;
                else
                    manualCampania = manual;
            }
        }

        string[] temas =
        {
            BitacoraTextos.T("Zonas", "Regions", "Regiões", "区域"),
            BitacoraTextos.T("Mapa", "Map", "Mapa", "地图"),
            BitacoraTextos.T("Civiles", "Civilians", "Civis", "平民"),
            BitacoraTextos.T("Recursos", "Resources", "Recursos", "资源"),
            BitacoraTextos.T("Aliento Negro", "Black Breath", "Sopro Negro", "黑息"),
            BitacoraTextos.T("Personajes", "Characters", "Personagens", "角色"),
            BitacoraTextos.T("Estados", "Status effects", "Estados", "状态"),
            BitacoraTextos.T("Exploración", "Exploration", "Exploração", "探索"),
            HeridasManualTexto.Titulo,
            ManualCaravana.Titulo
        };
        string[] temasCombate =
        {
            BitacoraTextos.T("Conceptos básicos", "Basic concepts", "Conceitos básicos", "基本概念"),
            BitacoraTextos.T("Estructura del campo", "Battlefield structure", "Estrutura do campo", "战场结构"),
            BitacoraTextos.T("Turnos y rondas", "Turns and rounds", "Turnos e rodadas", "回合与轮次"),
            BitacoraTextos.T("Puntos de Acción", "Action Points", "Pontos de Ação", "行动点"),
            BitacoraTextos.T("Ataque y defensa", "Attack and defense", "Ataque e defesa", "攻击与防御"),
            BitacoraTextos.T("Daños", "Damage", "Dano", "伤害"),
            BitacoraTextos.T("Estados", "Status effects", "Estados", "状态")
        };

        // Dos secciones: Campaña y Combate. En batalla, Combate va primero y es la que se abre por defecto.
        bool combatePrimero = EnBatalla;
        int fila = 0;
        int filaElegida = -1;
        string nombreElegido = null;
        for (int seccion = 0; seccion < 2; seccion++)
        {
            bool combate = (seccion == 0) == combatePrimero;
            string[] lista = combate ? temasCombate : temas;
            Parrafo(this.lista, combate ? BitacoraTextos.ManualSeccionCombate : BitacoraTextos.ManualSeccionCampania,
                25, FontStyles.Bold | FontStyles.SmallCaps, Bordo);
            for (int i = 0; i < lista.Length; i++)
            {
                // Mostrar las mejoras junto a Recursos sin renumerar las solapas de escena.
                int tema = combate || i < 4 ? i + 1 : i == 4 ? ManualCaravana.Tema : i;
                int indiceFila = fila++;
                string nombre = lista[tema - 1];
                CrearFila(nombre, () => SeleccionarTema(tema, nombre, combate, indiceFila));
                if (combate == temaEsCombate && tema == (combate ? temaCombateSeleccionado : temaSeleccionado))
                {
                    filaElegida = indiceFila;
                    nombreElegido = nombre;
                }
            }
        }
        if (filaElegida < 0)
        {
            temaEsCombate = combatePrimero;
            filaElegida = 0;
            nombreElegido = combatePrimero ? temasCombate[temaCombateSeleccionado - 1] : temas[temaSeleccionado - 1];
        }
        SeleccionarTema(temaEsCombate ? temaCombateSeleccionado : temaSeleccionado, nombreElegido, temaEsCombate, filaElegida);
    }

    private bool temaEsCombate;
    private int temaCombateSeleccionado = 1;
    private int escenaManual = -1;

    // Al abrir el Manual en otra escena, arranca por la sección de esa escena (batalla = Combate).
    private void AlinearSeccionManualConEscena()
    {
        int escena = administrador != null ? administrador.escenaActual : 0;
        if (escena == escenaManual)
            return;
        escenaManual = escena;
        temaEsCombate = EnBatalla;
    }

    private void SeleccionarTema(int tema, string nombre, bool combate, int indiceFila)
    {
        temaEsCombate = combate;
        if (combate)
            temaCombateSeleccionado = tema;
        else
            temaSeleccionado = tema;
        AbrirDetalle(indiceFila, nombre);
        if (combate)
        {
            MostrarContenidoManual(manualCombate, tema, nombre);
            return;
        }
        if (tema == HeridasManualTexto.TemaManual || tema == ManualCaravana.Tema) // tema armado por codigo (sin contenido en la escena)
        {
            string[] parrafos = tema == ManualCaravana.Tema ? ManualCaravana.Parrafos() : HeridasManualTexto.Parrafos();
            for (int i = 0; i < parrafos.Length; i++)
            {
                if (i > 0)
                    Separador(detalle, 13);
                var parrafoHeridas = Parrafo(detalle, AdornoEncabezadoManual.Replace(parrafos[i], "$1"), 25);
                parrafoHeridas.lineSpacing = -4;
            }
            return;
        }
        HandbookManager manual = manualCampania;
        if (tema == 7 && manualCombate != null && (manual == null || manual.solapaEstados == null
            || manual.solapaEstados == manual.solapaExploracion))
            manual = manualCombate;

        MostrarContenidoManual(manual, tema, nombre);
    }

    private void MostrarContenidoManual(HandbookManager manual, int tema, string nombre)
    {
        GameObject contenido = manual != null ? manual.ObtenerContenido(tema, idioma) : null;
        if (contenido == null)
        {
            Parrafo(detalle, BitacoraTextos.T("No hay texto para este tema.", "No text is available for this topic.",
                "Não há texto para este tema.", "此主题暂无内容。"), 26, FontStyles.Italic);
            return;
        }

        bool primero = true;
        foreach (TextMeshProUGUI original in contenido.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            if (!original.enabled || string.IsNullOrWhiteSpace(original.text))
                continue;
            string texto = manual.LeerTexto(original, idioma);
            if (primero && original.gameObject.name == "Titulo")
            {
                if (!string.Equals(texto.Trim(), nombre, StringComparison.CurrentCultureIgnoreCase))
                    Parrafo(detalle, texto, 30, FontStyles.Bold);
            }
            else
            {
                if (!primero)
                    Separador(detalle, 13);
                string textoMaquetado = AdornoEncabezadoManual.Replace(texto, "$1");
                var parrafo = Parrafo(detalle, textoMaquetado, 25);
                parrafo.lineSpacing = -4;
                parrafo.spriteAsset = original.spriteAsset;
                parrafo.overrideColorTags = true;
            }
            primero = false;
        }
    }

    private static string Dia(int dia) => BitacoraTextos.Dia + " " + dia;
}

