using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public partial class EventosAdmin : MonoBehaviour
{
   const int DificultadBestiasAterradas = 12;
   const int DificultadHieloQuebradizo = 12;
   const int DificultadBrechaEnLaCalzada = 12;
   const int DificultadTechoInestable = 12;
   const int DificultadPasoPrecario = 11;
   const int DificultadAireEnrarecido = 10;
   const int DificultadRumorDeDesbande = 12;
   const int DificultadVadoTraicionero = 14;
   const int DificultadCarroEncajado = 13;
   const int DificultadMarcasDelCorreo = 10;
   const int DificultadPulsoDeMando = 11;
   const int DificultadHombrosFirmes = 13;
   const int DificultadManoCierta = 13;
   const int DificultadDosMiradas = 9;
   const int DificultadArengaEnLaLluvia = 11;
   const int DificultadRepasoDeManiobras = 12;
   const int DificultadRastroSospechoso = 10;
   const int DificultadCuervosDelPaso = 11;
   const int DificultadVigiaDelHielo = 10;
   const string ColorBeneficio = "#a0e812";
   const string ColorPerjuicio = "#ba3fef";
   const string ColorRiesgo = "#d8a205";
   const string ColorNeutral = "#d6d6d6";
   const string ItemIdBolsaOlvidada = "ITEM_SCRIPTS_CONSUMIBLES_GENERADOS_CONS12_AMPOLLAAISLANTE";
   [SerializeField] TextMeshProUGUI txtTitulo;
   [SerializeField] TextMeshProUGUI txtDescripcion;
   [SerializeField] private TMP_SpriteAsset spriteAssetRecursos;
   [SerializeField] Image imRetrato;
   [SerializeField] GameObject botonA;
   [SerializeField] GameObject botonB;
   [SerializeField] TextMeshProUGUI textBotonA;
   [SerializeField] TextMeshProUGUI textBotonB;
   
   [SerializeField] GameObject retratoParticipante1;
   [SerializeField] GameObject retratoParticipante2;

   [Header("Debug: ciclado de todos los eventos")]
   private List<int> debugIdsEventos;
   private int debugIndiceEventoActual = -1;
   private bool debugModoCicladoActivo;

   //Malos
   [SerializeField] Sprite Evento001; //Retraso Nocturno
   [SerializeField] Sprite Evento002; //Desapariciones Misteriosas
   [SerializeField] Sprite Evento003; //Bueyes Enfermos
   [SerializeField] Sprite Evento004; //Peaje Criminal
   [SerializeField] Sprite Evento005; //Personaje Enfermo
   [SerializeField] Sprite Evento006; //Arcas Robadas
   [SerializeField] Sprite Evento007; //Carro Deteriorado
   [SerializeField] Sprite Evento008; //Río Contaminado
   [SerializeField] Sprite Evento009; //Riña entre personajes
   [SerializeField] Sprite Evento010;  //Liderazgo Cuestionado  


   [SerializeField] Sprite Evento201; //Destello Esperanzador
   [SerializeField] Sprite Evento202; //Risotadas en la Caravana 
   [SerializeField] Sprite Evento203; //Caravana perdida 
   [SerializeField] Sprite Evento204; //Aserradero Abandonado 
   [SerializeField] Sprite Evento205; //Manada de Bueyes 
   [SerializeField] Sprite Evento206; //Civiles en Apuros 
   [SerializeField] Sprite Evento207; //Tranquilidad 
   [SerializeField] Sprite Evento208; //Voto de Confianza 
   [SerializeField] Sprite Evento209; //Lugareño Anciano 
   [SerializeField] Sprite Evento210; //Sueño Inspirador

    // Debug: abre la pantalla en modo ciclado para recorrer absolutamente todos los eventos
    // registrados en CatalogoEventosCampania, en orden, ignorando zona/origen/disponibilidad
    // especial. Se navega solo con las flechas del teclado (ver Update).
    public void AbrirEnModoDebugCicladoEventos()
    {
        debugModoCicladoActivo = true;
        debugIdsEventos = CatalogoEventosCampania.ObtenerTodosLosIdsParaDebug();
        if (debugIdsEventos == null || debugIdsEventos.Count == 0)
        {
            Debug.LogWarning("[EventosAdmin] Debug: no hay eventos registrados en CatalogoEventosCampania.");
            return;
        }

        debugIndiceEventoActual = 0;
        MostrarEventoDebugActual();
    }

    private void DebugSiguienteEvento()
    {
        if (!debugModoCicladoActivo || debugIdsEventos == null || debugIdsEventos.Count == 0)
        {
            return;
        }

        debugIndiceEventoActual = (debugIndiceEventoActual + 1) % debugIdsEventos.Count;
        MostrarEventoDebugActual();
    }

    private void DebugEventoAnterior()
    {
        if (!debugModoCicladoActivo || debugIdsEventos == null || debugIdsEventos.Count == 0)
        {
            return;
        }

        debugIndiceEventoActual--;
        if (debugIndiceEventoActual < 0)
        {
            debugIndiceEventoActual = debugIdsEventos.Count - 1;
        }

        MostrarEventoDebugActual();
    }

    private void MostrarEventoDebugActual()
    {
        // Bucle acotado (no recursivo) por si varios eventos seguidos tiran excepcion -ej.
        // ninguno o solo 1 Heroe en el roster-, para no arriesgar un stack overflow.
        for (int intentos = 0; intentos < debugIdsEventos.Count; intentos++)
        {
            int id = debugIdsEventos[debugIndiceEventoActual];
            try
            {
                EmpezarEvento(id);
                Debug.Log("[EventosAdmin] Debug ciclado: evento " + (debugIndiceEventoActual + 1) + "/" + debugIdsEventos.Count + " (ID " + id + ")");
                return;
            }
            catch (System.Exception ex)
            {
                // Algunos eventos requieren estado de partida que puede no estar disponible en
                // debug (ej. 2 Heroes distintos). Se loguea y se salta al siguiente.
                Debug.LogWarning("[EventosAdmin] Debug: el evento ID " + id + " tiro una excepcion al mostrarlo, se salta al siguiente. Detalle: " + ex.Message);
                debugIndiceEventoActual = (debugIndiceEventoActual + 1) % debugIdsEventos.Count;
            }
        }

        Debug.LogWarning("[EventosAdmin] Debug: ningun evento pudo mostrarse (revisa que haya suficientes Heroes en el roster).");
    }

    // Flechas del teclado para ciclar en modo debug. No hace nada fuera del modo ciclado,
    // asi que no afecta el juego normal.
    private void Update()
    {
        if (!debugModoCicladoActivo || EntradaTextoUI.BloquearAtajos)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.RightArrow))
        {
            DebugSiguienteEvento();
        }
        else if (Input.GetKeyDown(KeyCode.LeftArrow))
        {
            DebugEventoAnterior();
        }
    }

    public bool TirarEventoMalo()
    {
        return TirarEventoMalo(TipoOrigenEventoCampania.Nodo);
    }

   public bool TirarEventoMalo(TipoOrigenEventoCampania origen)
    {
        return TirarEventoAleatorio(origen, TipoResultadoEventoCampania.Malo);
    }

   public bool TirarEventoBueno()
   {
        return TirarEventoBueno(TipoOrigenEventoCampania.Nodo);
   }

   public bool TirarEventoBueno(TipoOrigenEventoCampania origen)
   {
        return TirarEventoAleatorio(origen, TipoResultadoEventoCampania.Bueno);
   }

   bool TirarEventoAleatorio(TipoOrigenEventoCampania origen, TipoResultadoEventoCampania resultado)
   {
        int zonaId = CampaignManager.Instance != null && CampaignManager.Instance.scAtributosZona != null
            ? CampaignManager.Instance.scAtributosZona.ID
            : IdsZonaCampania.Generica;
        List<int> eventosUsados = CampaignManager.Instance != null
            ? CampaignManager.Instance.ObtenerEventosAleatoriosUsadosMapa()
            : null;

        if (!CatalogoEventosCampania.TryObtenerEventoAleatorio(origen, resultado, zonaId, eventosUsados, out int idEvento))
        {
            return false;
        }

        if (CampaignManager.Instance != null)
        {
            CampaignManager.Instance.RegistrarEventoAleatorioUsadoEnMapa(idEvento);
        }

        EmpezarEvento(idEvento);
        return true;
   }

   int eventoActual;
    bool reclutamientoEventoResuelto;
    public void EmpezarEvento(int ID)
    {
        eventoActual = ID;
        ReiniciarDecisionBitacora();
        reclutamientoEventoResuelto = false;
        despuesDelEvento = null;
        CampaignManager.Instance?.RegistrarLlegadaEventoNodoSiPendiente(ID); // Bitacora: linea propia del evento de nodo
        PrepararVista(ID, null, null);
    }

    // Volver a dibujar la prueba no registra otra llegada ni vuelve a sortear al compañero.
    internal bool PuedeDelegar => eventoActual is 11 or 12 or 13 or 14 or 15 or 23 or 82 or 85 or 91 or 97 or 100 or 116 or 123 or 205 or 211 or 212 or 213 or 214 or 215 or 216 or 219 or 223 or 296 or 324 or 327;

    // Una opción puede quedar como única salida por falta de oro o de voluntarios.
    internal bool EsDecision => (botonA.activeSelf && botonB.activeSelf) || eventoActual == 5;

    internal bool MencionaEstados => eventoActual is 16 or 17 or 18 or 19 or 96 or 97 or 98
        or 105 or 119 or 120 or 121 or 122 or 216 or 217 or 218 or 219 or 224 or 295 or 296 or 297 or 303
        or 322 or 323 or 324 or 325 or 327 or 330;

    internal static bool Disponible(Personaje p) =>
        p && !p.Camp_Muerto && !p.EstaMoribundo && !p.Camp_Herido && !p.EstaEnfermo();

    internal List<Personaje> Candidatos(int indice)
    {
        var otro = indice == 0 ? participanteEvento2 : participanteEvento1;
        return CampaignManager.Instance.scMenuPersonajes.listaPersonajes.FindAll(p => Disponible(p) && p != otro);
    }

    Personaje SortearSano(Personaje otro = null)
    {
        var cm = CampaignManager.Instance;
        var lista = cm.scMenuPersonajes.listaPersonajes;
        var excluir = lista.FindAll(p => !Disponible(p) || p == otro);
        return excluir.Count == lista.Count ? null : cm.ObtenerPersonajeAleatorio(excluir, eventoActual == 205 ? 2 : -1);
    }

    static int ProbabilidadCaza(Personaje p) => LimitarProbabilidad(60 + (int)((p?.fNivelActual ?? 0) * 5));

    internal int ProbabilidadCon(Personaje p, PanelEventosCampania.Prueba prueba)
    {
        if (prueba.Porcentaje) return ProbabilidadCaza(p);
        return Mathf.Clamp(21 + prueba.Modificador(p) - prueba.Meta, 0, 20) * 5;
    }

    internal void CambiarParticipante(int indice, Personaje elegido)
    {
        if (!PuedeDelegar || panelEventos.MostrandoResultado || !Candidatos(indice).Contains(elegido)) return;
        PrepararVista(eventoActual, indice == 0 ? elegido : participanteEvento1, indice == 1 ? elegido : participanteEvento2);
    }

    void PrepararVista(int ID, Personaje elegido, Personaje segundo)
    {
        pruebasSello.Clear();
        (string Relato, string Botin, string Descanso, bool Nedukazal) recursos = default;
        (string Relato, string Efectos) claro = default;
        botonA.SetActive(true);
        botonB.SetActive(true);

        participanteEvento1 = null;
        participanteEvento2 = null;
        retratoParticipante1.SetActive(false);
        retratoParticipante2.SetActive(false);

        // Los eventos aleatorios llegan filtrados por origen y zona desde CatalogoEventosCampania.

        // EVENTOS DE NODO MALOS GENERICOS 1 -80  Hechos: 10/80
        if (ID == 1) //Retraso Nocturno
        {
            imRetrato.sprite = Evento001;
            txtTitulo.text = TRADU.i.Traducir("Retraso Nocturno");

            txtDescripcion.text = TRADU.i.Traducir("Un guía perdió los mapas de la región. La Caravana se detiene a buscarlos.\n\n");
            txtDescripcion.text += L("Antorcha en mano, los guías vuelven sobre sus pasos y revisan las zanjas. El resto espera junto a los carros.\n\n", "The guides retrace their steps by torchlight, searching the ditches. The others wait by the wagons.\n\n", "Com tochas na mão, os guias refazem o caminho e vasculham as valas. Os demais esperam junto às carroças.\n\n", "向导们举着火把沿原路返回，仔细搜寻路边的沟渠。其余人留在车旁等候。\n\n");

            //El efecto de los eventos se aplica al apretar el boton de salir o de opcion
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>Retraso de 5 horas.</b></color>");

            botonA.SetActive(false);

            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 2) //Desapariciones Misteriosas
        {
            imRetrato.sprite = Evento002;
            txtTitulo.text = TRADU.i.Traducir("Desapariciones Misteriosas");

            txtDescripcion.text = TRADU.i.Traducir("Varios Civiles desaparecieron durante la marcha. La búsqueda no dio resultado. Sus familias tendrán que seguir sin ellos.\n\n");
            txtDescripcion.text += L("Nadie oyó gritos. Las mantas siguen dobladas en los carros y las raciones están intactas. Esa noche, el doble de gente se presenta a hacer guardia.\n\n", "No one heard a cry. The blankets are still folded in the wagons, the rations untouched. That night, twice as many people turn up for the watch.\n\n", "Ninguém ouviu gritos. As mantas continuam dobradas nas carroças e as rações estão intactas. Naquela noite, o dobro de gente se apresenta para fazer a guarda.\n\n", "没人听见呼救声。毯子还整齐地叠在车上，口粮也原封未动。那天夜里，主动来守夜的人比平时多了一倍。\n\n");

            //El efecto de los eventos se aplica al apretar el boton de salir o de opcion
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>Pierdes 4-12 Civiles, -5 Esperanza</b></color>");

            botonA.SetActive(false);

            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 3) //Bueyes Enfermos
        {
            imRetrato.sprite = Evento003;
            txtTitulo.text = TRADU.i.Traducir("Bueyes Enfermos");

            txtDescripcion.text = TRADU.i.Traducir("Uno de los Bueyes cayó enfermo y no puede continuar. Los cuidadores aconsejan revisar al resto antes de que la enfermedad se propague.\n\n");
            txtDescripcion.text += L("El buey respira con dificultad y tiene espuma blanca en el hocico. Los demás también parecen agotados. ¿Será el cansancio del viaje?\n\n", "The ox struggles to breathe, white foam around its muzzle. The others look exhausted too. Is it just the long march?\n\n", "O boi respira com dificuldade e tem espuma branca no focinho. Os outros também parecem exaustos. Será só o cansaço da viagem?\n\n", "病牛喘着粗气，嘴边泛着白沫。其他牛看着也很疲惫。难道只是赶路累了？\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Revisarlos demorará la marcha: retraso de 5 horas.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Ignorar las advertencias: morirán 1-3 Bueyes más.</color>\n\n");


            textBotonA.text = TRADU.i.Traducir("Revisarlos");
            textBotonB.text = TRADU.i.Traducir("Ignorar");
        }
        if (ID == 4) //Peaje criminal
        {
            imRetrato.sprite = Evento004;
            txtTitulo.text = TRADU.i.Traducir("Peaje Criminal");

            txtDescripcion.text = TRADU.i.Traducir("Un grupo de bandidos bloquea el único paso seguro y exige un peaje desmedido para dejar avanzar a la Caravana.\n\n");
            txtDescripcion.text += L("Entre las rocas asoman varios arqueros. Detrás de los troncos esperan más hombres armados. El cabecilla, en cambio, parece muy tranquilo.\n\n", "Archers peer out from the rocks. More armed men wait behind the trees. Their leader looks perfectly at ease.\n\n", "Alguns arqueiros espreitam entre as pedras. Há mais homens armados atrás das árvores. O chefe do bando parece bem à vontade.\n\n", "岩石间探出几个弓手，树后还藏着更多持械的人。匪首倒是一脸从容。\n\n");
            txtDescripcion.text += L("<color=#ba3fef>-1 Oro por cada Civil.</color>\n\n", "<color=#ba3fef>-1 Gold per Civilian.</color>\n\n", "<color=#ba3fef>-1 de Ouro por Civil.</color>\n\n", "<color=#ba3fef>每名平民 -1 金币。</color>\n\n");
            txtDescripcion.text += L("<color=#d8a205>Comenzará una batalla.</color>\n\n", "<color=#d8a205>A battle will begin.</color>\n\n", "<color=#d8a205>Uma batalha começará.</color>\n\n", "<color=#d8a205>将开始一场战斗。</color>\n\n");


            textBotonA.text = TRADU.i.Traducir("Pagar");
            textBotonB.text = TRADU.i.Traducir("Luchar");
        }
        if (ID == 5) //Personaje Enfermo
        {
            imRetrato.sprite = Evento005;
            txtTitulo.text = TRADU.i.Traducir("Personaje Enfermo");
            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(true);
            retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;

            int idiomaEnfermo = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
            txtDescripcion.text = "<b><color=#d1006f>" + participanteEvento1.sNombre + "</color></b> " + SeleccionarTextoLocal(
                "apenas logra mantenerse en pie. La fiebre avanza y necesitará varios días para recuperarse.\n\n",
                "can barely remain standing. The fever is worsening, and recovery will take several days.\n\n",
                "mal consegue ficar de pé. A febre está piorando, e a recuperação levará vários dias.\n\n",
                idiomaEnfermo,
                "勉强能站稳。热病仍在加剧，需要好几天才能康复。\n\n");
            txtDescripcion.text += L("Le tiemblan las manos y apenas prueba la comida. Los curanderos le hacen sitio en un carro y piden a los demás que se mantengan a distancia.\n\n", "Their hands shake and they barely touch their food. The healers make room in a wagon and ask everyone else to keep their distance.\n\n", "As mãos tremem e a comida fica quase intocada. Os curandeiros abrem espaço numa carroça e pedem aos outros que mantenham distância.\n\n", "这名英雄双手发抖，几乎吃不下东西。治疗师在一辆车上腾出地方，嘱咐其他人别靠得太近。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Obtendrá el estado Enfermo por 4-7 días. Cada nivel del Séquito de Curanderos reducirá el tiempo de recuperación en 1 día.\n\n\n\n\n");

            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Puedes comprar medicina por 45 Oro para reducir la Enfermedad un día extra.</color>\n\n");


            textBotonA.text = TRADU.i.Traducir("Pagar");
            if (CampaignManager.Instance.GetOroActuales() < 45)
            {
                botonA.SetActive(false);
            }
            textBotonB.text = TRADU.i.Traducir("No pagar");
        }
        if (ID == 6) //Arcas Robadas
        {
            imRetrato.sprite = Evento006;
            txtTitulo.text = TRADU.i.Traducir("Arcas Robadas");

            txtDescripcion.text = TRADU.i.Traducir("Un guardia da la alarma. Alguien forzó un cofre del carro de las arcas durante la noche. Falta parte del Oro.\n\n");
            txtDescripcion.text += L("Las huellas se pierden entre los carros. Los guardias juran que estuvieron despiertos toda la noche. Ninguno vio al ladrón.\n\n", "The tracks disappear among the wagons. The guards swear they were awake all night. None of them saw the thief.\n\n", "As pegadas se perdem entre as carroças. Os guardas juram que ficaram acordados a noite toda. Nenhum deles viu o ladrão.\n\n", "脚印到了车队中间就断了。守卫们发誓整夜都醒着，却没一个人看见小偷。\n\n");
            int oroRobado = CampaignManager.Instance.GetOroActuales() / 4; //25% del oro actual
            if (oroRobado > CampaignManager.Instance.GetOroActuales()) { oroRobado = CampaignManager.Instance.GetOroActuales(); }
            int seguridad = LimitarProbabilidad(MiliciaBalance.ObtenerProbabilidadArcasRobadas(CampaignManager.Instance.ObtenerCantidadMilicianos()));

            txtDescripcion.text += TRADU.i.Traducir("<b>Oro Robado:  ") + oroRobado + "\n\n</b>";
            AgregarDescripcionTiradaPorcentual(seguridad,
                "de éxito (40 base + 5 por Miliciano)", "success chance (40 base + 5 per Militiaman)", "de chance de sucesso (40 base + 5 por Miliciano)",
                "recuperas el Oro; -1 Civil y -5 Esperanza.",
                "recover the Gold; -1 Civilian and -5 Hope.",
                "você recupera o Ouro; -1 Civil e -5 de Esperança.",
                "pierdes el 25 % del Oro actual y -5 Esperanza.",
                "lose 25% of current Gold and -5 Hope.",
                "você perde 25% do Ouro atual e -5 de Esperança.",
                ColorPerjuicio, ColorPerjuicio, true,
                null, null, null,
            "成功率（基础40 + 每名民兵5）",
            "你追回了金币；-1 平民，-5 希望。",
            "损失当前25%的金币，-5 希望。",
            null);

            txtDescripcion.text += L("<color=#ba3fef>-25% del Oro actual.</color>\n\n", "<color=#ba3fef>-25% of current Gold.</color>\n\n", "<color=#ba3fef>-25% do Ouro atual.</color>\n\n", "<color=#ba3fef>损失当前25%的金币。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Interrogar");

            textBotonB.text = TRADU.i.Traducir("No interrogar");
        }
        if (ID == 7) //Carro Deteriorado
        {
            imRetrato.sprite = Evento007;
            txtTitulo.text = TRADU.i.Traducir("Carro Deteriorado");

            txtDescripcion.text = L("Un carro de Suministros se hundió en el barro y se le partió el eje. Para salvar la carga hay que hacer espacio en otro carro y dejar atrás los Materiales.\n\n", "A Supply wagon sank into the mud and broke an axle. To save the cargo, you'll have to leave the Materials behind and make room in another wagon.\n\n", "Uma carroça de Suprimentos atolou e o eixo quebrou. Para salvar a carga, é preciso deixar os Materiais para trás e abrir espaço em outra carroça.\n\n", "一辆补给车陷进泥里，车轴断了。想保住补给，就得卸下另一辆车上的材料，腾出地方。\n\n");
            txtDescripcion.text += L("Los carreteros discuten a gritos qué dejar atrás. No hay tiempo para reparar el eje.\n\n", "The drivers shout over each other about what to leave behind. There's no time to fix the axle.\n\n", "Os carroceiros discutem aos gritos o que deixar para trás. Não há tempo para consertar o eixo.\n\n", "车夫们为了该丢下什么吵了起来。修车轴已经来不及了。\n\n");
            txtDescripcion.text += L("<color=#ba3fef>-60 Suministros.</color>\n\n", "<color=#ba3fef>-60 Supplies.</color>\n\n", "<color=#ba3fef>-60 Suprimentos.</color>\n\n", "<color=#ba3fef>-60 补给。</color>\n\n");
            txtDescripcion.text += L("<color=#ba3fef>-20 Materiales.</color>\n\n", "<color=#ba3fef>-20 Materials.</color>\n\n", "<color=#ba3fef>-20 Materiais.</color>\n\n", "<color=#ba3fef>-20 材料。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Abandonar suministros");

            textBotonB.text = TRADU.i.Traducir("Abandonar materiales");
        }
        if (ID == 8) //Río Contaminado
        {
            imRetrato.sprite = Evento008;
            txtTitulo.text = TRADU.i.Traducir("Río Contaminado");

            txtDescripcion.text = TRADU.i.Traducir("La Caravana llega a un río caudaloso. El agua parece limpia y varios Civiles corren a refrescarse.\n\n");
            txtDescripcion.text += L("Nadie sabe si el Aliento Negro llegó hasta aquí.\n\n", "No one knows whether the Black Breath has reached this far.\n\n", "Ninguém sabe se o Respiro Negro chegou até aqui.\n\n", "没人知道黑息是否已经蔓延到了这里。\n\n");
            txtDescripcion.text += L("En la orilla no hay peces muertos ni manchas oscuras. Tampoco se oye un solo pájaro. Los niños ya se están quitando las botas.\n\n", "There are no dead fish or dark stains along the bank. There's no birdsong either. The children are already pulling off their boots.\n\n", "Não há peixes mortos nem manchas escuras na margem. Também não se ouve um único pássaro. As crianças já estão tirando as botas.\n\n", "岸边没有死鱼，也没有黑斑。四下里连一声鸟叫都听不到。孩子们已经开始脱靴子了。\n\n");

            int chancesContaminado = LimitarProbabilidad(30 + (int)(CampaignManager.Instance.GetValorAlientoNegro() / CampaignManager.HorasPorPasoMapa) * 3);
            txtDescripcion.text += L("<color=#ba3fef>-15 Esperanza.</color>\n\n", "<color=#ba3fef>-15 Hope.</color>\n\n", "<color=#ba3fef>-15 de Esperança.</color>\n\n", "<color=#ba3fef>-15 希望。</color>\n\n");
            AgregarDescripcionTiradaPorcentual(chancesContaminado,
                "de contaminación (según el Aliento Negro)", "contamination risk (from the Black Breath)", "de contaminação (segundo o Respiro Negro)",
                "el agua está contaminada; -25 Civiles y -10 Esperanza.",
                "the water is contaminated; -25 Civilians and -10 Hope.",
                "a água está contaminada; -25 Civis e -10 de Esperança.",
                "el agua es segura; -1 Fatiga.",
                "the water is safe; -1 Fatigue.",
                "a água é segura; -1 de Fadiga.",
                ColorPerjuicio, ColorBeneficio, false,
                null, null, null,
            "污染概率（取决于黑息）",
            "水源已被污染；-25 平民，-10 希望。",
            "水源是安全的；-1 疲劳。",
            null);

            textBotonA.text = TRADU.i.Traducir("Negarse");

            textBotonB.text = TRADU.i.Traducir("Dejarlos");
        }
        if (ID == 9) //Riña
        {
            imRetrato.sprite = Evento009;
            txtTitulo.text = TRADU.i.Traducir("Riña");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(true);
            retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;

            participanteEvento2 = CampaignManager.Instance.ObtenerPersonajeAleatorio(new List<Personaje> { participanteEvento1 });
            retratoParticipante2.SetActive(true);
            retratoParticipante2.GetComponent<Image>().sprite = participanteEvento2.spRetrato;

            txtDescripcion.text = TRADU.i.Traducir("Un alboroto junto a los carros de los Héroes revela a <b><color=#d1006f>") + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> y <b><color=#d1006f>") + participanteEvento2.sNombre + TRADU.i.Traducir("</color></b> discutiendo tras un entrenamiento que terminó mal.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Los demás se apartan. Cada uno insiste en que tiene razón y los dos esperan tu veredicto.\n\n");
            txtDescripcion.text += L("Ninguno cede. Se hace silencio junto a los carros.\n\n", "Neither backs down. The crowd by the wagons falls silent.\n\n", "Nenhum dos dois cede. O silêncio toma conta da roda junto às carroças.\n\n", "两人互不相让，车旁的人群安静下来。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Apoya a uno de los dos. El otro sufrirá Baja Moral durante 5 días.</color>\n\n");

            textBotonA.text = "" + participanteEvento1.sNombre;

            textBotonB.text = "" + participanteEvento2.sNombre;
        }
        if (ID == 10) //Liderazgo Cuestionado
        {
            imRetrato.sprite = Evento010;
            txtTitulo.text = TRADU.i.Traducir("Liderazgo Cuestionado");

            txtDescripcion.text = TRADU.i.Traducir("Un Civil de origen noble cuestiona tu liderazgo a viva voz y afirma que él conduciría mejor a la Caravana. Sus argumentos son débiles, pero la multitud que se reúne empieza a dudar.\n\n");
            txtDescripcion.text += L("Algunos Civiles asienten. Otros se vuelven hacia ti. El noble espera tu respuesta.\n\n", "A few Civilians nod. Others turn to you. The nobleman waits for your answer.\n\n", "Alguns Civis concordam com a cabeça. Outros se viram para você. O nobre espera sua resposta.\n\n", "几名平民点头赞同，其他人转头看向你。那位贵族正等你答话。\n\n");

            int chances = LimitarProbabilidad(35 + (int)CampaignManager.Instance.GetEsperanzaActual() / 5);
            AgregarDescripcionTiradaPorcentual(chances,
                "de éxito (según la Esperanza)", "success chance (from Hope)", "de chance de sucesso (segundo a Esperança)",
                "+15 Esperanza.", "+15 Hope.", "+15 de Esperança.",
                "-20 Esperanza.", "-20 Hope.", "-20 de Esperança.",
                ColorBeneficio, ColorPerjuicio, true,
                null, null, null,
            "成功率（取决于希望）",
            "+15 希望。",
            "-20 希望。",
            null);
            txtDescripcion.text += L("<color=#ba3fef>Su familia se va y se lleva lo que había aportado: -65 Oro, -8 Civiles, -10 Esperanza.</color>\n\n", "<color=#ba3fef>His family leaves and takes back what they had put in: -65 Gold, -8 Civilians, -10 Hope.</color>\n\n", "<color=#ba3fef>A família dele vai embora e leva o que tinha investido: -65 de Ouro, -8 Civis, -10 de Esperança.</color>\n\n", "<color=#ba3fef>他的家人离开车队，带走了当初投入的一切：-65 金币，-8 平民，-10 希望。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Discurso");

            textBotonB.text = TRADU.i.Traducir("Golpear");
        }
        if (ID == 11) // Paso Precario
        {
            imRetrato.sprite = Evento007;
            txtTitulo.text = TRADU.i.Traducir("Paso Precario");

            participanteEvento1 = elegido ?? SortearSano();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            txtDescripcion.text = L("La Caravana llega a un tramo angosto de tablones flojos sobre piedra rota. Se puede cruzar, pero basta un mal paso para que alguien caiga.\n\n", "The Caravan reaches a narrow stretch of loose planks over broken rock. It can be crossed, but one bad step is enough for someone to fall.\n\n", "A Caravana chega a um trecho estreito de tábuas soltas sobre pedra partida. Dá para atravessar, mas basta um passo em falso para alguém cair.\n\n", "车队来到一段狭窄的路，碎石上铺着松动的木板。能过去，但只要一步踩错就会有人摔下去。\n\n");
            txtDescripcion.text += L("Se oye correr el agua bajo los tablones agrietados. Dar un rodeo costaría horas de marcha.\n\n", "Water rushes beneath the cracked planks. Going around would add hours to the march.\n\n", "Dá para ouvir a água correndo sob as tábuas rachadas. O desvio levaria horas.\n\n", "开裂的木板下传来流水声。绕路得多走好几个小时。\n\n");
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text += TRADU.i.Traducir("<b><color=#d1006f>") + participanteEvento1.sNombre + L("</color></b> se ofrece a ir adelante y guiar a los carros.\n\n", "</color></b> offers to go first and guide the wagons.\n\n", "</color></b> se oferece para ir na frente e guiar as carroças.\n\n", "</color></b> 主动走在前面，为车辆引路。\n\n");
            }
            else
            {
                txtDescripcion.text += L("Uno de los Héroes se ofrece a ir adelante y guiar a los carros.\n\n", "One of the Heroes offers to go first and guide the wagons.\n\n", "Um dos Heróis se oferece para ir na frente e guiar as carroças.\n\n", "一位英雄主动走在前面，为车辆引路。\n\n");
            }
            AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, ObtenerTSReflejosTotal(participanteEvento1), DificultadPasoPrecario,
                "+35 Experiencia.", "+35 Experience.", "+35 de Experiência.",
                "obtiene Herida.", "suffers an Injury.", "sofre um Ferimento.",
            "+35 经验。",
            "受到负伤。");

            txtDescripcion.text += L("<color=#ba3fef>+1 Fatiga.</color>\n\n", "<color=#ba3fef>+1 Fatigue.</color>\n\n", "<color=#ba3fef>+1 de Fadiga.</color>\n\n", "<color=#ba3fef>+1 疲劳。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Guiar el cruce");
            textBotonB.text = TRADU.i.Traducir("Rodear");
        }
        if (ID == 12) // Aire Enrarecido
        {
            imRetrato.sprite = Evento005;
            txtTitulo.text = TRADU.i.Traducir("Aire Enrarecido");

            participanteEvento1 = elegido ?? SortearSano();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            txtDescripcion.text = L("Desde una bodega medio enterrada llegan golpes y pedidos de ayuda. El aire que sale de adentro huele a moho y raspa la garganta.\n\n", "Knocking and cries for help come from a half-buried cellar. The air drifting out smells of mould and scrapes the throat.\n\n", "De um porão meio soterrado vêm batidas e pedidos de socorro. O ar que sai lá de dentro cheira a mofo e arranha a garganta.\n\n", "一座半埋在土里的地窖传出敲击声和呼救声。里面飘出的空气带着霉味，呛得人喉咙发痒。\n\n");
            txtDescripcion.text += L("Los Civiles se agolpan alrededor de la entrada, pero nadie se anima a bajar. Las voces de adentro son cada vez más débiles y la luz de las antorchas apenas alcanza los primeros escalones.\n\n", "Civilians crowd around the entrance, but no one dares go down. The voices inside grow weaker, and the torchlight barely reaches the first steps.\n\n", "Os Civis se aglomeram em volta da entrada, mas ninguém se atreve a descer. As vozes lá dentro estão cada vez mais fracas, e a luz das tochas mal alcança os primeiros degraus.\n\n", "平民们挤在入口周围，却没人敢下去。里面的声音越来越微弱，火把的光只能照到最上面几级台阶。\n\n");
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text += TRADU.i.Traducir("<b><color=#d1006f>") + participanteEvento1.sNombre + L("</color></b> puede bajar a sacar a los que sigan vivos.\n\n", "</color></b> can go down and bring out whoever is still alive.\n\n", "</color></b> pode descer e tirar quem ainda estiver vivo.\n\n", "</color></b> 可以下去，把还活着的人救出来。\n\n");
            }
            else
            {
                txtDescripcion.text += L("Uno de los Héroes puede bajar a sacar a los que sigan vivos.\n\n", "One of the Heroes can go down and bring out whoever is still alive.\n\n", "Um dos Heróis pode descer e tirar quem ainda estiver vivo.\n\n", "一位英雄可以下去，把还活着的人救出来。\n\n");
            }
            AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Fortaleza, ObtenerTSFortalezaTotal(participanteEvento1), DificultadAireEnrarecido,
                "+6-10 Civiles y +30 Experiencia.", "+6-10 Civilians and +30 Experience.", "+6-10 Civis e +30 de Experiência.",
                "Enfermo por 3 días.", "Sick for 3 days.", "Doente por 3 dias.",
            "+6-10 平民，+30 经验。",
            "患病，持续3天。");

            txtDescripcion.text += L("<color=#ba3fef>-12 Esperanza.</color>\n\n", "<color=#ba3fef>-12 Hope.</color>\n\n", "<color=#ba3fef>-12 de Esperança.</color>\n\n", "<color=#ba3fef>-12 希望。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Entrar");
            textBotonB.text = TRADU.i.Traducir("Sellarla");
        }
        if (ID == 13) // Rumor de Desbande
        {
            imRetrato.sprite = Evento010;
            txtTitulo.text = TRADU.i.Traducir("Rumor de Desbande");

            participanteEvento1 = elegido ?? SortearSano();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            txtDescripcion.text = L("De carro en carro corre el rumor de que hay peligro cerca. Cada vez que alguien lo cuenta, la amenaza parece más grave.\n\n", "Word spreads from wagon to wagon that danger is near. The threat grows with each telling.\n\n", "Corre de carroça em carroça o boato de que há perigo por perto. A ameaça cresce a cada relato.\n\n", "附近有危险的消息在车队里传开了，越传越吓人。\n\n");
            txtDescripcion.text += L("Algunas familias ya atan sus bultos y miran hacia el camino de regreso. Otras esperan a ver quién da el primer paso.\n\n", "Some families are already tying up their bundles and looking back down the road. Others wait to see who leaves first.\n\n", "Algumas famílias já amarram as trouxas e olham para o caminho de volta. Outras esperam para ver quem vai primeiro.\n\n", "有几家人已经捆好行李，望着来时的路。其他人都在等，看谁先走。\n\n");
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text += TRADU.i.Traducir("<b><color=#d1006f>") + participanteEvento1.sNombre + L("</color></b> puede salir a hablarles antes de que sea tarde.\n\n", "</color></b> can go and talk to them before it is too late.\n\n", "</color></b> pode ir falar com eles antes que seja tarde.\n\n", "</color></b> 可以趁事态失控前出面安抚众人。\n\n");
            }
            else
            {
                txtDescripcion.text += L("Uno de los Héroes puede salir a hablarles antes de que sea tarde.\n\n", "One of the Heroes can go and talk to them before it is too late.\n\n", "Um dos Heróis pode ir falar com eles antes que seja tarde.\n\n", "一位英雄可以趁事态失控前出面安抚众人。\n\n");
            }
            AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Mental, ObtenerTSMentalTotal(participanteEvento1), DificultadRumorDeDesbande,
                "+35 Experiencia y +4 Esperanza.", "+35 Experience and +4 Hope.", "+35 de Experiência e +4 de Esperança.",
                "Baja Moral por 72 h y -10 Esperanza.", "Low Morale for 72 h and -10 Hope.", "Moral Baixa por 72 h e -10 de Esperança.",
            "+35 经验，+4 希望。",
            "低落士气，持续72小时，-10 希望。");

            txtDescripcion.text += L("<color=#ba3fef>-10 Esperanza.</color>\n\n", "<color=#ba3fef>-10 Hope.</color>\n\n", "<color=#ba3fef>-10 de Esperança.</color>\n\n", "<color=#ba3fef>-10 希望。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Hablar");
            textBotonB.text = TRADU.i.Traducir("Imponer silencio");
        }
        if (ID == 14) // Vado Traicionero
        {
            imRetrato.sprite = Evento008;
            txtTitulo.text = TRADU.i.Traducir("Vado Traicionero");

            participanteEvento1 = elegido ?? SortearSano();
            // Sólo para eventos que ya contemplan la alternativa sin segundo héroe.
            participanteEvento2 = segundo ?? SortearSano(participanteEvento1);
            retratoParticipante1.SetActive(participanteEvento1 != null);
            retratoParticipante2.SetActive(participanteEvento2 != null);
            txtDescripcion.text = L("Desde lejos la corriente parece mansa, pero apenas entran los primeros carros se nota que el fondo resbala y el agua tira fuerte.\n\n", "From a distance the current looks calm, but as soon as the first wagons roll in, the bottom proves slippery and the water pulls hard.\n\n", "De longe a correnteza parece mansa, mas assim que as primeiras carroças entram fica claro que o fundo escorrega e a água puxa forte.\n\n", "远看水流平缓，可头几辆车一下水，就发现河底湿滑，水流冲得很猛。\n\n");
            txtDescripcion.text += L("Los bueyes se resisten y uno de los carros ya se inclina peligrosamente. Del otro lado, la orilla parece cerca, pero cada paso en el agua helada se vuelve más difícil.\n\n", "The oxen balk, and one of the wagons is already tilting dangerously. The far bank looks close, but every step in the icy water grows harder.\n\n", "Os bois resistem e uma das carroças já se inclina perigosamente. Do outro lado, a margem parece perto, mas cada passo na água gelada fica mais difícil.\n\n", "役牛不肯往前，有一辆车已经危险地倾斜了。对岸看着不远，可在冰冷的河水里，每走一步都更加艰难。\n\n");
            txtDescripcion.text += L("Alguien tiene que meterse al agua y guiar a los bueyes.\n\n", "Someone has to wade in and lead the oxen across.\n\n", "Alguém precisa entrar na água e guiar os bois.\n\n", "得有人下水牵着役牛过河。\n\n");
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, ObtenerTSReflejosTotal(participanteEvento1), DificultadVadoTraicionero,
                    "+40 Experiencia.", "+40 Experience.", "+40 de Experiência.",
                    "Herida y -1 Buey.", "Injury and -1 Ox.", "Ferimento e -1 Boi.",
            "+40 经验。",
            "负伤，-1 役牛。");
            }

            if (participanteEvento2 != null)
            {
                retratoParticipante2.GetComponent<Image>().sprite = participanteEvento2.spRetrato;
                AgregarDescripcionTiradaD20(participanteEvento2, TipoTiradaEvento.Reflejos, ObtenerTSReflejosTotal(participanteEvento2), DificultadVadoTraicionero,
                    "+40 Experiencia.", "+40 Experience.", "+40 de Experiência.",
                    "Herida y -1 Buey.", "Injury and -1 Ox.", "Ferimento e -1 Boi.",
            "+40 经验。",
            "负伤，-1 役牛。");
                textBotonA.text = participanteEvento1 != null ? participanteEvento1.sNombre : L("Héroe 1", "Hero 1", "Herói 1", "英雄 1");
                textBotonB.text = participanteEvento2.sNombre;
            }
            else
            {
                txtDescripcion.text += L("<color=#ba3fef>Retraso de 5 horas.</color>\n\n", "<color=#ba3fef>5-hour delay.</color>\n\n", "<color=#ba3fef>Atraso de 5 horas.</color>\n\n", "<color=#ba3fef>延误5小时。</color>\n\n");
                textBotonA.text = TRADU.i.Traducir("Cruzar");
                textBotonB.text = TRADU.i.Traducir("Rodear");
            }
        }
        if (ID == 15) // Carro Encajado
        {
            imRetrato.sprite = Evento007;
            txtTitulo.text = TRADU.i.Traducir("Carro Encajado");

            participanteEvento1 = elegido ?? SortearSano();
            // Sólo para eventos que ya contemplan la alternativa sin segundo héroe.
            participanteEvento2 = segundo ?? SortearSano(participanteEvento1);
            retratoParticipante1.SetActive(participanteEvento1 != null);
            retratoParticipante2.SetActive(participanteEvento2 != null);
            txtDescripcion.text = L("Un carro quedó trabado entre piedras y barro seco. Si no lo sacan pronto, toda la columna se frena detrás.\n\n", "A wagon is wedged between rocks and dried mud. If it is not freed soon, the whole column stalls behind it.\n\n", "Uma carroça ficou presa entre pedras e barro seco. Se não a tirarem logo, a coluna inteira para atrás dela.\n\n", "一辆车卡在石头和干泥之间。不赶紧弄出来，整支队伍都得堵在后面。\n\n");
            txtDescripcion.text += L("Ni las palancas ni las cuerdas han movido la rueda. Detrás del carro ya se amontonan los demás.\n\n", "Neither ropes nor levers have budged the wheel. Wagons are already backing up behind it.\n\n", "Nem as cordas nem as alavancas conseguiram mover a roda. As outras carroças já se acumulam atrás dela.\n\n", "用绳子拉、拿杠杆撬，车轮还是纹丝不动。后面的车已经堵成一片。\n\n");
            txtDescripcion.text += L("Hace falta fuerza para moverlo sin lastimarse.\n\n", "It takes strength to move it without getting hurt.\n\n", "É preciso força para movê-la sem se machucar.\n\n", "得有足够的力气，才能推动它而不受伤。\n\n");
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Fortaleza, ObtenerTSFortalezaTotal(participanteEvento1), DificultadCarroEncajado,
                    "+35 Experiencia y +3 Esperanza.", "+35 Experience and +3 Hope.", "+35 de Experiência e +3 de Esperança.",
                    "Herida y +1 Fatiga.", "Injury and +1 Fatigue.", "Ferimento e +1 de Fadiga.",
            "+35 经验，+3 希望。",
            "负伤，+1 疲劳。");
            }

            if (participanteEvento2 != null)
            {
                retratoParticipante2.GetComponent<Image>().sprite = participanteEvento2.spRetrato;
                AgregarDescripcionTiradaD20(participanteEvento2, TipoTiradaEvento.Fortaleza, ObtenerTSFortalezaTotal(participanteEvento2), DificultadCarroEncajado,
                    "+35 Experiencia y +3 Esperanza.", "+35 Experience and +3 Hope.", "+35 de Experiência e +3 de Esperança.",
                    "Herida y +1 Fatiga.", "Injury and +1 Fatigue.", "Ferimento e +1 de Fadiga.",
            "+35 经验，+3 希望。",
            "负伤，+1 疲劳。");
                textBotonA.text = participanteEvento1 != null ? participanteEvento1.sNombre : L("Héroe 1", "Hero 1", "Herói 1", "英雄 1");
                textBotonB.text = participanteEvento2.sNombre;
            }
            else
            {
                txtDescripcion.text += L("<color=#ba3fef>+1 Fatiga.</color>\n\n", "<color=#ba3fef>+1 Fatigue.</color>\n\n", "<color=#ba3fef>+1 de Fadiga.</color>\n\n", "<color=#ba3fef>+1 疲劳。</color>\n\n");
                textBotonA.text = TRADU.i.Traducir("Empujarlo");
                textBotonB.text = TRADU.i.Traducir("Descargarlo");
            }
        }
        if (ID == 82) //Bestias Aterradas
        {
            imRetrato.sprite = Evento008;
            txtTitulo.text = TRADU.i.Traducir("Bestias Aterradas");

            participanteEvento1 = elegido ?? SortearSano();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            if (participanteEvento1) retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
            int tsReflejos = ObtenerTSReflejosTotal(participanteEvento1);

            txtDescripcion.text = L("Un grupo de bestias enloquecidas por el humo sale de entre los árboles quemados y cruza el camino a la carrera.\n\n", "A pack of beasts, maddened by the smoke, bursts out of the burnt trees and charges across the road.\n\n", "Um bando de feras, enlouquecidas pela fumaça, sai das árvores queimadas e atravessa o caminho em disparada.\n\n", "一群被浓烟逼疯的野兽从焦黑的树林里冲出来，横穿道路狂奔而过。\n\n");
            txtDescripcion.text += L("Los bueyes se encabritan. Si nadie los sujeta, van a arrastrar los carros.\n\n", "The oxen rear. If no one holds them, they will drag the wagons off.\n\n", "Os bois empinam. Se ninguém os segurar, vão arrastar as carroças.\n\n", "役牛受惊乱跳。要是没人拉住，它们会把车拖走。\n\n");
            txtDescripcion.text += L("Los carreteros tiran de las riendas con todas sus fuerzas, pero los animales tienen los ojos en blanco y no responden a nada. Hay que actuar antes de que alguien termine bajo las ruedas.\n\n", "The wagoners haul on the reins with all their strength, but the animals' eyes are rolling and they respond to nothing. Someone has to act before a person ends up under the wheels.\n\n", "Os carroceiros puxam as rédeas com toda a força, mas os animais estão com os olhos revirados e não respondem a nada. É preciso agir antes que alguém acabe debaixo das rodas.\n\n", "车夫们拼尽全力拉住缰绳，可牲口们双眼翻白，对什么都没有反应。必须在有人被卷进车轮之前采取行动。\n\n");
            AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, tsReflejos, DificultadBestiasAterradas,
                "+40 Experiencia.", "+40 Experience.", "+40 de Experiência.",
                "-2 Bueyes.", "-2 Oxen.", "-2 Bois.",
            "+40 经验。",
            "-2 役牛。");
            txtDescripcion.text += L("<color=#ba3fef>Retraso de 5 horas.</color>\n\n", "<color=#ba3fef>5-hour delay.</color>\n\n", "<color=#ba3fef>Atraso de 5 horas.</color>\n\n", "<color=#ba3fef>延误5小时。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Contenerlos");
            textBotonB.text = TRADU.i.Traducir("Apartarse");
        }
        if (ID == 83) //Fuego en la Retaguardia
        {
            imRetrato.sprite = Evento001;
            txtTitulo.text = TRADU.i.Traducir("Fuego en la Retaguardia");

            txtDescripcion.text = L("Detrás de la Caravana se reaviva un foco de incendio y el viento empuja las llamas hacia los últimos carros.\n\n", "A fire flares up again behind the Caravan, and the wind pushes the flames toward the rear wagons.\n\n", "Um foco de incêndio volta a arder atrás da Caravana, e o vento empurra as chamas para as últimas carroças.\n\n", "车队后方的一处火头又烧了起来，风把火焰推向队尾的车辆。\n\n");
            txtDescripcion.text += L("Hay gritos, los bueyes tironean y parte de la carga empieza a humear.\n\n", "People shout, the oxen strain at their yokes and some of the cargo starts to smoke.\n\n", "Há gritos, os bois puxam as cangas e parte da carga começa a fumegar.\n\n", "人们惊叫，役牛拼命拉扯，部分货物开始冒烟。\n\n");
            txtDescripcion.text += L("Las chispas caen sobre las lonas. Apenas queda tiempo para decidir qué salvar.\n\n", "Sparks land on the wagon covers. There's barely time to choose what to save.\n\n", "Faíscas caem sobre as lonas. Mal dá tempo de escolher o que salvar.\n\n", "火星落在篷布上。得赶快决定抢救什么。\n\n");
            txtDescripcion.text += L("<color=#ba3fef>-15 Suministros, +3 Esperanza.</color>\n\n", "<color=#ba3fef>-15 Supplies, +3 Hope.</color>\n\n", "<color=#ba3fef>-15 Suprimentos, +3 de Esperança.</color>\n\n", "<color=#ba3fef>-15 补给，+3 希望。</color>\n\n");
            txtDescripcion.text += L("<color=#ba3fef>-15-25 Materiales.</color>\n\n", "<color=#ba3fef>-15-25 Materials.</color>\n\n", "<color=#ba3fef>-15-25 Materiais.</color>\n\n", "<color=#ba3fef>-15-25 材料。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Apagarlo");
            textBotonB.text = TRADU.i.Traducir("Abandonar carga");
        }
        if (ID == 84) // Tambores en la Niebla
        {
            imRetrato.sprite = Evento010;
            txtTitulo.text = TRADU.i.Traducir("Tambores en la Niebla");

            txtDescripcion.text = L("Entre la niebla suenan tambores. Nadie sabe de dónde vienen.\n\n", "Drums sound through the fog. No one can tell where they come from.\n\n", "Tambores soam em meio à névoa. Ninguém sabe de onde vêm.\n\n", "雾中传来鼓声，没人知道是从哪儿来的。\n\n");
            txtDescripcion.text += L("Los Civiles miran a todos lados y se pegan a los carros.\n\n", "The Civilians glance in every direction and huddle close to the wagons.\n\n", "Os Civis olham para todos os lados e se encostam nas carroças.\n\n", "平民们四下张望，紧紧挨着车辆。\n\n");
            txtDescripcion.text += L("Los golpes son lentos y regulares. A ratos suenan delante de la columna y, al poco tiempo, a sus espaldas. Los guías piden silencio.\n\n", "The beat is slow and steady. One moment it comes from ahead of the column, the next from behind. The guides call for silence.\n\n", "As batidas são lentas e ritmadas. Ora vêm da frente da coluna, ora de trás. Os guias pedem silêncio.\n\n", "鼓点缓慢而有节奏，忽而在队伍前方响起，忽而又转到身后。向导示意大家安静。\n\n");
            txtDescripcion.text += L("<color=#ba3fef>+1 Fatiga.</color>\n\n", "<color=#ba3fef>+1 Fatigue.</color>\n\n", "<color=#ba3fef>+1 de Fadiga.</color>\n\n", "<color=#ba3fef>+1 疲劳。</color>\n\n");
            txtDescripcion.text += L("<color=#ba3fef>Retraso de 5 horas.</color>\n\n", "<color=#ba3fef>5-hour delay.</color>\n\n", "<color=#ba3fef>Atraso de 5 horas.</color>\n\n", "<color=#ba3fef>延误5小时。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Apurar el paso");
            textBotonB.text = TRADU.i.Traducir("Esperar");
        }
        if (ID == 85) // Hielo Quebradizo
        {
            imRetrato.sprite = Evento007;
            txtTitulo.text = TRADU.i.Traducir("Hielo Quebradizo");

            participanteEvento1 = elegido ?? SortearSano();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text = TRADU.i.Traducir("Un tramo helado del camino cruje bajo el peso de la Caravana. ") + "<b><color=#d1006f>" + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> puede intentar guiar el cruce antes de que el hielo ceda.\n\n");
            }
            else
            {
                txtDescripcion.text = TRADU.i.Traducir("Un tramo helado del camino cruje bajo el peso de la Caravana. Uno de los Héroes puede intentar guiar el cruce antes de que el hielo ceda.\n\n");
            }
            txtDescripcion.text += L("Bajo la capa blanca se adivina agua oscura que corre despacio. Cada carro que avanza arranca un chasquido nuevo, y los Civiles se aferran a las barandas sin atreverse a respirar fuerte.\n\n", "Beneath the white crust, dark water can be glimpsed flowing slowly. Every wagon that rolls forward draws a fresh crack, and the Civilians cling to the rails without daring to breathe too hard.\n\n", "Sob a camada branca se adivinha água escura correndo devagar. Cada carroça que avança arranca um novo estalo, e os Civis se agarram às bordas sem ousar respirar forte.\n\n", "白色的冰层下隐约可见暗色的水在缓缓流动。每有一辆车往前挪，就传来一声新的脆响，平民们紧抓着车栏，连大气都不敢出。\n\n");
            AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, ObtenerTSReflejosTotal(participanteEvento1), DificultadHieloQuebradizo,
                "+40 Experiencia.", "+40 Experience.", "+40 de Experiência.",
                "obtiene Herida.", "suffers an Injury.", "sofre um Ferimento.",
            "+40 经验。",
            "受到负伤。");

            txtDescripcion.text += L("<color=#ba3fef>Retraso de 5 horas.</color>\n\n", "<color=#ba3fef>5-hour delay.</color>\n\n", "<color=#ba3fef>Atraso de 5 horas.</color>\n\n", "<color=#ba3fef>延误5小时。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Cruzar");
            textBotonB.text = TRADU.i.Traducir("Rodear");
        }
        if (ID == 86) // Efigies del Paso
        {
            imRetrato.sprite = Evento001;
            txtTitulo.text = TRADU.i.Traducir("Efigies del Paso");

            txtDescripcion.text = TRADU.i.Traducir("A los costados del camino aparecen varias efigies Kale'Tav clavadas en la nieve, adornadas con huesos, plumas y telas endurecidas por el hielo.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Aunque nadie se acerque, su sola presencia alcanza para inquietar a la Caravana.\n\n");
            txtDescripcion.text += L("Algunos Civiles evitan mirarlas, otros murmuran plegarias al pasar. El viento hace sonar los huesos entre sí como si las efigies hablaran.\n\n", "Some Civilians avoid looking at them; others murmur prayers as they pass. The wind knocks the bones together as if the effigies were speaking.\n\n", "Alguns Civis evitam olhar para elas, outros murmuram preces ao passar. O vento faz os ossos baterem uns nos outros, como se as efígies falassem.\n\n", "有些平民刻意不去看它们，也有人经过时低声祈祷。风吹得骨头相互碰撞，仿佛那些人偶在说话。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>-6 Esperanza</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 87) // Partida de Caza
        {
            imRetrato.sprite = Evento005;
            txtTitulo.text = TRADU.i.Traducir("Partida de Caza");

            txtDescripcion.text = L("Entre las rocas asoman figuras encapuchadas que desaparecen enseguida. Es una partida de caza Kale'Tav.\n\n", "Hooded figures show themselves among the rocks and vanish just as fast. It is a Kale'Tav hunting party.\n\n", "Figuras encapuzadas surgem entre as rochas e somem logo em seguida. É um grupo de caça Kale'Tav.\n\n", "岩石间闪过几个戴兜帽的身影，转眼就不见了。是凯尔塔夫的狩猎队。\n\n");
            txtDescripcion.text += L("De vez en cuando asoma una capucha en lo alto de la cornisa. Por más que apuren a los bueyes, los cazadores mantienen la distancia.\n\n", "Every so often a hood appears on the ridge. However hard the drivers push the oxen, the hunters keep pace.\n\n", "De vez em quando, um capuz aparece no alto da encosta. Por mais que os carroceiros apressem os bois, os caçadores mantêm a mesma distância.\n\n", "山崖上不时露出一顶兜帽。车夫再怎么催牛加速，猎手们和车队之间的距离始终没变。\n\n");
            txtDescripcion.text += L("<color=#d8a205>Comenzará una batalla.</color>\n\n", "<color=#d8a205>A battle will begin.</color>\n\n", "<color=#d8a205>Uma batalha começará.</color>\n\n", "<color=#d8a205>将开始一场战斗。</color>\n\n");
            txtDescripcion.text += L("<color=#ba3fef>+1 Fatiga, -3 Esperanza.</color>\n\n", "<color=#ba3fef>+1 Fatigue, -3 Hope.</color>\n\n", "<color=#ba3fef>+1 de Fadiga, -3 de Esperança.</color>\n\n", "<color=#ba3fef>+1 疲劳，-3 希望。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Prepararse");
            textBotonB.text = TRADU.i.Traducir("Esconder a los Civiles");
        }
        if (ID == 88) // Frío Hasta los Huesos
        {
            imRetrato.sprite = Evento005;
            txtTitulo.text = TRADU.i.Traducir("Frío Hasta los Huesos");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text = "<b><color=#d1006f>" + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> soporta el avance como puede, pero el frío del Paso termina calándole más de la cuenta.\n\n");
            }
            else
            {
                txtDescripcion.text = TRADU.i.Traducir("Uno de los Héroes soporta el avance como puede, pero el frío del Paso termina calándole más de la cuenta.\n\n");
            }
            txtDescripcion.text += L("Tiene los labios morados y los dedos tan rígidos que apenas puede sujetar el arma. Bajo las mantas sigue temblando.\n\n", "Their lips are blue, their fingers too stiff to grip a weapon. Even under the blankets, they shiver.\n\n", "Os lábios estão roxos e os dedos tão rígidos que mal consegue segurar a arma. Mesmo sob as mantas, continua tremendo.\n\n", "这名英雄嘴唇发紫，手指僵得几乎握不住武器，裹着毯子还在发抖。\n\n");

            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>Estado Enfermo durante 3 días.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 89) // Tótem de Guerra
        {
            imRetrato.sprite = Evento010;
            txtTitulo.text = TRADU.i.Traducir("Tótem de Guerra");

            txtDescripcion.text = TRADU.i.Traducir("La Caravana encuentra un tótem recién erigido, cubierto con sangre seca y cintas agitadas por el viento.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Los Civiles reconocen la advertencia. Los Kale'Tav defienden estas tierras.\n\n");
            txtDescripcion.text += L("Las madres llaman a los niños de vuelta a los carros y nadie se atreve a tocar el tótem, como si mirarlo fuera suficiente para atraer a quienes lo levantaron.\n\n", "Mothers call their children back to the wagons and no one dares touch the totem, as if merely looking at it were enough to draw those who raised it.\n\n", "As mães chamam as crianças de volta às carroças e ninguém ousa tocar no totem, como se olhar para ele bastasse para atrair quem o ergueu.\n\n", "母亲们把孩子叫回车上，谁也不敢碰那根图腾，仿佛光是看着它，就会把立起它的人招来。\n\n");
            txtDescripcion.text += KaleTavRituales.FuerzaActual < KaleTavRituales.FuerzaMaxima
                ? TRADU.i.Traducir("<color=#ba3fef><b>La Fuerza Kale'Tav aumenta en 1. -3 Esperanza.</b></color>")
                : "<color=#ba3fef><b>" + BitacoraTextos.T("-3 Esperanza.", "-3 Hope.", "-3 Esperança.", "-3 希望。") + "</b></color>";

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 90) // Golpes Bajo el Empedrado
        {
            imRetrato.sprite = Evento010;
            txtTitulo.text = TRADU.i.Traducir("Golpes Bajo el Empedrado");

            txtDescripcion.text = L("Debajo del empedrado se oyen golpes sordos, como si algo enorme tanteara el camino desde abajo.\n\n", "Dull blows sound beneath the cobbles, as if something huge were feeling its way along the road from below.\n\n", "Batidas surdas soam sob o calçamento, como se algo enorme tateasse o caminho por baixo.\n\n", "石板路下传来沉闷的撞击声，仿佛有什么庞然大物在地下摸索着道路。\n\n");
            txtDescripcion.text += L("Nada sale a la superficie, pero nadie vuelve a caminar tranquilo.\n\n", "Nothing comes up, but no one walks easy after that.\n\n", "Nada sobe à superfície, mas ninguém volta a caminhar tranquilo.\n\n", "最终什么也没钻出来，但再也没人能安心赶路了。\n\n");
            txtDescripcion.text += L("Los bueyes se niegan a pisar ciertas piedras. Los Civiles caminan pegados a los carros, sin apartar la vista del suelo.\n\n", "The oxen refuse to set foot on certain stones. The Civilians stay close to the wagons, eyes on the ground.\n\n", "Os bois se recusam a pisar em certas pedras. Os Civis andam junto às carroças sem tirar os olhos do chão.\n\n", "役牛碰到某些石板就不肯落蹄。平民们紧挨着车走，眼睛一直盯着地面。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>+1 Fatiga, -4 Esperanza</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 91) // Brecha en la Calzada
        {
            imRetrato.sprite = Evento007;
            txtTitulo.text = TRADU.i.Traducir("Brecha en la Calzada");

            participanteEvento1 = elegido ?? SortearSano();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            txtDescripcion.text = TRADU.i.Traducir("La calzada se hundió. Entre los carros volcados y las zanjas apenas queda espacio para pasar.\n\n");
            txtDescripcion.text += L("Entre los bultos abandonados, una rueda todavía gira al viento.\n\n", "A wheel still turns in the wind among the abandoned bundles.\n\n", "Entre os volumes abandonados, uma roda ainda gira ao vento.\n\n", "散落的行李间，一个车轮还在风中打转。\n\n");
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text += "<b><color=#d1006f>" + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> puede intentar guiar a la Caravana por el borde de la brecha.\n\n");
            }
            else
            {
                txtDescripcion.text += TRADU.i.Traducir("Uno de los Héroes puede intentar guiar a la Caravana por el borde de la brecha.\n\n");
            }
            AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, ObtenerTSReflejosTotal(participanteEvento1), DificultadBrechaEnLaCalzada,
                "+40 Experiencia.", "+40 Experience.", "+40 de Experiência.",
                "obtiene Herida.", "suffers an Injury.", "sofre um Ferimento.",
            "+40 经验。",
            "受到负伤。");

            txtDescripcion.text += L("<color=#ba3fef>+1 Fatiga.</color>\n\n", "<color=#ba3fef>+1 Fatigue.</color>\n\n", "<color=#ba3fef>+1 de Fadiga.</color>\n\n", "<color=#ba3fef>+1 疲劳。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Guiar el cruce");
            textBotonB.text = TRADU.i.Traducir("Rodear la brecha");
        }
        if (ID == 92) // Ecos en el Pozo
        {
            imRetrato.sprite = Evento005;
            txtTitulo.text = TRADU.i.Traducir("Ecos en el Pozo");

            txtDescripcion.text = L("De la boca de un pozo viejo suben gritos cortados y un ruido de uñas contra la piedra.\n\n", "Broken screams and the scrape of nails on stone rise from the mouth of an old well.\n\n", "Da boca de um poço velho sobem gritos entrecortados e um som de unhas raspando a pedra.\n\n", "一口老井的井口传出断断续续的惨叫，还有指甲刮擦石头的声音。\n\n");
            txtDescripcion.text += L("Desde arriba no se ve nada, pero algo se mueve allá abajo.\n\n", "Nothing can be seen from above, but something is moving down there.\n\n", "De cima não se vê nada, mas algo se mexe lá embaixo.\n\n", "从上面什么也看不见，但下面确实有东西在动。\n\n");
            txtDescripcion.text += L("Los Civiles retroceden. Entre los gritos, algunos distinguen un nombre.\n\n", "The Civilians step back from the well. A few of them make out a name amid the screams.\n\n", "Os Civis se afastam do poço. Em meio aos gritos, alguns distinguem um nome.\n\n", "平民们从井边退开。几个人在尖叫声中听见了一个名字。\n\n");
            txtDescripcion.text += L("<color=#d8a205>Comenzará una batalla.</color>\n\n", "<color=#d8a205>A battle will begin.</color>\n\n", "<color=#d8a205>Uma batalha começará.</color>\n\n", "<color=#d8a205>将开始一场战斗。</color>\n\n");
            txtDescripcion.text += L("<color=#ba3fef>-5 Esperanza.</color>\n\n", "<color=#ba3fef>-5 Hope.</color>\n\n", "<color=#ba3fef>-5 de Esperança.</color>\n\n", "<color=#ba3fef>-5 希望。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Investigar");
            textBotonB.text = TRADU.i.Traducir("Seguir");
        }
        if (ID == 93) // Campanas sin Torre
        {
            imRetrato.sprite = Evento001;
            txtTitulo.text = TRADU.i.Traducir("Campanas sin Torre");

            txtDescripcion.text = TRADU.i.Traducir("En algún lugar de Nedukazal repican las campanas de alarma. Desde el camino no se ve ninguna torre.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("El eco rebota entre casas y corrales vacíos. ¿Queda alguien que pueda oírlas?\n\n");
            txtDescripcion.text += L("Las campanas callan. La caravana se queda a la escucha.\n\n", "The bells fall silent. The caravan stops to listen.\n\n", "Os sinos se calam. A caravana para e escuta.\n\n", "钟声停了。车队驻足倾听。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>-6 Esperanza</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 94) // Acecho en los Tejados
        {
            imRetrato.sprite = Evento002;
            txtTitulo.text = TRADU.i.Traducir("Acecho en los Tejados");

            txtDescripcion.text = L("Sobre los tejados y las tapias cruzan sombras rápidas que desaparecen antes de que alguien pueda apuntarles.\n\n", "Quick shadows cross the rooftops and walls, gone before anyone can take aim.\n\n", "Sombras rápidas cruzam os telhados e os muros e somem antes que alguém consiga mirar.\n\n", "迅捷的黑影掠过屋顶和墙头，还没等人瞄准就消失了。\n\n");
            txtDescripcion.text += L("A veces se oye una teja que cae o un roce contra la madera, siempre un poco más cerca de los carros. Los Civiles caminan con la vista en alto, y los guardias apenas parpadean. Lo que sea que está allá arriba está esperando un descuido.\n\n", "Now and then a tile falls or something scrapes against wood, always a little closer to the wagons. The Civilians walk with their eyes raised, and the guards barely blink. Whatever is up there is waiting for a mistake.\n\n", "Às vezes se ouve uma telha caindo ou um roçar contra a madeira, sempre um pouco mais perto das carroças. Os Civis caminham olhando para cima, e os guardas mal piscam. Seja o que for que está lá em cima, está esperando um descuido.\n\n", "不时传来瓦片掉落或擦过木头的声音，而且总是离车队更近一点。平民们仰着头走路，守卫们几乎不敢眨眼。上面不管是什么东西，都在等着有人疏忽。\n\n");
            txtDescripcion.text += L("<color=#ba3fef>+1 Fatiga.</color>\n\n", "<color=#ba3fef>+1 Fatigue.</color>\n\n", "<color=#ba3fef>+1 de Fadiga.</color>\n\n", "<color=#ba3fef>+1 疲劳。</color>\n\n");
            txtDescripcion.text += L("<color=#ba3fef>Algunos se quedan atrás: -3 Civiles, -4 Esperanza.</color>\n\n", "<color=#ba3fef>Some fall behind: -3 Civilians, -4 Hope.</color>\n\n", "<color=#ba3fef>Alguns ficam para trás: -3 Civis, -4 de Esperança.</color>\n\n", "<color=#ba3fef>有人掉了队：-3 平民，-4 希望。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Cerrar filas");
            textBotonB.text = TRADU.i.Traducir("Apurar el paso");
        }
        if (ID == 95) // Puerta Astillada
        {
            imRetrato.sprite = Evento006;
            txtTitulo.text = TRADU.i.Traducir("Puerta Astillada");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            txtDescripcion.text = TRADU.i.Traducir("Tras una puerta atrancada, la Caravana encuentra un refugio improvisado que no resistió el ataque.\n\n");
            txtDescripcion.text += L("Hay mantas revueltas, cuencos volcados y un juguete de madera tirado junto a la puerta.\n\n", "There are tangled blankets, overturned bowls and a wooden toy lying by the door.\n\n", "Há mantas reviradas, tigelas viradas e um brinquedo de madeira caído junto à porta.\n\n", "毯子被扯得乱七八糟，碗翻倒在地，门边还丢着一个木头玩具。\n\n");
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text += "<b><color=#d1006f>" + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> se queda mirando en silencio las marcas de garras en la madera y los restos del forcejeo.\n\n");
            }
            else
            {
                txtDescripcion.text += TRADU.i.Traducir("Uno de los Héroes se queda mirando en silencio las marcas de garras en la madera y los restos del forcejeo.\n\n");
            }

            txtDescripcion.text += TRADU.i.Traducir("Cuando vuelven al camino, la imagen sigue pesándole.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>Obtiene Baja Moral por 3 días.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 81) //Cenizas en el Camino
        {
            imRetrato.sprite = Evento001;
            txtTitulo.text = TRADU.i.Traducir("Cenizas en el Camino");

            txtDescripcion.text = L("Una ráfaga caliente levanta una nube de ceniza alrededor de la Caravana.\n", "A hot gust raises a cloud of ash around the Caravan.\n", "Uma rajada quente levanta uma nuvem de cinzas ao redor da Caravana.\n", "一阵热风在车队周围卷起漫天灰烬。\n");
            txtDescripcion.text += L("Los Civiles se tapan la cara como pueden y los bueyes no quieren avanzar.\n\n", "The Civilians cover their faces as best they can, and the oxen refuse to move.\n\n", "Os Civis cobrem o rosto como podem, e os bois se recusam a avançar.\n\n", "平民们尽力捂住口鼻，役牛也不肯再往前走。\n\n");
            txtDescripcion.text += L("La ceniza se mete en los ojos, en la comida y en el agua de los barriles. Los guías apenas distinguen el camino y la columna avanza a tientas, con las manos apoyadas en los carros para no perderse.\n\n", "The ash gets into eyes, food and the water barrels. The guides can barely make out the road, and the column gropes forward, hands on the wagons so no one gets lost.\n\n", "A cinza entra nos olhos, na comida e na água dos barris. Os guias mal distinguem o caminho e a coluna avança às cegas, com as mãos apoiadas nas carroças para ninguém se perder.\n\n", "灰烬钻进眼睛，落进食物和水桶里。向导们几乎看不清道路，队伍只能摸索着前进，人们把手搭在车上，以免走散。\n\n");
            txtDescripcion.text += L("<color=#ba3fef>Retraso de 5 horas.</color>\n\n", "<color=#ba3fef>5-hour delay.</color>\n\n", "<color=#ba3fef>Atraso de 5 horas.</color>\n\n", "<color=#ba3fef>延误5小时。</color>\n\n");
            txtDescripcion.text += L("<color=#ba3fef>-5 Esperanza, +1 Fatiga.</color>\n\n", "<color=#ba3fef>-5 Hope, +1 Fatigue.</color>\n\n", "<color=#ba3fef>-5 de Esperança, +1 de Fadiga.</color>\n\n", "<color=#ba3fef>-5 希望，+1 疲劳。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Esperar");
            textBotonB.text = TRADU.i.Traducir("Seguir");
        }

        // EVENTOS DE NODO BUENOS GENERICOS  201-280 Hechos: 10/80
        if (ID == 201) // Destello Esperanzador
        {
            imRetrato.sprite = Evento201;
            txtTitulo.text = TRADU.i.Traducir("Destello Esperanzador");

            txtDescripcion.text = TRADU.i.Traducir("Durante la noche, una luz clara brilla en el horizonte, hacia el puerto. Sea una señal o una casualidad, basta para devolver algo de fe a la Caravana.\n\n");
            txtDescripcion.text += L("Los que estaban de guardia despiertan a los demás para que lo vean. Durante un rato, nadie habla de muertos ni de hambre, solo de lo que harán al llegar.\n\n", "Those on watch wake the others so they can see it. For a while, no one talks of the dead or of hunger, only of what they will do when they arrive.\n\n", "Os que estavam de guarda acordam os outros para que vejam. Por um tempo, ninguém fala de mortos nem de fome, só do que farão ao chegar.\n\n", "守夜的人把其他人叫醒，让他们也来看看。有那么一阵子，没人再提死者和饥饿，大家只谈论到了之后要做些什么。\n\n");

            //El efecto de los eventos se aplica al apretar el boton de salir o de opcion
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>+15 Esperanza</b></color>");

            botonA.SetActive(false);

            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 202) // Risotadas en la Caravana
        {
            imRetrato.sprite = Evento202;
            txtTitulo.text = TRADU.i.Traducir("Risotadas en la Caravana");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(true);
            retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;

            participanteEvento2 = CampaignManager.Instance.ObtenerPersonajeAleatorio(new List<Personaje> { participanteEvento1 });
            retratoParticipante2.SetActive(true);
            retratoParticipante2.GetComponent<Image>().sprite = participanteEvento2.spRetrato;

            txtDescripcion.text = TRADU.i.Traducir("Durante la noche, <b><color=#d1006f>") + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> y <b><color=#d1006f>") + participanteEvento2.sNombre + L("</color></b> se ponen a contar anécdotas con algunos Civiles, y al rato las risas se oyen en toda la Caravana.\n", "</color></b> start swapping stories with some Civilians, and soon the laughter carries through the whole Caravan.\n", "</color></b> começam a contar histórias com alguns Civis, e logo as risadas se ouvem por toda a Caravana.\n", "</color></b> 和几位平民聊起了往事，没过多久，整个车队都能听到笑声。\n");
            txtDescripcion.text += L("Por un rato, nadie piensa en lo que viene.\n\n", "For a while, no one thinks about what lies ahead.\n\n", "Por um tempo, ninguém pensa no que vem pela frente.\n\n", "有那么一会儿，没人去想前路如何。\n\n");
            txtDescripcion.text += L("Hasta los guardias se acercan a escuchar. Por una noche, la Caravana suena como un pueblo en día de fiesta.\n\n", "Even the guards come over to listen. For one night, the Caravan sounds like a village celebrating a feast day.\n\n", "Até os guardas se aproximam para ouvir. Por uma noite, a Caravana soa como um povoado em festa.\n\n", "连守卫也凑过来听。这一夜，车队里热闹得像村里过节一样。\n\n");

            //El efecto de los eventos se aplica al apretar el boton de salir o de opcion
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>+5 Esperanza</b>\n\n</color>");
            txtDescripcion.text += "<color=#a0e812><b>" + participanteEvento1.sNombre + TRADU.i.Traducir(" y ") + participanteEvento2.sNombre + TRADU.i.Traducir(" ganan Alta Moral por 3 días.</b></color>");

            botonA.SetActive(false);

            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 203) // Caravana perdida
        {
            imRetrato.sprite = Evento203;
            txtTitulo.text = TRADU.i.Traducir("Caravana Perdida");

            int idiomaCaravanaPerdida = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
            txtDescripcion.text = SeleccionarTextoLocal(
                "Varios carros destruidos yacen entre cadáveres. La otra Caravana no sobrevivió, pero parte de su carga sigue intacta.\n\n",
                "Several shattered wagons lie among the dead. The other Caravan did not survive, but part of its cargo remains intact.\n\n",
                "Várias carroças destruídas jazem entre os mortos. A outra Caravana não sobreviveu, mas parte da carga continua intacta.\n\n",
                idiomaCaravanaPerdida,
                "几辆破损的马车散落在尸体之间。另一支车队没能幸存，但部分货物仍完好无损。\n\n");
            txtDescripcion.text += L("Por las insignias de los carros, venían del norte, como ustedes. Algunos cuerpos todavía aferran sus bultos, y en el suelo quedan las marcas de una huida desesperada. Los Civiles miran en silencio: podrían haber sido ellos.\n\n", "Judging by the markings on the wagons, they came from the north, like you. Some bodies still clutch their bundles, and the ground bears the marks of a desperate flight. The Civilians look on in silence: it could have been them.\n\n", "Pelas insígnias das carroças, vinham do norte, como vocês. Alguns corpos ainda agarram suas trouxas, e no chão ficaram as marcas de uma fuga desesperada. Os Civis olham em silêncio: poderiam ter sido eles.\n\n", "从车上的标记来看，他们和你们一样来自北方。有些尸体还紧紧抓着包袱，地上留着仓皇逃命的痕迹。平民们默默看着：那本可能是他们自己。\n\n");
            txtDescripcion.text += SeleccionarTextoLocal(
                "<color=#d8a205>Saquear: +21-35 Suministros, +5-11 Materiales, +15-35 Oro y -5 Esperanza.</color>\n\n",
                "<color=#d8a205>Loot: +21-35 Supplies, +5-11 Materials, +15-35 Gold, and -5 Hope.</color>\n\n",
                "<color=#d8a205>Saquear: +21-35 Suprimentos, +5-11 Materiais, +15-35 de Ouro e -5 de Esperança.</color>\n\n",
                idiomaCaravanaPerdida,
                "<color=#d8a205>洗劫：+21-35 补给，+5-11 材料，+15-35 金币，-5 希望。</color>\n\n");
            txtDescripcion.text += SeleccionarTextoLocal(
                "<color=#a0e812>Dar sepultura: +15 Esperanza.</color>\n\n",
                "<color=#a0e812>Bury the dead: +15 Hope.</color>\n\n",
                "<color=#a0e812>Sepultar os mortos: +15 de Esperança.</color>\n\n",
                idiomaCaravanaPerdida,
                "<color=#a0e812>安葬死者：+15 希望。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Saquear");

            textBotonB.text = TRADU.i.Traducir("Honrar");
        }
        if (ID == 204) // Aserradero Abandonado
        {
            imRetrato.sprite = Evento204;
            txtTitulo.text = TRADU.i.Traducir("Aserradero Abandonado");

            int idiomaAserradero = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
            txtDescripcion.text = SeleccionarTextoLocal(
                "La Caravana encuentra un aserradero abandonado con madera aún aprovechable. Cargarla toda dará buenos materiales, pero agotará a los Civiles y consumirá horas.\n\n",
                "The Caravan finds an abandoned sawmill with usable timber. Taking it all will yield plenty of materials, but exhaust the Civilians and cost precious hours.\n\n",
                "A Caravana encontra uma serraria abandonada com madeira aproveitável. Levar tudo renderá muitos materiais, mas cansará os Civis e consumirá horas preciosas.\n\n",
                idiomaAserradero,
                "车队发现了一处废弃的锯木厂，仍有可用的木材。全部运走能获得不少材料，但会耗尽平民的体力并消耗时间。\n\n");
            txtDescripcion.text += L("Las sierras están oxidadas y el techo se hunde en una esquina, pero los tablones apilados siguen secos. Quienquiera que trabajaba aquí se fue con prisa: todavía hay herramientas colgadas y una olla sobre el fogón apagado.\n\n", "The saws are rusted and one corner of the roof is caving in, but the stacked planks are still dry. Whoever worked here left in a hurry: tools still hang on the walls and a pot sits over the cold hearth.\n\n", "As serras estão enferrujadas e o telhado cede num canto, mas as tábuas empilhadas continuam secas. Quem trabalhava aqui saiu com pressa: ainda há ferramentas penduradas e uma panela sobre o fogão apagado.\n\n", "锯子已经生锈，屋顶一角塌陷，但堆放的木板依然干燥。在这里干活的人走得很匆忙：墙上还挂着工具，熄灭的灶上还放着一口锅。\n\n");
            txtDescripcion.text += SeleccionarTextoLocal(
                "<color=#d8a205>Cargar todo: +65-90 Materiales, +1 Fatiga y retraso de 5 horas.</color>\n\n",
                "<color=#d8a205>Take everything: +65-90 Materials, +1 Fatigue, and a 5-hour delay.</color>\n\n",
                "<color=#d8a205>Levar tudo: +65-90 Materiais, +1 de Fadiga e um atraso de 5 horas.</color>\n\n",
                idiomaAserradero,
                "<color=#d8a205>全部运走：+65-90 材料，+1 疲劳，延误5小时。</color>\n\n");
            txtDescripcion.text += SeleccionarTextoLocal(
                "<color=#a0e812>Recoger lo cercano: +15-26 Materiales.</color>\n\n",
                "<color=#a0e812>Gather what is nearby: +15-26 Materials.</color>\n\n",
                "<color=#a0e812>Recolher o que está perto: +15-26 Materiais.</color>\n\n",
                idiomaAserradero,
                "<color=#a0e812>只捡取附近的：+15-26 材料。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Todo");

            textBotonB.text = TRADU.i.Traducir("Un poco");
        }
        if (ID == 205) // Manada de Bueyes
        {
            imRetrato.sprite = Evento205;
            txtTitulo.text = TRADU.i.Traducir("Manada de Bueyes");
            participanteEvento1 = elegido ?? SortearSano();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            if (participanteEvento1) retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;

            int chances = ProbabilidadCaza(participanteEvento1);
            txtDescripcion.text = TRADU.i.Traducir("En un claro pasta una manada de bueyes sanos y bien alimentados. Al ver los carros, los animales se asustan.\n");
            txtDescripcion.text += L("\nNo hay pastores ni corrales a la vista.\n", "\nThere's no sign of a herder or a pen nearby.\n", "\nNão há sinal de pastores nem de currais por perto.\n", "\n附近看不到牧人，也没有牛栏。\n");
            txtDescripcion.text += "\n<b><color=#d1006f>" + participanteEvento1?.sNombre + "</color></b>\n\n";
            AgregarDescripcionTiradaPorcentual(chances,
                "de éxito (según el Nivel)", "success chance (from Level)", "de chance de sucesso (segundo o Nível)",
                "+50-80 Suministros y +55 Experiencia.", "+50-80 Supplies and +55 Experience.", "+50-80 Suprimentos e +55 de Experiência.",
                "Herida y pierde el 60 % de su Vida actual.", "Injury and loses 60% of current Health.", "Ferimento e perde 60% da Vida atual.",
                ColorBeneficio, ColorPerjuicio, true,
                "Si decides cazarlos:", "If you decide to hunt them:", "Se decidir caçá-los:",
            "成功率（取决于等级）",
            "+50-80 补给，+55 经验。",
            "负伤，损失当前60%的生命值。",
            "如果你决定猎杀他们：");
            txtDescripcion.text += SeleccionarTextoLocal(
                "<b>▸ Si decides domesticarlos:</b>\n<color=#a0e812>+2-3 Bueyes.</color>\n\n",
                "<b>▸ If you decide to domesticate them:</b>\n<color=#a0e812>+2-3 Oxen.</color>\n\n",
                "<b>▸ Se decidir domesticá-los:</b>\n<color=#a0e812>+2-3 Bois.</color>\n\n",
                TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol,
                "<b>▸ 如果你决定驯服它们：</b>\n<color=#a0e812>+2-3 役牛。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Cazarlos");

            textBotonB.text = TRADU.i.Traducir("Domesticarlos");
        }
        if (ID == 206) // Civiles en Apuros
        {
            imRetrato.sprite = Evento206;
            txtTitulo.text = TRADU.i.Traducir("Civiles en Apuros");

            int idiomaCiviles = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
            txtDescripcion.text = SeleccionarTextoLocal(
                "Un grupo de Civiles corre hacia la Caravana con bandidos pisándoles los talones. Los más débiles no llegarán sin ayuda.\n\n",
                "A group of Civilians runs toward the Caravan with bandits close behind. The weakest will not make it without help.\n\n",
                "Um grupo de Civis corre em direção à Caravana com bandidos logo atrás. Os mais fracos não conseguirão chegar sem ajuda.\n\n",
                idiomaCiviles,
                "一群平民朝车队跑来，身后紧跟着匪徒。体弱者若无人相助，恐怕无法赶到。\n\n");
            txtDescripcion.text += L("Una mujer corre con un niño en brazos. Un anciano tropieza y los bandidos le pisan los talones.\n\n", "A woman runs with a child in her arms. An old man stumbles, the bandits close behind him.\n\n", "Uma mulher corre com uma criança no colo. Um idoso tropeça e os bandidos já estão logo atrás dele.\n\n", "一名妇人抱着孩子奔跑。一位老人踉跄了一下，强盗已经追到了身后。\n\n");
            txtDescripcion.text += SeleccionarTextoLocal(
                "<color=#d8a205>Defenderlos: combate normal; +18-26 Civiles.</color>\n\n",
                "<color=#d8a205>Defend them: normal battle; +18-26 Civilians.</color>\n\n",
                "<color=#d8a205>Defendê-los: batalha normal; +18-26 Civis.</color>\n\n",
                idiomaCiviles,
                "<color=#d8a205>保护他们：普通战斗；+18-26 平民。</color>\n\n");
            txtDescripcion.text += SeleccionarTextoLocal(
                "<color=#d8a205>Huir con los más ágiles: +5-10 Civiles y -5 Esperanza.</color>\n\n",
                "<color=#d8a205>Flee with the fastest: +5-10 Civilians and -5 Hope.</color>\n\n",
                "<color=#d8a205>Fugir com os mais ágeis: +5-10 Civis e -5 de Esperança.</color>\n\n",
                idiomaCiviles,
                "<color=#d8a205>带着跑得快的人逃走：+5-10 平民，-5 希望。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Defender");

            textBotonB.text = TRADU.i.Traducir("Huir");
        }
        if (ID == 207) // Tranquilidad
        {
            imRetrato.sprite = Evento207;
            txtTitulo.text = TRADU.i.Traducir("Tranquilidad");

            int idiomaTranquilidad = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
            txtDescripcion.text = L("El camino atraviesa un tramo sin humo ni ruinas. El viento trae olor a hierba y los bueyes avanzan sin que nadie tenga que apurarlos. Hasta los niños, que llevaban días en silencio, vuelven a correr entre los carros.\n\n", "The road crosses a stretch free of smoke and ruins. The wind carries the smell of grass, and the oxen move along without anyone having to drive them. Even the children, silent for days, run between the wagons again.\n\n", "O caminho atravessa um trecho sem fumaça nem ruínas. O vento traz cheiro de grama e os bois avançam sem que ninguém precise apressá-los. Até as crianças, que estavam caladas havia dias, voltam a correr entre as carroças.\n\n", "道路穿过一段没有浓烟和废墟的地方。风中带着青草的气息，役牛不用人催也走得很稳。就连沉默了好几天的孩子们，也重新在车辆之间跑来跑去。\n\n");
            txtDescripcion.text += SeleccionarTextoLocal(
                "Por un instante solo se oyen pasos, murmullos y alguna risa. La paz es tan extraña que hasta el aire parece más limpio.\n\n<color=#a0e812>Aliento Negro -10 h.</color>\n\n",
                "For a moment there are only footsteps, murmurs, and scattered laughter. The peace is so strange that even the air seems cleaner.\n\n<color=#a0e812>Black Breath -10 h.</color>\n\n",
                "Por um instante, ouvem-se apenas passos, murmúrios e algumas risadas. A paz é tão estranha que até o ar parece mais limpo.\n\n<color=#a0e812>Respiro Negro -10 h.</color>\n\n",
                idiomaTranquilidad,
                "一时间，只听得见脚步声、低语和偶尔的笑声。这份宁静如此陌生，连空气都仿佛清新了几分。\n\n<color=#a0e812>黑息 -10 小时。</color>\n\n");


            botonA.SetActive(false);

            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 208) // Voto de Confianza
        {
            imRetrato.sprite = Evento208;
            txtTitulo.text = TRADU.i.Traducir("Voto de Confianza");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(true);
            retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;

            int idiomaVoto = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
            txtDescripcion.text = "<b><color=#d1006f>" + participanteEvento1.sNombre + "</color></b> " + SeleccionarTextoLocal(
                "te ofrece una bolsa de monedas como voto de confianza.\n\n",
                "offers you a purse of coins as a sign of trust.\n\n",
                "oferece uma bolsa de moedas como voto de confiança.\n\n",
                idiomaVoto,
                "向你递上一袋钱币，以示信任。\n\n");
            txtDescripcion.text += L("Es todo lo que pudieron reunir entre los suyos. Sostiene la bolsa en alto y espera tu respuesta.\n\n", "It's all their people could scrape together. They hold out the purse and wait for your answer.\n\n", "É tudo o que o grupo conseguiu juntar. A bolsa continua estendida à espera da sua resposta.\n\n", "这是乡亲们能凑出的全部钱财。对方把钱袋递到你面前，等你答复。\n\n");
            txtDescripcion.text += SeleccionarTextoLocal(
                "<color=#a0e812>Rechazar el Oro: Alta Moral por 4 días y +55 Experiencia.</color>\n\n",
                "<color=#a0e812>Refuse the Gold: High Morale for 4 days and +55 Experience.</color>\n\n",
                "<color=#a0e812>Recusar o Ouro: Moral Alta por 4 dias e +55 de Experiência.</color>\n\n",
                idiomaVoto,
                "<color=#a0e812>拒绝金币：获得高昂士气，持续4天，+55 经验。</color>\n\n");
            txtDescripcion.text += SeleccionarTextoLocal(
                "<color=#a0e812>Aceptar el Oro: +120-160 Oro.</color>\n\n",
                "<color=#a0e812>Accept the Gold: +120-160 Gold.</color>\n\n",
                "<color=#a0e812>Aceitar o Ouro: +120-160 de Ouro.</color>\n\n",
                idiomaVoto,
                "<color=#a0e812>接受金币：+120-160 金币。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Rechazar");

            textBotonB.text = TRADU.i.Traducir("Aceptar");
        }
        if (ID == 209) // Lugareño Anciano
        {
            imRetrato.sprite = Evento209;
            txtTitulo.text = TRADU.i.Traducir("Lugareño Anciano");

            int idiomaAnciano = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
            txtDescripcion.text = SeleccionarTextoLocal(
                "Un anciano de la región hace señas a la Caravana. No piensa huir del Aliento Negro, pero ofrece compartir lo que sabe del terreno.\n\n",
                "An old local waves down the Caravan. He does not intend to flee the Black Breath, but offers to share what he knows of the land.\n\n",
                "Um ancião da região chama a Caravana. Ele não pretende fugir do Respiro Negro, mas oferece compartilhar o que sabe sobre o terreno.\n\n",
                idiomaAnciano,
                "一位当地老人向车队招手示意。他并不打算逃离黑息，但愿意分享自己对这片地形的了解。\n\n");
            txtDescripcion.text += L("Conoce cada arroyo y cada sendero de la zona, y habla de ellos como de viejos amigos. Cuando le preguntan por qué no se marcha, solo responde que es demasiado viejo para empezar de nuevo.\n\n", "He knows every stream and trail in the area and speaks of them like old friends. When asked why he will not leave, he only says he is too old to start over.\n\n", "Ele conhece cada riacho e cada trilha da região e fala deles como de velhos amigos. Quando perguntam por que não vai embora, só responde que é velho demais para recomeçar.\n\n", "他熟悉这一带的每条溪流和小路，说起它们就像在谈论老朋友。有人问他为什么不走，他只说自己太老了，没法从头再来。\n\n");
            txtDescripcion.text += SeleccionarTextoLocal(
                "<color=#a0e812>El anciano intentará indicarte un Atajo.</color>\n\n",
                "<color=#a0e812>The old man will try to point out a Shortcut.</color>\n\n",
                "<color=#a0e812>O ancião tentará indicar um Atalho.</color>\n\n",
                idiomaAnciano,
                "<color=#a0e812>老人会试着为你指出一条捷径。</color>\n\n");
            txtDescripcion.text += SeleccionarTextoLocal(
                "<color=#a0e812>El anciano te mostrará los nodos cercanos.</color>\n\n",
                "<color=#a0e812>The old man will reveal nearby nodes.</color>\n\n",
                "<color=#a0e812>O ancião revelará os nós próximos.</color>\n\n",
                idiomaAnciano,
                "<color=#a0e812>老人会为你标出附近的节点。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Atajo");

            textBotonB.text = TRADU.i.Traducir("Área");
        }
        if (ID == 210) // Sueño Inspirador
        {
            imRetrato.sprite = Evento210;
            txtTitulo.text = TRADU.i.Traducir("Sueño Inspirador");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(true);
            retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;

            int idiomaSueno = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
            txtDescripcion.text = "<b><color=#d1006f>" + participanteEvento1.sNombre + "</color></b> " + SeleccionarTextoLocal(
                "despierta con una certeza extraña: soñó con la Caravana llegando a salvo al puerto. Su convicción se contagia a quienes lo escuchan.\n\n",
                "wakes with a strange certainty: they dreamed of the Caravan reaching the port safely. Their conviction spreads to everyone who listens.\n\n",
                "desperta com uma certeza estranha: sonhou com a Caravana chegando em segurança ao porto. Sua convicção contagia quem escuta.\n\n",
                idiomaSueno,
                "带着一种奇异的笃定醒来：梦见车队安全抵达了港口。这份笃信感染了所有听闻此事的人。\n\n");
            txtDescripcion.text += L("Durante el desayuno describe el color de las velas y el sonido de las campanas. Dice que todavía puede oler el mar.\n\n", "Over breakfast, they describe the colour of the sails and the sound of the bells. They say they can still smell the sea.\n\n", "Durante o café da manhã, descreve a cor das velas e o som dos sinos. Diz que ainda sente o cheiro do mar.\n\n", "早饭时，这名英雄说起船帆的颜色和港口的钟声，还说现在都能闻见海的气息。\n\n");
            txtDescripcion.text += "<color=#a0e812><b><color=#d1006f>" + participanteEvento1.sNombre + "</color></b> " + SeleccionarTextoLocal(
                "gana 150 Experiencia y Alta Moral por 5 días.</color>\n\n",
                "gains 150 Experience and High Morale for 5 days.</color>\n\n",
                "ganha 150 de Experiência e Moral Alta por 5 dias.</color>\n\n",
                idiomaSueno,
                "获得150经验，以及持续5天的高昂士气。</color>\n\n");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 211) // Marcas del Correo
        {
            imRetrato.sprite = Evento209;
            txtTitulo.text = TRADU.i.Traducir("Marcas del Correo");

            participanteEvento1 = elegido ?? SortearSano();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            txtDescripcion.text = L("En un poste caído y en las piedras del camino apenas se distinguen unas marcas antiguas.\n\n", "Faded markings are just visible on a fallen post and a few stones by the road.\n\n", "Num poste caído e nas pedras do caminho, ainda se distinguem algumas marcas antigas.\n\n", "倒下的路桩和路旁的石头上，依稀能看见一些旧记号。\n\n");
            txtDescripcion.text += L("Los mensajeros las usaban para señalar pozos, puentes caídos y refugios.\n\n", "Couriers used them to mark wells, collapsed bridges and shelters.\n\n", "Os mensageiros usavam essas marcas para indicar poços, pontes caídas e abrigos.\n\n", "信使们曾用这些记号标出水井、断桥和避难处。\n\n");
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text += TRADU.i.Traducir("<b><color=#d1006f>") + participanteEvento1.sNombre + L("</color></b> puede intentar descifrarlas antes de que oscurezca.\n\n", "</color></b> can try to decipher them before dark.\n\n", "</color></b> pode tentar decifrá-las antes de escurecer.\n\n", "</color></b> 可以趁天黑前试着解读。\n\n");
            }
            else
            {
                txtDescripcion.text += L("Uno de los Héroes puede intentar descifrarlas antes de que oscurezca.\n\n", "One of the Heroes can try to decipher them before dark.\n\n", "Um dos Heróis pode tentar decifrá-las antes de escurecer.\n\n", "一位英雄可以趁天黑前试着解读。\n\n");
            }
            AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Mental, ObtenerTSMentalTotal(participanteEvento1), DificultadMarcasDelCorreo,
                "revela nodos cercanos y gana 30 Experiencia.", "reveals nearby nodes and gains 30 Experience.", "revela nós próximos e ganha 30 de Experiência.",
                "+1 Fatiga.", "+1 Fatigue.", "+1 de Fadiga.",
            "揭示附近节点，获得30经验。",
            "+1 疲劳。");

            txtDescripcion.text += L("<color=#a0e812>+3 Esperanza.</color>\n\n", "<color=#a0e812>+3 Hope.</color>\n\n", "<color=#a0e812>+3 de Esperança.</color>\n\n", "<color=#a0e812>+3 希望。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Interpretarlas");
            textBotonB.text = TRADU.i.Traducir("Seguir");
        }
        if (ID == 212) // Pulso de Mando
        {
            imRetrato.sprite = Evento208;
            txtTitulo.text = TRADU.i.Traducir("Pulso de Mando");

            participanteEvento1 = elegido ?? SortearSano();
            // Sólo para eventos que ya contemplan la alternativa sin segundo héroe.
            participanteEvento2 = segundo ?? SortearSano(participanteEvento1);
            retratoParticipante1.SetActive(participanteEvento1 != null);
            retratoParticipante2.SetActive(participanteEvento2 != null);
            txtDescripcion.text = L("Carros, Civiles y animales se amontonan en un paso angosto y la columna se frena. Alguien tiene que poner orden.\n\n", "Wagons, Civilians and animals pile up in a narrow pass and the column grinds to a halt. Someone has to take charge.\n\n", "Carroças, Civis e animais se amontoam numa passagem estreita e a coluna para. Alguém precisa pôr ordem.\n\n", "车辆、平民和牲口在狭窄的路口挤成一团，队伍停了下来。得有人出来维持秩序。\n\n");
            txtDescripcion.text += L("Los carreteros se gritan de un extremo al otro de la fila. Un buey se suelta del yugo y una familia intenta pasar por el borde del barranco.\n\n", "Drivers shout at each other down the line. An ox slips its yoke and a family tries to squeeze past along the edge of the ravine.\n\n", "Os carroceiros gritam de uma ponta a outra da fila. Um boi se solta da canga e uma família tenta passar pela beira do barranco.\n\n", "车夫们隔着长队互相喊话。一头牛挣脱了轭，还有一家人想沿着崖边挤过去。\n\n");
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Mental, ObtenerTSMentalTotal(participanteEvento1), DificultadPulsoDeMando,
                    "+30 Experiencia y +6 Esperanza.", "+30 Experience and +6 Hope.", "+30 de Experiência e +6 de Esperança.",
                    "-6 Esperanza.", "-6 Hope.", "-6 de Esperança.",
            "+30 经验，+6 希望。",
            "-6 希望。");
            }

            if (participanteEvento2 != null)
            {
                retratoParticipante2.GetComponent<Image>().sprite = participanteEvento2.spRetrato;
                AgregarDescripcionTiradaD20(participanteEvento2, TipoTiradaEvento.Mental, ObtenerTSMentalTotal(participanteEvento2), DificultadPulsoDeMando,
                    "+30 Experiencia y +6 Esperanza.", "+30 Experience and +6 Hope.", "+30 de Experiência e +6 de Esperança.",
                    "-6 Esperanza.", "-6 Hope.", "-6 de Esperança.",
            "+30 经验，+6 希望。",
            "-6 希望。");
                textBotonA.text = participanteEvento1 != null ? participanteEvento1.sNombre : L("Héroe 1", "Hero 1", "Herói 1", "英雄 1");
                textBotonB.text = participanteEvento2.sNombre;
            }
            else
            {
                txtDescripcion.text += L("<color=#a0e812>+3 Esperanza.</color>\n\n", "<color=#a0e812>+3 Hope.</color>\n\n", "<color=#a0e812>+3 de Esperança.</color>\n\n", "<color=#a0e812>+3 希望。</color>\n\n");
                textBotonA.text = TRADU.i.Traducir("Ordenar");
                textBotonB.text = TRADU.i.Traducir("Esperar");
            }
        }
        if (ID == 213) // Hombros Firmes
        {
            imRetrato.sprite = Evento207;
            txtTitulo.text = TRADU.i.Traducir("Hombros Firmes");

            participanteEvento1 = elegido ?? SortearSano();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            txtDescripcion.text = L("Un Civil agotado cae en medio del camino. Los demás pasan a su lado sin detenerse.\n\n", "An exhausted Civilian collapses in the middle of the road. The others walk past without stopping.\n\n", "Um Civil exausto cai no meio do caminho. Os outros passam ao lado sem parar.\n\n", "一名精疲力竭的平民倒在路中间，其他人从旁边走过，没有停下。\n\n");
            txtDescripcion.text += L("Tiene los pies en carne viva. Intenta levantarse y vuelve a caer.\n\n", "His feet are rubbed raw. He tries to stand and falls again.\n\n", "Ele está com os pés em carne viva. Tenta se levantar e cai de novo.\n\n", "他的脚磨破了皮，刚试着站起来就又倒下了。\n\n");
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text += TRADU.i.Traducir("<b><color=#d1006f>") + participanteEvento1.sNombre + L("</color></b> se ofrece a cargarlo, aunque le costará fuerzas que quizás necesite más adelante.\n\n", "</color></b> offers to carry him, though it will cost strength that may be needed later.\n\n", "</color></b> se oferece para carregá-lo, embora isso custe forças que talvez façam falta mais adiante.\n\n", "</color></b> 主动提出背他走，只是这会耗掉之后可能用得上的体力。\n\n");
            }
            else
            {
                txtDescripcion.text += L("Uno de los Héroes se ofrece a cargarlo, aunque le costará fuerzas que quizás necesite más adelante.\n\n", "One of the Heroes offers to carry him, though it will cost strength that may be needed later.\n\n", "Um dos Heróis se oferece para carregá-lo, embora isso custe forças que talvez façam falta mais adiante.\n\n", "一位英雄主动提出背他走，只是这会耗掉之后可能用得上的体力。\n\n");
            }
            AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Fortaleza, ObtenerTSFortalezaTotal(participanteEvento1), DificultadHombrosFirmes,
                "+50 Experiencia y +5 Esperanza.", "+50 Experience and +5 Hope.", "+50 de Experiência e +5 de Esperança.",
                "obtiene Fatigado.", "becomes Fatigued.", "fica Fatigado.",
            "+50 经验，+5 希望。",
            "陷入疲劳状态。");

            txtDescripcion.text += L("<color=#ba3fef>-1 Civil, -5 Esperanza.</color>\n\n", "<color=#ba3fef>-1 Civilian, -5 Hope.</color>\n\n", "<color=#ba3fef>-1 Civil, -5 de Esperança.</color>\n\n", "<color=#ba3fef>-1 平民，-5 希望。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Cargarlo");
            textBotonB.text = TRADU.i.Traducir("Dejarlo");
        }
        if (ID == 214) // Manos Certeras
        {
            imRetrato.sprite = Evento209;
            txtTitulo.text = TRADU.i.Traducir("Manos Certeras");

            participanteEvento1 = elegido ?? SortearSano();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            txtDescripcion.text = L("Una ráfaga arrastra una cartera con mapas y notas hasta el borde de un barranco. Queda colgando sobre el vacío.\n\n", "A gust sweeps a satchel of maps and notes to the edge of a ravine. It hangs over the drop.\n\n", "Uma rajada arrasta uma bolsa com mapas e anotações até a beira de um barranco. A bolsa fica pendurada sobre o precipício.\n\n", "一阵风把装着地图和笔记的挎包吹到了崖边。挎包悬在半空中。\n\n");
            txtDescripcion.text += L("Sin esos mapas, los guías tendrán que adivinar el rumbo. La tierra del borde empieza a ceder.\n\n", "Without those maps, the guides will have to guess which way to go. The ground at the edge starts to give way.\n\n", "Sem os mapas, os guias terão de adivinhar o caminho. A terra na beirada começa a ceder.\n\n", "没了地图，向导只能靠猜来认路。崖边的泥土开始松动。\n\n");
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text += TRADU.i.Traducir("<b><color=#d1006f>") + participanteEvento1.sNombre + L("</color></b> puede intentar recuperarla antes de que caiga.\n\n", "</color></b> can try to grab it before it falls.\n\n", "</color></b> pode tentar pegá-la antes que caia.\n\n", "</color></b> 可以试着在它掉下去之前抓住它。\n\n");
            }
            else
            {
                txtDescripcion.text += L("Uno de los Héroes puede intentar recuperarla antes de que caiga.\n\n", "One of the Heroes can try to grab it before it falls.\n\n", "Um dos Heróis pode tentar pegá-la antes que caia.\n\n", "一位英雄可以试着在它掉下去之前抓住它。\n\n");
            }
            AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, ObtenerTSReflejosTotal(participanteEvento1), DificultadManoCierta,
                "revela nodos cercanos; +35 Experiencia y +4 Esperanza.", "reveals nearby nodes; +35 Experience and +4 Hope.", "revela nós próximos; +35 de Experiência e +4 de Esperança.",
                "obtiene Herida.", "suffers an Injury.", "sofre um Ferimento.",
            "揭示附近节点；+35 经验，+4 希望。",
            "受到负伤。");

            txtDescripcion.text += L("<color=#ba3fef>-10 Esperanza.</color>\n\n", "<color=#ba3fef>-10 Hope.</color>\n\n", "<color=#ba3fef>-10 de Esperança.</color>\n\n", "<color=#ba3fef>-10 希望。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Recuperarla");
            textBotonB.text = TRADU.i.Traducir("Dejarla ir");
        }
        if (ID == 215) // Dos Miradas
        {
            imRetrato.sprite = Evento210;
            txtTitulo.text = TRADU.i.Traducir("Dos Miradas");

            participanteEvento1 = elegido ?? SortearSano();
            // Sólo para eventos que ya contemplan la alternativa sin segundo héroe.
            participanteEvento2 = segundo ?? SortearSano(participanteEvento1);
            retratoParticipante1.SetActive(participanteEvento1 != null);
            retratoParticipante2.SetActive(participanteEvento2 != null);
            txtDescripcion.text = L("El camino se divide en varios senderos parecidos y las señales se contradicen. Dos miembros de la Caravana proponen rumbos distintos. ¿A quién escuchas?\n\n", "The road splits into several similar trails and the signs contradict each other. Two members of the Caravan propose different routes. Whom do you listen to?\n\n", "O caminho se divide em várias trilhas parecidas e as placas se contradizem. Dois membros da Caravana propõem rumos diferentes. Quem você escuta?\n\n", "道路分成几条相似的小路，路标彼此矛盾。车队里有两人各自提出了不同的方向。你听谁的？\n\n");
            txtDescripcion.text += L("Uno señala las huellas frescas de otros viajeros. El otro te muestra unas marcas antiguas talladas en la piedra.\n\n", "One points to fresh tracks left by other travellers. The other shows you old signs carved into the rock.\n\n", "Um aponta para as pegadas recentes de outros viajantes. O outro mostra marcas antigas talhadas na pedra.\n\n", "一人指着其他旅人刚留下的脚印，另一人让你看石头上刻着的旧路标。\n\n");
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Mental, ObtenerTSMentalTotal(participanteEvento1), DificultadDosMiradas,
                    "+25 Experiencia y -5 h de Aliento Negro.", "+25 Experience and -5 h of Black Breath.", "+25 de Experiência e -5 h de Respiro Negro.",
                    "+1 Fatiga.", "+1 Fatigue.", "+1 de Fadiga.",
            "+25 经验，黑息 -5 小时。",
            "+1 疲劳。");
            }

            if (participanteEvento2 != null)
            {
                retratoParticipante2.GetComponent<Image>().sprite = participanteEvento2.spRetrato;
                AgregarDescripcionTiradaD20(participanteEvento2, TipoTiradaEvento.Mental, ObtenerTSMentalTotal(participanteEvento2), DificultadDosMiradas,
                    "+25 Experiencia y -5 h de Aliento Negro.", "+25 Experience and -5 h of Black Breath.", "+25 de Experiência e -5 h de Respiro Negro.",
                    "+1 Fatiga.", "+1 Fatigue.", "+1 de Fadiga.",
            "+25 经验，黑息 -5 小时。",
            "+1 疲劳。");
                textBotonA.text = participanteEvento1 != null ? participanteEvento1.sNombre : L("Héroe 1", "Hero 1", "Herói 1", "英雄 1");
                textBotonB.text = participanteEvento2.sNombre;
            }
            else
            {
                txtDescripcion.text += L("<color=#a0e812>+4 Esperanza.</color>\n\n", "<color=#a0e812>+4 Hope.</color>\n\n", "<color=#a0e812>+4 de Esperança.</color>\n\n", "<color=#a0e812>+4 希望。</color>\n\n");
                textBotonA.text = TRADU.i.Traducir("Decidir");
                textBotonB.text = TRADU.i.Traducir("Mantener la ruta");
            }
        }
        if (ID == 281) // Brote entre las Brasas
        {
            imRetrato.sprite = Evento201;
            txtTitulo.text = TRADU.i.Traducir("Brote entre las Brasas");

            txtDescripcion.text = TRADU.i.Traducir("Entre los troncos calcinados, unos Civiles descubren un brote verde que asoma bajo la ceniza.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("La noticia pasa de carro en carro. Aún crece algo en el Bosque Ardiente.\n\n");
            txtDescripcion.text += L("Una niña se agacha junto al brote y lo rodea con piedras para protegerlo del viento.\n\n", "A little girl crouches beside the sprout and rings it with stones to shield it from the wind.\n\n", "Uma menina se agacha junto ao broto e o cerca com pedras para protegê-lo do vento.\n\n", "一个小女孩蹲在嫩芽旁，用石头围住它，替它挡风。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>+10 Esperanza</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 282) // Madera Medio Quemada
        {
            imRetrato.sprite = Evento204;
            txtTitulo.text = TRADU.i.Traducir("Madera Medio Quemada");

            txtDescripcion.text = L("Junto al camino hay árboles caídos y restos de construcciones quemadas. No todo es ceniza: parte de la madera todavía sirve.\n\n", "Fallen trees and burnt-out structures line the road. Not everything is ash: some of the timber is still usable.\n\n", "À beira do caminho há árvores caídas e restos de construções queimadas. Nem tudo virou cinza: parte da madeira ainda serve.\n\n", "路边有倒下的树木和烧毁的建筑残骸。并非全都烧成了灰，有些木材还能用。\n\n");
            txtDescripcion.text += L("Las vigas más gruesas resistieron el fuego por dentro, aunque por fuera estén negras. Separarlas de las brasas llevaría tiempo y manos, pero la Caravana siempre necesita madera para reparar ejes, ruedas y cercos.\n\n", "The thickest beams survived the fire on the inside, even if they are black on the outside. Pulling them from the embers would take time and hands, but the Caravan always needs wood to repair axles, wheels and fences.\n\n", "As vigas mais grossas resistiram ao fogo por dentro, mesmo estando pretas por fora. Separá-las das brasas levaria tempo e mãos, mas a Caravana sempre precisa de madeira para consertar eixos, rodas e cercas.\n\n", "最粗的几根梁木外面虽已焦黑，里面却没被烧透。把它们从余烬里拖出来要花时间和人手，但车队修车轴、车轮和围栏，向来少不了木头。\n\n");
            txtDescripcion.text += L("<color=#d8a205>+15-30 Materiales, retraso de 5 horas.</color>\n\n", "<color=#d8a205>+15-30 Materials, 5-hour delay.</color>\n\n", "<color=#d8a205>+15-30 Materiais, atraso de 5 horas.</color>\n\n", "<color=#d8a205>+15-30 材料，延误5小时。</color>\n\n");
            txtDescripcion.text += L("<color=#a0e812>+3 Esperanza.</color>\n\n", "<color=#a0e812>+3 Hope.</color>\n\n", "<color=#a0e812>+3 de Esperança.</color>\n\n", "<color=#a0e812>+3 希望。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Recolectar");
            textBotonB.text = TRADU.i.Traducir("Dejarlo");
        }
        if (ID == 283) // Refugio de Piedra
        {
            imRetrato.sprite = Evento207;
            txtTitulo.text = TRADU.i.Traducir("Refugio de Piedra");

            txtDescripcion.text = TRADU.i.Traducir("Entre varias rocas altas, la Caravana encuentra un reparo natural que corta el viento por un rato.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("No dura mucho, pero alcanza para recomponerse antes de seguir.\n\n");
            txtDescripcion.text += L("Los Civiles se acurrucan contra la roca, comparten mantas y se frotan las manos. Por primera vez en horas, se puede hablar sin gritar por encima del viento.\n\n", "The Civilians huddle against the rock, share blankets and rub their hands. For the first time in hours, people can talk without shouting over the wind.\n\n", "Os Civis se encolhem contra a rocha, dividem mantas e esfregam as mãos. Pela primeira vez em horas, dá para conversar sem gritar por cima do vento.\n\n", "平民们紧靠着岩石，分享毯子，搓着双手。几个小时以来，人们第一次不用顶着风大喊就能说话。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>-1 Fatiga</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 284) // Sendero del Carnero
        {
            imRetrato.sprite = Evento209;
            txtTitulo.text = TRADU.i.Traducir("Sendero del Carnero");

            txtDescripcion.text = L("Huellas frescas de carnero se meten por una cornisa estrecha que parece saltarse parte de la subida.\n\n", "Fresh ram tracks lead onto a narrow ledge that seems to skip part of the climb.\n\n", "Pegadas frescas de carneiro entram por uma cornija estreita que parece pular parte da subida.\n\n", "新鲜的山羊蹄印通向一条狭窄的岩檐，似乎能绕过一段上坡路。\n\n");
            txtDescripcion.text += L("Por ahí se ahorrarían horas de subida, pero la cornisa apenas deja lugar para un carro y el precipicio cae sin fondo visible. Los guías discuten en voz baja: los carneros pasan sin problema, pero no cargan suministros ni niños.\n\n", "That way would save hours of climbing, but the ledge barely leaves room for a wagon and the drop below has no visible bottom. The guides argue quietly: the rams pass without trouble, but they do not carry supplies or children.\n\n", "Por ali se economizariam horas de subida, mas a saliência mal dá espaço para uma carroça e o precipício cai sem fundo visível. Os guias discutem em voz baixa: os carneiros passam sem problema, mas não carregam suprimentos nem crianças.\n\n", "走那条路能省下几个小时的攀爬，但崖边窄得只容一辆车通过，下方的悬崖深不见底。向导们低声争论：山羊过去不成问题，可它们不用驮补给，也不用带孩子。\n\n");
            txtDescripcion.text += L("<color=#a0e812>Puede abrir un Atajo.</color>\n\n", "<color=#a0e812>May open a Shortcut.</color>\n\n", "<color=#a0e812>Pode abrir um Atalho.</color>\n\n", "<color=#a0e812>可能开辟一条捷径。</color>\n\n");
            txtDescripcion.text += L("<color=#a0e812>+4 Esperanza.</color>\n\n", "<color=#a0e812>+4 Hope.</color>\n\n", "<color=#a0e812>+4 de Esperança.</color>\n\n", "<color=#a0e812>+4 希望。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Seguir el rastro");
            textBotonB.text = TRADU.i.Traducir("Mantener la ruta");
        }
        if (ID == 285) // Cielo Abierto
        {
            imRetrato.sprite = Evento209;
            txtTitulo.text = TRADU.i.Traducir("Cielo Abierto");

            txtDescripcion.text = TRADU.i.Traducir("Por un momento, la niebla se abre y desde una altura se alcanza a ver con claridad buena parte del Paso.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("La Caravana aprovecha para orientarse mejor antes de seguir.\n\n");
            txtDescripcion.text += L("Los guías señalan crestas, gargantas y pasos que hasta ahora eran solo rumores. Alguien dibuja lo que ve sobre un trozo de cuero antes de que la niebla vuelva a cerrarse.\n\n", "The guides point out ridges, gorges and passes that until now were only rumours. Someone sketches what they see on a scrap of leather before the fog closes in again.\n\n", "Os guias apontam cristas, gargantas e passagens que até agora eram só boatos. Alguém desenha o que vê num pedaço de couro antes que a névoa volte a se fechar.\n\n", "向导们指着山脊、峡谷和山口——这些地方直到现在都还只是传闻。有人趁浓雾还没重新合拢，把看到的景象画在了一块皮子上。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>Se revelarán nodos cercanos.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 286) // Efigie Derribada
        {
            imRetrato.sprite = Evento201;
            txtTitulo.text = TRADU.i.Traducir("Efigie Derribada");

            txtDescripcion.text = TRADU.i.Traducir("Una efigie Kale'Tav yace derribada a un lado del camino, partida por la mitad y cubierta de nieve.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Los Civiles se pasan la noticia en voz baja. Alguien se atrevió a derribarla.\n\n");
            txtDescripcion.text += L("Un niño se anima a tocarla. Varios se acercan a ver por dónde se partió.\n\n", "A child dares to touch it. Others come closer to see where it broke.\n\n", "Uma criança toma coragem e toca na figura. Outras pessoas se aproximam para ver onde ela se partiu.\n\n", "一个孩子壮着胆子摸了摸雕像。几个人凑近去看断口。\n\n");
            txtDescripcion.text += KaleTavRituales.FuerzaActual > KaleTavRituales.FuerzaInicial
                ? TRADU.i.Traducir("<color=#a0e812><b>-1 Fuerza Kale'Tav, +5 Esperanza.</b></color>")
                : "<color=#a0e812><b>" + BitacoraTextos.T("+5 Esperanza.", "+5 Hope.", "+5 Esperança.", "+5 希望。") + "</b></color>";

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 287) // Juramento del Paso
        {
            imRetrato.sprite = Evento210;
            txtTitulo.text = TRADU.i.Traducir("Juramento del Paso");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text = TRADU.i.Traducir("Frente al viento helado, <b><color=#d1006f>") + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> se detiene un instante, mira el camino y hace un juramento en voz baja.\n\n");
            }
            else
            {
                txtDescripcion.text = TRADU.i.Traducir("Frente al viento helado, uno de los Héroes se detiene un instante, mira el camino y hace un juramento en voz baja.\n\n");
            }

            txtDescripcion.text += TRADU.i.Traducir("La determinación con la que retoma la marcha contagia al resto.\n\n");
            txtDescripcion.text += L("Nadie llega a oír las palabras exactas, pero varios Civiles enderezan la espalda y vuelven a caminar con la cabeza en alto, contra el viento.\n\n", "No one catches the exact words, but several Civilians straighten their backs and walk on with their heads held high, into the wind.\n\n", "Ninguém chega a ouvir as palavras exatas, mas vários Civis endireitam as costas e voltam a caminhar de cabeça erguida, contra o vento.\n\n", "没人听清具体说了什么，但好几位平民挺直了腰背，重新昂首顶风前行。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>Gana 50 Experiencia y Alta Moral por 3 días.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 288) // Viento a Favor
        {
            imRetrato.sprite = Evento207;
            txtTitulo.text = TRADU.i.Traducir("Viento a Favor");

            txtDescripcion.text = TRADU.i.Traducir("El viento cambia de golpe y barre la niebla helada del frente por un buen trecho.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("La Caravana consigue avanzar con mejor ritmo y algo más de seguridad.\n\n");
            txtDescripcion.text += L("Por primera vez en días se ve el camino varios pasos adelante. Los guías aprovechan para marcar el rumbo y los bueyes, sin la escarcha en los ojos, tiran con más ganas.\n\n", "For the first time in days, the road can be seen several paces ahead. The guides take the chance to mark the route, and the oxen, free of frost in their eyes, pull with more will.\n\n", "Pela primeira vez em dias se vê o caminho vários passos à frente. Os guias aproveitam para marcar o rumo, e os bois, sem a geada nos olhos, puxam com mais vontade.\n\n", "几天来第一次能看清前方好几步远的路。向导们趁机标出路线，役牛眼里没了霜雪，拉起车来也更有劲了。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>Aliento Negro -5 h</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 289) // Faroles Prestados
        {
            imRetrato.sprite = Evento209;
            txtTitulo.text = TRADU.i.Traducir("Faroles Prestados");

            txtDescripcion.text = TRADU.i.Traducir("En puertas, postes y cercos alguien dejó faroles encendidos apuntando hacia el rumbo más seguro, como si Nedukazal todavía intentara guiar a los vivos.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("La Caravana aprovecha esas luces para orientarse mejor entre caseríos arrasados y ruinas dispersas.\n\n");
            txtDescripcion.text += L("Nadie sabe quién los enciende cada noche, y nadie se atreve a apagar ni uno solo.\n\n", "No one knows who lights them each night, and no one dares put out a single one.\n\n", "Ninguém sabe quem os acende toda noite, e ninguém se atreve a apagar um sequer.\n\n", "没人知道每晚是谁点亮了它们，也没人敢熄灭其中任何一盏。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>Se revelarán nodos cercanos.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 290) // Barricada Todavía en Pie
        {
            imRetrato.sprite = Evento207;
            txtTitulo.text = TRADU.i.Traducir("Barricada Todavía en Pie");

            txtDescripcion.text = TRADU.i.Traducir("Una vieja barricada de muebles, carros y vigas oculta a la Caravana de posibles vigías entre las ruinas.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("La Caravana se detiene a descansar antes de volver a campo abierto.\n\n");
            txtDescripcion.text += L("Entre los muebles hay iniciales grabadas y fechas recientes. Alguien resistió aquí hasta hace muy poco.\n\n", "Initials and recent dates are carved into the furniture. Someone held out here until very recently.\n\n", "Entre os móveis há iniciais gravadas e datas recentes. Alguém resistiu aqui até muito pouco tempo atrás.\n\n", "家具上刻着姓名缩写和最近的日期。直到不久前，还有人在这里坚守。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>-1 Fatiga</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 291) // Sótano con Vida
        {
            imRetrato.sprite = Evento206;
            txtTitulo.text = TRADU.i.Traducir("Sótano con Vida");

            txtDescripcion.text = TRADU.i.Traducir("Detrás de una bodega semienterrada y casi tapada por escombros encuentran a un pequeño grupo de supervivientes escondidos.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Suben a la luz temblando, pero al ver a la Caravana aceptan marcharse con ustedes.\n\n");
            txtDescripcion.text += L("Llevaban días sin ver el sol, racionando un último saco de harina y turnándose para vigilar la puerta. Uno de ellos llora en silencio al ver tanta gente.\n\n", "They had gone days without seeing the sun, rationing a last sack of flour and taking turns watching the door. One of them weeps quietly at the sight of so many people.\n\n", "Estavam havia dias sem ver o sol, racionando um último saco de farinha e se revezando para vigiar a porta. Um deles chora em silêncio ao ver tanta gente.\n\n", "他们好几天没见过太阳，靠最后一袋面粉省着过活，轮流守着门口。看到这么多人，其中一个人默默地哭了起来。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>+6-12 Civiles, +4 Esperanza</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 292) // Señales de Tiza
        {
            imRetrato.sprite = Evento209;
            txtTitulo.text = TRADU.i.Traducir("Señales de Tiza");

            txtDescripcion.text = L("En muros y postes aparecen marcas de tiza hechas a las apuradas: flechas, cruces, advertencias.\n\n", "Hasty chalk marks cover walls and posts: arrows, crosses, warnings.\n\n", "Em muros e postes aparecem marcas de giz feitas às pressas: setas, cruzes, avisos.\n\n", "墙上和柱子上有匆忙画下的粉笔记号：箭头、叉号、警告。\n\n");
            txtDescripcion.text += L("Alguien fue guiando por aquí a otros supervivientes.\n\n", "Someone has been guiding other survivors through here.\n\n", "Alguém andou guiando outros sobreviventes por aqui.\n\n", "有人一直在这里为其他幸存者指路。\n\n");
            txtDescripcion.text += L("Algunas marcas ya se borran con la humedad, otras parecen de esta misma mañana. Seguirlas podría llevar a la Caravana por un camino más seguro, o hacia lo que obligó a esa gente a escapar tan apurada.\n\n", "Some marks are already fading in the damp; others look as if they were made this very morning. Following them could lead the Caravan along a safer path, or toward whatever forced those people to flee in such a hurry.\n\n", "Algumas marcas já se apagam com a umidade, outras parecem desta mesma manhã. Segui-las poderia levar a Caravana por um caminho mais seguro, ou até aquilo que obrigou essa gente a fugir com tanta pressa.\n\n", "有些记号已被潮气抹淡，有些看上去像是今天早上才画的。顺着它们走，也许能把车队引上一条更安全的路，也可能会通向逼得那些人仓皇出逃的东西。\n\n");
            txtDescripcion.text += L("<color=#a0e812>Revela nodos cercanos.</color>\n\n", "<color=#a0e812>Reveals nearby nodes.</color>\n\n", "<color=#a0e812>Revela nós próximos.</color>\n\n", "<color=#a0e812>揭示附近节点。</color>\n\n");
            txtDescripcion.text += L("<color=#a0e812>+5 Esperanza.</color>\n\n", "<color=#a0e812>+5 Hope.</color>\n\n", "<color=#a0e812>+5 de Esperança.</color>\n\n", "<color=#a0e812>+5 希望。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Seguirlas");
            textBotonB.text = TRADU.i.Traducir("Reforzar el camino");
        }
        if (ID == 293) // Valor en la Plaza
        {
            imRetrato.sprite = Evento208;
            txtTitulo.text = TRADU.i.Traducir("Valor en la Plaza");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text = "<b><color=#d1006f>" + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> alcanza a ver a un puñado de habitantes de Nedukazal resistiendo con antorchas y lanzas improvisadas mientras otros evacuan un caserío cercano.\n\n");
            }
            else
            {
                txtDescripcion.text = TRADU.i.Traducir("Uno de los Héroes alcanza a ver a un puñado de habitantes de Nedukazal resistiendo con antorchas y lanzas improvisadas mientras otros evacuan un caserío cercano.\n\n");
            }

            txtDescripcion.text += TRADU.i.Traducir("Al verlos resistir, retoma la marcha con paso firme.\n\n");
            txtDescripcion.text += L("Antes de que la columna se aleje, uno de los defensores alza la lanza a modo de saludo.\n\n", "Before the column moves on, one of the defenders raises a spear in salute.\n\n", "Antes que a coluna se afaste, um dos defensores ergue a lança em saudação.\n\n", "在队伍走远之前，一名守卫者举起长矛致意。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>Gana 45 Experiencia y Alta Moral por 3 días.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 294) // Campamento entre Columnas
        {
            imRetrato.sprite = Evento207;
            txtTitulo.text = TRADU.i.Traducir("Campamento entre Columnas");

            txtDescripcion.text = TRADU.i.Traducir("La Caravana atraviesa un viejo puesto en ruinas. Entre las columnas caídas aún quedan muros en pie.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Los carros avanzan a cubierto por primera vez en horas.\n\n");
            txtDescripcion.text += L("Las paredes conservan restos de pinturas antiguas, apenas visibles bajo el hollín.\n\n", "The walls still bear traces of old paintings, barely visible under the soot.\n\n", "As paredes conservam restos de pinturas antigas, mal visíveis sob a fuligem.\n\n", "墙上还残留着古老壁画的痕迹，在煤灰下几乎看不清。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>-1 Fatiga, +3 Esperanza</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }

        // EVENTOS DE DESCANSO MALOS GENERICOS 101-199
        if (ID == 101) // Humo en el Campamento
        {
            imRetrato.sprite = Evento001;
            txtTitulo.text = TRADU.i.Traducir("Humo en el Campamento");

            txtDescripcion.text = TRADU.i.Traducir("La leña húmeda y el viento jugaron en contra. El humo del campamento se metió entre los carros y casi nadie pudo descansar bien.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Por la mañana, hay ojos irritados, tos y bastante malhumor.\n\n");
            txtDescripcion.text += L("Los cuidadores tuvieron que mover a los bueyes dos veces. Los niños durmieron con trapos húmedos sobre la cara.\n\n", "The handlers had to move the oxen twice. The children slept with damp cloths over their faces.\n\n", "Os tratadores precisaram mudar os bois de lugar duas vezes. As crianças dormiram com panos úmidos sobre o rosto.\n\n", "赶牛的人夜里把牛群挪了两次。孩子们脸上盖着湿布睡了一夜。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>+1 Fatiga, -3 Esperanza</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 102) // Guardia Somnolienta
        {
            imRetrato.sprite = Evento010;
            txtTitulo.text = TRADU.i.Traducir("Guardia Somnolienta");

            txtDescripcion.text = TRADU.i.Traducir("Una parte de la guardia nocturna se quedó dormida por momentos. No pasó nada grave, pero el campamento amaneció inquieto.\n\n");
            txtDescripcion.text += L("Hay huellas junto a las tiendas y un saco de grano fuera de su sitio. Los guardias no saben explicar ninguna de las dos cosas.\n\n", "There are tracks by the tents and a sack of grain has been moved. The guards can't explain either.\n\n", "Há pegadas perto das barracas e um saco de grãos fora do lugar. Os guardas não sabem explicar o que aconteceu.\n\n", "帐篷旁多了些脚印，一袋粮食也被挪过。守卫说不清是怎么回事。\n\n");
            txtDescripcion.text += L("<color=#ba3fef>+1 Fatiga.</color>\n\n", "<color=#ba3fef>+1 Fatigue.</color>\n\n", "<color=#ba3fef>+1 de Fadiga.</color>\n\n", "<color=#ba3fef>+1 疲劳。</color>\n\n");
            txtDescripcion.text += L("<color=#ba3fef>Aliento Negro +5 h.</color>\n\n", "<color=#ba3fef>Black Breath +5 h.</color>\n\n", "<color=#ba3fef>Respiro Negro +5 h.</color>\n\n", "<color=#ba3fef>黑息 +5 小时。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Doblar guardia");
            textBotonB.text = TRADU.i.Traducir("Dejarlos dormir");
        }
        if (ID == 103) // Raciones Mojadas
        {
            imRetrato.sprite = Evento007;
            txtTitulo.text = TRADU.i.Traducir("Raciones Mojadas");

            txtDescripcion.text = L("De noche se filtró agua en un carro de comida y parte de las raciones se mojó.\n\n", "Water seeped into a food wagon overnight and some of the rations got soaked.\n\n", "À noite entrou água numa carroça de comida e parte das rações ficou molhada.\n\n", "夜里有水渗进了一辆粮车，部分口粮被泡湿了。\n\n");
            txtDescripcion.text += L("El pan se deshace entre los dedos, la harina se volvió pasta y la carne seca huele a humedad. Algunos proponen secarlo todo junto al fuego, otros prefieren no arriesgarse a que alguien enferme. Lo que se haga, habrá que hacerlo antes de partir.\n\n", "The bread crumbles between the fingers, the flour has turned to paste and the dried meat smells of damp. Some suggest drying it all by the fire; others would rather not risk anyone falling ill. Whatever is done must be done before setting out.\n\n", "O pão se desfaz entre os dedos, a farinha virou pasta e a carne seca cheira a umidade. Alguns propõem secar tudo junto ao fogo, outros preferem não arriscar que alguém adoeça. O que for feito, terá que ser antes de partir.\n\n", "面包一捏就碎，面粉成了糊，肉干散发着潮味。有人提议全都拿到火边烘干，也有人宁可不冒让人生病的风险。不管怎么处理，都得在出发前做完。\n\n");
            txtDescripcion.text += L("<color=#ba3fef>Retraso de 5 horas.</color>\n\n", "<color=#ba3fef>5-hour delay.</color>\n\n", "<color=#ba3fef>Atraso de 5 horas.</color>\n\n", "<color=#ba3fef>延误5小时。</color>\n\n");
            txtDescripcion.text += L("<color=#ba3fef>-18 Suministros.</color>\n\n", "<color=#ba3fef>-18 Supplies.</color>\n\n", "<color=#ba3fef>-18 Suprimentos.</color>\n\n", "<color=#ba3fef>-18 补给。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Secarlas");
            textBotonB.text = TRADU.i.Traducir("Desecharlas");
        }
        if (ID == 104) // Discusión en la Fogata
        {
            imRetrato.sprite = Evento009;
            txtTitulo.text = TRADU.i.Traducir("Discusión en la Fogata");

            txtDescripcion.text = TRADU.i.Traducir("Una discusión junto al fuego despertó a medio campamento.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Nadie salió herido. Los gritos duraron buena parte de la noche.\n\n");
            txtDescripcion.text += L("Por la mañana, los implicados se evitan y varios Civiles cambiaron sus mantas de lugar para no dormir cerca de ellos.\n\n", "In the morning, those involved avoid each other, and several Civilians have moved their blankets so as not to sleep near them.\n\n", "De manhã, os envolvidos se evitam, e vários Civis mudaram suas mantas de lugar para não dormir perto deles.\n\n", "第二天早上，争吵的双方互相躲着，好几位平民也把铺盖挪到了别处，不愿睡在他们旁边。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>-5 Esperanza</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 105) // Herramientas Perdidas
        {
            imRetrato.sprite = Evento007;
            txtTitulo.text = TRADU.i.Traducir("Herramientas Perdidas");

            txtDescripcion.text = L("Al levantar el campamento faltan varias herramientas. Puede que hayan quedado tiradas en la oscuridad.\n\n", "As camp is struck, several tools are missing. They may have been left lying somewhere in the dark.\n\n", "Ao desmontar o acampamento, faltam várias ferramentas. Talvez tenham ficado jogadas no escuro.\n\n", "收拾营地时，发现少了好几件工具，可能是落在黑暗里了。\n\n");
            txtDescripcion.text += L("El carretero jura que guardó el martillo, las dos sierras y la caja de clavos. Sin esas herramientas, reparar la próxima rueda será mucho más difícil.\n\n", "The driver swears he put away the hammer, both saws and the box of nails. Without them, fixing the next broken wheel will be much harder.\n\n", "O carroceiro jura que guardou o martelo, as duas serras e a caixa de pregos. Sem essas ferramentas, vai ser bem mais difícil consertar a próxima roda quebrada.\n\n", "车夫发誓自己收好了锤子、两把锯子和那盒钉子。没了这些工具，下次车轮坏了就难修了。\n\n");
            txtDescripcion.text += L("<color=#ba3fef>Retraso de 5 horas.</color>\n\n", "<color=#ba3fef>5-hour delay.</color>\n\n", "<color=#ba3fef>Atraso de 5 horas.</color>\n\n", "<color=#ba3fef>延误5小时。</color>\n\n");
            txtDescripcion.text += L("<color=#ba3fef>-12 Materiales.</color>\n\n", "<color=#ba3fef>-12 Materials.</color>\n\n", "<color=#ba3fef>-12 Materiais.</color>\n\n", "<color=#ba3fef>-12 材料。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Buscarlas");
            textBotonB.text = TRADU.i.Traducir("Reemplazarlas");
        }
        if (ID == 106) // Escalofríos Nocturnos
        {
            imRetrato.sprite = Evento005;
            txtTitulo.text = TRADU.i.Traducir("Escalofríos Nocturnos");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text = "<b><color=#d1006f>" + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> se despertó varias veces con escalofríos y malestar. Al amanecer apenas puede sostenerse en pie.\n\n");
            }
            else
            {
                txtDescripcion.text = TRADU.i.Traducir("Uno de los Héroes se despertó varias veces con escalofríos y malestar. Al amanecer apenas puede sostenerse en pie.\n\n");
            }
            txtDescripcion.text += L("Ni las mantas consiguen quitarle el frío. Los curanderos le traen un caldo caliente y le aconsejan reposo.\n\n", "Even under the blankets, the chill won't pass. The healers bring hot broth and recommend rest.\n\n", "Nem as mantas espantam o frio. Os curandeiros trazem um caldo quente e recomendam repouso.\n\n", "裹着毯子还是冷。治疗师端来热汤，嘱咐这名英雄好好休息。\n\n");

            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>Estado Enfermo durante 3 días.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 107) // Noche en Vela
        {
            imRetrato.sprite = Evento010;
            txtTitulo.text = TRADU.i.Traducir("Noche en Vela");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text = "<b><color=#d1006f>" + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> no logró descansar bien por una serie de pesadillas y sobresaltos.\n\n");
            }
            else
            {
                txtDescripcion.text = TRADU.i.Traducir("Uno de los Héroes no logró descansar bien por una serie de pesadillas y sobresaltos.\n\n");
            }

            txtDescripcion.text += L("Al amanecer le cuesta seguir el ritmo de los demás.\n\n", "At dawn, keeping up with the others is a struggle.\n\n", "Ao amanhecer, custa a acompanhar o ritmo dos outros.\n\n", "天亮后，这位英雄几乎跟不上其他人的步伐。\n\n");
            txtDescripcion.text += L("Tiene ojeras profundas, se sobresalta con cualquier ruido y casi no prueba el desayuno. Cuando le preguntan qué soñó, solo niega con la cabeza y sigue ajustando sus correas.\n\n", "There are deep shadows under their eyes; they flinch at every sound and barely touch breakfast. When asked what they dreamed, they only shake their head and keep adjusting their straps.\n\n", "Tem olheiras profundas, se assusta com qualquer ruído e quase não toca no café da manhã. Quando perguntam o que sonhou, apenas balança a cabeça e continua ajustando as correias.\n\n", "眼圈乌黑，一点动静就会惊跳，早饭也几乎没动。有人问做了什么梦，也只是摇摇头，继续整理身上的皮带。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>+1 Fatiga.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 108) // Práctica Imprudente
        {
            imRetrato.sprite = Evento009;
            txtTitulo.text = TRADU.i.Traducir("Práctica Imprudente");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text = "<b><color=#d1006f>" + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> quiso aprovechar el descanso para practicar por su cuenta. Un mal movimiento terminó en una lesión innecesaria.\n\n");
            }
            else
            {
                txtDescripcion.text = TRADU.i.Traducir("Uno de los Héroes quiso aprovechar el descanso para practicar por su cuenta. Un mal movimiento terminó en una lesión innecesaria.\n\n");
            }
            txtDescripcion.text += L("La torcedura duele cada vez que apoya el pie. Los veteranos le aconsejan que por hoy deje la práctica.\n\n", "Every step jars the sprain. The veterans suggest calling it a day.\n\n", "A torção dói sempre que põe o pé no chão. Os veteranos aconselham encerrar o treino por hoje.\n\n", "脚一着地，扭伤的地方就疼。老兵劝这名英雄今天先别练了。\n\n");

            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>Sufre una Herida.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 109) // Brasas Errantes
        {
            imRetrato.sprite = Evento001;
            txtTitulo.text = TRADU.i.Traducir("Brasas Errantes");

            txtDescripcion.text = TRADU.i.Traducir("El viento nocturno arrastra brasas encendidas desde los árboles caídos y obliga a mover parte del campamento una y otra vez.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Nadie duerme del todo tranquilo en el Bosque Ardiente.\n\n");
            txtDescripcion.text += L("Los guardias pasan la noche apagando chispas con mantas mojadas y los niños duermen dentro de los carros. Al amanecer, varias lonas tienen agujeros quemados.\n\n", "The guards spend the night beating out sparks with wet blankets, and the children sleep inside the wagons. By dawn, several canvases have burn holes.\n\n", "Os guardas passam a noite apagando faíscas com mantas molhadas, e as crianças dormem dentro das carroças. Ao amanhecer, várias lonas têm buracos queimados.\n\n", "守卫们整夜用湿毯子扑打火星，孩子们睡在车里。天亮时，好几块篷布都被烧出了洞。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>+1 Fatiga, -4 Esperanza</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 110) // Tronco Reavivado
        {
            imRetrato.sprite = Evento001;
            txtTitulo.text = TRADU.i.Traducir("Tronco Reavivado");

            txtDescripcion.text = TRADU.i.Traducir("Ya entrada la noche, un tronco que parecía apagado vuelve a encenderse cerca de los carros.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Apagan el fuego a tiempo, aunque pierden parte de los Suministros.\n\n");
            txtDescripcion.text += L("Nadie sufrió quemaduras. Varias mantas quedaron inservibles y medio campamento sigue tosiendo por el humo.\n\n", "No one was burned. Several blankets are ruined, and half the camp is still coughing from the smoke.\n\n", "Ninguém se queimou. Várias mantas ficaram inutilizadas e metade do acampamento ainda tosse por causa da fumaça.\n\n", "没人烧伤，但好几条毯子都烧坏了，营地里还有一半人在咳嗽。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>-12 Suministros</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 111) // Cánticos de Madrugada
        {
            imRetrato.sprite = Evento010;
            txtTitulo.text = TRADU.i.Traducir("Cánticos de Madrugada");

            txtDescripcion.text = TRADU.i.Traducir("Antes del amanecer, unos cánticos graves atraviesan el Paso y llegan al campamento mezclados con el viento.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Nadie ve a los Kale'Tav, pero el sonido basta para que casi nadie vuelva a dormir tranquilo.\n\n");
            txtDescripcion.text += L("Los Civiles se abrazan bajo las mantas y los guardias aprietan sus armas, mirando hacia la oscuridad. Cuando sale el sol, el canto se apaga.\n\n", "The Civilians huddle together under their blankets and the guards grip their weapons, staring into the dark. When the sun rises, the chanting fades.\n\n", "Os Civis se abraçam sob as mantas e os guardas apertam as armas, olhando para a escuridão. Quando o sol nasce, o canto se apaga.\n\n", "平民们在毯子下紧紧相拥，守卫们握紧武器，盯着黑暗。太阳升起时，吟唱声渐渐消失了。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>+1 Fatiga, -4 Esperanza</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 112) // Huellas alrededor del Campamento
        {
            imRetrato.sprite = Evento007;
            txtTitulo.text = TRADU.i.Traducir("Huellas alrededor del Campamento");

            txtDescripcion.text = TRADU.i.Traducir("Al amanecer encuentran huellas frescas marcando un círculo incompleto alrededor del campamento.\n\n");
            txtDescripcion.text += L("Quien las dejó llegó hasta el campamento sin que la guardia lo advirtiera.\n\n", "Whoever left them got this close without the guards noticing.\n\n", "Quem deixou essas pegadas chegou até o acampamento sem que os guardas percebessem.\n\n", "留下脚印的人摸到了营地边上，守卫却毫无察觉。\n\n");
            txtDescripcion.text += L("El rastro pasa junto a las tiendas de los niños y se aleja de los carros de provisiones. Los guías sospechan que alguien vino a observar los relevos de la guardia.\n\n", "The tracks skirt the children's tents and veer away from the supply wagons. The guides suspect someone came to watch the changing of the guard.\n\n", "As pegadas passam junto às barracas das crianças e se afastam das carroças de provisões. Os guias suspeitam que alguém veio observar a troca da guarda.\n\n", "脚印从孩子们的帐篷旁经过，却绕开了补给车。向导怀疑有人来摸清守卫换岗的时辰。\n\n");
            txtDescripcion.text += L("<color=#ba3fef>Retraso de 5 horas.</color>\n\n", "<color=#ba3fef>5-hour delay.</color>\n\n", "<color=#ba3fef>Atraso de 5 horas.</color>\n\n", "<color=#ba3fef>延误5小时。</color>\n\n");
            txtDescripcion.text += L("<color=#ba3fef>Los rumores corren igual: -9 Esperanza.</color>\n\n", "<color=#ba3fef>Rumours spread anyway: -9 Hope.</color>\n\n", "<color=#ba3fef>Os boatos correm mesmo assim: -9 de Esperança.</color>\n\n", "<color=#ba3fef>流言还是传开了：-9 希望。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Revisar");
            textBotonB.text = TRADU.i.Traducir("Mantener la calma");
        }
        if (ID == 113) // Vigilia Helada
        {
            imRetrato.sprite = Evento010;
            txtTitulo.text = TRADU.i.Traducir("Vigilia Helada");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text = "<b><color=#d1006f>" + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> pasó buena parte de la noche en vela, atento a cada ruido del viento entre las piedras.\n\n");
            }
            else
            {
                txtDescripcion.text = TRADU.i.Traducir("Uno de los Héroes pasó buena parte de la noche en vela, atento a cada ruido del viento entre las piedras.\n\n");
            }

            txtDescripcion.text += TRADU.i.Traducir("Al amanecer sigue en pie, pero el descanso no alcanzó para despejarle la cabeza.\n\n");
            txtDescripcion.text += L("Al servirse el caldo, le tiembla tanto la mano que derrama un poco.\n\n", "Their hand shakes as they ladle out the broth, spilling some of it.\n\n", "Ao se servir do caldo, a mão treme tanto que derrama um pouco.\n\n", "盛汤时手抖得厉害，汤洒了出来。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>Obtiene Baja Moral por 3 días.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 114) // Símbolo en la Nieve
        {
            imRetrato.sprite = Evento001;
            txtTitulo.text = TRADU.i.Traducir("Símbolo en la Nieve");

            txtDescripcion.text = TRADU.i.Traducir("Muy cerca de las tiendas aparece un símbolo Kale'Tav trazado durante la noche sobre la nieve endurecida.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("La marca deja claro que la Caravana fue observada mientras dormía.\n\n");
            txtDescripcion.text += L("Nadie de guardia vio ni oyó nada. Algunos Civiles quieren borrarlo de inmediato; otros temen que eso sea justamente lo que esperan. Mientras tanto, el símbolo sigue ahí, casi brillando con la primera luz del día.\n\n", "No one on watch saw or heard a thing. Some Civilians want to erase it at once; others fear that is exactly what is expected of them. Meanwhile, the symbol is still there, almost gleaming in the first light of day.\n\n", "Ninguém de guarda viu ou ouviu nada. Alguns Civis querem apagá-lo imediatamente; outros temem que seja exatamente isso o que se espera deles. Enquanto isso, o símbolo continua ali, quase brilhando com a primeira luz do dia.\n\n", "守夜的人什么都没看见，也什么都没听见。有些平民想马上把它抹掉，另一些人则担心，这恰恰是对方想看到的。与此同时，那个符号仍留在原地，在晨光中几乎闪闪发亮。\n\n");
            txtDescripcion.text += KaleTavRituales.FuerzaActual < KaleTavRituales.FuerzaMaxima
                ? TRADU.i.Traducir("<color=#ba3fef><b>La Fuerza Kale'Tav aumenta en 1. -2 Esperanza.</b></color>")
                : "<color=#ba3fef><b>" + BitacoraTextos.T("-2 Esperanza.", "-2 Hope.", "-2 Esperança.", "-2 希望。") + "</b></color>";

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 115) // Luz Ahogada
        {
            imRetrato.sprite = Evento001;
            txtTitulo.text = TRADU.i.Traducir("Luz Ahogada");

            txtDescripcion.text = TRADU.i.Traducir("El hollín obstruye las lámparas. Cada vez que alguien consigue encender una mecha húmeda, el viento la apaga.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("A oscuras, pocos se atreven a cerrar los ojos.\n\n");
            txtDescripcion.text += L("En la oscuridad, cada crujido suena más cerca y cada sombra parece moverse. Hasta los guardias hablan en susurros.\n\n", "In the dark, every creak sounds closer and every shadow seems to move. Even the guards speak in whispers.\n\n", "Na escuridão, cada rangido soa mais perto e cada sombra parece se mexer. Até os guardas falam aos sussurros.\n\n", "黑暗中，每一声吱呀都像是更近了，每一道影子都像在移动。就连守卫们也压低了声音说话。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>+1 Fatiga, -3 Esperanza</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 116) // Techo Inestable
        {
            imRetrato.sprite = Evento007;
            txtTitulo.text = TRADU.i.Traducir("Techo Inestable");

            participanteEvento1 = elegido ?? SortearSano();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            txtDescripcion.text = TRADU.i.Traducir("La Caravana acampa en un galpón saqueado. Cada vez que cruje el techo hundido, todos alzan la vista.\n\n");
            txtDescripcion.text += L("Las vigas están podridas y una ya se dobla sobre los carros. Si cede durante la noche, alguien va a terminar debajo. Mudarse costaría horas.\n\n", "The beams are rotten and one is already sagging over the wagons. If it gives way during the night, someone will end up underneath. Moving would cost hours.\n\n", "As vigas estão podres e uma já se curva sobre as carroças. Se ceder durante a noite, alguém vai acabar embaixo. Mudar de lugar custaria horas.\n\n", "房梁已经腐朽，有一根正弯垂在车辆上方。要是夜里塌下来，肯定会有人被压在底下。换地方又得耽误好几个小时。\n\n");
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text += "<b><color=#d1006f>" + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> puede intentar asegurarlo antes de que ceda.\n\n");
            }
            else
            {
                txtDescripcion.text += TRADU.i.Traducir("Uno de los Héroes puede intentar asegurarlo antes de que ceda.\n\n");
            }
            AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, ObtenerTSReflejosTotal(participanteEvento1), DificultadTechoInestable,
                "+35 Experiencia.", "+35 Experience.", "+35 de Experiência.",
                "obtiene Herida.", "suffers an Injury.", "sofre um Ferimento.",
            "+35 经验。",
            "受到负伤。");

            txtDescripcion.text += L("<color=#ba3fef>+1 Fatiga.</color>\n\n", "<color=#ba3fef>+1 Fatigue.</color>\n\n", "<color=#ba3fef>+1 de Fadiga.</color>\n\n", "<color=#ba3fef>+1 疲劳。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Asegurarlo");
            textBotonB.text = TRADU.i.Traducir("Mover campamento");
        }
        if (ID == 117) // Ruidos en la Bodega
        {
            imRetrato.sprite = Evento005;
            txtTitulo.text = TRADU.i.Traducir("Ruidos en la Bodega");

            txtDescripcion.text = L("De una bodega cerrada, cerca del campamento, llegan golpes, una respiración áspera y algo que se arrastra entre los barriles.\n\n", "From a locked cellar near the camp come knocks, a rasping breath and something dragging itself between the barrels.\n\n", "De um porão fechado, perto do acampamento, vêm batidas, uma respiração áspera e algo se arrastando entre os barris.\n\n", "营地附近一间锁着的地窖里传来敲击声、粗重的喘息，还有什么东西在木桶间拖行。\n\n");
            txtDescripcion.text += L("La puerta está atrancada desde afuera, con tablas clavadas a las apuradas. Alguien no quería que lo que hay dentro saliera. Los Civiles se alejan en silencio, pero los golpes no se detienen y el campamento entero espera una decisión.\n\n", "The door is barred from the outside, with planks hastily nailed across it. Someone did not want whatever is inside to get out. The Civilians back away quietly, but the knocking does not stop, and the whole camp waits for a decision.\n\n", "A porta está trancada por fora, com tábuas pregadas às pressas. Alguém não queria que o que está lá dentro saísse. Os Civis se afastam em silêncio, mas as batidas não param, e o acampamento inteiro espera uma decisão.\n\n", "门是从外面堵死的，上面草草钉着木板。有人不想让里面的东西出来。平民们悄悄退开，可撞击声没有停，整个营地都在等一个决定。\n\n");
            txtDescripcion.text += L("<color=#d8a205>Comenzará una batalla.</color>\n\n", "<color=#d8a205>A battle will begin.</color>\n\n", "<color=#d8a205>Uma batalha começará.</color>\n\n", "<color=#d8a205>将开始一场战斗。</color>\n\n");
            txtDescripcion.text += L("<color=#ba3fef>+1 Fatiga.</color>\n\n", "<color=#ba3fef>+1 Fatigue.</color>\n\n", "<color=#ba3fef>+1 de Fadiga.</color>\n\n", "<color=#ba3fef>+1 疲劳。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Investigar");
            textBotonB.text = TRADU.i.Traducir("Atrancar");
        }
        if (ID == 118) // Lista en la Pared
        {
            imRetrato.sprite = Evento010;
            txtTitulo.text = TRADU.i.Traducir("Lista en la Pared");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text = "<b><color=#d1006f>" + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> encuentra en una pared una larga lista de nombres escritos a las apuradas, tachados a medida que Nedukazal iba cayendo.\n\n");
            }
            else
            {
                txtDescripcion.text = TRADU.i.Traducir("Uno de los Héroes encuentra en una pared una larga lista de nombres escritos a las apuradas, tachados a medida que Nedukazal iba cayendo.\n\n");
            }

            txtDescripcion.text += TRADU.i.Traducir("Al cerrar los ojos, sigue viendo los nombres tachados.\n\n");
            txtDescripcion.text += L("Algunos nombres tienen al lado una palabra: huyó, murió, desaparecido. Los últimos ni siquiera llegaron a tacharse, como si ya no hubiera quedado nadie para hacerlo.\n\n", "Some names have a single word beside them: fled, dead, missing. The last ones were never even crossed out, as if there was no one left to do it.\n\n", "Alguns nomes têm ao lado uma palavra: fugiu, morreu, desaparecido. Os últimos nem chegaram a ser riscados, como se já não restasse ninguém para fazê-lo.\n\n", "有些名字旁边写着一个词：逃走、死亡、失踪。最后几个名字甚至没来得及划掉，仿佛已经没有人留下来做这件事了。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>Obtiene Baja Moral por 3 días.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }

        // EVENTOS DE DESCANSO BUENOS GENERICOS 301-399
        if (ID == 301) // Noche Serena
        {
            imRetrato.sprite = Evento207;
            txtTitulo.text = TRADU.i.Traducir("Noche Serena");

            txtDescripcion.text = TRADU.i.Traducir("Por una noche, el campamento se mantiene en calma. No hay sobresaltos, no hay discusiones y hasta el aire parece más liviano.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("El descanso le hace bien a la Caravana.\n\n");
            txtDescripcion.text += L("Los guardias se relevan sin despertar a nadie. Junto a los carros, alguien tararea una canción.\n\n", "The watch changes without waking anyone. Someone hums a tune by the wagons.\n\n", "Os guardas trocam de turno sem acordar ninguém. Perto das carroças, alguém cantarola.\n\n", "守卫换岗时没惊醒任何人。车旁有人轻声哼着歌。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>-1 Fatiga</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 302) // Fogón Compartido
        {
            imRetrato.sprite = Evento202;
            txtTitulo.text = TRADU.i.Traducir("Fogón Compartido");

            txtDescripcion.text = TRADU.i.Traducir("Alrededor del fogón, algunos Civiles y Héroes comparten historias simples, comida caliente y un rato de charla.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Hacía días que no se sentaban todos juntos.\n\n");
            txtDescripcion.text += L("Un Civil descorcha una botella de vino que guardaba para una ocasión especial. Nadie le pregunta cuál.\n\n", "A Civilian uncorks a bottle of wine he'd been saving for a special occasion. Nobody asks which one.\n\n", "Um Civil abre uma garrafa de vinho que guardava para uma ocasião especial. Ninguém pergunta qual.\n\n", "一名平民打开了一瓶留着过节的酒。没人问今天是什么节。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>+6 Esperanza</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 303) // Manos Voluntariosas
        {
            imRetrato.sprite = Evento204;
            txtTitulo.text = TRADU.i.Traducir("Manos Voluntariosas");

            txtDescripcion.text = TRADU.i.Traducir("Antes de dormir, un grupo de Civiles se ofrece a ayudar con tareas atrasadas del campamento.\n\n");
            txtDescripcion.text += L("Unos remiendan las lonas y otros engrasan los ejes. Hasta los más chicos ayudan a ordenar la carga.\n\n", "Some mend the wagon covers while others grease the axles. Even the youngest help sort the cargo.\n\n", "Uns remendam as lonas, outros lubrificam os eixos. Até os menores ajudam a organizar a carga.\n\n", "有人缝补篷布，有人给车轴上油，连小孩子也来帮忙整理货物。\n\n");
            txtDescripcion.text += L("<color=#a0e812>+1 carga de Productivos.</color>\n\n",
                "<color=#a0e812>+1 stack of Productive.</color>\n\n",
                "<color=#a0e812>+1 acúmulo de Produtivos.</color>\n\n", "<color=#a0e812>+1层高效。</color>\n\n");
            txtDescripcion.text += L("<color=#a0e812>+4 Esperanza.</color>\n\n", "<color=#a0e812>+4 Hope.</color>\n\n", "<color=#a0e812>+4 de Esperança.</color>\n\n", "<color=#a0e812>+4 希望。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Organizar");
            textBotonB.text = TRADU.i.Traducir("Descansar");
        }
        if (ID == 304) // Sueño Reparador
        {
            imRetrato.sprite = Evento210;
            txtTitulo.text = TRADU.i.Traducir("Sueño Reparador");

            txtDescripcion.text = TRADU.i.Traducir("El cansancio pesa, pero esta vez el campamento logra dormir sin interrupciones. Incluso quienes suelen despertarse con cualquier ruido descansan mejor.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Al amanecer, el ánimo acompaña.\n\n");
            txtDescripcion.text += L("Hay risas durante el desayuno, los carreteros cargan sin quejarse y hasta el cielo parece menos gris. Nadie sabe cuánto va a durar, pero por hoy la Caravana arranca con fuerzas renovadas.\n\n", "There is laughter over breakfast, the wagoners load up without complaint and even the sky seems less grey. No one knows how long it will last, but today the Caravan sets off with renewed strength.\n\n", "Há risadas no café da manhã, os carroceiros carregam sem reclamar e até o céu parece menos cinzento. Ninguém sabe quanto vai durar, mas hoje a Caravana parte com forças renovadas.\n\n", "早饭时有说有笑，车夫们装车毫无怨言，连天空都显得不那么灰暗了。没人知道这能持续多久，但今天，车队带着重新振作的精神出发了。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>-1 Fatiga, +3 Esperanza</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 305) // Hallazgo entre los Carros
        {
            imRetrato.sprite = Evento203;
            txtTitulo.text = TRADU.i.Traducir("Hallazgo entre los Carros");

            txtDescripcion.text = L("Al ordenar los carros aparece un lote de provisiones que nadie había anotado.\n\n", "While sorting the wagons, someone finds a batch of provisions that was never recorded.\n\n", "Ao arrumar as carroças, aparece um lote de provisões que ninguém tinha anotado.\n\n", "整理车辆时，发现了一批从未登记过的补给。\n\n");
            txtDescripcion.text += L("Bajo unas mantas viejas encuentran sacos de harina, carne salada y dos quesos envueltos en tela. Nadie recuerda haberlos guardado ahí.\n\n", "Under a pile of old blankets lie sacks of flour, salted meat and two cheeses wrapped in cloth. No one remembers putting them there.\n\n", "Debaixo de umas mantas velhas encontram sacos de farinha, carne salgada e dois queijos embrulhados em pano. Ninguém se lembra de ter guardado tudo ali.\n\n", "旧毯子底下压着几袋面粉、一些腌肉和两块用布包好的奶酪。没人记得是谁放在那里的。\n\n");
            txtDescripcion.text += L("<color=#a0e812>+20 Suministros.</color>\n\n", "<color=#a0e812>+20 Supplies.</color>\n\n", "<color=#a0e812>+20 Suprimentos.</color>\n\n", "<color=#a0e812>+20 补给。</color>\n\n");
            txtDescripcion.text += L("<color=#a0e812>+5 Esperanza.</color>\n\n", "<color=#a0e812>+5 Hope.</color>\n\n", "<color=#a0e812>+5 de Esperança.</color>\n\n", "<color=#a0e812>+5 希望。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Guardar");
            textBotonB.text = TRADU.i.Traducir("Repartir");
        }
        if (ID == 306) // Bolsa Olvidada
        {
            imRetrato.sprite = Evento203;
            txtTitulo.text = TRADU.i.Traducir("Bolsa Olvidada");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text = "<b><color=#d1006f>" + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> encontró una pequeña bolsa atrapada entre mantas y cuerdas mientras acomodaba los carros.\n\n");
            }
            else
            {
                txtDescripcion.text = TRADU.i.Traducir("Uno de los Héroes encontró una pequeña bolsa atrapada entre mantas y cuerdas mientras acomodaba los carros.\n\n");
            }

            txtDescripcion.text += TRADU.i.Traducir("Dentro había un consumible todavía intacto, olvidado desde hace quién sabe cuánto.\n\n");
            txtDescripcion.text += L("Nadie reconoce las iniciales bordadas en la bolsa. Tras preguntar de carro en carro, deciden aprovechar el contenido.\n\n", "No one recognises the initials stitched on the pouch. They ask at every wagon, but no one claims it. They decide to put the contents to use.\n\n", "Ninguém reconhece as iniciais bordadas na bolsa. Depois de perguntar de carroça em carroça, decidem aproveitar o conteúdo.\n\n", "没人认得袋上绣的姓名首字母。挨车问过也没人认领，大家便决定用掉里面的东西。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>Obtienes 1 consumible.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 307) // Lección junto al Fuego
        {
            imRetrato.sprite = Evento202;
            txtTitulo.text = TRADU.i.Traducir("Lección junto al Fuego");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text = "<b><color=#d1006f>" + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> pasó buena parte del descanso repasando errores y aciertos del camino junto al fuego.\n\n");
            }
            else
            {
                txtDescripcion.text = TRADU.i.Traducir("Uno de los Héroes pasó buena parte del descanso repasando errores y aciertos del camino junto al fuego.\n\n");
            }

            txtDescripcion.text += TRADU.i.Traducir("Alguien pregunta qué harían distinto si volvieran a caer en una emboscada.\n\n");
            txtDescripcion.text += L("Entre sorbos de caldo, un veterano de la escolta cuenta cómo salió con vida de una emboscada años atrás.\n\n", "Between sips of broth, a veteran of the escort tells how he survived an ambush years ago.\n\n", "Entre goles de caldo, um veterano da escolta conta como sobreviveu a uma emboscada anos atrás.\n\n", "一名护卫老兵边喝汤边讲起多年前自己是怎么从一场伏击中逃生的。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>Gana 45 Experiencia.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 308) // Palabras Necesarias
        {
            imRetrato.sprite = Evento208;
            txtTitulo.text = TRADU.i.Traducir("Palabras Necesarias");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text = TRADU.i.Traducir("Antes de dormir, varios Civiles se acercan a <b><color=#d1006f>") + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> para agradecerle por lo que viene haciendo.\n\n");
            }
            else
            {
                txtDescripcion.text = TRADU.i.Traducir("Antes de dormir, varios Civiles se acercan a uno de los Héroes para agradecerle por lo que viene haciendo.\n\n");
            }

            txtDescripcion.text += TRADU.i.Traducir("Hasta entonces, creía que nadie se había dado cuenta.\n\n");
            txtDescripcion.text += L("Una niña le regala una piedra pulida que encontró en el camino, y una anciana le promete rezar por su regreso.\n\n", "A little girl gives a polished stone she found on the road, and an old woman promises to pray for a safe return.\n\n", "Uma menina dá de presente uma pedra polida que encontrou no caminho, e uma anciã promete rezar pelo seu retorno.\n\n", "一个小女孩送上一块路上捡到的光滑石子，一位老妇人则许诺会为平安归来祈祷。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>Obtiene Alta Moral por 4 días.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 309) // Calor de las Cenizas
        {
            imRetrato.sprite = Evento207;
            txtTitulo.text = TRADU.i.Traducir("Calor de las Cenizas");

            txtDescripcion.text = TRADU.i.Traducir("Bajo la ceniza, la tierra aún está tibia.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Esta noche el calor alcanza para todos.\n\n");
            txtDescripcion.text += L("Los Civiles extienden las mantas directamente sobre el suelo tibio y los niños se duermen enseguida. Por una vez, también los adultos duermen de corrido, sin despertarse con frío a mitad de la noche.\n\n", "The Civilians spread their blankets straight onto the warm ground and the children fall asleep at once. For once, even the adults sleep through the night without waking up cold.\n\n", "Os Civis estendem as mantas diretamente sobre o chão morno e as crianças adormecem logo. Pela primeira vez, até os adultos dormem a noite inteira sem acordar com frio.\n\n", "平民们直接把毯子铺在温热的地面上，孩子们很快就睡着了。难得一次，连大人们也一觉睡到天亮，半夜没有被冻醒。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>-1 Fatiga</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 310) // Hongos del Carbón
        {
            imRetrato.sprite = Evento203;
            txtTitulo.text = TRADU.i.Traducir("Hongos del Carbón");

            txtDescripcion.text = TRADU.i.Traducir("Entre raíces chamuscadas y troncos huecos, algunos Civiles encuentran hongos resistentes al calor todavía aprovechables.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Juntan suficientes para reponer parte de las reservas.\n\n");
            txtDescripcion.text += L("Una anciana que conoce el bosque revisa cada uno antes de que vaya a la olla y descarta los dudosos sin dar explicaciones. Nadie se atreve a discutirle.\n\n", "An old woman who knows the forest checks each one before it goes into the pot and discards the doubtful ones without explanation. No one dares argue with her.\n\n", "Uma anciã que conhece a floresta examina cada um antes de ir para a panela e descarta os duvidosos sem dar explicações. Ninguém se atreve a discutir com ela.\n\n", "一位熟悉这片森林的老妇人在下锅前逐一检查，把可疑的挑出来扔掉，也不多做解释。没人敢跟她争。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>+18 Suministros</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 314) // Paredón contra el Viento
        {
            imRetrato.sprite = Evento207;
            txtTitulo.text = TRADU.i.Traducir("Paredón contra el Viento");

            txtDescripcion.text = TRADU.i.Traducir("La Caravana acampa al pie de un paredón de roca que frena las ráfagas más fuertes del Paso.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Esta noche las lonas apenas se mueven.\n\n");
            txtDescripcion.text += L("Las fogatas arden parejas, la sopa se calienta sin volcarse y hasta los bueyes se echan a dormir sin inquietud.\n\n", "The fires burn evenly, the soup heats without spilling and even the oxen lie down to sleep without unease.\n\n", "As fogueiras ardem por igual, a sopa esquenta sem derramar e até os bois se deitam para dormir sem inquietação.\n\n", "篝火烧得平稳，汤热了也不会打翻，就连役牛也安心地卧下睡了。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>-1 Fatiga</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 315) // Paso en Silencio
        {
            imRetrato.sprite = Evento202;
            txtTitulo.text = TRADU.i.Traducir("Paso en Silencio");

            txtDescripcion.text = TRADU.i.Traducir("Cae la noche. Por primera vez en días no se oyen tambores, cuervos ni cánticos a lo lejos.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Al principio, todos escuchan con atención. Pasan las horas y el campamento se aquieta.\n\n");
            txtDescripcion.text += L("Algunos guardias se quedan despiertos de todos modos, por costumbre, pero hasta ellos terminan cabeceando junto al fuego.\n\n", "Some guards stay awake anyway, out of habit, but even they end up nodding off by the fire.\n\n", "Alguns guardas ficam acordados mesmo assim, por costume, mas até eles acabam cochilando junto ao fogo.\n\n", "有些守卫出于习惯仍然醒着，但最后连他们也在火边打起了瞌睡。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>+5 Esperanza</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 316) // Rastro del Rebaño
        {
            imRetrato.sprite = Evento209;
            txtTitulo.text = TRADU.i.Traducir("Rastro del Rebaño");

            txtDescripcion.text = TRADU.i.Traducir("Antes de levantar el campamento, encuentran un rastro de animales que cruza una ladera más amable que la ruta habitual.\n\n");
            txtDescripcion.text += L("Las huellas son de cabras monteses, que siempre eligen el camino más firme. Seguirlas implicaría desviarse un poco, pero los guías creen que podría ahorrar horas de lucha contra el hielo y el barro, si el terreno no los traiciona más adelante.\n\n", "The tracks belong to mountain goats, which always choose the firmest ground. Following them would mean a slight detour, but the guides think it could save hours of struggling through ice and mud, if the terrain does not betray them further on.\n\n", "As pegadas são de cabras-monteses, que sempre escolhem o caminho mais firme. Segui-las implicaria um pequeno desvio, mas os guias acham que poderia poupar horas de luta contra o gelo e a lama, se o terreno não os trair mais adiante.\n\n", "这些足迹是野山羊留下的，它们总会挑最结实的路走。跟着走要稍微绕一点，但向导们认为，只要前面的地形不出岔子，就能省下好几个小时与冰雪泥泞的搏斗。\n\n");
            txtDescripcion.text += L("<color=#a0e812>Puede abrir un Atajo.</color>\n\n", "<color=#a0e812>May open a Shortcut.</color>\n\n", "<color=#a0e812>Pode abrir um Atalho.</color>\n\n", "<color=#a0e812>可能开辟一条捷径。</color>\n\n");
            txtDescripcion.text += L("<color=#a0e812>Revela nodos cercanos.</color>\n\n", "<color=#a0e812>Reveals nearby nodes.</color>\n\n", "<color=#a0e812>Revela nós próximos.</color>\n\n", "<color=#a0e812>揭示附近节点。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Seguirlo");
            textBotonB.text = TRADU.i.Traducir("Estudiarlo");
        }
        if (ID == 317) // Aurora del Paso
        {
            imRetrato.sprite = Evento210;
            txtTitulo.text = TRADU.i.Traducir("Aurora del Paso");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text = "<b><color=#d1006f>" + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> contempla en silencio la aurora helada que se abre sobre las cumbres antes de la marcha.\n\n");
            }
            else
            {
                txtDescripcion.text = TRADU.i.Traducir("Uno de los Héroes contempla en silencio la aurora helada que se abre sobre las cumbres antes de la marcha.\n\n");
            }

            txtDescripcion.text += TRADU.i.Traducir("Cuando se apagan los últimos colores, vuelve a los carros con mejor ánimo.\n\n");
            txtDescripcion.text += L("Todavía mira hacia las cumbres cuando los carros se ponen en marcha.\n\n", "As the wagons start to roll, the Hero is still looking back at the peaks.\n\n", "Quando as carroças começam a andar, ainda olha para os picos.\n\n", "车队动身时，这名英雄还在回望山巅。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>Gana 35 Experiencia y Alta Moral por 3 días.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 318) // Ventana Vigilante
        {
            imRetrato.sprite = Evento209;
            txtTitulo.text = TRADU.i.Traducir("Ventana Vigilante");

            txtDescripcion.text = TRADU.i.Traducir("Desde lo alto, los guardias distinguen caminos, corrales y tejados que no se veían desde abajo.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Desde allí se ve por dónde salir de las ruinas.\n\n");
            txtDescripcion.text += L("Los guías dibujan un mapa rápido sobre un trozo de lona antes de bajar.\n\n", "The guides sketch a quick map on a scrap of canvas before coming down.\n\n", "Os guias desenham um mapa rápido num pedaço de lona antes de descer.\n\n", "下来之前，向导们在一块篷布上匆匆画了张地图。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>Se revelarán nodos cercanos.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 319) // Fogón entre Escombros
        {
            imRetrato.sprite = Evento207;
            txtTitulo.text = TRADU.i.Traducir("Fogón entre Escombros");

            txtDescripcion.text = TRADU.i.Traducir("Entre los muros derruidos, la Caravana usa lonas viejas y carretas rotas para resguardar el fogón del viento.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Desde el camino no se ve la luz del fuego. Esta noche pueden dormir tranquilos.\n\n");
            txtDescripcion.text += L("Alguien encuentra una olla abollada entre los restos y la sopa de esa noche sabe mejor que nunca.\n\n", "Someone finds a dented pot among the debris, and that night's soup tastes better than ever.\n\n", "Alguém encontra uma panela amassada entre os escombros, e a sopa daquela noite tem um sabor melhor do que nunca.\n\n", "有人在废墟里翻出一口凹了的锅，那晚的汤比以往任何时候都香。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>-1 Fatiga</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 320) // Patio de Evacuación
        {
            imRetrato.sprite = Evento206;
            txtTitulo.text = TRADU.i.Traducir("Patio de Evacuación");

            txtDescripcion.text = TRADU.i.Traducir("Al reparo de un patio de posta, ocultos por lonas y carros volcados, encuentran a varios habitantes de Nedukazal esperando el momento para huir.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Al enterarse de que la Caravana partirá al amanecer, piden sumarse antes de que los Zarkil vuelvan a cruzar la región.\n\n");
            txtDescripcion.text += L("Traen poco equipaje, pero conocen bien los caminos de la región.\n\n", "They carry little baggage, but they know the roads of the region well.\n\n", "Trazem pouca bagagem, mas conhecem bem os caminhos da região.\n\n", "他们行李不多，却对这一带的道路了如指掌。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>+5-10 Civiles, +3 Esperanza</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 321) // Carta sin Enviar
        {
            imRetrato.sprite = Evento210;
            txtTitulo.text = TRADU.i.Traducir("Carta sin Enviar");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text = "<b><color=#d1006f>" + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> encuentra una carta que nunca llegó a salir de Nedukazal, escrita para alguien que esperaba noticias fuera del reino.\n\n");
            }
            else
            {
                txtDescripcion.text = TRADU.i.Traducir("Uno de los Héroes encuentra una carta que nunca llegó a salir de Nedukazal, escrita para alguien que esperaba noticias fuera del reino.\n\n");
            }

            txtDescripcion.text += TRADU.i.Traducir("Al leerla, piensa en quienes aún esperan noticias de la Caravana.\n\n");
            txtDescripcion.text += L("La guarda con cuidado entre sus cosas, con la idea de entregarla si algún día llega a destino.\n\n", "They tuck it carefully among their belongings, intending to deliver it if they ever reach its destination.\n\n", "Guarda a carta com cuidado entre suas coisas, com a ideia de entregá-la se algum dia chegar ao destino.\n\n", "小心地把信收进自己的行囊，打算哪天若能抵达，就亲手把它送到。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>Gana 40 Experiencia y Alta Moral por 3 días.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 311) // Comerciante Visitante
        {
            imRetrato.sprite = Evento208;
            txtTitulo.text = TRADU.i.Traducir("Comerciante Visitante");

            txtDescripcion.text = TRADU.i.Traducir("Cuando el campamento ya está armado, un comerciante rezagado se acerca a la Caravana con una mula cargada y una sonrisa cansada.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Dice que viene siguiendo el rastro del convoy desde hace días y que, si lo dejas instalarse un rato, puede abrir un pequeño puesto antes de seguir su camino.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>Al continuar, se abrirá un Puesto Comercial.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 312) // Refuerzo en el Camino
        {
            imRetrato.sprite = Evento201;
            txtTitulo.text = TRADU.i.Traducir("Refuerzo en el Camino");

            txtDescripcion.text = TRADU.i.Traducir("Ya entrada la noche, una figura se acerca al campamento con las manos a la vista y el equipo a cuestas.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Perdió a su grupo en el camino. Pide un lugar en la Caravana y ofrece luchar a tu lado.\n\n");
            txtDescripcion.text += L("Al dejar el equipo en el suelo, se le ven varias cicatrices recientes.\n\n", "As the traveller sets down their pack, you notice several fresh scars.\n\n", "Quando põe a bagagem no chão, dá para ver várias cicatrizes recentes.\n\n", "来人放下行囊，露出几道新疤。\n\n");
            txtDescripcion.text += L("<color=#a0e812>Un Héroe se une a la Caravana.</color>\n\n", "<color=#a0e812>A Hero joins the Caravan.</color>\n\n", "<color=#a0e812>Um Herói se junta à Caravana.</color>\n\n", "<color=#a0e812>一位英雄加入车队。</color>\n\n");
            txtDescripcion.text += L("<color=#d6d6d6>Sigue su camino.</color>", "<color=#d6d6d6>They go their own way.</color>", "<color=#d6d6d6>Segue o seu caminho.</color>", "<color=#d6d6d6>对方独自离开。</color>");

            textBotonA.text = TRADU.i.Traducir("Aceptar");
            textBotonB.text = TRADU.i.Traducir("Rechazar");
        }
        if (ID == 313) // Mensaje desde Serria
        {
            imRetrato.sprite = Evento201;
            txtTitulo.text = TRADU.i.Traducir("Mensaje desde Serria");

            txtDescripcion.text = TRADU.i.Traducir("En mitad del descanso, un ave desciende sobre uno de los carros con un mensaje atado a la pata.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("La nota viene de Serria: han enviado una misión de salvamento para asistir a la Caravana y marcan un punto de encuentro más adelante en el camino.\n\n");
            txtDescripcion.text += L("Los Civiles se pasan la nota de mano en mano, aunque muchos no saben leer.\n\n", "The Civilians pass the note from hand to hand, though many of them cannot read.\n\n", "Os Civis passam o bilhete de mão em mão, embora muitos não saibam ler.\n\n", "平民们把字条一个接一个地传看，尽管他们中许多人并不识字。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>Al continuar, se marcará una Misión de Salvamento en el mapa.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }

        // EVENTOS ESPECIFICOS (que no toquen al azar)  401 a ++
        if (ID == IdsEventoCampania.Claro)
        {
            imRetrato.sprite = Evento201;
            txtTitulo.text = TRADU.i.Traducir("Claro");

            claro.Relato = TRADU.i.Traducir("Has llegado a un hermoso claro que la corrupción y la pestilencia parecen no haber tocado.\n");
            claro.Relato += TRADU.i.Traducir("Es un excelente lugar para descansar y recuperar fuerzas.\n\n\n\n\n");

            //El efecto de los eventos se aplica al apretar el boton de salir o de opcion
            claro.Efectos = TRADU.i.Traducir("<color=#a0e812><b>+5 Esperanza.\n\nDescansar en este lugar tendrá también beneficios adicionales:\n-El Aliento Negro avanzará menos.\n-+10% curación recibida.\n-El evento será positivo.</b></color>");

            string premioClaro = L("\n- Ganás 1 carga de ", "\n- Gain 1 stack of ", "\n- Receba 1 acúmulo de ", "\n- 获得1层")
                + EnlacesEstadoEvento.TextoEstado(TipoEstadoCaravana.Presteza) + ".";
            txtDescripcion.text = claro.Relato + claro.Efectos + premioClaro;
            EnlacesEstadoEvento.VincularFueraDeEvento(txtDescripcion);
            botonA.SetActive(false);

            textBotonB.text = TRADU.i.Traducir("Continuar");


        }
        if (ID == 402) //
        {
            imRetrato.sprite = Evento201;
            txtTitulo.text = TRADU.i.Traducir("Asentamiento");

            txtDescripcion.text = TRADU.i.Traducir("Has llegado a un pequeño asentamiento. Los Civiles están desorganizados y necesitan liderazgo para sobrevivir al Aliento Negro.");
            txtDescripcion.text += L("\n\nLas defensas están a medio construir. Mientras unos discuten si quedarse o huir, otros ya esperan junto a los carros con sus pertenencias.\n", "\n\nThe defences are half built. While some argue over whether to stay or flee, others already stand by the wagons with their belongings.\n", "\n\nAs defesas estão pela metade. Enquanto alguns discutem se devem ficar ou fugir, outros já esperam ao lado das carroças com seus pertences.\n", "\n\n防御工事只修了一半。有人还在争论是走是留，有人已经带着家当等在车旁。\n");
            txtDescripcion.text += TRADU.i.Traducir("\nSe unirán 15-25 Civiles a la Caravana y aportarán 50-60 Suministros, 6-8 Materiales, 2-4 Bueyes y 60-70 Oro.");
            txtDescripcion.text += TRADU.i.Traducir("\nUn Héroe aleatorio se sumará a tus fuerzas.\n\n\n\n\n");



            //El efecto de los eventos se aplica al apretar el boton de salir o de opcion
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>\nAl descansar aquí, recibes un 20% más de curación.</b></color>");

            botonA.SetActive(false);

            textBotonB.text = TRADU.i.Traducir("Continuar");


        }
        if (ID == IdsEventoCampania.Recursos)
        {
            imRetrato.sprite = Evento201;
            txtTitulo.text = TRADU.i.Traducir("Recursos");

            recursos.Relato = TRADU.i.Traducir("Has llegado a un lugar rico en recursos naturales. Los Civiles recolectaron lo que pudieron.");

            recursos.Nedukazal = CampaignManager.Instance.scAtributosZona.ID == 3;
            if (recursos.Nedukazal)
            { recursos.Botin = TRADU.i.Traducir("\nSe conseguirán 25-40 Materiales y 60-85 Suministros."); }
            else
            { recursos.Botin = TRADU.i.Traducir("\nSe conseguirán 18-30 Materiales y 70-110 Suministros."); }

            //El efecto de los eventos se aplica al apretar el boton de salir o de opcion
            recursos.Descanso = TRADU.i.Traducir("<color=#a0e812><b>\n\nAl descansar aquí, las tareas de Recolección son un 20% más eficaces.</b></color>");

            txtDescripcion.text = recursos.Relato + recursos.Botin + recursos.Descanso;
            botonA.SetActive(false);

            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 404) //Mision de Rescate solicitada en menu descanso
        {
            imRetrato.sprite = Evento201;
            txtTitulo.text = TRADU.i.Traducir("Misión de Salvamento");

            txtDescripcion.text = TRADU.i.Traducir("El ave mensajera regresa con un mensaje atado a las patas. Indica el punto exacto donde la Caravana deberá encontrarse con el equipo de salvamento y los recursos cedidos por la ciudad de Serria.\n");
            txtDescripcion.text += L("\nLos Civiles celebran la noticia en voz baja y los guías marcan el lugar en sus mapas antes de seguir.\n", "\nThe Civilians celebrate the news quietly, and the guides mark the spot on their maps before moving on.\n", "\nOs Civis comemoram a notícia em voz baixa, e os guias marcam o local em seus mapas antes de seguir.\n", "\n平民们低声庆祝这个消息，向导们则在出发前把那个地点标在了地图上。\n");

            //El efecto de los eventos se aplica al apretar el boton de salir o de opcion
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>\n\nSe marcó en el camino el nodo donde te encontrarás con el equipo de salvamento.</b></color>");

            botonA.SetActive(false);

            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 405) //Llegar a Recursos solicitada en menu descanso
        {
            imRetrato.sprite = Evento201;
            txtTitulo.text = TRADU.i.Traducir("Un encuentro esperado");

            txtDescripcion.text = TRADU.i.Traducir("Has llegado al lugar señalado por el ave mensajera y te encuentras con el equipo de salvamento enviado por la Ciudad Puerto de Serria.\nEnseguida saludan a la Caravana y comienzan a descargar los recursos que trajeron para ayudarles en su travesía.\n\nLos ánimos mejoran de inmediato: ya no están solos en esta lucha.\n");


            int suministros = 30;
            suministros += MetaprogresionManager.Instance.SerriaTierGranjas * 10;

            //El efecto de los eventos se aplica al apretar el boton de salir o de opcion
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>\n\nSe han entregado ") + suministros + TRADU.i.Traducir(" Suministros. +25 Esperanza, +20 Materiales, +200 Oro. Un nuevo personaje se suma a la Caravana.</b></color>");
            CampaignManager.Instance.CambiarSuministrosActuales(suministros);
            CampaignManager.Instance.CambiarMaterialesActuales(20);
            CampaignManager.Instance.CambiarOroActual(200);
            CampaignManager.Instance.CambiarEsperanzaActual(25);
            if (!reclutamientoEventoResuelto)
            {
                reclutamientoEventoResuelto = true;
                int randomHeroe = UnityEngine.Random.Range(1, 101);
                if (CampaignManager.Instance.AgregarHeroeDeSalvamento(randomHeroe <= 50 ? 4 : 2))
                {
                    txtDescripcion.text += "\n" + L("Ganás 1 carga de ", "Gain 1 stack of ", "Você recebe 1 acúmulo de ", "获得1层")
                        + EnlacesEstadoEvento.TextoEstado(TipoEstadoCaravana.Compromiso) + ".";
                    EnlacesEstadoEvento.VincularFueraDeEvento(txtDescripcion);
                }
            }
            botonA.SetActive(false);

            textBotonB.text = TRADU.i.Traducir("Continuar");
        }

        if (ID == 16) // Siluetas entre los Árboles
        {
            imRetrato.sprite = Evento010;
            txtTitulo.text = TRADU.i.Traducir("Siluetas entre los Árboles");

            txtDescripcion.text = L("Entre la maleza, a un costado del camino, algo se mueve. Nadie sabe decir si son personas o sombras.\n\n", "Something moves in the brush beside the road. No one can tell whether it is people or shadows.\n\n", "Algo se move no mato, ao lado do caminho. Ninguém sabe dizer se são pessoas ou sombras.\n\n", "路边的灌木丛里有东西在动。没人说得清那是人还是影子。\n\n");
            txtDescripcion.text += L("En los carros ya se habla de un ataque.\n\n", "In the wagons, people are already talking of an attack.\n\n", "Nas carroças já se fala de um ataque.\n\n", "车队里已经有人在说要遇袭了。\n\n");
            txtDescripcion.text += L("Los guardias se adelantan con las armas listas, pero la maleza vuelve a quedarse quieta. Algunos Civiles juran haber visto ojos; otros, solo ramas movidas por el viento. Nadie quiere ser quien se equivoque.\n\n", "The guards move ahead with weapons ready, but the undergrowth goes still again. Some Civilians swear they saw eyes; others, only branches stirred by the wind. No one wants to be the one who gets it wrong.\n\n", "Os guardas se adiantam com as armas prontas, mas o mato volta a ficar quieto. Alguns Civis juram ter visto olhos; outros, só galhos mexidos pelo vento. Ninguém quer ser quem se engana.\n\n", "守卫们握着武器上前查看，灌木丛却又恢复了平静。有些平民发誓看到了眼睛，也有人说只是风吹动的树枝。谁都不想成为判断错的那个人。\n\n");
            txtDescripcion.text += L("<color=#ba3fef>Acobardados en el próximo combate: -2 VAL a todos.</color>\n\n", "<color=#ba3fef>Cowed in the next battle: -2 VAL to all.</color>\n\n", "<color=#ba3fef>Acovardados no próximo combate: -2 VAL para todos.</color>\n\n", "<color=#ba3fef>下一场战斗陷入怯战：全体 VAL -2。</color>\n\n");
            txtDescripcion.text += L("<color=#ba3fef>Retraso de 5 horas.</color>\n\n", "<color=#ba3fef>5-hour delay.</color>\n\n", "<color=#ba3fef>Atraso de 5 horas.</color>\n\n", "<color=#ba3fef>延误5小时。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Cerrar filas");
            textBotonB.text = TRADU.i.Traducir("Revisar");
        }
        if (ID == 17) // Barro que Retiene
        {
            imRetrato.sprite = Evento007;
            txtTitulo.text = TRADU.i.Traducir("Barro Espeso");

            txtDescripcion.text = L("El barro se pega a las ruedas, a las botas y a los arreos. Cada paso cuesta el doble.\n\n", "The mud clings to wheels, boots and harnesses. Every step takes twice the effort.\n\n", "A lama gruda nas rodas, nas botas e nos arreios. Cada passo custa o dobro.\n\n", "烂泥粘住车轮、靴子和挽具，每走一步都要费双倍的力气。\n\n");
            txtDescripcion.text += L("Los bueyes se hunden hasta las rodillas, las ruedas giran en falso y los carreteros empujan con el agua a la cintura. Cada carro que sale del lodazal deja una zanja más profunda para el siguiente, y la columna se estira cada vez más.\n\n", "The oxen sink up to their knees, the wheels spin uselessly and the wagoners push with water up to their waists. Every wagon that gets out of the mire leaves a deeper rut for the next, and the column stretches out further and further.\n\n", "Os bois afundam até os joelhos, as rodas giram em falso e os carroceiros empurram com a água pela cintura. Cada carroça que sai do lamaçal deixa uma vala mais funda para a seguinte, e a coluna se estica cada vez mais.\n\n", "役牛陷到了膝盖，车轮空转，车夫们站在齐腰深的泥水里推车。每辆车从泥潭里出来，都给后面的车留下更深的车辙，队伍也拉得越来越长。\n\n");
            txtDescripcion.text += L("<color=#ba3fef>Aletargados: menos velocidad en el próximo viaje.</color>\n\n", "<color=#ba3fef>Sluggish: less speed on the next journey.</color>\n\n", "<color=#ba3fef>Letárgicos: menos velocidade na próxima viagem.</color>\n\n", "<color=#ba3fef>迟滞：下次旅程速度降低。</color>\n\n");
            txtDescripcion.text += L("<color=#ba3fef>+1 Fatiga.</color>\n\n", "<color=#ba3fef>+1 Fatigue.</color>\n\n", "<color=#ba3fef>+1 de Fadiga.</color>\n\n", "<color=#ba3fef>+1 疲劳。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Forzar");
            textBotonB.text = TRADU.i.Traducir("Reacomodar");
        }
        if (ID == 18) // Promesa Incumplida
        {
            imRetrato.sprite = Evento001;
            txtTitulo.text = TRADU.i.Traducir("Promesa Incumplida");

            txtDescripcion.text = L("Junto al camino hay una manta, un fogón frío y un cartel que promete ayuda a quien espere ahí. Nadie vino.\n\n", "Beside the road lie a blanket, a cold fire pit and a sign promising help to whoever waits there. No one came.\n\n", "Ao lado do caminho há um cobertor, uma fogueira fria e uma placa prometendo ajuda a quem esperasse ali. Ninguém veio.\n\n", "路边有一条毯子、一堆熄灭的篝火，还有块牌子写着在此等候就会有人来救。没有人来过。\n\n");
            txtDescripcion.text += L("La lluvia ya borró parte de la firma. Unos Civiles se detienen a leer lo poco que queda.\n\n", "Rain has washed away part of the signature. A few Civilians stop to read what's left.\n\n", "A chuva já apagou parte da assinatura. Alguns Civis param para ler o que sobrou.\n\n", "雨水冲掉了半个署名。几名平民停下脚步，辨认剩下的字迹。\n\n");
            txtDescripcion.text += L("<color=#ba3fef>Desmotivación: -20% Experiencia en el próximo combate.</color>\n\n", "<color=#ba3fef>Demotivation: -20% Experience in the next battle.</color>\n\n", "<color=#ba3fef>Desmotivação: -20% de Experiência no próximo combate.</color>\n\n", "<color=#ba3fef>士气低落：下一场战斗经验 -20%。</color>\n\n");
            txtDescripcion.text += L("<color=#ba3fef>Retraso de 5 horas.</color>\n\n", "<color=#ba3fef>5-hour delay.</color>\n\n", "<color=#ba3fef>Atraso de 5 horas.</color>\n\n", "<color=#ba3fef>延误5小时。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Seguir");
            textBotonB.text = TRADU.i.Traducir("Detenerse");
        }
        if (ID == 19) // Rutina Floja
        {
            imRetrato.sprite = Evento009;
            txtTitulo.text = TRADU.i.Traducir("Rutina Floja");

            txtDescripcion.text = L("Después de varias horas tranquilas, la Caravana avanza por costumbre. Los relevos llegan tarde y casi nadie mira el terreno.\n\n", "After several quiet hours, the Caravan moves out of habit. Watches change late and hardly anyone keeps an eye on the ground.\n\n", "Depois de várias horas tranquilas, a Caravana avança por costume. As trocas de guarda atrasam e quase ninguém olha o terreno.\n\n", "平静地走了几个小时后，车队只是凭习惯前行。换岗总是迟到，几乎没人留意周围的地形。\n\n");
            txtDescripcion.text += L("Los guardias charlan y los exploradores caminan a la par de los carros. Nadie se adelanta a revisar el camino.\n\n", "The guards chat among themselves. The scouts walk beside the wagons, leaving the road ahead unchecked.\n\n", "Os guardas conversam e os exploradores caminham ao lado das carroças. Ninguém vai à frente verificar a estrada.\n\n", "守卫们只顾着闲聊，斥候也跟在车旁。前面的路没人去探了。\n\n");
            txtDescripcion.text += L("<color=#ba3fef>Descuidados por 1 viaje: -10% Exploración y +10% emboscadas.</color>\n\n", "<color=#ba3fef>Careless for 1 journey: -10% Exploration and +10% ambushes.</color>\n\n", "<color=#ba3fef>Descuidados por 1 viagem: -10% de Exploração e +10% de emboscadas.</color>\n\n", "<color=#ba3fef>疏于防备，持续1次旅程：探索 -10%，遭伏击 +10%。</color>\n\n");
            txtDescripcion.text += L("<color=#ba3fef>+1 Fatiga.</color>\n\n", "<color=#ba3fef>+1 Fatigue.</color>\n\n", "<color=#ba3fef>+1 de Fadiga.</color>\n\n", "<color=#ba3fef>+1 疲劳。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Dejarla");
            textBotonB.text = TRADU.i.Traducir("Ordenar");
        }
        if (ID == 119) // Pesadillas Compartidas
        {
            imRetrato.sprite = Evento010;
            txtTitulo.text = TRADU.i.Traducir("Pesadillas Compartidas");

            txtDescripcion.text = TRADU.i.Traducir("Durante la noche, gritos ahogados despiertan a medio campamento. Al amanecer nadie logra explicar lo que soñó, pero el miedo sigue flotando entre las tiendas.\n\n");
            txtDescripcion.text += L("Varios recuerdan una figura inmóvil al borde del campamento. Antes de desmontar las tiendas, revisan los alrededores dos veces.\n\n", "Several people remember a figure standing perfectly still at the edge of camp. They check the perimeter twice before taking down the tents.\n\n", "Várias pessoas se lembram de uma figura imóvel na beira do acampamento. Antes de desmontar as barracas, dão duas voltas pelos arredores.\n\n", "好几个人都记得营地边上站着一个一动不动的身影。拆帐篷前，他们把四周检查了两遍。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>La Caravana queda Acobardada para el próximo combate.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 120) // Descanso Incompleto
        {
            imRetrato.sprite = Evento007;
            txtTitulo.text = TRADU.i.Traducir("Descanso Incompleto");

            txtDescripcion.text = TRADU.i.Traducir("El viento no afloja y los carros crujen toda la noche. En el suelo duro, pocos consiguen dormir.\n\n");
            txtDescripcion.text += L("Los bostezos se contagian, las discusiones se encienden por cualquier cosa y hasta los bueyes parecen más lentos al arrancar. Va a ser una jornada larga.\n\n", "The yawns spread, arguments flare over nothing and even the oxen seem slower to get moving. It is going to be a long day.\n\n", "Os bocejos se espalham, as discussões surgem por qualquer coisa e até os bois parecem mais lentos ao partir. Vai ser uma jornada longa.\n\n", "哈欠一个接一个，一点小事就能吵起来，连役牛起步都显得更慢。今天会是漫长的一天。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>La Caravana queda Aletargada.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 121) // Quejas en Voz Baja
        {
            imRetrato.sprite = Evento001;
            txtTitulo.text = TRADU.i.Traducir("Quejas en Voz Baja");

            txtDescripcion.text = L("Junto a las fogatas se habla en voz baja: cansancio, dudas, recuerdos de días mejores. Nadie se va, pero el ánimo se gasta.\n\n", "Around the fires people talk in low voices: weariness, doubts, memories of better days. No one leaves, but spirits wear thin.\n\n", "Junto às fogueiras se fala baixo: cansaço, dúvidas, lembranças de dias melhores. Ninguém vai embora, mas o ânimo se desgasta.\n\n", "篝火旁，人们低声说着疲惫、疑虑，还有从前的好日子。没人离开，但士气在一点点消磨。\n\n");
            txtDescripcion.text += L("Alguien recuerda la casa que dejó atrás. Otro pregunta si el puerto existe de verdad. Nadie le responde.\n\n", "Someone talks about the house they left behind. Someone else asks if the port is even real. No one answers.\n\n", "Alguém fala da casa que deixou para trás. Outra pessoa pergunta se o porto existe mesmo. Ninguém responde.\n\n", "有人说起离家前住的房子。又有人问，那座港口真的存在吗？没人回答。\n\n");
            txtDescripcion.text += L("<color=#ba3fef>Desmotivación: -20% Experiencia en el próximo combate.</color>\n\n", "<color=#ba3fef>Demotivation: -20% Experience in the next battle.</color>\n\n", "<color=#ba3fef>Desmotivação: -20% de Experiência no próximo combate.</color>\n\n", "<color=#ba3fef>士气低落：下一场战斗经验 -20%。</color>\n\n");
            txtDescripcion.text += L("<color=#ba3fef>-9 Esperanza.</color>\n\n", "<color=#ba3fef>-9 Hope.</color>\n\n", "<color=#ba3fef>-9 de Esperança.</color>\n\n", "<color=#ba3fef>-9 希望。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Escucharlas");
            textBotonB.text = TRADU.i.Traducir("Cortarlas");
        }
        if (ID == 122) // Fogatas Demasiado Lejos
        {
            imRetrato.sprite = Evento007;
            txtTitulo.text = TRADU.i.Traducir("Fogatas Demasiado Lejos");

            txtDescripcion.text = TRADU.i.Traducir("El campamento queda demasiado disperso. Las fogatas no se cubren entre sí, los llamados tardan en llegar y nadie sabe quién sigue atento.\n\n");
            txtDescripcion.text += L("Algunos grupos ni siquiera ven las luces de los otros, y entre las tiendas quedan zonas oscuras que nadie vigila. Si algo se acerca durante la noche, la alarma va a tardar demasiado en correr de un extremo al otro.\n\n", "Some groups cannot even see each other's lights, and dark gaps no one watches open up between the tents. If something approaches in the night, the alarm will take far too long to travel from one end to the other.\n\n", "Alguns grupos nem sequer veem as luzes dos outros, e entre as barracas ficam zonas escuras que ninguém vigia. Se algo se aproximar durante a noite, o alarme vai demorar demais para correr de uma ponta à outra.\n\n", "有些人群甚至看不到其他人的火光，帐篷之间留下了无人看守的黑暗地带。如果夜里有什么东西靠近，警报要从营地一头传到另一头，就太迟了。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>La Caravana queda Descuidada por 1 viaje.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 216) // Arenga en la Lluvia
        {
            imRetrato.sprite = Evento010;
            txtTitulo.text = TRADU.i.Traducir("Arenga en la Lluvia");

            participanteEvento1 = elegido ?? SortearSano();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            txtDescripcion.text = L("Llueve sin parar. Los Civiles caminan cabizbajos y cada vez más despacio.\n\n", "The rain won't let up. The Civilians trudge on, heads down, their pace slowing.\n\n", "A chuva não dá trégua. Os Civis caminham de cabeça baixa, cada vez mais devagar.\n\n", "雨下个不停。平民们低着头，越走越慢。\n\n");
            txtDescripcion.text += L("Las botas se hunden en el barro. Hace horas que solo se oye la lluvia sobre las lonas y el llanto de los niños.\n\n", "Boots sink into the mud. For hours the only sounds have been rain on canvas and children crying.\n\n", "As botas afundam na lama. Há horas só se ouvem a chuva nas lonas e o choro das crianças.\n\n", "靴子陷进泥里。几个小时来，耳边只有雨打篷布的声音和孩子的哭声。\n\n");
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text += TRADU.i.Traducir("<b><color=#d1006f>") + participanteEvento1.sNombre + L("</color></b> se sube a un carro para hablarles.\n\n", "</color></b> climbs onto a wagon to speak to them.\n\n", "</color></b> sobe numa carroça para falar com eles.\n\n", "</color></b> 爬上一辆车，准备对大家讲话。\n\n");
            }
            AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Mental, ObtenerTSMentalTotal(participanteEvento1), DificultadArengaEnLaLluvia,
                "Inspiración para el próximo combate y +30 Experiencia.", "Inspiration for the next battle and +30 Experience.", "Inspiração para o próximo combate e +30 de Experiência.",
                "+2 Esperanza.", "+2 Hope.", "+2 de Esperança.",
                "为下一场战斗获得鼓舞，+30 经验。",
                "+2 希望。",
                ColorBeneficio, ColorBeneficio);
            txtDescripcion.text += L("<color=#a0e812>+3 Esperanza.</color>\n\n", "<color=#a0e812>+3 Hope.</color>\n\n", "<color=#a0e812>+3 de Esperança.</color>\n\n", "<color=#a0e812>+3 希望。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Hablar");
            textBotonB.text = TRADU.i.Traducir("Seguir");
        }
        if (ID == 217) // Camino a Favor
        {
            imRetrato.sprite = Evento201;
            txtTitulo.text = TRADU.i.Traducir("Camino a Favor");

            txtDescripcion.text = L("La Caravana llega a un tramo de camino firme y despejado. No va a durar mucho, pero se puede aprovechar.\n\n", "The Caravan reaches a stretch of firm, clear road. It will not last long, but it can be put to good use.\n\n", "A Caravana chega a um trecho de caminho firme e livre. Não vai durar muito, mas dá para aproveitar.\n\n", "车队来到一段坚实平坦的路。这段路不会太长，但可以好好利用。\n\n");
            txtDescripcion.text += L("El suelo está seco, no hay ramas caídas ni piedras sueltas, y los bueyes avanzan con paso firme. Los guías proponen apurar la marcha mientras se pueda; los más cansados preferirían aprovechar para descansar un poco.\n\n", "The ground is dry, there are no fallen branches or loose stones, and the oxen move along with a steady stride. The guides suggest picking up the pace while it lasts; the most tired would rather use it to rest a little.\n\n", "O chão está seco, não há galhos caídos nem pedras soltas, e os bois avançam com passo firme. Os guias propõem apressar a marcha enquanto der; os mais cansados prefeririam aproveitar para descansar um pouco.\n\n", "地面干燥，没有断枝和碎石，役牛走得稳稳当当。向导们提议趁现在加快行进，最疲惫的那些人则更想借机歇一歇。\n\n");
            txtDescripcion.text += L("<color=#a0e812>Presteza: +20% velocidad de la Caravana en el próximo viaje.</color>\n\n", "<color=#a0e812>Swiftness: +20% Caravan speed on the next journey.</color>\n\n", "<color=#a0e812>Presteza: +20% de velocidade da Caravana na próxima viagem.</color>\n\n", "<color=#a0e812>迅捷：下次旅程中车队速度 +20%。</color>\n\n");
            txtDescripcion.text += L("<color=#a0e812>+3 Esperanza.</color>\n\n", "<color=#a0e812>+3 Hope.</color>\n\n", "<color=#a0e812>+3 de Esperança.</color>\n\n", "<color=#a0e812>+3 希望。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Aprovecharlo");
            textBotonB.text = TRADU.i.Traducir("Revisar");
        }
        if (ID == 218) // Juramento de la Escolta
        {
            imRetrato.sprite = Evento201;
            txtTitulo.text = TRADU.i.Traducir("Juramento de la Escolta");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            // Sólo para eventos que ya contemplan la alternativa sin segundo héroe.
            participanteEvento2 = CampaignManager.Instance.scMenuPersonajes.listaPersonajes.Exists(
                p => p && p != participanteEvento1 && !p.Camp_Muerto)
                ? CampaignManager.Instance.ObtenerPersonajeAleatorio(new List<Personaje> { participanteEvento1 })
                : null;
            retratoParticipante1.SetActive(participanteEvento1 != null);
            retratoParticipante2.SetActive(participanteEvento2 != null);
            txtDescripcion.text = L("Antes de partir, dos Héroes proponen jurar frente a todos que no cederán terreno mientras quede alguien a quien proteger.\n\n", "Before setting out, two Heroes offer to swear before everyone that they will not give ground while anyone is left to protect.\n\n", "Antes de partir, dois Heróis propõem jurar diante de todos que não cederão terreno enquanto houver alguém a proteger.\n\n", "出发前，两位英雄提出当众立誓：只要还有人需要保护，就绝不后退一步。\n\n");
            txtDescripcion.text += L("Los Civiles se acercan a escuchar. Los niños trepan a los carros para ver por encima de los adultos.\n\n", "The Civilians gather round to listen. Children climb onto the wagons to see over the adults' heads.\n\n", "Os Civis se aproximam para ouvir. As crianças sobem nas carroças para enxergar por cima dos adultos.\n\n", "平民们围过来听，孩子们爬上车，好越过大人的头顶看清两人。\n\n");
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
            }
            if (participanteEvento2 != null)
            {
                retratoParticipante2.GetComponent<Image>().sprite = participanteEvento2.spRetrato;
            }
            txtDescripcion.text += L("<color=#a0e812>Compromiso: +20% Experiencia en el próximo combate.</color>\n\n", "<color=#a0e812>Commitment: +20% Experience in the next battle.</color>\n\n", "<color=#a0e812>Compromisso: +20% de Experiência no próximo combate.</color>\n\n", "<color=#a0e812>尽责：下一场战斗经验 +20%。</color>\n\n");
            txtDescripcion.text += L("<color=#a0e812>+4 Esperanza.</color>\n\n", "<color=#a0e812>+4 Hope.</color>\n\n", "<color=#a0e812>+4 de Esperança.</color>\n\n", "<color=#a0e812>+4 希望。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Aceptar");
            textBotonB.text = TRADU.i.Traducir("Reservarse");
        }
        if (ID == 219) // Rastro Sospechoso
        {
            imRetrato.sprite = Evento008;
            txtTitulo.text = TRADU.i.Traducir("Rastro Sospechoso");

            participanteEvento1 = elegido ?? SortearSano();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            txtDescripcion.text = L("Junto al camino hay marcas recientes. Algo, o alguien, viene siguiendo a la columna.\n\n", "There are fresh marks beside the road. Something, or someone, has been following the column.\n\n", "Há marcas recentes ao lado do caminho. Algo, ou alguém, vem seguindo a coluna.\n\n", "路边有新留下的痕迹。有什么东西，或者什么人，一直跟着队伍。\n\n");
            txtDescripcion.text += L("Las huellas aparecen a ambos lados del sendero. Los guardias vuelven la vista atrás cada vez que cruje una rama.\n\n", "Tracks appear on both sides of the trail. The guards glance over their shoulders at every snap of a twig.\n\n", "Há pegadas dos dois lados da trilha. A cada estalo de galho, os guardas olham para trás.\n\n", "小路两侧都有足迹。每听见树枝折断的声音，守卫就回头张望。\n\n");
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text += TRADU.i.Traducir("<b><color=#d1006f>") + participanteEvento1.sNombre + L("</color></b> puede seguir el rastro y organizar la guardia.\n\n", "</color></b> can follow the trail and organise the watch.\n\n", "</color></b> pode seguir o rastro e organizar a vigia.\n\n", "</color></b> 可以追查痕迹，并安排守卫。\n\n");
            }
            AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, ObtenerTSReflejosTotal(participanteEvento1), DificultadRastroSospechoso,
                "Vigilante por 1 viaje y +30 Experiencia.", "Vigilant for 1 journey and +30 Experience.", "Vigilante por 1 viagem e +30 de Experiência.",
                "Descuidados por 3 viajes.", "Careless for 3 journeys.", "Descuidada por 3 viagens.",
            "获得警戒状态，持续1次旅程，+30 经验。",
            "陷入疏于防备，持续3次旅程。");
            txtDescripcion.text += L("<color=#a0e812>+2 Esperanza.</color>\n\n", "<color=#a0e812>+2 Hope.</color>\n\n", "<color=#a0e812>+2 de Esperança.</color>\n\n", "<color=#a0e812>+2 希望。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Leer el rastro");
            textBotonB.text = TRADU.i.Traducir("Seguir");
        }
        if (ID == 322) // Círculo de Historias
        {
            imRetrato.sprite = Evento201;
            txtTitulo.text = TRADU.i.Traducir("Círculo de Historias");

            txtDescripcion.text = TRADU.i.Traducir("Alguien empieza a contar una historia vieja junto al fuego. Otra voz corrige un detalle, otra suma un recuerdo, y pronto media Caravana está escuchando con una sonrisa cansada.\n\n");
            txtDescripcion.text += L("Hay historias de héroes antiguos, de cosechas abundantes y de inviernos que parecían eternos y, sin embargo, terminaron. Nadie interrumpe, y por un rato el fuego parece calentar más que de costumbre.\n\n", "There are tales of ancient heroes, of plentiful harvests and of winters that seemed endless and yet came to an end. No one interrupts, and for a while the fire seems warmer than usual.\n\n", "Há histórias de heróis antigos, de colheitas fartas e de invernos que pareciam eternos e, mesmo assim, terminaram. Ninguém interrompe, e por um tempo o fogo parece aquecer mais do que de costume.\n\n", "有古老英雄的传说，有丰收的往事，也有那些看似永无尽头、最终却还是过去了的寒冬。没人打断，有那么一会儿，篝火似乎比平时更暖和。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>La Caravana obtiene Inspiración para el próximo combate. +2 VAL a todos.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 323) // Campamento Ligero
        {
            imRetrato.sprite = Evento007;
            txtTitulo.text = TRADU.i.Traducir("Campamento Ligero");

            txtDescripcion.text = TRADU.i.Traducir("Sin que nadie lo ordene demasiado, el campamento se arma con lo justo y queda listo para levantarse en minutos. Hay una sensación compartida de que hoy convendrá moverse rápido.\n\n");
            txtDescripcion.text += L("Las mantas se enrollan apenas se usan, los carros quedan orientados hacia el camino y los bueyes duermen con los arneses cerca. Nadie lo dice, pero todos duermen con un ojo abierto.\n\n", "Blankets are rolled up as soon as they are used, the wagons are left facing the road and the oxen sleep with their harnesses close by. No one says it, but everyone sleeps with one eye open.\n\n", "As mantas são enroladas assim que usadas, as carroças ficam viradas para o caminho e os bois dormem com os arreios por perto. Ninguém diz, mas todos dormem com um olho aberto.\n\n", "毯子一用完就卷起来，车辆都朝着道路停放，役牛睡觉时挽具就放在身边。没人说出口，但每个人都睁着一只眼睡觉。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>La Caravana obtiene Presteza: +20% velocidad de caravana en el próximo viaje.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 324) // Repaso de Maniobras
        {
            imRetrato.sprite = Evento201;
            txtTitulo.text = TRADU.i.Traducir("Repaso de Maniobras");

            participanteEvento1 = elegido ?? SortearSano();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            txtDescripcion.text = TRADU.i.Traducir("Antes de dormir, un Héroe propone repasar señales, posiciones y respuestas rápidas. Podría dejar a todos mejor preparados para el próximo choque.\n\n");
            txtDescripcion.text += L("Algunos Civiles se ofrecen a hacer de enemigos, y los niños miran fascinados. Es tarde y el cansancio pesa, pero un error en la próxima batalla podría costar mucho más que unas horas de sueño.\n\n", "Some Civilians volunteer to play the enemy, and the children watch, fascinated. It is late and weariness weighs heavily, but a mistake in the next battle could cost far more than a few hours of sleep.\n\n", "Alguns Civis se oferecem para fazer o papel de inimigos, e as crianças assistem fascinadas. Já é tarde e o cansaço pesa, mas um erro na próxima batalha poderia custar muito mais do que algumas horas de sono.\n\n", "有些平民自告奋勇扮演敌人，孩子们看得入了迷。夜已深，疲惫沉沉，但下一场战斗中的一个失误，代价可能远不止几个小时的睡眠。\n\n");
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text += TRADU.i.Traducir("<b><color=#d1006f>") + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> puede dirigir el repaso.\n\n");
            }
            AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Mental, ObtenerTSMentalTotal(participanteEvento1), DificultadRepasoDeManiobras,
                "Compromiso y +35 Experiencia.", "Commitment and +35 Experience.", "Compromisso e +35 de Experiência.",
                "+1 Fatiga.", "+1 Fatigue.", "+1 de Fadiga.",
            "获得尽责，+35 经验。",
            "+1 疲劳。");
            txtDescripcion.text += L("<color=#a0e812>+2 Esperanza.</color>\n\n", "<color=#a0e812>+2 Hope.</color>\n\n", "<color=#a0e812>+2 de Esperança.</color>\n\n", "<color=#a0e812>+2 希望。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Repasar");
            textBotonB.text = TRADU.i.Traducir("Descansar");
        }
        if (ID == 325) // Guardias Relevados
        {
            imRetrato.sprite = Evento007;
            txtTitulo.text = TRADU.i.Traducir("Guardias Relevados");

            txtDescripcion.text = TRADU.i.Traducir("Los turnos de guardia salen mejor de lo esperado. Nadie queda de más, nadie llega tarde y el campamento entero se siente más atento sin perder descanso.\n\n");
            txtDescripcion.text += L("En cada relevo, los guardias informan a quienes llegan de todo lo que vieron. El resto del campamento duerme tranquilo.\n\n", "At each change of watch, the guards tell the next shift what they saw. The rest of the camp sleeps soundly.\n\n", "A cada troca de turno, os guardas contam aos que chegam tudo o que viram. O resto do acampamento dorme tranquilo.\n\n", "每逢换岗，守卫都把所见所闻告诉接班的人。营地里其他人睡得很安稳。\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>La Caravana obtiene Vigilante por 1 viaje. +10% Exploración y -10% emboscadas.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 96) // Humo Inquieto
        {
            imRetrato.sprite = Evento001;
            txtTitulo.text = TRADU.i.Traducir("Humo Inquieto");

            txtDescripcion.text = L("El viento gira y el humo se mete bajo las capuchas y las lonas. La Caravana avanza entre toses, cada vez más lenta.\n\n", "The wind turns and the smoke creeps under hoods and canvas. The Caravan coughs its way forward, slower and slower.\n\n", "O vento vira e a fumaça entra por baixo dos capuzes e das lonas. A Caravana avança entre tosses, cada vez mais lenta.\n\n", "风向一变，浓烟钻进兜帽和篷布底下。车队在一片咳嗽声中前进，越走越慢。\n\n");
            txtDescripcion.text += L("Los ojos lloran, los bueyes se detienen a cada rato y los guías apenas ven más allá de unos pocos pasos. Algunos Civiles proponen esperar a que el viento cambie; otros temen que el humo solo empeore si se quedan quietos.\n\n", "Eyes water, the oxen keep stopping and the guides can barely see more than a few paces ahead. Some Civilians suggest waiting for the wind to change; others fear the smoke will only get worse if they stand still.\n\n", "Os olhos lacrimejam, os bois param a todo momento e os guias mal enxergam além de alguns passos. Alguns Civis propõem esperar o vento mudar; outros temem que a fumaça só piore se ficarem parados.\n\n", "眼睛被熏得直流泪，役牛走走停停，向导们几步之外就几乎看不清了。有些平民提议等风向转变，另一些人则担心原地不动只会让烟雾更浓。\n\n");
            txtDescripcion.text += L("<color=#ba3fef>Aletargados: menos velocidad en el próximo viaje.</color>\n\n", "<color=#ba3fef>Sluggish: less speed on the next journey.</color>\n\n", "<color=#ba3fef>Letárgicos: menos velocidade na próxima viagem.</color>\n\n", "<color=#ba3fef>迟滞：下次旅程速度降低。</color>\n\n");
            txtDescripcion.text += L("<color=#ba3fef>Retraso de 5 horas.</color>\n\n", "<color=#ba3fef>5-hour delay.</color>\n\n", "<color=#ba3fef>Atraso de 5 horas.</color>\n\n", "<color=#ba3fef>延误5小时。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Avanzar");
            textBotonB.text = TRADU.i.Traducir("Esperar");
        }
        if (ID == 97) // Cuervos del Paso
        {
            imRetrato.sprite = Evento010;
            txtTitulo.text = TRADU.i.Traducir("Cuervos del Paso");

            participanteEvento1 = elegido ?? SortearSano();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            txtDescripcion.text = L("Una bandada de cuervos se posa junto al camino y no se mueve cuando pasa la Caravana. Ninguno grazna. Entre los Civiles ya se habla de mal presagio.\n\n", "A flock of crows settles by the road and does not stir as the Caravan passes. Not one of them caws. The Civilians are already muttering about bad omens.\n\n", "Um bando de corvos pousa junto ao caminho e não se mexe quando a Caravana passa. Nenhum grasna. Entre os Civis já se fala em mau presságio.\n\n", "一群乌鸦落在路边，车队经过时一动不动，一声不叫。平民们已经在议论这是凶兆。\n\n");
            txtDescripcion.text += L("Una anciana cuenta que los cuervos se posaron así la víspera de la gran nevada que se llevó a medio pueblo. Esta vez nadie se ríe.\n\n", "An old woman remembers the crows gathering just like this on the eve of the blizzard that killed half her village. This time nobody laughs.\n\n", "Uma senhora conta que os corvos pousaram assim na véspera da nevasca que matou metade do povoado. Desta vez, ninguém ri.\n\n", "一位老妇人说，当年那场夺去半村人性命的暴风雪来临前，乌鸦也是这样停在路边的。这回没人笑。\n\n");
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text += TRADU.i.Traducir("<b><color=#d1006f>") + participanteEvento1.sNombre + L("</color></b> puede espantarlos y cortar el rumor.\n\n", "</color></b> can scare them off and stop the talk.\n\n", "</color></b> pode espantá-los e cortar o boato.\n\n", "</color></b> 可以把它们赶走，平息议论。\n\n");
            }
            AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Mental, ObtenerTSMentalTotal(participanteEvento1), DificultadCuervosDelPaso,
                "+2 Esperanza.", "+2 Hope.", "+2 de Esperança.",
                "Acobardados para el próximo combate.", "Doubtful for the next battle.", "Acobardada para o próximo combate.",
            "+2 希望。",
            "下一场战斗陷入怯战状态。");
            txtDescripcion.text += L("<color=#ba3fef>Acobardados en el próximo combate: -2 VAL a todos.</color>\n\n", "<color=#ba3fef>Cowed in the next battle: -2 VAL to all.</color>\n\n", "<color=#ba3fef>Acovardados no próximo combate: -2 VAL para todos.</color>\n\n", "<color=#ba3fef>下一场战斗陷入怯战：全体 VAL -2。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Romper el clima");
            textBotonB.text = TRADU.i.Traducir("Seguir");
        }
        if (ID == 98) // Eco Bajo los Pies
        {
            imRetrato.sprite = Evento001;
            txtTitulo.text = TRADU.i.Traducir("Eco Bajo los Pies");

            txtDescripcion.text = L("Bajo los pies de la Caravana suena un golpeteo hueco. Se corta de golpe. La gente apura el paso y rompe filas.\n\n", "A hollow knocking sounds beneath the Caravan's feet, then stops abruptly. People break ranks as they hurry ahead.\n\n", "Pancadas ocas vêm debaixo do chão e param de repente. As pessoas apressam o passo e saem de formação.\n\n", "车队脚下传来空洞的敲击声，又戛然而止。人们加快脚步，队形也乱了。\n\n");
            txtDescripcion.text += L("Los guardias gritan para mantener el orden, pero los Civiles ya no escuchan: cada uno mira el suelo como si fuera a abrirse. Nadie quiere quedarse atrás.\n\n", "The guards shout to keep order, but the Civilians are no longer listening: each one stares at the ground as if it were about to open up. No one wants to be left behind.\n\n", "Os guardas gritam para manter a ordem, mas os Civis já não escutam: cada um olha para o chão como se ele fosse se abrir. Ninguém quer ficar para trás.\n\n", "守卫们大声喊着维持秩序，可平民们已经听不进去了：每个人都盯着地面，仿佛它随时会裂开。谁都不想落在后面。\n\n");
            txtDescripcion.text += L("<color=#ba3fef>Descuidados por 1 viaje: -10% Exploración y +10% emboscadas.</color>\n\n", "<color=#ba3fef>Careless for 1 journey: -10% Exploration and +10% ambushes.</color>\n\n", "<color=#ba3fef>Descuidados por 1 viagem: -10% de Exploração e +10% de emboscadas.</color>\n\n", "<color=#ba3fef>疏于防备，持续1次旅程：探索 -10%，遭伏击 +10%。</color>\n\n");
            txtDescripcion.text += L("<color=#ba3fef>+1 Fatiga.</color>\n\n", "<color=#ba3fef>+1 Fatigue.</color>\n\n", "<color=#ba3fef>+1 de Fadiga.</color>\n\n", "<color=#ba3fef>+1 疲劳。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Apurar");
            textBotonB.text = TRADU.i.Traducir("Cerrar filas");
        }
        if (ID == 295) // Veta de Resina
        {
            imRetrato.sprite = Evento201;
            txtTitulo.text = TRADU.i.Traducir("Veta de Resina");

            txtDescripcion.text = L("Una veta de resina endurecida marca un paso firme entre raíces y tierra negra. Es angosto, pero podría sacar rápido a la Caravana de esta zona.\n\n", "A seam of hardened resin marks firm footing among roots and black earth. It is narrow, but it could get the Caravan out of here quickly.\n\n", "Um veio de resina endurecida marca um caminho firme entre raízes e terra negra. É estreito, mas pode tirar a Caravana daqui depressa.\n\n", "一道硬化的树脂在树根和黑土间标出一条结实的小路。路很窄，但能让车队尽快离开这一带。\n\n");
            txtDescripcion.text += L("La resina brilla como ámbar bajo la ceniza y huele dulce, a bosque viejo. Los guías creen que aguantará el peso de los carros, aunque nadie sabe qué hay debajo si se quiebra.\n\n", "The resin gleams like amber beneath the ash and smells sweet, of old forest. The guides believe it will bear the weight of the wagons, though no one knows what lies beneath if it cracks.\n\n", "A resina brilha como âmbar sob a cinza e tem um cheiro doce, de floresta antiga. Os guias acreditam que vai aguentar o peso das carroças, embora ninguém saiba o que há embaixo se ela quebrar.\n\n", "树脂在灰烬下泛着琥珀般的光泽，散发着古老森林的甜香。向导们认为它能承受车辆的重量，但若是裂开，谁也不知道下面是什么。\n\n");
            txtDescripcion.text += L("<color=#a0e812>Presteza: +20% velocidad de la Caravana en el próximo viaje.</color>\n\n", "<color=#a0e812>Swiftness: +20% Caravan speed on the next journey.</color>\n\n", "<color=#a0e812>Presteza: +20% de velocidade da Caravana na próxima viagem.</color>\n\n", "<color=#a0e812>迅捷：下次旅程中车队速度 +20%。</color>\n\n");
            txtDescripcion.text += L("<color=#a0e812>+3 Esperanza.</color>\n\n", "<color=#a0e812>+3 Hope.</color>\n\n", "<color=#a0e812>+3 de Esperança.</color>\n\n", "<color=#a0e812>+3 希望。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Aprovechar");
            textBotonB.text = TRADU.i.Traducir("Cautela");
        }
        if (ID == 296) // Vigía del Hielo
        {
            imRetrato.sprite = Evento008;
            txtTitulo.text = TRADU.i.Traducir("Vigía del Hielo");

            participanteEvento1 = elegido ?? SortearSano();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            txtDescripcion.text = L("Un filo de roca y hielo se alza sobre el Paso. Desde arriba se vería venir cualquier peligro.\n\n", "A ridge of rock and ice rises above the Pass. From up there, any danger could be seen coming.\n\n", "Uma crista de rocha e gelo se ergue sobre o Passo. Lá de cima daria para ver qualquer perigo chegando.\n\n", "一道岩石与冰凌构成的山脊耸立在隘口上方。站在上面，任何危险都能提前看到。\n\n");
            txtDescripcion.text += L("La roca está cubierta de escarcha y el viento arrecia con la altura. Abajo se abre la quebrada.\n\n", "Frost coats the rock and the wind picks up higher on the ridge. A ravine yawns below.\n\n", "A geada cobre a rocha e o vento fica mais forte a cada metro da subida. Lá embaixo se abre um desfiladeiro.\n\n", "岩石上结着霜，越往上风越急。脚下就是深谷。\n\n");
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text += TRADU.i.Traducir("<b><color=#d1006f>") + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> puede trepar y vigilar desde arriba.\n\n");
            }
            AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, ObtenerTSReflejosTotal(participanteEvento1), DificultadVigiaDelHielo,
                "Vigilante por 1 viaje y +30 Experiencia.", "Vigilant for 1 journey and +30 Experience.", "Vigilante por 1 viagem e +30 de Experiência.",
                "+1 Fatiga.", "+1 Fatigue.", "+1 de Fadiga.",
            "获得警戒状态，持续1次旅程，+30 经验。",
            "+1 疲劳。");
            txtDescripcion.text += L("<color=#a0e812>+2 Esperanza.</color>\n\n", "<color=#a0e812>+2 Hope.</color>\n\n", "<color=#a0e812>+2 de Esperança.</color>\n\n", "<color=#a0e812>+2 希望。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Subir");
            textBotonB.text = TRADU.i.Traducir("No subir");
        }
        if (ID == 297) // Señal de los Resistentes
        {
            imRetrato.sprite = Evento201;
            txtTitulo.text = TRADU.i.Traducir("Señal de los Resistentes");

            txtDescripcion.text = L("En una pared a medio caer hay marcas recientes. No son de los Zarkil: las dejó gente que todavía resiste.\n\n", "There are fresh marks on a half-collapsed wall. They are not Zarkil marks: they were left by people who are still holding out.\n\n", "Numa parede meio caída há marcas recentes. Não são dos Zarkil: foram deixadas por gente que ainda resiste.\n\n", "一面半塌的墙上有新留下的记号。不是扎奇尔人留下的，而是仍在抵抗的人们。\n\n");
            txtDescripcion.text += L("Las flechas indican dónde esconderse. Los círculos señalan agua potable y las cruces marcan las casas que conviene evitar.\n\n", "Arrows point to hiding places, circles mark drinking water and crosses warn which houses to avoid.\n\n", "As setas indicam esconderijos, os círculos marcam onde há água potável e as cruzes mostram quais casas evitar.\n\n", "箭头指向藏身处，圆圈标出饮用水的位置，画着叉的房子得绕开。\n\n");
            txtDescripcion.text += L("<color=#a0e812>Compromiso: +20% Experiencia en el próximo combate.</color>\n\n", "<color=#a0e812>Commitment: +20% Experience in the next battle.</color>\n\n", "<color=#a0e812>Compromisso: +20% de Experiência no próximo combate.</color>\n\n", "<color=#a0e812>尽责：下一场战斗经验 +20%。</color>\n\n");
            txtDescripcion.text += L("<color=#a0e812>Inspiración en el próximo combate: +2 VAL a todos.</color>\n\n", "<color=#a0e812>Inspiration in the next battle: +2 VAL to all.</color>\n\n", "<color=#a0e812>Inspiração no próximo combate: +2 VAL para todos.</color>\n\n", "<color=#a0e812>下一场战斗获得鼓舞：全体 VAL +2。</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Seguirla");
            textBotonB.text = TRADU.i.Traducir("Responder");
        }

        PrepararEventoNuevo(ID, elegido); // EventosCampaniaNuevos.cs

        if (ID < 401 || ID > 405)
        {
            AplicarClavesColorSemanticas(ID);
        }
        AplicarIconosAConsecuencias();
        bool mostrado = ID switch
        {
            IdsEventoCampania.Claro => MostrarClaro(claro.Relato, claro.Efectos),
            IdsEventoCampania.Recursos => MostrarNodoRecursos(recursos.Relato, recursos.Descanso, recursos.Nedukazal),
            _ => false
        };
        if (!mostrado)
            MostrarPanelEventos(ID);
   }

    private PanelEventosCampania panelEventos;
    readonly System.Collections.Generic.List<PanelEventosCampania.Prueba> pruebasSello = new();

    // La mecánica ya se ejecutó. Sólo se aplaza el cierre mientras se lee el desenlace.
    private void CerrarTrasTirada()
    {
        if (eleccionEjecutando != null) eleccionEjecutando.aplicada = true;
        if (!panelEventos || !panelEventos.isActiveAndEnabled || !panelEventos.EsperarCierre())
            FinalizarDecision();
    }

    System.Action despuesDelEvento;

    internal void FinalizarDecision()
    {
        var continuar = despuesDelEvento;
        var nota = eleccionPendiente ?? eleccionEjecutando;
        eleccionPendiente = null;
        despuesDelEvento = null;
        gameObject.SetActive(false);
        ContinuarDecisionConBitacora(nota, continuar);
    }

    private PanelNodoRecursos panelNodoRecursos;
    private PanelClaroCampania panelClaro;

    private bool MostrarClaro(string relato, string efectos)
    {
        if (panelClaro == null)
        {
            panelClaro = PanelClaroCampania.Crear(this, txtDescripcion.font, spriteAssetRecursos);
            if (panelClaro == null)
                return false;

            OcultarPresentacionAnterior();
        }

        if (!panelClaro.Mostrar(txtTitulo.text, relato, efectos, textBotonB.text))
            return false;

        ActivarVistaEvento(panelClaro);
        return true;
    }

    private void ActivarVistaEvento(Component vista)
    {
        if (panelEventos != null)
            panelEventos.gameObject.SetActive(panelEventos == vista);
        if (panelNodoRecursos != null)
            panelNodoRecursos.gameObject.SetActive(panelNodoRecursos == vista);
        if (panelClaro != null)
            panelClaro.gameObject.SetActive(panelClaro == vista);
    }

    private bool MostrarNodoRecursos(string relato, string descanso, bool nedukazal)
    {
        if (panelNodoRecursos == null)
        {
            panelNodoRecursos = PanelNodoRecursos.Crear(this);
            if (panelNodoRecursos == null)
                return false;

            OcultarPresentacionAnterior();
        }

        ActivarVistaEvento(panelNodoRecursos);
        var rangos = RangosNodoRecursos(nedukazal);
        panelNodoRecursos.Mostrar(txtTitulo.text, relato, descanso, textBotonB.text, rangos.Materiales, rangos.Suministros);
        return true;
    }

    private static (Vector2Int Materiales, Vector2Int Suministros) RangosNodoRecursos(bool nedukazal)
    {
        return nedukazal
            ? (new Vector2Int(25, 40), new Vector2Int(30, 45)) // Nedukazal: suministros a la mitad (antes 60-85, 2026-12-13)
            : (new Vector2Int(18, 30), new Vector2Int(70, 110));
    }

    private void OcultarPresentacionAnterior()
    {
        // Los controles serializados siguen proporcionando texto, estado y retratos al evento.
        var fondoAnterior = GetComponent<Image>();
        if (fondoAnterior != null)
            fondoAnterior.enabled = false;

        foreach (Transform hijo in transform)
        {
            if (hijo.TryGetComponent<PanelEventosCampania>(out _) ||
                hijo.TryGetComponent<PanelNodoRecursos>(out _) ||
                hijo.TryGetComponent<PanelClaroCampania>(out _))
                continue;

            if (!hijo.TryGetComponent<CanvasGroup>(out var grupo))
                grupo = hijo.gameObject.AddComponent<CanvasGroup>();
            grupo.alpha = 0;
            grupo.interactable = false;
            grupo.blocksRaycasts = false;
        }
    }

    private void MostrarPanelEventos(int id)
    {
        if (panelEventos == null)
        {
            panelEventos = PanelEventosCampania.Crear(this, txtDescripcion.font, spriteAssetRecursos);
            if (panelEventos == null)
                return;

            OcultarPresentacionAnterior();
        }

        ActivarVistaEvento(panelEventos);
        string accionA = botonA.activeSelf ? textBotonA.text : null;
        string accionB = botonB.activeSelf ? textBotonB.text : null;
        string relato = txtDescripcion.text.Trim();
        string detalleA = null;
        string detalleB = null;
        int inicio = ObtenerInicioConsecuencias(relato);
        if (inicio >= 0)
        {
            // La línea puede empezar con <b> u otra etiqueta anterior al color.
            inicio = inicio == 0 ? 0 : relato.LastIndexOf('\n', inicio - 1) + 1;
            string consecuencias = relato.Substring(inicio).Trim();
            string[] bloques = consecuencias.Split(new[] { "\n\n" }, System.StringSplitOptions.RemoveEmptyEntries);
            if (accionA == null || accionB == null)
            {
                if (accionA != null)
                    detalleA = consecuencias;
                else
                    detalleB = consecuencias;
            }
            else if (TieneConsecuenciasEnOrdenDeOpciones(id) && bloques.Length == 2)
            {
                detalleA = bloques[0];
                detalleB = bloques[1];
            }
            else if ((id == 14 || id == 15 || id == 212 || id == 215) && bloques.Length == 1)
            {
                detalleB = bloques[0];
            }

            // Las consecuencias compartidas o sin una opción explícita se mantienen en el relato.
            if (detalleA != null || detalleB != null)
                relato = relato.Substring(0, inicio).TrimEnd();
        }

        if (PuedeDelegar && !Disponible(participanteEvento1))
        {
            accionA = null;
            pruebasSello.Clear();
            relato += "\n\n" + L("No hay héroes sanos para intervenir.", "No healthy heroes can step in.",
                "Não há heróis saudáveis para intervir.", "没有健康的英雄可以出面。");
        }
        panelEventos.Mostrar(txtTitulo.text, AdaptarTintaAlPapiro(relato),
            accionA, AdaptarTintaAlPapiro(detalleA), accionB, AdaptarTintaAlPapiro(detalleB),
            retratoParticipante1.activeSelf ? participanteEvento1?.spRetrato : null, participanteEvento1?.sNombre,
            retratoParticipante2.activeSelf ? participanteEvento2?.spRetrato : null, participanteEvento2?.sNombre,
            pruebasSello, participanteEvento1, participanteEvento2, id,
            id == IdsEventoCampania.HerramientasPerdidas
                ? L("Seguir sin herramientas", "Continue without tools", "Seguir sem ferramentas", "不带工具继续") : null,
            id == IdsEventoCampania.HerramientasPerdidas
                ? L("Sin retraso ni costo en materiales. +1 carga de Improductivos.", "No delay or materials cost. +1 stack of Unproductive.",
                    "Sem atraso nem custo de materiais. +1 acúmulo de Improdutivos.", "不耗时间或材料。获得1层低效。") : null);
    }

    internal void ElegirSinReponerHerramientas(string etiqueta) =>
        EjecutarDecisionConBitacora(2, etiqueta, ResolverSinReponerHerramientas);

    void ResolverSinReponerHerramientas()
    {
        if (eventoActual != IdsEventoCampania.HerramientasPerdidas || !isActiveAndEnabled
            || !panelEventos || !panelEventos.isActiveAndEnabled || panelEventos.MostrandoResultado) return;
        OtorgarEstadoCaravana(TipoEstadoCaravana.Improductivos, null);
        CerrarTrasTirada();
    }

    private static bool TieneConsecuenciasEnOrdenDeOpciones(int id)
    {
        return EsEventoNuevoConOpcionesEnOrden(id) || id is 3 or 4 or 6 or 7 or 8 or 10 or 11 or 12 or 13 or 14 or 15 or 16 or 17 or 18 or 19
            or 81 or 82 or 83 or 84 or 85 or 87 or 91 or 92 or 94 or 96 or 97 or 98
            or 102 or 103 or 105 or 112 or 116 or 117 or 121
            or 211 or 212 or 213 or 214 or 215 or 216 or 217 or 218 or 219
            or 282 or 284 or 292 or 295 or 296 or 297 or 303 or 305 or 312 or 316 or 324;
    }

    private static string AdaptarTintaAlPapiro(string texto)
    {
        return texto?
            .Replace(ColorBeneficio, "#BFD5A9")
            .Replace(ColorPerjuicio, "#ECA38C")
            .Replace(ColorRiesgo, "#EBC180")
            .Replace(ColorNeutral, "#E4D2BD")
            .Replace("#d1006f", "#F0BC8A");
    }

    private void Awake()
    {
        AplicarSpriteAssetRecursos();
        if (retratoParticipante1 != null) FichaPersonajeCampania.AplicarFiltro(retratoParticipante1.GetComponent<Image>());
        if (retratoParticipante2 != null) FichaPersonajeCampania.AplicarFiltro(retratoParticipante2.GetComponent<Image>());
    }

    private void OnValidate()
    {
        AplicarSpriteAssetRecursos();
    }

    private void AplicarSpriteAssetRecursos()
    {
        if (txtDescripcion != null && spriteAssetRecursos != null)
        {
            TextoIconosCombate.NormalizarSpriteAsset(spriteAssetRecursos);
            txtDescripcion.spriteAsset = spriteAssetRecursos;
        }
    }

    private void AplicarIconosAConsecuencias()
    {
        if (txtDescripcion == null || spriteAssetRecursos == null || string.IsNullOrEmpty(txtDescripcion.text))
        {
            return;
        }

        AplicarSpriteAssetRecursos();

        string texto = txtDescripcion.text;
        int inicioConsecuencias = ObtenerInicioConsecuencias(texto);
        if (inicioConsecuencias < 0)
        {
            return;
        }

        string introduccion = texto.Substring(0, inicioConsecuencias);
        string consecuencias = texto.Substring(inicioConsecuencias);
        txtDescripcion.text = introduccion + TextoRecursosCampania.FormatearRecursos(consecuencias, true);
    }

    private void AplicarClavesColorSemanticas(int idEvento)
    {
        if (txtDescripcion == null || string.IsNullOrEmpty(txtDescripcion.text))
        {
            return;
        }

        string[] lineas = txtDescripcion.text.Split('\n');
        for (int i = 0; i < lineas.Length; i++)
        {
            string linea = lineas[i];
            if (!ContieneColorSemantico(linea))
            {
                continue;
            }

            string color = ObtenerColorSemantico(idEvento, linea);
            linea = ReemplazarColoresSemanticos(linea, color);
            lineas[i] = "<color=" + color + ">" + linea + "</color>";
        }

        txtDescripcion.text = string.Join("\n", lineas);
    }

    private static bool ContieneColorSemantico(string linea)
    {
        return linea.IndexOf("<color=" + ColorBeneficio, System.StringComparison.OrdinalIgnoreCase) >= 0
            || linea.IndexOf("<color=" + ColorPerjuicio, System.StringComparison.OrdinalIgnoreCase) >= 0
            || linea.IndexOf("<color=" + ColorRiesgo, System.StringComparison.OrdinalIgnoreCase) >= 0
            || linea.IndexOf("<color=" + ColorNeutral, System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static string ObtenerColorSemantico(int idEvento, string linea)
    {
        string minusculas = linea.ToLowerInvariant();
        bool eraBeneficio = linea.IndexOf("<color=" + ColorBeneficio, System.StringComparison.OrdinalIgnoreCase) >= 0;
        bool eraPerjuicio = linea.IndexOf("<color=" + ColorPerjuicio, System.StringComparison.OrdinalIgnoreCase) >= 0;

        if (idEvento == 203)
        {
            return ContieneValorNegativo(linea) ? ColorRiesgo : ColorBeneficio;
        }

        if (idEvento == 204)
        {
            return linea.Contains("65-90") ? ColorRiesgo : ColorBeneficio;
        }

        if (idEvento == 206)
        {
            return ColorRiesgo;
        }

        if (idEvento == 207 || idEvento == 209)
        {
            return ColorBeneficio;
        }

        if ((idEvento == 213 || idEvento == 214) && ContieneValorNegativo(linea))
        {
            return ColorPerjuicio;
        }

        if (minusculas.Contains("comenzará una batalla")
            || minusculas.Contains("a battle will begin")
            || minusculas.Contains("uma batalha começará")
            || minusculas.Contains("combate normal")
            || minusculas.Contains("luchar con")
            || minusculas.Contains("fight the")
            || minusculas.Contains("lutar contra"))
        {
            return ColorRiesgo;
        }

        bool beneficioNumerico = ContieneValorPositivo(linea) && ContieneRecursoBeneficioso(minusculas);
        bool perjuicioNumerico = ContieneValorNegativo(linea) && ContieneRecursoBeneficioso(minusculas);
        bool aumentoPerjudicial = ContieneAumentoPerjudicial(minusculas);
        bool expresaContrapartida = minusculas.Contains(" pero ")
            || minusculas.Contains(" but ")
            || minusculas.Contains(", mas ");

        if (expresaContrapartida
            || (eraPerjuicio && beneficioNumerico && (perjuicioNumerico || aumentoPerjudicial)))
        {
            return ColorRiesgo;
        }

        if (linea.IndexOf("<color=" + ColorRiesgo, System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return ColorRiesgo;
        }

        if (linea.IndexOf("<color=" + ColorNeutral, System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return ColorNeutral;
        }

        if (eraBeneficio)
        {
            return ColorBeneficio;
        }

        return eraPerjuicio && beneficioNumerico && !perjuicioNumerico && !aumentoPerjudicial
            ? ColorBeneficio
            : ColorPerjuicio;
    }

    private static bool ContieneValorPositivo(string texto)
    {
        for (int i = 0; i < texto.Length - 1; i++)
        {
            if (texto[i] == '+' && char.IsDigit(texto[i + 1]))
            {
                return true;
            }
        }

        return false;
    }

    private static bool ContieneValorNegativo(string texto)
    {
        for (int i = 0; i < texto.Length - 1; i++)
        {
            if (texto[i] == '-'
                && char.IsDigit(texto[i + 1])
                && (i == 0 || !char.IsDigit(texto[i - 1])))
            {
                return true;
            }
        }

        return false;
    }

    private static bool ContieneRecursoBeneficioso(string texto)
    {
        return texto.Contains("esperanza") || texto.Contains("hope") || texto.Contains("esperança")
            || texto.Contains("oro") || texto.Contains("gold") || texto.Contains("ouro")
            || texto.Contains("materiales") || texto.Contains("materials") || texto.Contains("materiais")
            || texto.Contains("suministros") || texto.Contains("supplies") || texto.Contains("suprimentos")
            || texto.Contains("civiles") || texto.Contains("civilians") || texto.Contains("civis")
            || texto.Contains("experiencia") || texto.Contains("experience") || texto.Contains("experiência")
            || texto.Contains("buey") || texto.Contains("bueyes") || texto.Contains("ox") || texto.Contains("boi");
    }

    private static bool ContieneAumentoPerjudicial(string texto)
    {
        bool aumentaFatiga = texto.Contains("fatiga") || texto.Contains("fatigue") || texto.Contains("fadiga");
        bool avanzaCorrupcion = texto.Contains("aliento negro") || texto.Contains("black breath") || texto.Contains("respiro negro");
        bool aumentaKaleTav = texto.Contains("kale'tav")
            && (texto.Contains("aumenta") || texto.Contains("increases"));

        return (ContieneValorPositivo(texto) && aumentaFatiga)
            || (avanzaCorrupcion
                && (texto.Contains("avanza") || texto.Contains("advance") || texto.Contains("avanç") || ContieneValorPositivo(texto)))
            || aumentaKaleTav;
    }

    private static string ReemplazarColoresSemanticos(string linea, string color)
    {
        return linea
            .Replace("<color=" + ColorBeneficio + ">", "<color=" + color + ">")
            .Replace("<color=" + ColorPerjuicio + ">", "<color=" + color + ">")
            .Replace("<color=" + ColorRiesgo + ">", "<color=" + color + ">")
            .Replace("<color=" + ColorNeutral + ">", "<color=" + color + ">");
    }

    private static int ObtenerInicioConsecuencias(string texto)
    {
        string[] coloresConsecuencia =
        {
            ColorBeneficio,
            ColorPerjuicio,
            ColorRiesgo,
            ColorNeutral
        };
        int primerInicio = -1;

        for (int i = 0; i < coloresConsecuencia.Length; i++)
        {
            int inicio = texto.IndexOf("<color=" + coloresConsecuencia[i], System.StringComparison.OrdinalIgnoreCase);
            if (inicio >= 0 && (primerInicio < 0 || inicio < primerInicio))
            {
                primerInicio = inicio;
            }
        }

        return primerInicio;
    }

    Personaje participanteEvento1;
    Personaje participanteEvento2;

    int ObtenerTSReflejosTotal(Personaje personaje)
    {
        if (personaje == null)
        {
            return 0;
        }

        int total = personaje.iTSReflejo;

        if (personaje.itemArma != null) total += personaje.itemArma.buffTSReflejo;
        if (personaje.itemArmadura != null) total += personaje.itemArmadura.buffTSReflejo;
        if (personaje.Accesorio1 != null) total += personaje.Accesorio1.buffTSReflejo;
        if (personaje.Accesorio2 != null) total += personaje.Accesorio2.buffTSReflejo;
        if (personaje.EstaBendecido()) total += 3;
        total += ObituarioHomenajes.PenalizacionTSDe(personaje);
        total += KaleTavRituales.PenalizacionTSDe(personaje);

        return total;
    }

    int ObtenerTSFortalezaTotal(Personaje personaje)
    {
        if (personaje == null)
        {
            return 0;
        }

        int total = personaje.iTSFortaleza;

        if (personaje.itemArma != null) total += personaje.itemArma.buffTSFortaleza;
        if (personaje.itemArmadura != null) total += personaje.itemArmadura.buffTSFortaleza;
        if (personaje.Accesorio1 != null) total += personaje.Accesorio1.buffTSFortaleza;
        if (personaje.Accesorio2 != null) total += personaje.Accesorio2.buffTSFortaleza;
        if (personaje.EstaBendecido()) total += 3;
        total += ObituarioHomenajes.PenalizacionTSDe(personaje);
        total += KaleTavRituales.PenalizacionTSDe(personaje);

        return total;
    }

    int ObtenerTSMentalTotal(Personaje personaje)
    {
        if (personaje == null)
        {
            return 0;
        }

        int total = personaje.iTSMental;

        if (personaje.itemArma != null) total += personaje.itemArma.buffTSMental;
        if (personaje.itemArmadura != null) total += personaje.itemArmadura.buffTSMental;
        if (personaje.Accesorio1 != null) total += personaje.Accesorio1.buffTSMental;
        if (personaje.Accesorio2 != null) total += personaje.Accesorio2.buffTSMental;
        if (personaje.EstaBendecido()) total += 3;
        total += ObituarioHomenajes.PenalizacionTSDe(personaje);
        total += KaleTavRituales.PenalizacionTSDe(personaje);

        return total;
    }

    void OtorgarItemDeEvento(string itemId)
    {
        if (CampaignManager.Instance == null
            || CampaignManager.Instance.scMenuPersonajes == null
            || CampaignManager.Instance.scMenuPersonajes.scEquipo == null)
        {
            return;
        }

        ItemDatabase itemDatabase = ItemSaveCatalog.GetRuntimeItemDatabase(CampaignManager.Instance);
        Item item = ItemSaveCatalog.InstantiateItemById(itemId, itemDatabase);
        if (item == null)
        {
            Debug.LogWarning("[EventosAdmin] No se pudo otorgar el item del evento. ID: " + itemId);
            return;
        }

        CampaignManager.Instance.scMenuPersonajes.scEquipo.listInventario.Add(item.gameObject);
        RuntimeAnalytics.TrackItemAcquired(item, "campaign_event");
    }

    void AplicarHeridaDeEvento(Personaje personaje)
    {
        if (personaje == null)
        {
            return;
        }

        bool yaEstabaHerido = personaje.Camp_Herido;
        SistemaHeridasCampania.AplicarHeridaLeveDeEvento(personaje);
        if (!yaEstabaHerido)
        {
            RuntimeAnalytics.TrackCharacterState(personaje, "injured", "campaign_event");
        }
    }

    private enum TipoTiradaEvento
    {
        Reflejos,
        Fortaleza,
        Mental
    }

    void RegistrarTiradaD20(
        Personaje participante,
        TipoTiradaEvento tipo,
        int tirada,
        int modificador,
        int dificultad,
        bool exito,
        string accionEs,
        string accionEn,
        string accionPt,
        string consecuenciaEs,
        string consecuenciaEn,
        string consecuenciaPt,
        string accionZh = null,
        string consecuenciaZh = null)
    {
        int idioma = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
        string nombre;
        string accion;
        string consecuencia;
        string nombreTirada;
        string etiquetaResultado;
        string siglaDificultad;

        switch (idioma)
        {
            case TRADU.IdiomaIngles:
                nombre = participante != null ? participante.sNombre : "A Hero";
                accion = accionEn;
                consecuencia = consecuenciaEn;
                nombreTirada = "Saving Throw — " + ObtenerNombreTipoTirada(tipo, idioma);
                etiquetaResultado = exito ? "Success" : "Failure";
                siglaDificultad = "DC";
                break;
            case TRADU.IdiomaPortugues:
                nombre = participante != null ? participante.sNombre : "Um Herói";
                accion = accionPt;
                consecuencia = consecuenciaPt;
                nombreTirada = "Teste de Resistência — " + ObtenerNombreTipoTirada(tipo, idioma);
                etiquetaResultado = exito ? "Sucesso" : "Falha";
                siglaDificultad = "CD";
                break;
            case TRADU.IdiomaChinoSimplificado:
                nombre = participante != null ? participante.sNombre : "一位英雄";
                accion = !string.IsNullOrEmpty(accionZh) ? accionZh : accionEn;
                consecuencia = !string.IsNullOrEmpty(consecuenciaZh) ? consecuenciaZh : consecuenciaEn;
                nombreTirada = "豁免检定 — " + ObtenerNombreTipoTirada(tipo, idioma);
                etiquetaResultado = exito ? "成功" : "失败";
                siglaDificultad = "难度";
                break;
            default:
                nombre = participante != null ? participante.sNombre : "Un Héroe";
                accion = accionEs;
                consecuencia = consecuenciaEs;
                nombreTirada = "Tirada de Salvación — " + ObtenerNombreTipoTirada(tipo, idioma);
                etiquetaResultado = exito ? "Éxito" : "Fallo";
                siglaDificultad = "CD";
                break;
        }

        int resultado = tirada + modificador;
        string operador = modificador >= 0 ? "+ " + modificador : "- " + Mathf.Abs(modificador);
        string textoLog = "—" + nombre + " " + accion + ". " + nombreTirada + ": 1d20 (" + tirada + ") "
            + operador + " = " + resultado + " vs " + siglaDificultad + " " + dificultad + ". "
            + etiquetaResultado + ": " + consecuencia;

        panelEventos?.Revelar(tirada, modificador, dificultad, exito, consecuencia,
            ObtenerNombreTipoTirada(tipo, idioma), participante, false);
        EscribirTiradaDeEvento(textoLog, nombre + " · " + nombreTirada + ": " + tirada + " " + operador
            + " = " + resultado + " / " + siglaDificultad + " " + dificultad + " · " + etiquetaResultado);
    }

    void RegistrarTiradaPorcentual(
        int tirada,
        int umbral,
        string accionEs,
        string accionEn,
        string accionPt,
        string umbralEs,
        string umbralEn,
        string umbralPt,
        string resultadoEs,
        string resultadoEn,
        string resultadoPt,
        string accionZh = null,
        string umbralZh = null,
        string resultadoZh = null)
    {
        int idioma = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
        string accion = SeleccionarTextoLocal(accionEs, accionEn, accionPt, idioma, accionZh);
        string descripcionUmbral = SeleccionarTextoLocal(umbralEs, umbralEn, umbralPt, idioma, umbralZh);
        string resultado = SeleccionarTextoLocal(resultadoEs, resultadoEn, resultadoPt, idioma, resultadoZh);
        string nombreTirada = idioma == TRADU.IdiomaIngles
            ? "Percentage Roll"
            : idioma == TRADU.IdiomaPortugues ? "Teste Percentual"
            : idioma == TRADU.IdiomaChinoSimplificado ? "百分比检定" : "Tirada porcentual";

        // El río expresa riesgo de contaminación. Una tirada baja implica fallo.
        bool bajoEsExito = pruebasSello.Count == 0 || pruebasSello[0].BajoEsExito;
        panelEventos?.Revelar(tirada, 0, umbral, (tirada <= umbral) == bajoEsExito,
            resultado, nombreTirada, null, true);
        string textoLog = "—" + accion + ". " + nombreTirada + ": " + tirada + "/100 vs " + umbral + " % "
            + descripcionUmbral + ". " + resultado;
        bool exito = (tirada <= umbral) == bajoEsExito;
        EscribirTiradaDeEvento(textoLog, nombreTirada + ": " + tirada + "/100 · " + umbral + "% · "
            + (exito ? L("Éxito", "Success", "Sucesso", "成功") : L("Fallo", "Failure", "Falha", "失败")));
    }

    static int LimitarProbabilidad(int probabilidad)
    {
        return Mathf.Clamp(probabilidad, 0, 100);
    }

    static string ObtenerNombreTipoTirada(TipoTiradaEvento tipo, int idioma)
    {
        if (idioma == TRADU.IdiomaIngles)
        {
            return tipo == TipoTiradaEvento.Reflejos ? "Reflex" : tipo == TipoTiradaEvento.Fortaleza ? "Fortitude" : "Mental";
        }

        if (idioma == TRADU.IdiomaPortugues)
        {
            return tipo == TipoTiradaEvento.Reflejos ? "Reflexos" : tipo == TipoTiradaEvento.Fortaleza ? "Fortitude" : "Mental";
        }

        if (idioma == TRADU.IdiomaChinoSimplificado)
        {
            return tipo == TipoTiradaEvento.Reflejos ? "反射" : tipo == TipoTiradaEvento.Fortaleza ? "坚韧" : "意志";
        }

        return tipo == TipoTiradaEvento.Reflejos ? "Reflejos" : tipo == TipoTiradaEvento.Fortaleza ? "Fortaleza" : "Mental";
    }

    static string SeleccionarTextoLocal(string textoEs, string textoEn, string textoPt, int idioma, string textoZh = null)
    {
        if (idioma == TRADU.IdiomaIngles)
        {
            return textoEn;
        }

        if (idioma == TRADU.IdiomaChinoSimplificado)
        {
            return !string.IsNullOrEmpty(textoZh) ? textoZh : textoEn;
        }

        return idioma == TRADU.IdiomaPortugues ? textoPt : textoEs;
    }

    // decisionEs/En/Pt es opcional: si se completa, se antepone un encabezado en negrita
    // marcando a qué decision del jugador corresponde esta tirada -para eventos donde una
    // de las dos opciones dispara una tirada de riesgo y la otra no, y sin esta marca no
    // queda claro cual es cual-.
    void AgregarDescripcionTiradaD20(
        Personaje participante,
        TipoTiradaEvento tipo,
        int modificador,
        int dificultad,
        string exitoEs,
        string exitoEn,
        string exitoPt,
        string falloEs,
        string falloEn,
        string falloPt,
        string exitoZh = null,
        string falloZh = null,
        string colorExito = ColorBeneficio,
        string colorFallo = ColorPerjuicio,
        string decisionEs = null,
        string decisionEn = null,
        string decisionPt = null,
        string decisionZh = null)
    {
        int idioma = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
        string nombreTirada;
        string siglaDificultad;
        string etiquetaExito;
        string etiquetaFallo;

        if (idioma == TRADU.IdiomaIngles)
        {
            nombreTirada = "Saving Throw — " + ObtenerNombreTipoTirada(tipo, idioma);
            siglaDificultad = "DC";
            etiquetaExito = "Success";
            etiquetaFallo = "Failure";
        }
        else if (idioma == TRADU.IdiomaPortugues)
        {
            nombreTirada = "Teste de Resistência — " + ObtenerNombreTipoTirada(tipo, idioma);
            siglaDificultad = "CD";
            etiquetaExito = "Sucesso";
            etiquetaFallo = "Falha";
        }
        else if (idioma == TRADU.IdiomaChinoSimplificado)
        {
            nombreTirada = "豁免检定 — " + ObtenerNombreTipoTirada(tipo, idioma);
            siglaDificultad = "难度";
            etiquetaExito = "成功";
            etiquetaFallo = "失败";
        }
        else
        {
            nombreTirada = "Tirada de Salvación — " + ObtenerNombreTipoTirada(tipo, idioma);
            siglaDificultad = "CD";
            etiquetaExito = "Éxito";
            etiquetaFallo = "Fallo";
        }

        string participanteFormateado = participante != null
            ? "<b><color=#d1006f>" + participante.sNombre + "</color></b> — "
            : string.Empty;
        string operador = modificador >= 0 ? "+ " + modificador : "- " + Mathf.Abs(modificador);
        string exito = SeleccionarTextoLocal(exitoEs, exitoEn, exitoPt, idioma, exitoZh);
        string fallo = SeleccionarTextoLocal(falloEs, falloEn, falloPt, idioma, falloZh);

        pruebasSello.Add(new PanelEventosCampania.Prueba {
            Modificador = tipo switch {
                TipoTiradaEvento.Reflejos => ObtenerTSReflejosTotal,
                TipoTiradaEvento.Fortaleza => ObtenerTSFortalezaTotal,
                _ => ObtenerTSMentalTotal
            },
            Tipo = ObtenerNombreTipoTirada(tipo, idioma), Bono = modificador, Meta = dificultad,
            Bien = exito, Mal = fallo, Participante = participante
        });
        AgregarEncabezadoDecisionSiCorresponde(decisionEs, decisionEn, decisionPt, idioma, decisionZh);
        txtDescripcion.text += "<color=" + ColorRiesgo + ">" + participanteFormateado + nombreTirada
            + ": 1d20 " + operador + " vs " + siglaDificultad + " " + dificultad + ".</color>\n";
        txtDescripcion.text += "<color=" + colorExito + ">" + etiquetaExito + ": " + exito + "</color>\n";
        txtDescripcion.text += "<color=" + colorFallo + ">" + etiquetaFallo + ": " + fallo + "</color>\n\n";
    }

    void AgregarDescripcionTiradaPorcentual(
        int probabilidad,
        string umbralEs,
        string umbralEn,
        string umbralPt,
        string exitoEs,
        string exitoEn,
        string exitoPt,
        string falloEs,
        string falloEn,
        string falloPt,
        string colorExito = ColorBeneficio,
        string colorFallo = ColorPerjuicio,
        bool resultadoBajoEsExito = true,
        string decisionEs = null,
        string decisionEn = null,
        string decisionPt = null,
        string umbralZh = null,
        string exitoZh = null,
        string falloZh = null,
        string decisionZh = null)
    {
        int idioma = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
        string nombreTirada = idioma == TRADU.IdiomaIngles
            ? "Probability"
            : idioma == TRADU.IdiomaPortugues ? "Probabilidade"
            : idioma == TRADU.IdiomaChinoSimplificado ? "概率" : "Probabilidad";
        string etiquetaExito = idioma == TRADU.IdiomaIngles ? "Success" : idioma == TRADU.IdiomaPortugues ? "Sucesso" : idioma == TRADU.IdiomaChinoSimplificado ? "成功" : "Éxito";
        string etiquetaFallo = idioma == TRADU.IdiomaIngles ? "Failure" : idioma == TRADU.IdiomaPortugues ? "Falha" : idioma == TRADU.IdiomaChinoSimplificado ? "失败" : "Fallo";
        string umbral = SeleccionarTextoLocal(umbralEs, umbralEn, umbralPt, idioma, umbralZh);
        string exito = SeleccionarTextoLocal(exitoEs, exitoEn, exitoPt, idioma, exitoZh);
        string fallo = SeleccionarTextoLocal(falloEs, falloEn, falloPt, idioma, falloZh);

        pruebasSello.Add(new PanelEventosCampania.Prueba {
            Tipo = umbral, Porcentaje = true, Meta = LimitarProbabilidad(probabilidad),
            BajoEsExito = resultadoBajoEsExito, Bien = resultadoBajoEsExito ? exito : fallo,
            Mal = resultadoBajoEsExito ? fallo : exito
        });
        AgregarEncabezadoDecisionSiCorresponde(decisionEs, decisionEn, decisionPt, idioma, decisionZh);
        txtDescripcion.text += "<color=" + ColorRiesgo + ">" + nombreTirada + ": "
            + LimitarProbabilidad(probabilidad) + "% " + umbral + ".</color>\n";
        string etiquetaResultadoBajo = resultadoBajoEsExito ? etiquetaExito : etiquetaFallo;
        string etiquetaResultadoAlto = resultadoBajoEsExito ? etiquetaFallo : etiquetaExito;
        txtDescripcion.text += "<color=" + colorExito + ">" + etiquetaResultadoBajo + ": " + exito + "</color>\n";
        txtDescripcion.text += "<color=" + colorFallo + ">" + etiquetaResultadoAlto + ": " + fallo + "</color>\n\n";
    }

    private void AgregarEncabezadoDecisionSiCorresponde(string decisionEs, string decisionEn, string decisionPt, int idioma, string decisionZh = null)
    {
        if (string.IsNullOrEmpty(decisionEs))
        {
            return;
        }

        string decision = SeleccionarTextoLocal(decisionEs, decisionEn, decisionPt, idioma, decisionZh);
        txtDescripcion.text += "<b>▸ " + decision + "</b>\n";
    }

    void CambiarFuerzaKaleTav(int delta)
    {
        if (CampaignManager.Instance == null || CampaignManager.Instance.scAtributosZona == null)
        {
            return;
        }

        KaleTavRituales.CambiarFuerza(delta);
    }

    void OtorgarEstadoCaravana(TipoEstadoCaravana tipo, string textoLog, int stacks = 1)
    {
        if (CampaignManager.Instance == null)
        {
            return;
        }

        CampaignManager.Instance.AgregarEstadoCaravana(tipo, stacks);
        if (!string.IsNullOrEmpty(textoLog))
        {
            EscribirDetalleDeEvento(TRADU.i.Traducir(textoLog));
        }
    }

    void OtorgarEstadoCaravanaPositivoAleatorio(string textoLog)
    {
        if (CampaignManager.Instance == null)
        {
            return;
        }

        TipoEstadoCaravana estado = CampaignManager.Instance.AgregarEstadoCaravanaPositivoAleatorio(1);
        if (!string.IsNullOrEmpty(textoLog))
        {
            EscribirDetalleDeEvento(TRADU.i.Traducir(textoLog) + " +" + EstadosCaravana.ObtenerNombreVisible(estado) + ".");
        }
    }

    void IntentarAbrirPuestoComercialDesdeEvento()
    {
        gameObject.SetActive(false);
        if (CampaignManager.Instance != null)
        {
            CampaignManager.Instance.AbrirPuestoComercial();
        }
    }

    void IntentarMarcarMisionSalvamentoDesdeEvento()
    {
        if (CampaignManager.Instance != null)
        {
            CampaignManager.Instance.IntentarCrearMisionSalvamentoEnMapa();
        }

        gameObject.SetActive(false);
    }

    public void ElegirOpcionA() => EjecutarDecisionConBitacora(0, textBotonA.text, ResolverOpcionA);

    void ResolverOpcionA()
    {
        if (panelEventos && panelEventos.MostrandoResultado) return;
        if (PuedeDelegar && !Disponible(participanteEvento1)) return;
        if (ResolverEventoNuevo(true)) // EventosCampaniaNuevos.cs
        {
            return;
        }

        // Eventos de nodo malos
        if (eventoActual == 3)
        {
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(5f);
            CampaignManager.Instance.CambiarBueyesActuales(-1);
            CerrarTrasTirada();
        }
        if (eventoActual == 4)
        {
            CampaignManager.Instance.CambiarOroActual((int)(CampaignManager.Instance.GetCivilesActual() * -1));
            CerrarTrasTirada();
        }
        if (eventoActual == 5)
        {
            CampaignManager.Instance.CambiarOroActual(-45);

            float tierCuranderos = ((CampaignManager.Instance.sequitoCuranderosMejoraCuracion * 100) - 10) / 5;
            int[] duracionesEnfermoHoras = { 72, 96, 120, 144 };
            int horasEnfermo = duracionesEnfermoHoras[UnityEngine.Random.Range(0, duracionesEnfermoHoras.Length)];
            float reduccionCuranderosHoras = ((int)tierCuranderos) switch
            {
                1 => 24f,
                2 => 48f,
                3 => 72f,
                4 => 96f,
                _ => 0f
            };
            participanteEvento1.AplicarEnfermoHoras(Mathf.Max(0f, horasEnfermo - reduccionCuranderosHoras));
            CerrarTrasTirada();
        }
        if (eventoActual == 6)
        {
            int random = UnityEngine.Random.Range(1, 101);
            int seguridad = LimitarProbabilidad(MiliciaBalance.ObtenerProbabilidadArcasRobadas(CampaignManager.Instance.ObtenerCantidadMilicianos()));
            if (random <= seguridad) //Encuentra al culpable
            {
                CampaignManager.Instance.CambiarCivilesActuales(-1);
                CampaignManager.Instance.CambiarEsperanzaActual(-5);
                RegistrarTiradaPorcentual(random, seguridad,
                    "Interrogatorio por las arcas robadas", "Interrogation over the stolen coffers", "Interrogatório sobre os cofres roubados",
                    "de éxito", "success chance", "de chance de sucesso",
                    "Éxito: el ladrón fue descubierto y el oro recuperado; -1 Civil y -5 Esperanza.",
                    "Success: the thief was found and the gold recovered; -1 Civilian and -5 Hope.",
                    "Sucesso: o ladrão foi descoberto e o ouro recuperado; -1 Civil e -5 de Esperança.",
            "审问被盗的钱箱",
            "成功率",
            "成功：窃贼被抓获，金币已追回；-1 平民，-5 希望。");
            }
            else
            {
                int oroRobado = CampaignManager.Instance.GetOroActuales() / 4; //25% del oro actual
                if (oroRobado > CampaignManager.Instance.GetOroActuales()) { oroRobado = CampaignManager.Instance.GetOroActuales(); }
                CampaignManager.Instance.CambiarOroActual(-oroRobado);
                CampaignManager.Instance.CambiarEsperanzaActual(-5);
                RegistrarTiradaPorcentual(random, seguridad,
                    "Interrogatorio por las arcas robadas", "Interrogation over the stolen coffers", "Interrogatório sobre os cofres roubados",
                    "de éxito", "success chance", "de chance de sucesso",
                    "Fallo: el ladrón escapó con " + oroRobado + " Oro y el interrogatorio costó -5 Esperanza.",
                    "Failure: the thief escaped with " + oroRobado + " Gold and the interrogation cost -5 Hope.",
                    "Falha: o ladrão fugiu com " + oroRobado + " de Ouro e o interrogatório custou -5 de Esperança.",
            "审问被盗的钱箱",
            "成功率",
            "失败：窃贼带着 " + oroRobado + " 金币逃走了，审问耗费了 -5 希望。");
            }

            CerrarTrasTirada();
        }
        if (eventoActual == 7)
        {
            CampaignManager.Instance.CambiarSuministrosActuales(-60);
            CerrarTrasTirada();
        }
        if (eventoActual == 8)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(-15);
            CerrarTrasTirada();
        }
        if (eventoActual == 9)
        {
            participanteEvento2.AplicarMoralBajaHoras(120f, txtTitulo.text); //Baja Moral
            CerrarTrasTirada();
        }
        if (eventoActual == 10)
        {
            int chances = LimitarProbabilidad(35 + (int)CampaignManager.Instance.GetEsperanzaActual() / 5);
            int tiradaPorcentual = UnityEngine.Random.Range(1, 101);
            if (tiradaPorcentual <= chances)
            {
                CampaignManager.Instance.CambiarEsperanzaActual(15);
                RegistrarTiradaPorcentual(tiradaPorcentual, chances,
                    "Discurso ante el noble", "Speech before the noble", "Discurso diante do nobre",
                    "de éxito", "success chance", "de chance de sucesso",
                    "Éxito: el discurso acalló las dudas; +15 Esperanza.",
                    "Success: the speech silenced the doubts; +15 Hope.",
                    "Sucesso: o discurso silenciou as dúvidas; +15 de Esperança.",
            "在贵族面前的演讲",
            "成功率",
            "成功：演讲平息了疑虑；+15 希望。");
            }
            else
            {
                CampaignManager.Instance.CambiarEsperanzaActual(-20);
                RegistrarTiradaPorcentual(tiradaPorcentual, chances,
                    "Discurso ante el noble", "Speech before the noble", "Discurso diante do nobre",
                    "de éxito", "success chance", "de chance de sucesso",
                    "Fallo: el discurso sembró más dudas; -20 Esperanza.",
                    "Failure: the speech raised further doubts; -20 Hope.",
                    "Falha: o discurso gerou ainda mais dúvidas; -20 de Esperança.",
            "在贵族面前的演讲",
            "成功率",
            "失败：演讲引发了更多疑虑；-20 希望。");
            }
            CerrarTrasTirada();
        }
        if (eventoActual == 11)
        {
            int tirada = UnityEngine.Random.Range(1, 21);
            int tsReflejos = ObtenerTSReflejosTotal(participanteEvento1);
            int resultado = tirada + tsReflejos;

            if (resultado >= DificultadPasoPrecario && participanteEvento1 != null)
            {
                participanteEvento1.RecibirExperiencia(35);
                RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, tirada, tsReflejos, DificultadPasoPrecario, true,
                    "intentó guiar a la Caravana por el paso precario",
                    "tried to guide the Caravan across the precarious crossing",
                    "tentou guiar a Caravana pela passagem precária",
                    "guio el cruce sin incidentes y ganó 35 Experiencia.",
                    "guided the crossing safely and gained 35 Experience.",
                    "guiou a travessia em segurança e ganhou 35 de Experiência.",
            "试图引导车队穿过危险的隘口",
            "顺利引导车队通过，未生变故，获得35经验。");
            }
            else if (participanteEvento1 != null)
            {
                AplicarHeridaDeEvento(participanteEvento1);
                RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, tirada, tsReflejos, DificultadPasoPrecario, false,
                    "intentó guiar a la Caravana por el paso precario",
                    "tried to guide the Caravan across the precarious crossing",
                    "tentou guiar a Caravana pela passagem precária",
                    "perdió pie entre los tablones y sufrió una Herida.",
                    "lost their footing among the planks and suffered an Injury.",
                    "perdeu o equilíbrio entre as tábuas e sofreu um Ferimento.",
            "试图引导车队穿过危险的隘口",
            "在木板间失足，身受负伤。");
            }

            CerrarTrasTirada();
        }
        if (eventoActual == 12)
        {
            int tirada = UnityEngine.Random.Range(1, 21);
            int tsFortaleza = ObtenerTSFortalezaTotal(participanteEvento1);
            int resultado = tirada + tsFortaleza;

            if (resultado >= DificultadAireEnrarecido && participanteEvento1 != null)
            {
                int civiles = UnityEngine.Random.Range(6, 11);
                participanteEvento1.RecibirExperiencia(30);
                CampaignManager.Instance.CambiarCivilesActuales(civiles);
                RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Fortaleza, tirada, tsFortaleza, DificultadAireEnrarecido, true,
                    "entró en la bodega de aire enrarecido",
                    "entered the cellar filled with stale air",
                    "entrou no porão de ar rarefeito",
                    "rescató " + civiles + " Civiles y ganó 30 Experiencia.",
                    "rescued " + civiles + " Civilians and gained 30 Experience.",
                    "resgatou " + civiles + " Civis e ganhou 30 de Experiência.",
            "进入了空气稀薄的货舱",
            "救出了 " + civiles + " 名平民，获得30经验。");
            }
            else if (participanteEvento1 != null)
            {
                participanteEvento1.AplicarEnfermoHoras(72f);
                RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Fortaleza, tirada, tsFortaleza, DificultadAireEnrarecido, false,
                    "entró en la bodega de aire enrarecido",
                    "entered the cellar filled with stale air",
                    "entrou no porão de ar rarefeito",
                    "el aire lo venció y quedó Enfermo por 3 días.",
                    "the foul air overwhelmed them; they became Sick for 3 days.",
                    "o ar nocivo o venceu; ficou Doente por 3 dias.",
            "进入了空气稀薄的货舱",
            "被浑浊的空气击倒，患病，持续3天。");
            }

            CerrarTrasTirada();
        }
        if (eventoActual == 13)
        {
            int tirada = UnityEngine.Random.Range(1, 21);
            int tsMental = ObtenerTSMentalTotal(participanteEvento1);
            int resultado = tirada + tsMental;

            if (resultado >= DificultadRumorDeDesbande && participanteEvento1 != null)
            {
                participanteEvento1.RecibirExperiencia(35);
                CampaignManager.Instance.CambiarEsperanzaActual(4);
                RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Mental, tirada, tsMental, DificultadRumorDeDesbande, true,
                    "intentó contener el rumor de desbande",
                    "tried to contain the rumor of desertion",
                    "tentou conter o rumor de deserção",
                    "apagó el rumor antes de que creciera; +35 Experiencia y +4 Esperanza.",
                    "stopped the rumor before it spread; +35 Experience and +4 Hope.",
                    "conteve o rumor antes que se espalhasse; +35 de Experiência e +4 de Esperança.",
            "试图平息溃散的谣言",
            "在谣言扩散前将其平息；+35 经验，+4 希望。");
            }
            else if (participanteEvento1 != null)
            {
                participanteEvento1.AplicarMoralBajaHoras(72f, txtTitulo.text);
                CampaignManager.Instance.CambiarEsperanzaActual(-10);
                RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Mental, tirada, tsMental, DificultadRumorDeDesbande, false,
                    "intentó contener el rumor de desbande",
                    "tried to contain the rumor of desertion",
                    "tentou conter o rumor de deserção",
                    "el rumor se agravó; obtuvo Baja Moral por 72 h y la Caravana perdió 10 Esperanza.",
                    "the rumor worsened; they suffered Low Morale for 72 h and the Caravan lost 10 Hope.",
                    "o rumor se agravou; ficou com Moral Baixa por 72 h e a Caravana perdeu 10 de Esperança.",
            "试图平息溃散的谣言",
            "谣言愈演愈烈；陷入低落士气，持续72小时，车队损失10希望。");
            }

            CerrarTrasTirada();
        }
        if (eventoActual == 14)
        {
            Personaje participante = participanteEvento1;
            int tirada = UnityEngine.Random.Range(1, 21);
            int tsReflejos = ObtenerTSReflejosTotal(participante);
            int resultado = tirada + tsReflejos;

            if (resultado >= DificultadVadoTraicionero && participante != null)
            {
                participante.RecibirExperiencia(40);
                RegistrarTiradaD20(participante, TipoTiradaEvento.Reflejos, tirada, tsReflejos, DificultadVadoTraicionero, true,
                    "ordenó el cruce del vado traicionero",
                    "organized the crossing of the treacherous ford",
                    "organizou a travessia do vau traiçoeiro",
                    "condujo a la Caravana sin pérdidas y ganó 40 Experiencia.",
                    "led the Caravan across without losses and gained 40 Experience.",
                    "conduziu a Caravana sem perdas e ganhou 40 de Experiência.",
            "下令穿越那处凶险的浅滩",
            "带领车队毫发无损地通过，获得40经验。");
            }
            else if (participante != null)
            {
                AplicarHeridaDeEvento(participante);
                CampaignManager.Instance.CambiarBueyesActuales(-1);
                RegistrarTiradaD20(participante, TipoTiradaEvento.Reflejos, tirada, tsReflejos, DificultadVadoTraicionero, false,
                    "ordenó el cruce del vado traicionero",
                    "organized the crossing of the treacherous ford",
                    "organizou a travessia do vau traiçoeiro",
                    "la corriente rompió la formación; sufrió una Herida y la Caravana perdió 1 Buey.",
                    "the current broke the formation; they suffered an Injury and the Caravan lost 1 Ox.",
                    "a corrente rompeu a formação; sofreu um Ferimento e a Caravana perdeu 1 Boi.",
            "下令穿越那处凶险的浅滩",
            "水流冲散了队形；身受负伤，车队损失1头役牛。");
            }

            CerrarTrasTirada();
        }
        if (eventoActual == 15)
        {
            Personaje participante = participanteEvento1;
            int tirada = UnityEngine.Random.Range(1, 21);
            int tsFortaleza = ObtenerTSFortalezaTotal(participante);
            int resultado = tirada + tsFortaleza;

            if (resultado >= DificultadCarroEncajado && participante != null)
            {
                participante.RecibirExperiencia(35);
                CampaignManager.Instance.CambiarEsperanzaActual(3);
                RegistrarTiradaD20(participante, TipoTiradaEvento.Fortaleza, tirada, tsFortaleza, DificultadCarroEncajado, true,
                    "intentó liberar el carro encajado",
                    "tried to free the stuck wagon",
                    "tentou soltar a carroça atolada",
                    "liberó el carro; +35 Experiencia y +3 Esperanza.",
                    "freed the wagon; +35 Experience and +3 Hope.",
                    "soltou a carroça; +35 de Experiência e +3 de Esperança.",
            "试图解救陷住的马车",
            "成功解救了马车；+35 经验，+3 希望。");
            }
            else if (participante != null)
            {
                AplicarHeridaDeEvento(participante);
                CampaignManager.Instance.CambiarFatigaActual(1);
                RegistrarTiradaD20(participante, TipoTiradaEvento.Fortaleza, tirada, tsFortaleza, DificultadCarroEncajado, false,
                    "intentó liberar el carro encajado",
                    "tried to free the stuck wagon",
                    "tentou soltar a carroça atolada",
                    "el esfuerzo lo hirió y la Caravana ganó +1 Fatiga.",
                    "the effort injured them and the Caravan gained +1 Fatigue.",
                    "o esforço o feriu e a Caravana ganhou +1 de Fadiga.",
            "试图解救陷住的马车",
            "用力过猛而受伤，车队 +1 疲劳。");
            }

            CerrarTrasTirada();
        }
        if (eventoActual == 82)
        {
            int tirada = UnityEngine.Random.Range(1, 21);
            int tsReflejos = ObtenerTSReflejosTotal(participanteEvento1);
            int resultado = tirada + tsReflejos;

            if (resultado >= DificultadBestiasAterradas)
            {
                participanteEvento1.RecibirExperiencia(40);
                RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, tirada, tsReflejos, DificultadBestiasAterradas, true,
                    "intentó contener a las bestias aterradas",
                    "tried to contain the terrified beasts",
                    "tentou conter as feras aterrorizadas",
                    "dominó el caos y ganó 40 Experiencia.",
                    "brought the chaos under control and gained 40 Experience.",
                    "controlou o caos e ganhou 40 de Experiência.",
            "试图安抚受惊的牲畜",
            "成功控制了混乱局面，获得40经验。");
            }
            else
            {
                CampaignManager.Instance.CambiarBueyesActuales(-2);
                RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, tirada, tsReflejos, DificultadBestiasAterradas, false,
                    "intentó contener a las bestias aterradas",
                    "tried to contain the terrified beasts",
                    "tentou conter as feras aterrorizadas",
                    "las bestias rompieron la formación y la Caravana perdió 2 Bueyes.",
                    "the beasts broke the formation and the Caravan lost 2 Oxen.",
                    "as feras romperam a formação e a Caravana perdeu 2 Bois.",
            "试图安抚受惊的牲畜",
            "牲畜冲散了队形，车队损失2头役牛。");
            }
            CerrarTrasTirada();
        }
        if (eventoActual == 83)
        {
            CampaignManager.Instance.CambiarSuministrosActuales(-15);
            CampaignManager.Instance.CambiarEsperanzaActual(3);
            CerrarTrasTirada();
        }
        if (eventoActual == 84)
        {
            CampaignManager.Instance.CambiarFatigaActual(1);
            CerrarTrasTirada();
        }
        if (eventoActual == 85)
        {
            int tirada = UnityEngine.Random.Range(1, 21);
            int tsReflejos = ObtenerTSReflejosTotal(participanteEvento1);
            int resultado = tirada + tsReflejos;

            if (resultado >= DificultadHieloQuebradizo)
            {
                if (participanteEvento1 != null)
                {
                    participanteEvento1.RecibirExperiencia(40);
                    RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, tirada, tsReflejos, DificultadHieloQuebradizo, true,
                        "intentó guiar a la Caravana sobre el hielo quebradizo",
                        "tried to guide the Caravan over the brittle ice",
                        "tentou guiar a Caravana sobre o gelo quebradiço",
                        "encontró un paso firme y ganó 40 Experiencia.",
                        "found firm footing and gained 40 Experience.",
                        "encontrou uma passagem firme e ganhou 40 de Experiência.",
            "试图引导车队穿越脆弱的薄冰",
            "找到了一条坚实的路径，获得40经验。");
                }
            }
            else if (participanteEvento1 != null)
            {
                AplicarHeridaDeEvento(participanteEvento1);
                RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, tirada, tsReflejos, DificultadHieloQuebradizo, false,
                    "intentó guiar a la Caravana sobre el hielo quebradizo",
                    "tried to guide the Caravan over the brittle ice",
                    "tentou guiar a Caravana sobre o gelo quebradiço",
                    "el hielo cedió bajo sus pies y sufrió una Herida.",
                    "the ice gave way beneath them and they suffered an Injury.",
                    "o gelo cedeu sob seus pés e sofreu um Ferimento.",
            "试图引导车队穿越脆弱的薄冰",
            "脚下的冰层破裂，身受负伤。");
            }

            CerrarTrasTirada();
        }
        if (eventoActual == 91)
        {
            int tirada = UnityEngine.Random.Range(1, 21);
            int tsReflejos = ObtenerTSReflejosTotal(participanteEvento1);
            int resultado = tirada + tsReflejos;

            if (resultado >= DificultadBrechaEnLaCalzada)
            {
                if (participanteEvento1 != null)
                {
                    participanteEvento1.RecibirExperiencia(40);
                    RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, tirada, tsReflejos, DificultadBrechaEnLaCalzada, true,
                        "intentó guiar a la Caravana por la brecha",
                        "tried to guide the Caravan across the breach",
                        "tentou guiar a Caravana pela brecha",
                        "marcó un paso seguro y ganó 40 Experiencia.",
                        "marked a safe route and gained 40 Experience.",
                        "marcou uma passagem segura e ganhou 40 de Experiência.",
            "试图引导车队穿过裂口",
            "标出了一条安全的路径，获得40经验。");
                }
            }
            else if (participanteEvento1 != null)
            {
                AplicarHeridaDeEvento(participanteEvento1);
                RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, tirada, tsReflejos, DificultadBrechaEnLaCalzada, false,
                    "intentó guiar a la Caravana por la brecha",
                    "tried to guide the Caravan across the breach",
                    "tentou guiar a Caravana pela brecha",
                    "cayó entre los escombros y sufrió una Herida.",
                    "fell among the rubble and suffered an Injury.",
                    "caiu entre os escombros e sofreu um Ferimento.",
            "试图引导车队穿过裂口",
            "跌入瓦砾之中，身受负伤。");
            }

            CerrarTrasTirada();
        }
        if (eventoActual == 87)
        {
            despuesDelEvento = () => CampaignManager.Instance.scMenuBatallas.EventoBatallaNormal(0, 0);
            CerrarTrasTirada();
        }
        if (eventoActual == 92)
        {
            despuesDelEvento = () => CampaignManager.Instance.scMenuBatallas.EventoBatallaNormal(0, 0);
            CerrarTrasTirada();
        }
        if (eventoActual == 81)
        {
            var campania = CampaignManager.Instance;
            if (campania.EsEventoCenizasDelTutorial())
                despuesDelEvento = campania.EsperarCenizasDelTutorial;
            else
                campania.CambiarValorAlientoNegroHoras(5f);
            CerrarTrasTirada();
        }
        if (eventoActual == 94)
        {
            CampaignManager.Instance.CambiarFatigaActual(1);
            CerrarTrasTirada();
        }
        if (eventoActual == 282)
        {
            CampaignManager.Instance.CambiarMaterialesActuales(UnityEngine.Random.Range(15, 31));
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(5f);
            CerrarTrasTirada();
        }
        if (eventoActual == 284)
        {
            CampaignManager.Instance.scMapaManager.nodoActual.EncontrarAtajo(2, 3);
            CerrarTrasTirada();
        }

        // Eventos de nodo buenos
        if (eventoActual == 203)
        {
            CampaignManager.Instance.CambiarSuministrosActuales(UnityEngine.Random.Range(21, 36));
            CampaignManager.Instance.CambiarMaterialesActuales(UnityEngine.Random.Range(5, 12));
            CampaignManager.Instance.CambiarOroActual(UnityEngine.Random.Range(15, 36));
            CampaignManager.Instance.CambiarEsperanzaActual(-5);

            CerrarTrasTirada();
        }
        if (eventoActual == 204)
        {
            CampaignManager.Instance.CambiarMaterialesActuales(UnityEngine.Random.Range(65, 91));
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(5f);
            CampaignManager.Instance.CambiarFatigaActual(1);

            CerrarTrasTirada();
        }
        if (eventoActual == 205)
        {
            int chances = ProbabilidadCaza(participanteEvento1);
            int tiradaPorcentual = UnityEngine.Random.Range(1, 101);
            if (tiradaPorcentual <= chances)
            {
                int rand = UnityEngine.Random.Range(50, 81);
                CampaignManager.Instance.CambiarSuministrosActuales(rand);
                participanteEvento1.RecibirExperiencia(55);
                RegistrarTiradaPorcentual(tiradaPorcentual, chances,
                    "Cacería de " + participanteEvento1.sNombre,
                    participanteEvento1.sNombre + "'s hunt",
                    "Caçada de " + participanteEvento1.sNombre,
                    "de éxito", "success chance", "de chance de sucesso",
                    "Éxito: regresó con " + rand + " Suministros y ganó 55 Experiencia.",
                    "Success: returned with " + rand + " Supplies and gained 55 Experience.",
                    "Sucesso: voltou com " + rand + " Suprimentos e ganhou 55 de Experiência.",
            participanteEvento1.sNombre + " 的狩猎",
            "成功率",
            "成功：带着 " + rand + " 份补给归来，获得55经验。");
            }
            else
            {
                AplicarHeridaDeEvento(participanteEvento1);
                participanteEvento1.fVidaActual -= participanteEvento1.fVidaActual * 0.6f;
                RegistrarTiradaPorcentual(tiradaPorcentual, chances,
                    "Cacería de " + participanteEvento1.sNombre,
                    participanteEvento1.sNombre + "'s hunt",
                    "Caçada de " + participanteEvento1.sNombre,
                    "de éxito", "success chance", "de chance de sucesso",
                    "Fallo: sufrió una Herida y perdió el 60 % de su Vida actual.",
                    "Failure: suffered an Injury and lost 60% of current Health.",
                    "Falha: sofreu um Ferimento e perdeu 60% da Vida atual.",
            participanteEvento1.sNombre + " 的狩猎",
            "成功率",
            "失败：身受负伤，损失当前60%的生命值。");
            }
            CerrarTrasTirada();
        }
        if (eventoActual == 206)
        {
            CampaignManager.Instance.CambiarCivilesActuales(UnityEngine.Random.Range(18, 27));
            despuesDelEvento = () => CampaignManager.Instance.scMenuBatallas.EventoBatallaNormal(-206, 0); // Forzar encuentro de facción Bandidos
            CerrarTrasTirada();
        }
        if (eventoActual == 208)
        {
            participanteEvento1.RecibirExperiencia(55);
            participanteEvento1.AplicarMoralAltaHoras(96f, txtTitulo.text);

            CerrarTrasTirada();

        }
        if (eventoActual == 209)
        {
            CampaignManager.Instance.scMapaManager.nodoActual.EncontrarAtajo(2, 3);

            CerrarTrasTirada();

        }
        if (eventoActual == 210)
        {
            
            participanteEvento1.RecibirExperiencia(150);
            participanteEvento1.AplicarMoralAltaHoras(120f, txtTitulo.text);
            gameObject.SetActive(false);

        }
        if (eventoActual == 211)
        {
            int tirada = UnityEngine.Random.Range(1, 21);
            int tsMental = ObtenerTSMentalTotal(participanteEvento1);
            int resultado = tirada + tsMental;

            if (resultado >= DificultadMarcasDelCorreo && participanteEvento1 != null)
            {
                participanteEvento1.RecibirExperiencia(30);
                CampaignManager.Instance.scMapaManager.nodoActual.TiradaExploracion(100, true);
                RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Mental, tirada, tsMental, DificultadMarcasDelCorreo, true,
                    "intentó interpretar las marcas del correo",
                    "tried to interpret the courier marks",
                    "tentou interpretar as marcas do correio",
                    "descifró el código, reveló nodos cercanos y ganó 30 Experiencia.",
                    "decoded the marks, revealed nearby nodes, and gained 30 Experience.",
                    "decifrou as marcas, revelou nós próximos e ganhou 30 de Experiência.",
            "试图解读信件上的记号",
            "破译了密码，揭示附近节点，获得30经验。");
            }
            else
            {
                CampaignManager.Instance.CambiarFatigaActual(1);
                RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Mental, tirada, tsMental, DificultadMarcasDelCorreo, false,
                    "intentó interpretar las marcas del correo",
                    "tried to interpret the courier marks",
                    "tentou interpretar as marcas do correio",
                    "la demora no reveló nada y la Caravana ganó +1 Fatiga.",
                    "the delay revealed nothing and the Caravan gained +1 Fatigue.",
                    "o atraso não revelou nada e a Caravana ganhou +1 de Fadiga.",
            "试图解读信件上的记号",
            "耽搁却一无所获，车队 +1 疲劳。");
            }
            CerrarTrasTirada();
        }
        if (eventoActual == 212)
        {
            Personaje participante = participanteEvento1;
            int tirada = UnityEngine.Random.Range(1, 21);
            int tsMental = ObtenerTSMentalTotal(participante);
            int resultado = tirada + tsMental;

            if (resultado >= DificultadPulsoDeMando && participante != null)
            {
                participante.RecibirExperiencia(30);
                CampaignManager.Instance.CambiarEsperanzaActual(6);
                RegistrarTiradaD20(participante, TipoTiradaEvento.Mental, tirada, tsMental, DificultadPulsoDeMando, true,
                    "intentó recomponer la fila",
                    "tried to restore order to the line",
                    "tentou reorganizar a fila",
                    "impuso orden; +30 Experiencia y +6 Esperanza.",
                    "restored order; +30 Experience and +6 Hope.",
                    "restabeleceu a ordem; +30 de Experiência e +6 de Esperança.",
            "试图重整队列",
            "恢复了秩序；+30 经验，+6 希望。");
            }
            else
            {
                CampaignManager.Instance.CambiarEsperanzaActual(-6);
                RegistrarTiradaD20(participante, TipoTiradaEvento.Mental, tirada, tsMental, DificultadPulsoDeMando, false,
                    "intentó recomponer la fila",
                    "tried to restore order to the line",
                    "tentou reorganizar a fila",
                    "la confusión se extendió y la Caravana perdió 6 Esperanza.",
                    "the confusion spread and the Caravan lost 6 Hope.",
                    "a confusão se espalhou e a Caravana perdeu 6 de Esperança.",
            "试图重整队列",
            "混乱蔓延开来，车队损失6希望。");
            }
            CerrarTrasTirada();
        }
        if (eventoActual == 213)
        {
            int tirada = UnityEngine.Random.Range(1, 21);
            int tsFortaleza = participanteEvento1 != null ? ObtenerTSFortalezaTotal(participanteEvento1) : 0;
            int resultado = tirada + tsFortaleza;

            if (resultado >= DificultadHombrosFirmes && participanteEvento1 != null)
            {
                participanteEvento1.RecibirExperiencia(50);
                CampaignManager.Instance.CambiarEsperanzaActual(5);
                RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Fortaleza, tirada, tsFortaleza, DificultadHombrosFirmes, true,
                    "cargó al Civil agotado durante la marcha",
                    "carried the exhausted Civilian during the march",
                    "carregou o Civil exausto durante a marcha",
                    "sostuvo el paso; +50 Experiencia y +5 Esperanza.",
                    "kept pace; +50 Experience and +5 Hope.",
                    "manteve o ritmo; +50 de Experiência e +5 de Esperança.",
            "在行军途中背负着精疲力竭的平民",
            "撑住了行进的步伐；+50 经验，+5 希望。");
            }
            else if (participanteEvento1 != null)
            {
                participanteEvento1.SetCampFatigado(true);
                RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Fortaleza, tirada, tsFortaleza, DificultadHombrosFirmes, false,
                    "cargó al Civil agotado durante la marcha",
                    "carried the exhausted Civilian during the march",
                    "carregou o Civil exausto durante a marcha",
                    "el esfuerzo lo dejó Fatigado.",
                    "the effort left them Fatigued.",
                    "o esforço o deixou Fatigado.",
            "在行军途中背负着精疲力竭的平民",
            "过度的劳累让他陷入疲劳。");
            }
            CerrarTrasTirada();
        }
        if (eventoActual == 214)
        {
            int tirada = UnityEngine.Random.Range(1, 21);
            int tsReflejos = ObtenerTSReflejosTotal(participanteEvento1);
            int resultado = tirada + tsReflejos;

            if (resultado >= DificultadManoCierta && participanteEvento1 != null)
            {
                participanteEvento1.RecibirExperiencia(35);
                CampaignManager.Instance.scMapaManager.nodoActual.TiradaExploracion(100, true);
                CampaignManager.Instance.CambiarEsperanzaActual(4);
                RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, tirada, tsReflejos, DificultadManoCierta, true,
                    "intentó recuperar la cartera de viaje",
                    "tried to recover the travel satchel",
                    "tentou recuperar a bolsa de viagem",
                    "la recuperó, reveló nodos cercanos; +35 Experiencia y +4 Esperanza.",
                    "recovered it and revealed nearby nodes; +35 Experience and +4 Hope.",
                    "recuperou-a e revelou nós próximos; +35 de Experiência e +4 de Esperança.",
            "试图找回旅途中的钱包",
            "找回了钱包，揭示附近节点；+35 经验，+4 希望。");
            }
            else if (participanteEvento1 != null)
            {
                AplicarHeridaDeEvento(participanteEvento1);
                RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, tirada, tsReflejos, DificultadManoCierta, false,
                    "intentó recuperar la cartera de viaje",
                    "tried to recover the travel satchel",
                    "tentou recuperar a bolsa de viagem",
                    "perdió el equilibrio y sufrió una Herida.",
                    "lost their footing and suffered an Injury.",
                    "perdeu o equilíbrio e sofreu um Ferimento.",
            "试图找回旅途中的钱包",
            "失去平衡，身受负伤。");
            }
            CerrarTrasTirada();
        }
        if (eventoActual == 215)
        {
            Personaje participante = participanteEvento1;
            int tirada = UnityEngine.Random.Range(1, 21);
            int tsMental = ObtenerTSMentalTotal(participante);
            int resultado = tirada + tsMental;

            if (resultado >= DificultadDosMiradas && participante != null)
            {
                participante.RecibirExperiencia(25);
                CampaignManager.Instance.CambiarValorAlientoNegroHoras(-5f);
                RegistrarTiradaD20(participante, TipoTiradaEvento.Mental, tirada, tsMental, DificultadDosMiradas, true,
                    "defendió su lectura de la ruta",
                    "defended their reading of the route",
                    "defendeu sua leitura da rota",
                    "eligió bien; +25 Experiencia y -5 h de Aliento Negro.",
                    "chose correctly; +25 Experience and -5 h of Black Breath.",
                    "escolheu corretamente; +25 de Experiência e -5 h de Respiro Negro.",
            "坚持自己对路线的判断",
            "选择正确；+25 经验，黑息 -5 小时。");
            }
            else
            {
                CampaignManager.Instance.CambiarFatigaActual(1);
                RegistrarTiradaD20(participante, TipoTiradaEvento.Mental, tirada, tsMental, DificultadDosMiradas, false,
                    "defendió su lectura de la ruta",
                    "defended their reading of the route",
                    "defendeu sua leitura da rota",
                    "la duda retrasó la marcha y la Caravana ganó +1 Fatiga.",
                    "the hesitation delayed the march and the Caravan gained +1 Fatigue.",
                    "a hesitação atrasou a marcha e a Caravana ganhou +1 de Fadiga.",
            "坚持自己对路线的判断",
            "犹豫拖慢了行程，车队 +1 疲劳。");
            }
            CerrarTrasTirada();
        }

        // Eventos de descanso malos
        if (eventoActual == 102)
        {
            CampaignManager.Instance.CambiarFatigaActual(1);
            CerrarTrasTirada();
        }
        if (eventoActual == 103)
        {
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(5f);
            CerrarTrasTirada();
        }
        if (eventoActual == 105)
        {
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(5f);
            CerrarTrasTirada();
        }
        if (eventoActual == 112)
        {
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(5f);
            CerrarTrasTirada();
        }
        if (eventoActual == 116)
        {
            int tirada = UnityEngine.Random.Range(1, 21);
            int tsReflejos = ObtenerTSReflejosTotal(participanteEvento1);
            int resultado = tirada + tsReflejos;

            if (resultado >= DificultadTechoInestable)
            {
                if (participanteEvento1 != null)
                {
                    participanteEvento1.RecibirExperiencia(35);
                    RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, tirada, tsReflejos, DificultadTechoInestable, true,
                        "intentó asegurar el techo inestable",
                        "tried to secure the unstable roof",
                        "tentou escorar o teto instável",
                        "afianzó la estructura y ganó 35 Experiencia.",
                        "secured the structure and gained 35 Experience.",
                        "firmou a estrutura e ganhou 35 de Experiência.",
            "试图固定摇摇欲坠的屋顶",
            "稳固了结构，获得35经验。");
                }
            }
            else if (participanteEvento1 != null)
            {
                AplicarHeridaDeEvento(participanteEvento1);
                RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, tirada, tsReflejos, DificultadTechoInestable, false,
                    "intentó asegurar el techo inestable",
                    "tried to secure the unstable roof",
                    "tentou escorar o teto instável",
                    "parte del techo cedió y sufrió una Herida.",
                    "part of the roof collapsed and they suffered an Injury.",
                    "parte do teto cedeu e sofreu um Ferimento.",
            "试图固定摇摇欲坠的屋顶",
            "部分屋顶坍塌，身受负伤。");
            }
            CerrarTrasTirada();
        }
        if (eventoActual == 117)
        {
            despuesDelEvento = () => CampaignManager.Instance.scMenuBatallas.EventoBatallaNormal(0, 0);
            CerrarTrasTirada();
        }

        // Eventos de descanso buenos
        if (eventoActual == IdsEventoCampania.ManosVoluntariosas)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Productivos, null);
            CerrarTrasTirada();
        }
        if (eventoActual == 305)
        {
            CampaignManager.Instance.CambiarSuministrosActuales(20);
            CerrarTrasTirada();
        }
        if (eventoActual == 316)
        {
            CampaignManager.Instance.scMapaManager.nodoActual.EncontrarAtajo(2, 3);
            CerrarTrasTirada();
        }
        if (eventoActual == 16)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Acobardados, "-La Caravana cerró filas, pero el miedo quedó instalado. Acobardados para el próximo combate.");
            CerrarTrasTirada();
        }
        if (eventoActual == 17)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Aletargados, "-La Caravana forzó el paso entre el barro y quedó Aletargada.");
            CerrarTrasTirada();
        }
        if (eventoActual == 18)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Desmotivacion, "-La escena de la promesa incumplida dejó a la Caravana desmotivada.");
            CerrarTrasTirada();
        }
        if (eventoActual == 19)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Descuidados, "-La rutina floja se impuso y la Caravana quedó Descuidados por 1 viaje.");
            CerrarTrasTirada();
        }
        if (eventoActual == 121)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Desmotivacion, "-Las quejas en voz baja drenaron el ánimo. Desmotivación para el próximo combate.");
            CerrarTrasTirada();
        }
        if (eventoActual == 216)
        {
            if (participanteEvento1 != null)
            {
                int tirada = UnityEngine.Random.Range(1, 21);
                int tsMental = ObtenerTSMentalTotal(participanteEvento1);
                int resultado = tirada + tsMental;
                if (resultado >= DificultadArengaEnLaLluvia)
                {
                    participanteEvento1.RecibirExperiencia(30);
                    OtorgarEstadoCaravana(TipoEstadoCaravana.Inspiracion, null);
                    RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Mental, tirada, tsMental, DificultadArengaEnLaLluvia, true,
                        "alzó la voz bajo la lluvia",
                        "raised their voice beneath the rain",
                        "ergueu a voz sob a chuva",
                        "la arenga sostuvo a la Caravana; +30 Experiencia e Inspiración para el próximo combate.",
                        "the speech rallied the Caravan; +30 Experience and Inspiration for the next battle.",
                        "o discurso reanimou a Caravana; +30 de Experiência e Inspiração para o próximo combate.",
            "在雨中高声呼喊",
            "这番激励稳住了车队；+30 经验，并为下一场战斗获得鼓舞。");
                }
                else
                {
                    CampaignManager.Instance.CambiarEsperanzaActual(2);
                    RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Mental, tirada, tsMental, DificultadArengaEnLaLluvia, false,
                        "alzó la voz bajo la lluvia",
                        "raised their voice beneath the rain",
                        "ergueu a voz sob a chuva",
                        "la arenga no encendió a todos, pero sostuvo el ánimo; +2 Esperanza.",
                        "the speech failed to rally everyone, but steadied their spirits; +2 Hope.",
                        "o discurso não reanimou a todos, mas sustentou o ânimo; +2 de Esperança.",
            "在雨中高声呼喊",
            "这番话并未点燃所有人，但稳住了士气；+2 希望。");
                }
            }
            else
            {
                OtorgarEstadoCaravana(TipoEstadoCaravana.Inspiracion, "-La arenga logró encender a la Caravana. Inspiración para el próximo combate.");
            }
            CerrarTrasTirada();
        }
        if (eventoActual == 217)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Presteza, "-La Caravana aprovechó el buen tramo de camino y obtuvo Presteza.");
            CerrarTrasTirada();
        }
        if (eventoActual == 218)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Compromiso, "-El juramento de la escolta reforzó el Compromiso de la Caravana.");
            CerrarTrasTirada();
        }
        if (eventoActual == 219)
        {
            if (participanteEvento1 != null)
            {
                int tirada = UnityEngine.Random.Range(1, 21);
                int tsReflejos = ObtenerTSReflejosTotal(participanteEvento1);
                int resultado = tirada + tsReflejos;
                if (resultado >= DificultadRastroSospechoso)
                {
                    participanteEvento1.RecibirExperiencia(30);
                    OtorgarEstadoCaravana(TipoEstadoCaravana.Vigilante, null);
                    RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, tirada, tsReflejos, DificultadRastroSospechoso, true,
                        "intentó leer el rastro sospechoso",
                        "tried to read the suspicious trail",
                        "tentou interpretar o rastro suspeito",
                        "detectó el peligro a tiempo; +30 Experiencia y Vigilante por 1 viaje.",
                        "spotted the danger in time; +30 Experience and Vigilant for 1 journey.",
                        "percebeu o perigo a tempo; +30 de Experiência e Vigilante por 1 viagem.",
            "试图辨读可疑的踪迹",
            "及时察觉了危险；+30 经验，获得警戒状态，持续1次旅程。");
                }
                else
                {
                    OtorgarEstadoCaravana(TipoEstadoCaravana.Descuidados, null, 3);
                    RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, tirada, tsReflejos, DificultadRastroSospechoso, false,
                        "intentó leer el rastro sospechoso",
                        "tried to read the suspicious trail",
                        "tentou interpretar o rastro suspeito",
                        "interpretó mal las señales y la Caravana quedó Descuidados por 3 viajes.",
                        "misread the signs and the Caravan became Careless for 3 journeys.",
                        "interpretou mal os sinais e a Caravana ficou Descuidada por 3 viagens.",
            "试图辨读可疑的踪迹",
            "误判了迹象，车队陷入疏于防备，持续3次旅程。");
                }
            }
            else
            {
                OtorgarEstadoCaravana(TipoEstadoCaravana.Vigilante, "-La Caravana ajustó la vigilancia tras ver el rastro.");
            }
            CerrarTrasTirada();
        }
        if (eventoActual == 324)
        {
            if (participanteEvento1 != null)
            {
                int tirada = UnityEngine.Random.Range(1, 21);
                int tsMental = ObtenerTSMentalTotal(participanteEvento1);
                int resultado = tirada + tsMental;
                if (resultado >= DificultadRepasoDeManiobras)
                {
                    participanteEvento1.RecibirExperiencia(35);
                    OtorgarEstadoCaravana(TipoEstadoCaravana.Compromiso, null);
                    RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Mental, tirada, tsMental, DificultadRepasoDeManiobras, true,
                        "dirigió un repaso de maniobras",
                        "led a review of the Caravan's maneuvers",
                        "conduziu uma revisão de manobras",
                        "ordenó al grupo; +35 Experiencia y Compromiso.",
                        "brought the group into order; +35 Experience and Commitment.",
                        "organizou o grupo; +35 de Experiência e Compromisso.",
            "主持了一次演练复习",
            "整肃了队伍；+35 经验，获得尽责。");
                }
                else
                {
                    CampaignManager.Instance.CambiarFatigaActual(1);
                    RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Mental, tirada, tsMental, DificultadRepasoDeManiobras, false,
                        "dirigió un repaso de maniobras",
                        "led a review of the Caravan's maneuvers",
                        "conduziu uma revisão de manobras",
                        "el ejercicio se volvió confuso y la Caravana ganó +1 Fatiga.",
                        "the exercise became confused and the Caravan gained +1 Fatigue.",
                        "o exercício se tornou confuso e a Caravana ganhou +1 de Fadiga.",
            "主持了一次演练复习",
            "演练陷入混乱，车队 +1 疲劳。");
                }
            }
            else
            {
                OtorgarEstadoCaravana(TipoEstadoCaravana.Compromiso, "-El repaso de maniobras dejó a la Caravana con más Compromiso.");
            }
            CerrarTrasTirada();
        }
        if (eventoActual == 96)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Aletargados, "-El humo inquieto dejó a la Caravana Aletargada.");
            CerrarTrasTirada();
        }
        if (eventoActual == 97)
        {
            if (participanteEvento1 != null)
            {
                int tirada = UnityEngine.Random.Range(1, 21);
                int tsMental = ObtenerTSMentalTotal(participanteEvento1);
                int resultado = tirada + tsMental;
                if (resultado >= DificultadCuervosDelPaso)
                {
                    CampaignManager.Instance.CambiarEsperanzaActual(2);
                    RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Mental, tirada, tsMental, DificultadCuervosDelPaso, true,
                        "enfrentó el mal augurio de los cuervos",
                        "faced the crows' dark omen",
                        "enfrentou o mau agouro dos corvos",
                        "rompió el miedo y la Caravana ganó +2 Esperanza.",
                        "broke the fear and the Caravan gained +2 Hope.",
                        "rompeu o medo e a Caravana ganhou +2 de Esperança.",
            "直面乌鸦带来的不祥之兆",
            "打破了恐惧，车队 +2 希望。");
                }
                else
                {
                    OtorgarEstadoCaravana(TipoEstadoCaravana.Acobardados, null);
                    RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Mental, tirada, tsMental, DificultadCuervosDelPaso, false,
                        "enfrentó el mal augurio de los cuervos",
                        "faced the crows' dark omen",
                        "enfrentou o mau agouro dos corvos",
                        "el presagio se impuso y la Caravana quedó Acobardada para el próximo combate.",
                        "the omen prevailed and the Caravan became Doubtful for the next battle.",
                        "o presságio prevaleceu e a Caravana ficou Acobardada para o próximo combate.",
            "直面乌鸦带来的不祥之兆",
            "凶兆应验，车队在下一场战斗中陷入怯战。");
                }
            }
            else
            {
                OtorgarEstadoCaravana(TipoEstadoCaravana.Acobardados, "-Los cuervos del paso dejaron a la Caravana Acobardada.");
            }
            CerrarTrasTirada();
        }
        if (eventoActual == 98)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Descuidados, "-El eco bajo los pies desordenó la marcha. Descuidados por 1 viaje.");
            CerrarTrasTirada();
        }
        if (eventoActual == 295)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Presteza, "-La veta de resina permitió ordenar una salida rápida. Presteza.");
            CerrarTrasTirada();
        }
        if (eventoActual == 296)
        {
            if (participanteEvento1 != null)
            {
                int tirada = UnityEngine.Random.Range(1, 21);
                int tsReflejos = ObtenerTSReflejosTotal(participanteEvento1);
                int resultado = tirada + tsReflejos;
                if (resultado >= DificultadVigiaDelHielo)
                {
                    participanteEvento1.RecibirExperiencia(30);
                    OtorgarEstadoCaravana(TipoEstadoCaravana.Vigilante, null);
                    RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, tirada, tsReflejos, DificultadVigiaDelHielo, true,
                        "subió al filo de hielo para vigilar la ruta",
                        "climbed the icy ridge to survey the route",
                        "subiu à crista de gelo para vigiar a rota",
                        "leyó el terreno; +30 Experiencia y Vigilante por 1 viaje.",
                        "read the terrain; +30 Experience and Vigilant for 1 journey.",
                        "leu o terreno; +30 de Experiência e Vigilante por 1 viagem.",
            "爬上冰脊瞭望路线",
            "读懂了地形；+30 经验，获得警戒状态，持续1次旅程。");
                }
                else
                {
                    CampaignManager.Instance.CambiarFatigaActual(1);
                    RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, tirada, tsReflejos, DificultadVigiaDelHielo, false,
                        "subió al filo de hielo para vigilar la ruta",
                        "climbed the icy ridge to survey the route",
                        "subiu à crista de gelo para vigiar a rota",
                        "bajó agotado y la Caravana ganó +1 Fatiga.",
                        "came down exhausted and the Caravan gained +1 Fatigue.",
                        "desceu exausto e a Caravana ganhou +1 de Fadiga.",
            "爬上冰脊瞭望路线",
            "精疲力竭地下来，车队 +1 疲劳。");
                }
            }
            else
            {
                OtorgarEstadoCaravana(TipoEstadoCaravana.Vigilante, "-La Caravana logró una mejor vigilancia desde el hielo.");
            }
            CerrarTrasTirada();
        }
        if (eventoActual == 297)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Compromiso, "-La señal de los resistentes reforzó el Compromiso de la Caravana.");
            CerrarTrasTirada();
        }
        if (eventoActual == 292)
        {
            CampaignManager.Instance.scMapaManager.nodoActual.TiradaExploracion(100, true);
            CerrarTrasTirada();
        }
        if (eventoActual == 312)
        {
            despuesDelEvento = IncorporarHeroeDeEvento;
            CerrarTrasTirada();
        }

    }
    void IncorporarHeroeDeEvento()
    {
        if (reclutamientoEventoResuelto) return;
        reclutamientoEventoResuelto = true;
        var campania = CampaignManager.Instance;
        if (eventoActual == 312)
            campania.SinLineasDeBitacoraDeEvento(() => campania.AgregarHeroeDeReclutamiento(0));
        else
            campania.AgregarHeroeDeReclutamiento(0);
    }

    internal void CerrarRecuento()
    {
        if (eventoActual != IdsEventoCampania.Recursos) return;
        TutorialEvents.Emit(new TutorialEventPayload(TutorialEventNames.CampaignResourceNodeContinued, gameObject)
            .Add("campaignEventId", eventoActual)
            .Add("type", 5));
        gameObject.SetActive(false);
    }

    public void ElegirOpcionB() => EjecutarDecisionConBitacora(1, textBotonB.text, ResolverOpcionB);

    void ResolverOpcionB()
    {
        if (eventoActual == IdsEventoCampania.Recursos && panelNodoRecursos != null &&
            !panelNodoRecursos.PuedeRecolectar()) return;
        if (panelEventos && panelEventos.MostrandoResultado) return;
        if (CampaignManager.Instance.scTutorialManager.tutorialActivo && (CampaignManager.Instance.scTutorialManager.pasoActual == 12 || CampaignManager.Instance.scTutorialManager.pasoActual == 22))
        {
            CampaignManager.Instance.scTutorialManager.SiguientePaso();
        }
        if (PuedeDelegar && participanteEvento2 && !Disponible(participanteEvento2)) return;
        if (ResolverEventoNuevo(false)) // EventosCampaniaNuevos.cs
        {
            return;
        }
        // Eventos de nodo malos
        if (eventoActual == 1)
        {
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(5f);
            gameObject.SetActive(false);
        }
        if (eventoActual == 318)
        {
            CampaignManager.Instance.scMapaManager.nodoActual.TiradaExploracion(100, true);
            gameObject.SetActive(false);
        }
        if (eventoActual == 2)
        {
            TutorialEvents.Emit(new TutorialEventPayload(TutorialEventNames.CampaignMissingPeopleEventContinued, gameObject)
                .Add("campaignEventId", eventoActual)
                .Add("type", 2));
            int civilesperdidos = UnityEngine.Random.Range(4, 13);
            CampaignManager.Instance.CambiarCivilesActuales(-civilesperdidos);
            CampaignManager.Instance.CambiarEsperanzaActual(-5);
            gameObject.SetActive(false);
        }
        if (eventoActual == 3)
        {
            int bueyesperdidos = 1 + UnityEngine.Random.Range(1, 4);
            CampaignManager.Instance.CambiarBueyesActuales(-bueyesperdidos);
            CerrarTrasTirada();
        }
        if (eventoActual == 4)
        {

            despuesDelEvento = () => CampaignManager.Instance.scMenuBatallas.EventoBatallaNormal(502, 0);
            CerrarTrasTirada();
        }
        if (eventoActual == 5)
        {
            float tierCuranderos = ((CampaignManager.Instance.sequitoCuranderosMejoraCuracion * 100) - 10) / 5;
            int[] duracionesEnfermoHoras = { 96, 120, 144, 168 };
            int horasEnfermo = duracionesEnfermoHoras[UnityEngine.Random.Range(0, duracionesEnfermoHoras.Length)];
            float reduccionCuranderosHoras = ((int)tierCuranderos) switch
            {
                1 => 24f,
                2 => 48f,
                3 => 72f,
                4 => 96f,
                _ => 0f
            };
            participanteEvento1.AplicarEnfermoHoras(Mathf.Max(0f, horasEnfermo - reduccionCuranderosHoras));
            CerrarTrasTirada();
        }
        if (eventoActual == 6)
        {
            int oroRobado = CampaignManager.Instance.GetOroActuales() / 4; //25% del oro actual
            if (oroRobado > CampaignManager.Instance.GetOroActuales()) { oroRobado = CampaignManager.Instance.GetOroActuales(); }
            CampaignManager.Instance.CambiarOroActual(-oroRobado);
            int idioma = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
            EscribirDetalleDeEvento(SeleccionarTextoLocal(
                "—La Caravana renunció al interrogatorio. El ladrón escapó con " + oroRobado + " Oro.",
                "—The Caravan declined the interrogation. The thief escaped with " + oroRobado + " Gold.",
                "—A Caravana desistiu do interrogatório. O ladrão fugiu com " + oroRobado + " de Ouro.",
                idioma,
                "—车队放弃了审问。窃贼带着 " + oroRobado + " 金币逃走了。"), true);

            CerrarTrasTirada();
        }
        if (eventoActual == 7)
        {
            CampaignManager.Instance.CambiarMaterialesActuales(-20);
            CerrarTrasTirada();
        }
        if (eventoActual == 8)
        {
            int chancesCont = LimitarProbabilidad(30 + (int)(CampaignManager.Instance.GetValorAlientoNegro() / CampaignManager.HorasPorPasoMapa) * 3);
            int tiradaPorcentual = UnityEngine.Random.Range(1, 101);
            if (tiradaPorcentual <= chancesCont)
            {
                int civilesPerdidos = 25;
                CampaignManager.Instance.CambiarCivilesActuales(-civilesPerdidos);
                CampaignManager.Instance.CambiarEsperanzaActual(-10);
                RegistrarTiradaPorcentual(tiradaPorcentual, chancesCont,
                    "Riesgo del río", "River risk", "Risco do rio",
                    "de contaminación", "contamination risk", "de contaminação",
                    "Fallo: el agua estaba contaminada; -" + civilesPerdidos + " Civiles y -10 Esperanza.",
                    "Failure: the water was contaminated; -" + civilesPerdidos + " Civilians and -10 Hope.",
                    "Falha: a água estava contaminada; -" + civilesPerdidos + " Civis e -10 de Esperança.",
            "河流的风险",
            "污染概率",
            "失败：河水已被污染；-" + civilesPerdidos + " 平民，-10 希望。");
            }
            else
            {
                CampaignManager.Instance.CambiarFatigaActual(-1);
                RegistrarTiradaPorcentual(tiradaPorcentual, chancesCont,
                    "Riesgo del río", "River risk", "Risco do rio",
                    "de contaminación", "contamination risk", "de contaminação",
                    "Éxito: el agua era segura y los Civiles se refrescaron; -1 Fatiga.",
                    "Success: the water was safe and the Civilians recovered; -1 Fatigue.",
                    "Sucesso: a água era segura e os Civis se recuperaram; -1 de Fadiga.",
            "河流的风险",
            "污染概率",
            "成功：河水是安全的，平民们得以解渴；-1 疲劳。");
            }
            CerrarTrasTirada();
        }
        if (eventoActual == 9)
        {
            participanteEvento1.AplicarMoralBajaHoras(120f, txtTitulo.text); //Baja Moral
            CerrarTrasTirada();
        }
        if (eventoActual == 10)
        {

            CampaignManager.Instance.CambiarEsperanzaActual(-10);
            CampaignManager.Instance.CambiarOroActual(-65);
            CampaignManager.Instance.CambiarCivilesActuales(-8);

            CerrarTrasTirada();
        }
        if (eventoActual == 11)
        {
            CampaignManager.Instance.CambiarFatigaActual(1);
            CerrarTrasTirada();
        }
        if (eventoActual == 12)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(-12);
            CerrarTrasTirada();
        }
        if (eventoActual == 13)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(-10);
            CerrarTrasTirada();
        }
        if (eventoActual == 14)
        {
            if (participanteEvento2 != null)
            {
                Personaje participante = participanteEvento2;
                int tirada = UnityEngine.Random.Range(1, 21);
                int tsReflejos = ObtenerTSReflejosTotal(participante);
                int resultado = tirada + tsReflejos;

                if (resultado >= DificultadVadoTraicionero)
                {
                    participante.RecibirExperiencia(40);
                    RegistrarTiradaD20(participante, TipoTiradaEvento.Reflejos, tirada, tsReflejos, DificultadVadoTraicionero, true,
                        "ordenó el cruce del vado traicionero",
                        "organized the crossing of the treacherous ford",
                        "organizou a travessia do vau traiçoeiro",
                        "condujo a la Caravana sin pérdidas y ganó 40 Experiencia.",
                        "led the Caravan across without losses and gained 40 Experience.",
                        "conduziu a Caravana sem perdas e ganhou 40 de Experiência.",
            "下令穿越那处凶险的浅滩",
            "带领车队毫发无损地通过，获得40经验。");
                }
                else
                {
                    AplicarHeridaDeEvento(participante);
                    CampaignManager.Instance.CambiarBueyesActuales(-1);
                    RegistrarTiradaD20(participante, TipoTiradaEvento.Reflejos, tirada, tsReflejos, DificultadVadoTraicionero, false,
                        "ordenó el cruce del vado traicionero",
                        "organized the crossing of the treacherous ford",
                        "organizou a travessia do vau traiçoeiro",
                        "la corriente rompió la formación; sufrió una Herida y la Caravana perdió 1 Buey.",
                        "the current broke the formation; they suffered an Injury and the Caravan lost 1 Ox.",
                        "a corrente rompeu a formação; sofreu um Ferimento e a Caravana perdeu 1 Boi.",
            "下令穿越那处凶险的浅滩",
            "水流冲散了队形；身受负伤，车队损失1头役牛。");
                }
            }
            else
            {
                CampaignManager.Instance.CambiarValorAlientoNegroHoras(5f);
            }
            CerrarTrasTirada();
        }
        if (eventoActual == 15)
        {
            if (participanteEvento2 != null)
            {
                Personaje participante = participanteEvento2;
                int tirada = UnityEngine.Random.Range(1, 21);
                int tsFortaleza = ObtenerTSFortalezaTotal(participante);
                int resultado = tirada + tsFortaleza;

                if (resultado >= DificultadCarroEncajado)
                {
                    participante.RecibirExperiencia(35);
                    CampaignManager.Instance.CambiarEsperanzaActual(3);
                    RegistrarTiradaD20(participante, TipoTiradaEvento.Fortaleza, tirada, tsFortaleza, DificultadCarroEncajado, true,
                        "intentó liberar el carro encajado",
                        "tried to free the stuck wagon",
                        "tentou soltar a carroça atolada",
                        "liberó el carro; +35 Experiencia y +3 Esperanza.",
                        "freed the wagon; +35 Experience and +3 Hope.",
                        "soltou a carroça; +35 de Experiência e +3 de Esperança.",
            "试图解救陷住的马车",
            "成功解救了马车；+35 经验，+3 希望。");
                }
                else
                {
                    AplicarHeridaDeEvento(participante);
                    CampaignManager.Instance.CambiarFatigaActual(1);
                    RegistrarTiradaD20(participante, TipoTiradaEvento.Fortaleza, tirada, tsFortaleza, DificultadCarroEncajado, false,
                        "intentó liberar el carro encajado",
                        "tried to free the stuck wagon",
                        "tentou soltar a carroça atolada",
                        "el esfuerzo lo hirió y la Caravana ganó +1 Fatiga.",
                        "the effort injured them and the Caravan gained +1 Fatigue.",
                        "o esforço o feriu e a Caravana ganhou +1 de Fadiga.",
            "试图解救陷住的马车",
            "用力过猛而受伤，车队 +1 疲劳。");
                }
            }
            else
            {
                CampaignManager.Instance.CambiarFatigaActual(1);
            }
            CerrarTrasTirada();
        }
        if (eventoActual == 82)
        {
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(5f);
            CerrarTrasTirada();
        }
        if (eventoActual == 83)
        {
            CampaignManager.Instance.CambiarMaterialesActuales(-UnityEngine.Random.Range(15, 26));
            CerrarTrasTirada();
        }
        if (eventoActual == 84)
        {
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(5f);
            CerrarTrasTirada();
        }
        if (eventoActual == 85)
        {
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(5f);
            CerrarTrasTirada();
        }
        if (eventoActual == 90)
        {
            CampaignManager.Instance.CambiarFatigaActual(1);
            CampaignManager.Instance.CambiarEsperanzaActual(-4);
            gameObject.SetActive(false);
        }
        if (eventoActual == 91)
        {
            CampaignManager.Instance.CambiarFatigaActual(1);
            CerrarTrasTirada();
        }
        if (eventoActual == 92)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(-5);
            CerrarTrasTirada();
        }
        if (eventoActual == 93)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(-6);
            gameObject.SetActive(false);
        }
        if (eventoActual == 94)
        {
            CampaignManager.Instance.CambiarCivilesActuales(-3);
            CampaignManager.Instance.CambiarEsperanzaActual(-4);
            CerrarTrasTirada();
        }
        if (eventoActual == 95)
        {
            if (participanteEvento1 != null)
            {
                participanteEvento1.AplicarMoralBajaHoras(72f, txtTitulo.text);
            }
            gameObject.SetActive(false);
        }
        if (eventoActual == 87)
        {
            CampaignManager.Instance.CambiarFatigaActual(1);
            CampaignManager.Instance.CambiarEsperanzaActual(-3);
            CerrarTrasTirada();
        }
        if (eventoActual == 81)
        {
            var campania = CampaignManager.Instance;
            if (campania.EsEventoCenizasDelTutorial())
            {
                campania.AplicarSeguirCenizasDelTutorial();
                despuesDelEvento = campania.NotificarCenizasTutorialContinuadas;
            }
            else
            {
                campania.CambiarEsperanzaActual(-5);
                campania.CambiarFatigaActual(1);
            }
            CerrarTrasTirada();
        }


        // Eventos de nodo buenos
        if (eventoActual == 201)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(15);
            gameObject.SetActive(false);
        }
        if (eventoActual == 202)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(5);
            participanteEvento1.AplicarMoralAltaHoras(72f, txtTitulo.text); //Buena Moral
            participanteEvento2.AplicarMoralAltaHoras(72f, txtTitulo.text); //Buena Moral
            gameObject.SetActive(false);
        }
        if (eventoActual == 203)
        {


            CampaignManager.Instance.CambiarEsperanzaActual(15);

            CerrarTrasTirada();
        }
        if (eventoActual == 204)
        {
            CampaignManager.Instance.CambiarMaterialesActuales(UnityEngine.Random.Range(15, 27));
            CerrarTrasTirada();
        }
        if (eventoActual == 205)
        {
            CampaignManager.Instance.CambiarBueyesActuales(UnityEngine.Random.Range(2, 4));
            CerrarTrasTirada();
        }
        if (eventoActual == 206)
        {
            CampaignManager.Instance.CambiarCivilesActuales(UnityEngine.Random.Range(5, 11));
            CampaignManager.Instance.CambiarEsperanzaActual(-5);
            CerrarTrasTirada();
        }
        if (eventoActual == 207)
        {
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(-10f);
            gameObject.SetActive(false);
        }
        if (eventoActual == 208)
        {
            CampaignManager.Instance.CambiarOroActual(UnityEngine.Random.Range(120, 161));
            CerrarTrasTirada();

        }
        if (eventoActual == 209)
        {
            CampaignManager.Instance.scMapaManager.nodoActual.TiradaExploracion(100, true);

            CerrarTrasTirada();

        }
        if (eventoActual == 210)
        {
            participanteEvento1.RecibirExperiencia(150);
            participanteEvento1.AplicarMoralAltaHoras(120f, txtTitulo.text);
            gameObject.SetActive(false);
        }
        if (eventoActual == 211)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(3);
            CerrarTrasTirada();
        }
        if (eventoActual == 212)
        {
            if (participanteEvento2 != null)
            {
                Personaje participante = participanteEvento2;
                int tirada = UnityEngine.Random.Range(1, 21);
                int tsMental = ObtenerTSMentalTotal(participante);
                int resultado = tirada + tsMental;

                if (resultado >= DificultadPulsoDeMando)
                {
                    participante.RecibirExperiencia(30);
                    CampaignManager.Instance.CambiarEsperanzaActual(6);
                    RegistrarTiradaD20(participante, TipoTiradaEvento.Mental, tirada, tsMental, DificultadPulsoDeMando, true,
                        "intentó recomponer la fila",
                        "tried to restore order to the line",
                        "tentou reorganizar a fila",
                        "impuso orden; +30 Experiencia y +6 Esperanza.",
                        "restored order; +30 Experience and +6 Hope.",
                        "restabeleceu a ordem; +30 de Experiência e +6 de Esperança.",
            "试图重整队列",
            "恢复了秩序；+30 经验，+6 希望。");
                }
                else
                {
                    CampaignManager.Instance.CambiarEsperanzaActual(-6);
                    RegistrarTiradaD20(participante, TipoTiradaEvento.Mental, tirada, tsMental, DificultadPulsoDeMando, false,
                        "intentó recomponer la fila",
                        "tried to restore order to the line",
                        "tentou reorganizar a fila",
                        "la confusión se extendió y la Caravana perdió 6 Esperanza.",
                        "the confusion spread and the Caravan lost 6 Hope.",
                        "a confusão se espalhou e a Caravana perdeu 6 de Esperança.",
            "试图重整队列",
            "混乱蔓延开来，车队损失6希望。");
                }
            }
            else
            {
                CampaignManager.Instance.CambiarEsperanzaActual(3);
            }
            CerrarTrasTirada();
        }
        if (eventoActual == 213)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(-5);
            CampaignManager.Instance.CambiarCivilesActuales(-1);
            CerrarTrasTirada();
        }
        if (eventoActual == 214)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(-10);
            CerrarTrasTirada();
        }
        if (eventoActual == 215)
        {
            if (participanteEvento2 != null)
            {
                Personaje participante = participanteEvento2;
                int tirada = UnityEngine.Random.Range(1, 21);
                int tsMental = ObtenerTSMentalTotal(participante);
                int resultado = tirada + tsMental;

                if (resultado >= DificultadDosMiradas)
                {
                    participante.RecibirExperiencia(25);
                    CampaignManager.Instance.CambiarValorAlientoNegroHoras(-5f);
                    RegistrarTiradaD20(participante, TipoTiradaEvento.Mental, tirada, tsMental, DificultadDosMiradas, true,
                        "defendió su lectura de la ruta",
                        "defended their reading of the route",
                        "defendeu sua leitura da rota",
                        "eligió bien; +25 Experiencia y -5 h de Aliento Negro.",
                        "chose correctly; +25 Experience and -5 h of Black Breath.",
                        "escolheu corretamente; +25 de Experiência e -5 h de Respiro Negro.",
            "坚持自己对路线的判断",
            "选择正确；+25 经验，黑息 -5 小时。");
                }
                else
                {
                    CampaignManager.Instance.CambiarFatigaActual(1);
                    RegistrarTiradaD20(participante, TipoTiradaEvento.Mental, tirada, tsMental, DificultadDosMiradas, false,
                        "defendió su lectura de la ruta",
                        "defended their reading of the route",
                        "defendeu sua leitura da rota",
                        "la duda retrasó la marcha y la Caravana ganó +1 Fatiga.",
                        "the hesitation delayed the march and the Caravan gained +1 Fatigue.",
                        "a hesitação atrasou a marcha e a Caravana ganhou +1 de Fadiga.",
            "坚持自己对路线的判断",
            "犹豫拖慢了行程，车队 +1 疲劳。");
                }
            }
            else
            {
                CampaignManager.Instance.CambiarEsperanzaActual(4);
            }
            CerrarTrasTirada();
        }
        if (eventoActual == 281)
        {
            TutorialEvents.Emit(new TutorialEventPayload(TutorialEventNames.CampaignRestRandomEventContinued, gameObject)
                .Add("campaignEventId", eventoActual)
                .Add("origin", "rest"));
            CampaignManager.Instance.CambiarEsperanzaActual(10);
            gameObject.SetActive(false);
        }
        if (eventoActual == 282)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(3);
            CerrarTrasTirada();
        }
        if (eventoActual == 284)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(4);
            CerrarTrasTirada();
        }
        if (eventoActual == 289)
        {
            CampaignManager.Instance.scMapaManager.nodoActual.TiradaExploracion(100, true);
            gameObject.SetActive(false);
        }
        if (eventoActual == 291)
        {
            CampaignManager.Instance.CambiarCivilesActuales(UnityEngine.Random.Range(6, 13));
            CampaignManager.Instance.CambiarEsperanzaActual(4);
            gameObject.SetActive(false);
        }
        // Eventos de descanso malos
        if (eventoActual == 86)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(-6);
            gameObject.SetActive(false);
        }
        if (eventoActual == 88)
        {
            if (participanteEvento1 != null)
            {
                participanteEvento1.AplicarEnfermoHoras(72f);
            }
            gameObject.SetActive(false);
        }
        if (eventoActual == 89)
        {
            CambiarFuerzaKaleTav(1);
            CampaignManager.Instance.CambiarEsperanzaActual(-3);
            gameObject.SetActive(false);
        }
        if (eventoActual == 283)
        {
            CampaignManager.Instance.CambiarFatigaActual(-1);
            gameObject.SetActive(false);
        }
        if (eventoActual == 285)
        {
            CampaignManager.Instance.scMapaManager.nodoActual.TiradaExploracion(100, true);
            gameObject.SetActive(false);
        }
        if (eventoActual == 286)
        {
            CambiarFuerzaKaleTav(-1);
            CampaignManager.Instance.CambiarEsperanzaActual(5);
            gameObject.SetActive(false);
        }
        if (eventoActual == 287)
        {
            if (participanteEvento1 != null)
            {
                participanteEvento1.RecibirExperiencia(50);
                participanteEvento1.AplicarMoralAltaHoras(72f, txtTitulo.text);
            }
            gameObject.SetActive(false);
        }
        if (eventoActual == 288)
        {
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(-5f);
            gameObject.SetActive(false);
        }
        if (eventoActual == 290)
        {
            CampaignManager.Instance.CambiarFatigaActual(-1);
            gameObject.SetActive(false);
        }
        if (eventoActual == 292)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(5);
            CerrarTrasTirada();
        }
        if (eventoActual == 293)
        {
            if (participanteEvento1 != null)
            {
                participanteEvento1.RecibirExperiencia(45);
                participanteEvento1.AplicarMoralAltaHoras(72f, txtTitulo.text);
            }
            gameObject.SetActive(false);
        }
        if (eventoActual == 294)
        {
            CampaignManager.Instance.CambiarFatigaActual(-1);
            CampaignManager.Instance.CambiarEsperanzaActual(3);
            gameObject.SetActive(false);
        }

        // Eventos de descanso malos
        if (eventoActual == 101)
        {
            CampaignManager.Instance.CambiarFatigaActual(1);
            CampaignManager.Instance.CambiarEsperanzaActual(-3);
            gameObject.SetActive(false);
        }
        if (eventoActual == 102)
        {
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(5f);
            CerrarTrasTirada();
        }
        if (eventoActual == 103)
        {
            CampaignManager.Instance.CambiarSuministrosActuales(-18);
            CerrarTrasTirada();
        }
        if (eventoActual == 104)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(-5);
            gameObject.SetActive(false);
        }
        if (eventoActual == 105)
        {
            CampaignManager.Instance.CambiarMaterialesActuales(-12);
            CerrarTrasTirada();
        }
        if (eventoActual == 106)
        {
            if (participanteEvento1 != null)
            {
                participanteEvento1.AplicarEnfermoHoras(72f);
            }
            gameObject.SetActive(false);
        }
        if (eventoActual == 107)
        {
            CampaignManager.Instance.CambiarFatigaActual(1);
            gameObject.SetActive(false);
        }
        if (eventoActual == 108)
        {
            if (participanteEvento1 != null)
            {
                AplicarHeridaDeEvento(participanteEvento1);
            }
            gameObject.SetActive(false);
        }

        // Eventos de descanso buenos
        if (eventoActual == 301)
        {
            CampaignManager.Instance.CambiarFatigaActual(-1);
            gameObject.SetActive(false);
        }
        if (eventoActual == 302)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(6);
            gameObject.SetActive(false);
        }
        if (eventoActual == 303)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(4);
            CerrarTrasTirada();
        }
        if (eventoActual == 304)
        {
            CampaignManager.Instance.CambiarFatigaActual(-1);
            CampaignManager.Instance.CambiarEsperanzaActual(3);
            gameObject.SetActive(false);
        }
        if (eventoActual == 305)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(5);
            CerrarTrasTirada();
        }
        if (eventoActual == 306)
        {
            OtorgarItemDeEvento(ItemIdBolsaOlvidada);
            gameObject.SetActive(false);
        }
        if (eventoActual == 307)
        {
            if (participanteEvento1 != null)
            {
                participanteEvento1.RecibirExperiencia(45);
            }
            gameObject.SetActive(false);
        }
        if (eventoActual == 308)
        {
            if (participanteEvento1 != null)
            {
                participanteEvento1.AplicarMoralAltaHoras(96f, txtTitulo.text);
            }
            gameObject.SetActive(false);
        }
        if (eventoActual == 109)
        {
            CampaignManager.Instance.CambiarFatigaActual(1);
            CampaignManager.Instance.CambiarEsperanzaActual(-4);
            gameObject.SetActive(false);
        }
        if (eventoActual == 110)
        {
            CampaignManager.Instance.CambiarSuministrosActuales(-12);
            gameObject.SetActive(false);
        }
        if (eventoActual == 112)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(-9);
            CerrarTrasTirada();
        }
        if (eventoActual == 111)
        {
            CampaignManager.Instance.CambiarFatigaActual(1);
            CampaignManager.Instance.CambiarEsperanzaActual(-4);
            gameObject.SetActive(false);
        }
        if (eventoActual == 113)
        {
            if (participanteEvento1 != null)
            {
                participanteEvento1.AplicarMoralBajaHoras(72f, txtTitulo.text);
            }
            gameObject.SetActive(false);
        }
        if (eventoActual == 114)
        {
            CambiarFuerzaKaleTav(1);
            CampaignManager.Instance.CambiarEsperanzaActual(-2);
            gameObject.SetActive(false);
        }
        if (eventoActual == 115)
        {
            CampaignManager.Instance.CambiarFatigaActual(1);
            CampaignManager.Instance.CambiarEsperanzaActual(-3);
            gameObject.SetActive(false);
        }
        if (eventoActual == 116)
        {
            CampaignManager.Instance.CambiarFatigaActual(1);
            CerrarTrasTirada();
        }
        if (eventoActual == 117)
        {
            CampaignManager.Instance.CambiarFatigaActual(1);
            CerrarTrasTirada();
        }
        if (eventoActual == 118)
        {
            if (participanteEvento1 != null)
            {
                participanteEvento1.AplicarMoralBajaHoras(72f, txtTitulo.text);
            }
            gameObject.SetActive(false);
        }
        if (eventoActual == 309)
        {
            CampaignManager.Instance.CambiarFatigaActual(-1);
            gameObject.SetActive(false);
        }
        if (eventoActual == 310)
        {
            CampaignManager.Instance.CambiarSuministrosActuales(18);
            gameObject.SetActive(false);
        }
        if (eventoActual == 314)
        {
            CampaignManager.Instance.CambiarFatigaActual(-1);
            gameObject.SetActive(false);
        }
        if (eventoActual == 315)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(5);
            gameObject.SetActive(false);
        }
        if (eventoActual == 316)
        {
            CampaignManager.Instance.scMapaManager.nodoActual.TiradaExploracion(100, true);
            CerrarTrasTirada();
        }
        if (eventoActual == 317)
        {
            if (participanteEvento1 != null)
            {
                participanteEvento1.RecibirExperiencia(35);
                participanteEvento1.AplicarMoralAltaHoras(72f, txtTitulo.text);
            }
            gameObject.SetActive(false);
        }
        if (eventoActual == 319)
        {
            CampaignManager.Instance.CambiarFatigaActual(-1);
            gameObject.SetActive(false);
        }
        if (eventoActual == 320)
        {
            CampaignManager.Instance.CambiarCivilesActuales(UnityEngine.Random.Range(5, 11));
            CampaignManager.Instance.CambiarEsperanzaActual(3);
            gameObject.SetActive(false);
        }
        if (eventoActual == 321)
        {
            if (participanteEvento1 != null)
            {
                participanteEvento1.RecibirExperiencia(40);
                participanteEvento1.AplicarMoralAltaHoras(72f, txtTitulo.text);
            }
            gameObject.SetActive(false);
        }
        if (eventoActual == 312)
        {
            CerrarTrasTirada();
        }
        if (eventoActual == 311)
        {
            IntentarAbrirPuestoComercialDesdeEvento();
        }
        if (eventoActual == 313)
        {
            IntentarMarcarMisionSalvamentoDesdeEvento();
        }
        if (eventoActual == 16)
        {
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(5f);
            CerrarTrasTirada();
        }
        if (eventoActual == 17)
        {
            CampaignManager.Instance.CambiarFatigaActual(1);
            CerrarTrasTirada();
        }
        if (eventoActual == 18)
        {
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(5f);
            CerrarTrasTirada();
        }
        if (eventoActual == 19)
        {
            CampaignManager.Instance.CambiarFatigaActual(1);
            CerrarTrasTirada();
        }
        if (eventoActual == 119)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Acobardados, null);
            CampaignManager.Instance.EscribirLog(L("-Las pesadillas dejaron a la Caravana Acobardada para el próximo combate.", "-The nightmares left the Caravan Cowed for the next battle.", "-Os pesadelos deixaram a Caravana Acovardada para o próximo combate.", "-噩梦让车队在下一场战斗中陷入怯战。"));
            gameObject.SetActive(false);
        }
        if (eventoActual == 120)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Aletargados,
                "-El descanso incompleto dejó a la Caravana Aletargada.");
            gameObject.SetActive(false);
        }
        if (eventoActual == 121)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(-9);
            CerrarTrasTirada();
        }
        if (eventoActual == 122)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Descuidados, null);
            CampaignManager.Instance.EscribirLog(L("-La dispersión de las fogatas dejó a la Caravana Descuidada por 1 viaje.", "-The scattered campfires left the Caravan Careless for 1 journey.", "-As fogueiras espalhadas deixaram a Caravana Descuidada por 1 viagem.", "-篝火过于分散，车队陷入疏于防备，持续1次旅程。"));
            gameObject.SetActive(false);
        }
        if (eventoActual == 216)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(3);
            CerrarTrasTirada();
        }
        if (eventoActual == 217)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(3);
            CerrarTrasTirada();
        }
        if (eventoActual == 218)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(4);
            CerrarTrasTirada();
        }
        if (eventoActual == 219)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(2);
            CerrarTrasTirada();
        }
        if (eventoActual == 322)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Inspiracion, "-Las historias junto al fuego dejaron a la Caravana con Inspiración.");
            gameObject.SetActive(false);
        }
        if (eventoActual == 323)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Presteza, "-El campamento ligero dejó a la Caravana lista para avanzar con Presteza.");
            gameObject.SetActive(false);
        }
        if (eventoActual == 324)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(2);
            CerrarTrasTirada();
        }
        if (eventoActual == 325)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Vigilante, "-Los guardias relevados dejaron a la Caravana Vigilante.");
            gameObject.SetActive(false);
        }
        if (eventoActual == 96)
        {
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(5f);
            CerrarTrasTirada();
        }
        if (eventoActual == 97)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Acobardados, "-El presagio de los cuervos dejó a la Caravana Acobardada.");
            CerrarTrasTirada();
        }
        if (eventoActual == 98)
        {
            CampaignManager.Instance.CambiarFatigaActual(1);
            CerrarTrasTirada();
        }
        if (eventoActual == 295)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(3);
            CerrarTrasTirada();
        }
        if (eventoActual == 296)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(2);
            CerrarTrasTirada();
        }
        if (eventoActual == 297)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Inspiracion, "-La respuesta dejada en Nedukazal inspiró a la Caravana.");
            CerrarTrasTirada();
        }


        //Especificos no aleatorios
        if (eventoActual == 401) //Claro
        {
            CampaignManager.Instance.CambiarEsperanzaActual(5);
            TutorialEvents.Emit(new TutorialEventPayload(TutorialEventNames.CampaignRestNodeContinued, gameObject)
                .Add("campaignEventId", eventoActual)
                .Add("type", 3));
            gameObject.SetActive(false);
        }

        if (eventoActual == 402) //Asentamiento
        {
            int civiles = UnityEngine.Random.Range(15, 26);
            CampaignManager.Instance.CambiarCivilesActuales(civiles);
            int suministros = UnityEngine.Random.Range(50, 61);
            CampaignManager.Instance.CambiarSuministrosActuales(suministros);
            int materiales = UnityEngine.Random.Range(6, 9);
            CampaignManager.Instance.CambiarMaterialesActuales(materiales);
            int bueyes = UnityEngine.Random.Range(2, 5);
            CampaignManager.Instance.CambiarBueyesActuales(bueyes);
            int oro = UnityEngine.Random.Range(60, 71);
            CampaignManager.Instance.CambiarOroActual(oro);
            gameObject.SetActive(false);

            IncorporarHeroeDeEvento();
        }


        if (eventoActual == IdsEventoCampania.Recursos)
        {
            bool nedukazal = CampaignManager.Instance.scAtributosZona.ID == 3;
            var rangos = RangosNodoRecursos(nedukazal);
            int suministros = UnityEngine.Random.Range(rangos.Suministros.x, rangos.Suministros.y + 1);
            CampaignManager.Instance.CambiarSuministrosActuales(suministros);
            int materiales = UnityEngine.Random.Range(rangos.Materiales.x, rangos.Materiales.y + 1);
            CampaignManager.Instance.CambiarMaterialesActuales(materiales);
            int idioma = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
            CampaignManager.Instance.EscribirLog(SeleccionarTextoLocal(
                $"Has obtenido {materiales} materiales y {suministros} suministros en el nodo de recursos.",
                $"You obtained {materiales} materials and {suministros} supplies at the resource node.",
                $"Você obteve {materiales} materiais e {suministros} suprimentos no nó de recursos.",
                idioma,
                $"你在资源节点获得了 {materiales} 份材料和 {suministros} 份补给。"));

            if (panelNodoRecursos != null && panelNodoRecursos.isActiveAndEnabled)
                panelNodoRecursos.Contar(materiales, suministros);
            else
                CerrarRecuento();
            return;
        }

        if (eventoActual == 404) //Mision de Salvamento
        {
            IntentarMarcarMisionSalvamentoDesdeEvento();
        }
         if(eventoActual == 405) //Mision de Salvamento Llegada
        {
           //Efectos arriba
           gameObject.SetActive(false);
       }

   }
}
