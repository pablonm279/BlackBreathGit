using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EventosAdmin : MonoBehaviour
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
    public void EmpezarEvento(int ID)
    {
        eventoActual = ID;
        CampaignManager.Instance?.RegistrarLlegadaEventoNodoSiPendiente(ID); // Bitacora: linea propia del evento de nodo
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

            txtDescripcion.text = TRADU.i.Traducir("Uno de los guías perdió los mapas de la región. La Caravana deberá detenerse a buscarlos antes de internarse a ciegas en el camino.\n\n");

            //El efecto de los eventos se aplica al apretar el boton de salir o de opcion
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>Retraso de 5 horas.</b></color>");

            botonA.SetActive(false);

            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 2) //Desapariciones Misteriosas
        {
            imRetrato.sprite = Evento002;
            txtTitulo.text = TRADU.i.Traducir("Desapariciones Misteriosas");

            txtDescripcion.text = TRADU.i.Traducir("Varios Civiles desaparecieron durante la marcha sin dejar rastro. Tras una búsqueda breve y estéril, solo queda consolar a sus familias y continuar.\n\n");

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
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides pagar el peaje, perderás 1 de Oro por Civil.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Luchar contra los Bandidos.</color>\n\n");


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

            txtDescripcion.text = TRADU.i.Traducir("El grito de un guardia te lleva hasta el carro de las arcas. Un cofre fue forzado durante la noche y parte del botín ha desaparecido.\n\n");
            int oroRobado = CampaignManager.Instance.GetOroActuales() / 4; //25% del oro actual
            if (oroRobado > CampaignManager.Instance.GetOroActuales()) { oroRobado = CampaignManager.Instance.GetOroActuales(); }
            int seguridad = LimitarProbabilidad(40 + (int)CampaignManager.Instance.GetMiliciasActual());

            txtDescripcion.text += TRADU.i.Traducir("<b>Oro Robado:  ") + oroRobado + "\n\n</b>";
            AgregarDescripcionTiradaPorcentual(seguridad,
                "de éxito (40 base + Milicianos)", "success chance (40 base + Militia)", "de chance de sucesso (40 base + Milicianos)",
                "recuperas el Oro; -1 Civil y -5 Esperanza.",
                "recover the Gold; -1 Civilian and -5 Hope.",
                "você recupera o Ouro; -1 Civil e -5 de Esperança.",
                "pierdes el 25 % del Oro actual y -5 Esperanza.",
                "lose 25% of current Gold and -5 Hope.",
                "você perde 25% do Ouro atual e -5 de Esperança.",
                ColorPerjuicio, ColorPerjuicio, true,
                "Si interrogas a la tripulación:", "If you interrogate the crew:", "Se interrogar a tripulação:",
            "成功率（基础40 + 民兵）",
            "你追回了金币；-1 平民，-5 希望。",
            "损失当前25%的金币，-5 希望。",
            "如果你审问船员：");

            txtDescripcion.text += TRADU.i.Traducir("<b>▸ Si no interrogas:</b>\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>Perderás el 25% del Oro actual, sin arriesgar nada más.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Interrogar");

            textBotonB.text = TRADU.i.Traducir("No interrogar");
        }
        if (ID == 7) //Carro Deteriorado
        {
            imRetrato.sprite = Evento007;
            txtTitulo.text = TRADU.i.Traducir("Carro Deteriorado");

            txtDescripcion.text = TRADU.i.Traducir("Un carro de Suministros se hundió en el barro y el eje terminó por quebrarse. La carga aún puede salvarse, pero hará falta sacrificar materiales para trasladarla.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides abandonar los suministros, perderás 60 Suministros.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides abandonar los materiales, sacrificarás 20 Materiales para salvar la carga.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Abandonar suministros");

            textBotonB.text = TRADU.i.Traducir("Abandonar materiales");
        }
        if (ID == 8) //Río Contaminado
        {
            imRetrato.sprite = Evento008;
            txtTitulo.text = TRADU.i.Traducir("Río Contaminado");

            txtDescripcion.text = TRADU.i.Traducir("La Caravana encuentra un Río de buen caudal y agua que parece limpia. Varios Civiles, entusiasmados, se dirigen hacia él para refrescarse.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("El agua podría estar contaminada por el Aliento Negro. Puedes negarle a los Civiles el acceso al agua o dejarlos a su propia suerte.\n\n");

            int chancesContaminado = LimitarProbabilidad(30 + (int)(CampaignManager.Instance.GetValorAlientoNegro() / CampaignManager.HorasPorPasoMapa) * 3);
            txtDescripcion.text += TRADU.i.Traducir("<b>▸ Si les niegas el acceso:</b>\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>Perderás 15 de Esperanza.</color>\n\n");
            AgregarDescripcionTiradaPorcentual(chancesContaminado,
                "de contaminación (según el Aliento Negro)", "contamination risk (from the Black Breath)", "de contaminação (segundo o Respiro Negro)",
                "el agua está contaminada; -25 Civiles y -10 Esperanza.",
                "the water is contaminated; -25 Civilians and -10 Hope.",
                "a água está contaminada; -25 Civis e -10 de Esperança.",
                "el agua es segura; -1 Fatiga.",
                "the water is safe; -1 Fatigue.",
                "a água é segura; -1 de Fadiga.",
                ColorPerjuicio, ColorBeneficio, false,
                "Si dejas que beban:", "If you let them drink:", "Se deixar que bebam:",
            "污染概率（取决于黑息）",
            "水源已被污染；-25 平民，-10 希望。",
            "水源是安全的；-1 疲劳。",
            "如果你让他们喝水：");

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
            txtDescripcion.text += TRADU.i.Traducir("La tensión sube y los demás caravaneros miran con incomodidad. Ambos reclaman tener la razón y esperan tu juicio.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Debes apoyar a uno de los dos. El otro obtendrá Baja Moral por 5 días. Apoyas a:</color>\n\n");

            textBotonA.text = "" + participanteEvento1.sNombre;

            textBotonB.text = "" + participanteEvento2.sNombre;
        }
        if (ID == 10) //Liderazgo Cuestionado
        {
            imRetrato.sprite = Evento010;
            txtTitulo.text = TRADU.i.Traducir("Liderazgo Cuestionado");

            txtDescripcion.text = TRADU.i.Traducir("Un Civil de origen noble cuestiona tu liderazgo a viva voz y afirma que él conduciría mejor a la Caravana. Sus argumentos son débiles, pero la multitud que se reúne empieza a dudar.\n\n");

            int chances = LimitarProbabilidad(35 + (int)CampaignManager.Instance.GetEsperanzaActual() / 5);
            AgregarDescripcionTiradaPorcentual(chances,
                "de éxito (según la Esperanza)", "success chance (from Hope)", "de chance de sucesso (segundo a Esperança)",
                "+15 Esperanza.", "+15 Hope.", "+15 de Esperança.",
                "-20 Esperanza.", "-20 Hope.", "-20 de Esperança.",
                ColorBeneficio, ColorPerjuicio, true,
                "Si le respondes con un discurso:", "If you answer with a speech:", "Se responder com um discurso:",
            "成功率（取决于希望）",
            "+15 希望。",
            "-20 希望。",
            "如果你用演讲回应：");
            txtDescripcion.text += TRADU.i.Traducir("<b>▸ Si lo golpeas:</b>\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>Su familia abandona la Caravana, retirando su inversión: -65 Oro, -8 Civiles, -10 Esperanza.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Discurso");

            textBotonB.text = TRADU.i.Traducir("Golpear");
        }
        if (ID == 11) // Paso Precario
        {
            imRetrato.sprite = Evento007;
            txtTitulo.text = TRADU.i.Traducir("Paso Precario");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            txtDescripcion.text = TRADU.i.Traducir("La Caravana llega a un tramo estrecho, quebrado y lleno de tablones flojos. No parece imposible de cruzar, pero sí lo bastante traicionero como para convertir un descuido en accidente.\n\n");
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text += TRADU.i.Traducir("<b><color=#d1006f>") + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> puede intentar guiar el cruce antes de que cunda el pánico.\n\n");
            }
            else
            {
                txtDescripcion.text += TRADU.i.Traducir("Uno de los Héroes puede intentar guiar el cruce antes de que cunda el pánico.\n\n");
            }
            AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, ObtenerTSReflejosTotal(participanteEvento1), DificultadPasoPrecario,
                "+35 Experiencia.", "+35 Experience.", "+35 de Experiência.",
                "obtiene Herida.", "suffers an Injury.", "sofre um Ferimento.",
            "+35 经验。",
            "受到负伤。");

            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides rodear el tramo, la Caravana ganará +1 Fatiga.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Guiar el cruce");
            textBotonB.text = TRADU.i.Traducir("Rodear");
        }
        if (ID == 12) // Aire Enrarecido
        {
            imRetrato.sprite = Evento005;
            txtTitulo.text = TRADU.i.Traducir("Aire Enrarecido");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            txtDescripcion.text = TRADU.i.Traducir("Desde una bodega medio tapada llegan golpes apagados y pedidos de ayuda. El aire que sale por la entrada está cargado de polvo viejo, moho y algo que raspa la garganta apenas uno se acerca.\n\n");
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text += TRADU.i.Traducir("<b><color=#d1006f>") + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> puede intentar entrar y sacar a quienes sigan con vida antes de que colapse el lugar.\n\n");
            }
            else
            {
                txtDescripcion.text += TRADU.i.Traducir("Uno de los Héroes puede intentar entrar y sacar a quienes sigan con vida antes de que colapse el lugar.\n\n");
            }
            AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Fortaleza, ObtenerTSFortalezaTotal(participanteEvento1), DificultadAireEnrarecido,
                "+6-10 Civiles y +30 Experiencia.", "+6-10 Civilians and +30 Experience.", "+6-10 Civis e +30 de Experiência.",
                "Enfermo por 3 días.", "Sick for 3 days.", "Doente por 3 dias.",
            "+6-10 平民，+30 经验。",
            "患病，持续3天。");

            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides sellar la entrada y seguir, -12 Esperanza.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Entrar");
            textBotonB.text = TRADU.i.Traducir("Sellarla");
        }
        if (ID == 13) // Rumor de Desbande
        {
            imRetrato.sprite = Evento010;
            txtTitulo.text = TRADU.i.Traducir("Rumor de Desbande");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            txtDescripcion.text = TRADU.i.Traducir("Una versión exagerada de un peligro cercano se esparce de carro en carro y empieza a levantar un pánico innecesario. En pocos minutos, varios Civiles ya hablan de abandonar la marcha antes de quedar atrapados.\n\n");
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text += TRADU.i.Traducir("<b><color=#d1006f>") + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> puede intentar frenarlo con calma antes de que empeore.\n\n");
            }
            else
            {
                txtDescripcion.text += TRADU.i.Traducir("Uno de los Héroes puede intentar frenar el rumor con calma antes de que empeore.\n\n");
            }
            AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Mental, ObtenerTSMentalTotal(participanteEvento1), DificultadRumorDeDesbande,
                "+35 Experiencia y +4 Esperanza.", "+35 Experience and +4 Hope.", "+35 de Experiência e +4 de Esperança.",
                "Baja Moral por 72 h y -10 Esperanza.", "Low Morale for 72 h and -10 Hope.", "Moral Baixa por 72 h e -10 de Esperança.",
            "+35 经验，+4 希望。",
            "低落士气，持续72小时，-10 希望。");

            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides imponer silencio por la fuerza, -10 Esperanza.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Hablar");
            textBotonB.text = TRADU.i.Traducir("Imponer silencio");
        }
        if (ID == 14) // Vado Traicionero
        {
            imRetrato.sprite = Evento008;
            txtTitulo.text = TRADU.i.Traducir("Vado Traicionero");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            participanteEvento2 = CampaignManager.Instance.ObtenerPersonajeAleatorio(participanteEvento1 != null ? new List<Personaje> { participanteEvento1 } : null);
            retratoParticipante1.SetActive(participanteEvento1 != null);
            retratoParticipante2.SetActive(participanteEvento2 != null);
            txtDescripcion.text = TRADU.i.Traducir("La corriente parece mansa desde lejos, pero apenas los primeros carros tocan el vado queda claro que el fondo es resbaladizo y el agua tira con más fuerza de la esperada.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Alguien tendrá que adelantarse para ordenar el cruce de los bueyes y evitar que todo se desarme en medio del paso.\n\n");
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
                textBotonA.text = participanteEvento1 != null ? participanteEvento1.sNombre : TRADU.i.Traducir("Héroe 1");
                textBotonB.text = participanteEvento2.sNombre;
            }
            else
            {
                txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides no arriesgar el cruce, el rodeo sumará un retraso de 5 horas.</color>\n\n");
                textBotonA.text = TRADU.i.Traducir("Cruzar");
                textBotonB.text = TRADU.i.Traducir("Rodear");
            }
        }
        if (ID == 15) // Carro Encajado
        {
            imRetrato.sprite = Evento007;
            txtTitulo.text = TRADU.i.Traducir("Carro Encajado");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            participanteEvento2 = CampaignManager.Instance.ObtenerPersonajeAleatorio(participanteEvento1 != null ? new List<Personaje> { participanteEvento1 } : null);
            retratoParticipante1.SetActive(participanteEvento1 != null);
            retratoParticipante2.SetActive(participanteEvento2 != null);
            txtDescripcion.text = TRADU.i.Traducir("Uno de los carros queda mal encajado entre piedras y barro duro. Si no lo sacan pronto, la marcha se trabará alrededor suyo y el malhumor empezará a crecer.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Hace falta fuerza y aguante para moverlo sin terminar lastimado.\n\n");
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
                textBotonA.text = participanteEvento1 != null ? participanteEvento1.sNombre : TRADU.i.Traducir("Héroe 1");
                textBotonB.text = participanteEvento2.sNombre;
            }
            else
            {
                txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides descargar el carro y seguir, +1 Fatiga.</color>\n\n");
                textBotonA.text = TRADU.i.Traducir("Empujarlo");
                textBotonB.text = TRADU.i.Traducir("Descargarlo");
            }
        }
        if (ID == 82) //Bestias Aterradas
        {
            imRetrato.sprite = Evento008;
            txtTitulo.text = TRADU.i.Traducir("Bestias Aterradas");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(true);
            retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
            int tsReflejos = ObtenerTSReflejosTotal(participanteEvento1);

            txtDescripcion.text = TRADU.i.Traducir("Un grupo de bestias enloquecidas por el humo y el fuego irrumpe cerca del camino, cruzando entre los árboles calcinados con una violencia desesperada.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Los bueyes se inquietan al instante y varios Civiles retroceden alarmados. Si nadie actúa rápido, el caos podría extenderse a toda la Caravana.\n\n");
            AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, tsReflejos, DificultadBestiasAterradas,
                "+40 Experiencia.", "+40 Experience.", "+40 de Experiência.",
                "-2 Bueyes.", "-2 Oxen.", "-2 Bois.",
            "+40 经验。",
            "-2 役牛。");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides apartarte y ceder el paso, sumarás un retraso de 5 horas.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Contenerlos");
            textBotonB.text = TRADU.i.Traducir("Apartarse");
        }
        if (ID == 83) //Fuego en la Retaguardia
        {
            imRetrato.sprite = Evento001;
            txtTitulo.text = TRADU.i.Traducir("Fuego en la Retaguardia");

            txtDescripcion.text = TRADU.i.Traducir("Un foco de incendio vuelve a encenderse detrás de la Caravana y el viento empuja las llamas hacia ella.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Durante unos instantes cunde el pánico: varios Civiles gritan, los bueyes tironean de los carros y parte de la carga corre peligro de prenderse fuego.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides apagarlo, la Caravana consumirá recursos en contener las llamas. -15 Suministros, +3 Esperanza.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides abandonar carga, perderás 15-25 Materiales, pero evitarás que el fuego se acerque más.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Apagarlo");
            textBotonB.text = TRADU.i.Traducir("Abandonar carga");
        }
        if (ID == 84) // Tambores en la Niebla
        {
            imRetrato.sprite = Evento010;
            txtTitulo.text = TRADU.i.Traducir("Tambores en la Niebla");

            txtDescripcion.text = TRADU.i.Traducir("Entre la niebla y el viento se cuela un ritmo de tambores que nadie logra ubicar con claridad.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Los Civiles miran alrededor con inquietud. Puedes forzar a la Caravana a apurar el paso o frenar un momento hasta recuperar la calma.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides apurar el paso, el esfuerzo dejará a la Caravana más cansada. +1 Fatiga.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides esperar, sumarás un retraso de 5 horas.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Apurar el paso");
            textBotonB.text = TRADU.i.Traducir("Esperar");
        }
        if (ID == 85) // Hielo Quebradizo
        {
            imRetrato.sprite = Evento007;
            txtTitulo.text = TRADU.i.Traducir("Hielo Quebradizo");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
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
            AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, ObtenerTSReflejosTotal(participanteEvento1), DificultadHieloQuebradizo,
                "+40 Experiencia.", "+40 Experience.", "+40 de Experiência.",
                "obtiene Herida.", "suffers an Injury.", "sofre um Ferimento.",
            "+40 经验。",
            "受到负伤。");

            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides rodear el tramo, sumarás un retraso de 5 horas.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Cruzar");
            textBotonB.text = TRADU.i.Traducir("Rodear");
        }
        if (ID == 86) // Efigies del Paso
        {
            imRetrato.sprite = Evento001;
            txtTitulo.text = TRADU.i.Traducir("Efigies del Paso");

            txtDescripcion.text = TRADU.i.Traducir("A los costados del camino aparecen varias efigies Kale'Tav clavadas en la nieve, adornadas con huesos, plumas y telas endurecidas por el hielo.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Aunque nadie se acerque, su sola presencia alcanza para inquietar a la Caravana.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>-6 Esperanza</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 87) // Partida de Caza
        {
            imRetrato.sprite = Evento005;
            txtTitulo.text = TRADU.i.Traducir("Partida de Caza");

            txtDescripcion.text = TRADU.i.Traducir("Figuras encapuchadas se recortan un instante entre las rocas y luego desaparecen. No hace falta ver más para entender que una partida de caza Kale'Tav anda cerca.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Puedes preparar a los Héroes para un enfrentamiento o esconder a los Civiles y perder tiempo en el desorden.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides prepararte, comenzará una batalla.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides esconder a los Civiles, el miedo y el desorden dejarán secuelas. +1 Fatiga, -3 Esperanza.</color>\n\n");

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

            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>Obtiene Enfermo por 3 días.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 89) // Tótem de Guerra
        {
            imRetrato.sprite = Evento010;
            txtTitulo.text = TRADU.i.Traducir("Tótem de Guerra");

            txtDescripcion.text = TRADU.i.Traducir("La Caravana encuentra un tótem recién erigido, cubierto con sangre seca y cintas agitadas por el viento.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Los Civiles entienden enseguida que no están cruzando un desierto vacío, sino un territorio que alguien defiende con fanatismo.\n\n");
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

            txtDescripcion.text = TRADU.i.Traducir("Bajo el suelo helado y la piedra llegan golpes sordos y repetidos, como si algo enorme estuviera tanteando el camino desde abajo.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Los Civiles aprietan el paso sin que nadie se los ordene. Aunque no llegue a emerger nada, el simple sonido basta para desgastar a la Caravana.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>+1 Fatiga, -4 Esperanza</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 91) // Brecha en la Calzada
        {
            imRetrato.sprite = Evento007;
            txtTitulo.text = TRADU.i.Traducir("Brecha en la Calzada");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            txtDescripcion.text = TRADU.i.Traducir("Un tramo del camino se ha hundido y dejó un paso quebrado entre carros volcados, zanjas y piedras sueltas.\n\n");
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text += "<b><color=#d1006f>" + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> puede intentar guiar el cruce antes de que alguien caiga al desnivel.\n\n");
            }
            else
            {
                txtDescripcion.text += TRADU.i.Traducir("Uno de los Héroes puede intentar guiar el cruce antes de que alguien caiga al desnivel.\n\n");
            }
            AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, ObtenerTSReflejosTotal(participanteEvento1), DificultadBrechaEnLaCalzada,
                "+40 Experiencia.", "+40 Experience.", "+40 de Experiência.",
                "obtiene Herida.", "suffers an Injury.", "sofre um Ferimento.",
            "+40 经验。",
            "受到负伤。");

            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides rodear la brecha, la Caravana ganará +1 Fatiga.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Guiar el cruce");
            textBotonB.text = TRADU.i.Traducir("Rodear la brecha");
        }
        if (ID == 92) // Ecos en el Pozo
        {
            imRetrato.sprite = Evento005;
            txtTitulo.text = TRADU.i.Traducir("Ecos en el Pozo");

            txtDescripcion.text = TRADU.i.Traducir("Desde la boca de un viejo pozo subterráneo suben gritos cortados y el sonido de uñas raspando piedra.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Nadie alcanza a ver qué hay abajo, pero está claro que algo se mueve en las profundidades. Puedes investigar o forzar a la Caravana a seguir.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides investigar, comenzará una batalla.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides seguir, el miedo se extenderá entre los Civiles. -5 Esperanza.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Investigar");
            textBotonB.text = TRADU.i.Traducir("Seguir");
        }
        if (ID == 93) // Campanas sin Torre
        {
            imRetrato.sprite = Evento001;
            txtTitulo.text = TRADU.i.Traducir("Campanas sin Torre");

            txtDescripcion.text = TRADU.i.Traducir("En algún punto de Nedukazal suenan campanas de alarma, aunque nadie alcanza a ver de dónde vienen.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("El sonido viaja entre ruinas, corrales vacíos y casas abandonadas, y deja a la Caravana con la sensación de haber llegado demasiado tarde para ayudar a alguien.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>-6 Esperanza</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 94) // Acecho en los Tejados
        {
            imRetrato.sprite = Evento002;
            txtTitulo.text = TRADU.i.Traducir("Acecho en los Tejados");

            txtDescripcion.text = TRADU.i.Traducir("Sombras veloces se recortan por momentos sobre tejados, tapias y galpones derruidos, y desaparecen antes de que nadie pueda apuntarlas bien.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Puedes cerrar filas y avanzar con más cuidado o apurar el paso antes de que bajen sobre la Caravana.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides cerrar filas, el avance será más tenso. +1 Fatiga.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides apurar el paso, varios Civiles quedarán rezagados en el desorden. -3 Civiles, -4 Esperanza.</color>\n\n");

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

            txtDescripcion.text = TRADU.i.Traducir("Una ráfaga caliente levanta una espesa nube de cenizas y brasas apagadas alrededor de la Caravana.\n");
            txtDescripcion.text += TRADU.i.Traducir("Los Civiles se cubren el rostro como pueden, los bueyes se inquietan y por varios instantes avanzar se vuelve peligroso.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Puedes ordenar una breve parada hasta que el aire se despeje o forzar la marcha para no perder tiempo.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides esperar, sumarás un retraso de 5 horas.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides seguir, las cenizas incomodarán a los Civiles. -5 Esperanza, +1 Fatiga.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Esperar");
            textBotonB.text = TRADU.i.Traducir("Seguir");
        }

        // EVENTOS DE NODO BUENOS GENERICOS  201-280 Hechos: 10/80
        if (ID == 201) // Destello Esperanzador
        {
            imRetrato.sprite = Evento201;
            txtTitulo.text = TRADU.i.Traducir("Destello Esperanzador");

            txtDescripcion.text = TRADU.i.Traducir("Durante la noche, una luz clara brilla en el horizonte, hacia el puerto. Sea una señal o una casualidad, basta para devolver algo de fe a la Caravana.\n\n");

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

            txtDescripcion.text = TRADU.i.Traducir("Durante la noche, <b><color=#d1006f>") + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> y <b><color=#d1006f>") + participanteEvento2.sNombre + TRADU.i.Traducir("</color></b>, junto con algunos Civiles, comienzan a contar chistes y anécdotas, riendo y disfrutando del momento.\n");
            txtDescripcion.text += TRADU.i.Traducir("La atmósfera se vuelve más ligera y optimista, y por un instante el peso de la situación parece desvanecerse.\n\n\n\n");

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
            txtDescripcion.text += SeleccionarTextoLocal(
                "<color=#d8a205>Cargar todo: +65-90 Materiales, +1 Fatiga y retraso de 5 horas.</color>\n\n",
                "<color=#d8a205>Take everything: +65-90 Materials, +1 Fatigue, and a 5 hour delay.</color>\n\n",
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
            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio(null, 2);
            retratoParticipante1.SetActive(true);
            retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;

            int chances = LimitarProbabilidad(60 + (int)(participanteEvento1.fNivelActual * 5));
            txtDescripcion.text = TRADU.i.Traducir("La Caravana se detiene en un claro donde pasta una manada de bueyes. Los animales parecen sanos y bien alimentados, pero están asustados por la presencia de la Caravana.\n");
            txtDescripcion.text += "\n<b><color=#d1006f>" + participanteEvento1.sNombre + "</color></b>\n\n";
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
            txtDescripcion.text = SeleccionarTextoLocal(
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
            txtDescripcion.text += SeleccionarTextoLocal(
                "<color=#a0e812>Preguntar por un atajo: intentará generar un Atajo.</color>\n\n",
                "<color=#a0e812>Ask about a shortcut: attempts to create a Shortcut.</color>\n\n",
                "<color=#a0e812>Perguntar por um atalho: tentará gerar um Atalho.</color>\n\n",
                idiomaAnciano,
                "<color=#a0e812>询问捷径：将尝试生成一条捷径。</color>\n\n");
            txtDescripcion.text += SeleccionarTextoLocal(
                "<color=#a0e812>Preguntar por los alrededores: revela nodos cercanos.</color>\n\n",
                "<color=#a0e812>Ask about the surroundings: reveals nearby nodes.</color>\n\n",
                "<color=#a0e812>Perguntar pelos arredores: revela nós próximos.</color>\n\n",
                idiomaAnciano,
                "<color=#a0e812>询问周边情况：揭示附近节点。</color>\n\n");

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

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            txtDescripcion.text = TRADU.i.Traducir("En un poste vencido y en varias piedras cercanas aparecen marcas antiguas de correo, casi borradas por el tiempo. Todavía parece posible sacar algo útil de ese código si alguien sabe leerlo bien.\n\n");
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text += TRADU.i.Traducir("<b><color=#d1006f>") + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> puede intentar interpretarlas antes de que se pierda la luz.\n\n");
            }
            else
            {
                txtDescripcion.text += TRADU.i.Traducir("Uno de los Héroes puede intentar interpretarlas antes de que se pierda la luz.\n\n");
            }
            AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Mental, ObtenerTSMentalTotal(participanteEvento1), DificultadMarcasDelCorreo,
                "revela nodos cercanos y gana 30 Experiencia.", "reveals nearby nodes and gains 30 Experience.", "revela nós próximos e ganha 30 de Experiência.",
                "+1 Fatiga.", "+1 Fatigue.", "+1 de Fadiga.",
            "揭示附近节点，获得30经验。",
            "+1 疲劳。");

            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812>-Si decides seguir sin detenerte, +3 Esperanza.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Interpretarlas");
            textBotonB.text = TRADU.i.Traducir("Seguir");
        }
        if (ID == 212) // Pulso de Mando
        {
            imRetrato.sprite = Evento208;
            txtTitulo.text = TRADU.i.Traducir("Pulso de Mando");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            participanteEvento2 = CampaignManager.Instance.ObtenerPersonajeAleatorio(participanteEvento1 != null ? new List<Personaje> { participanteEvento1 } : null);
            retratoParticipante1.SetActive(participanteEvento1 != null);
            retratoParticipante2.SetActive(participanteEvento2 != null);
            txtDescripcion.text = TRADU.i.Traducir("Un embotellamiento de carros, Civiles y animales corta el ritmo de la marcha. Todavía no es grave, pero si nadie ordena la fila con autoridad la confusión puede extenderse bastante.\n\n");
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
                textBotonA.text = participanteEvento1 != null ? participanteEvento1.sNombre : TRADU.i.Traducir("Héroe 1");
                textBotonB.text = participanteEvento2.sNombre;
            }
            else
            {
                txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812>-Si decides dejar que la fila se acomode sola, +3 Esperanza.</color>\n\n");
                textBotonA.text = TRADU.i.Traducir("Ordenar");
                textBotonB.text = TRADU.i.Traducir("Esperar");
            }
        }
        if (ID == 213) // Hombros Firmes
        {
            imRetrato.sprite = Evento207;
            txtTitulo.text = TRADU.i.Traducir("Hombros Firmes");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            txtDescripcion.text = TRADU.i.Traducir("Un Civil agotado se desploma en el camino. Nadie parece notarlo, o nadie le da importancia: pasan a su lado como si nada.\n\n");
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text += TRADU.i.Traducir("<b><color=#d1006f>") + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> se ofrece a levantarlo y cargarlo. Pero puedes ordenarle que guarde sus fuerzas para los peligros del camino.\n\n");
            }
            else
            {
                txtDescripcion.text += TRADU.i.Traducir("Uno de los Héroes se ofrece a levantarlo y cargarlo. Pero puedes ordenarle que guarde sus fuerzas para los peligros del camino.\n\n");
            }
            AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Fortaleza, ObtenerTSFortalezaTotal(participanteEvento1), DificultadHombrosFirmes,
                "+50 Experiencia y +5 Esperanza.", "+50 Experience and +5 Hope.", "+50 de Experiência e +5 de Esperança.",
                "obtiene Fatigado.", "becomes Fatigued.", "fica Fatigado.",
            "+50 经验，+5 希望。",
            "陷入疲劳状态。");

            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides dejar al Civil, -5 Esperanza. -1 Civil.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Cargarlo");
            textBotonB.text = TRADU.i.Traducir("Dejarlo");
        }
        if (ID == 214) // Manos Certeras
        {
            imRetrato.sprite = Evento209;
            txtTitulo.text = TRADU.i.Traducir("Manos Certeras");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            txtDescripcion.text = TRADU.i.Traducir("Una ráfaga arrastra una cartera de viaje con mapas, notas y referencias útiles justo hasta un borde incómodo de alcanzar. Todavía puede recuperarse, pero hace falta velocidad y precisión.\n\n");
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text += TRADU.i.Traducir("<b><color=#d1006f>") + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> puede intentar atraparla antes de que se pierda del todo.\n\n");
            }
            else
            {
                txtDescripcion.text += TRADU.i.Traducir("Uno de los Héroes puede intentar atraparla antes de que se pierda del todo.\n\n");
            }
            AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, ObtenerTSReflejosTotal(participanteEvento1), DificultadManoCierta,
                "revela nodos cercanos; +35 Experiencia y +4 Esperanza.", "reveals nearby nodes; +35 Experience and +4 Hope.", "revela nós próximos; +35 de Experiência e +4 de Esperança.",
                "obtiene Herida.", "suffers an Injury.", "sofre um Ferimento.",
            "揭示附近节点；+35 经验，+4 希望。",
            "受到负伤。");

            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides dejarla ir, -10 Esperanza.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Recuperarla");
            textBotonB.text = TRADU.i.Traducir("Dejarla ir");
        }
        if (ID == 215) // Dos Miradas
        {
            imRetrato.sprite = Evento210;
            txtTitulo.text = TRADU.i.Traducir("Dos Miradas");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            participanteEvento2 = CampaignManager.Instance.ObtenerPersonajeAleatorio(participanteEvento1 != null ? new List<Personaje> { participanteEvento1 } : null);
            retratoParticipante1.SetActive(participanteEvento1 != null);
            retratoParticipante2.SetActive(participanteEvento2 != null);
            txtDescripcion.text = TRADU.i.Traducir("La ruta se abre en varias direcciones parecidas y las pocas señales útiles parecen haberse cruzado unas con otras. Dos miembros de la Caravana tienen opiniones encontradas. ¿A quién escucharás?\n\n");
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
                textBotonA.text = participanteEvento1 != null ? participanteEvento1.sNombre : TRADU.i.Traducir("Héroe 1");
                textBotonB.text = participanteEvento2.sNombre;
            }
            else
            {
                txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812>-Si decides mantener la ruta sin arriesgarte, +4 Esperanza.</color>\n\n");
                textBotonA.text = TRADU.i.Traducir("Decidir");
                textBotonB.text = TRADU.i.Traducir("Mantener la ruta");
            }
        }
        if (ID == 281) // Brote entre las Brasas
        {
            imRetrato.sprite = Evento201;
            txtTitulo.text = TRADU.i.Traducir("Brote entre las Brasas");

            txtDescripcion.text = TRADU.i.Traducir("Entre los troncos calcinados y la tierra ennegrecida, algunos Civiles descubren un pequeño brote verde abriéndose paso entre las brasas frías.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("La visión recorre rápidamente la Caravana. Por un instante, el Bosque Ardiente deja de parecer un lugar completamente perdido.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>+10 Esperanza</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 282) // Madera Medio Quemada
        {
            imRetrato.sprite = Evento204;
            txtTitulo.text = TRADU.i.Traducir("Madera Medio Quemada");

            txtDescripcion.text = TRADU.i.Traducir("Al borde del camino, la Caravana encuentra restos de árboles derribados y estructuras carbonizadas. No todo quedó reducido a ceniza: parte de la madera todavía podría aprovecharse.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Algunos Civiles sugieren detenerse para separar lo útil antes de seguir adelante. Tomará algo de tiempo, pero podría reforzar las reservas de Materiales.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides recolectar, obtendrás 15-30 Materiales, pero sumarás un retraso de 5 horas.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812>-Si decides dejarlo, evitarás el retraso. +3 Esperanza.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Recolectar");
            textBotonB.text = TRADU.i.Traducir("Dejarlo");
        }
        if (ID == 283) // Refugio de Piedra
        {
            imRetrato.sprite = Evento207;
            txtTitulo.text = TRADU.i.Traducir("Refugio de Piedra");

            txtDescripcion.text = TRADU.i.Traducir("Entre varias rocas altas, la Caravana encuentra un reparo natural que corta el viento por un rato.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("No dura mucho, pero alcanza para recomponerse antes de seguir.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>-1 Fatiga</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 284) // Sendero del Carnero
        {
            imRetrato.sprite = Evento209;
            txtTitulo.text = TRADU.i.Traducir("Sendero del Carnero");

            txtDescripcion.text = TRADU.i.Traducir("Unas huellas frescas de carnero de montaña se internan por una cornisa estrecha que parece evitar parte del ascenso.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Puedes seguir el rastro e intentar usar ese paso o mantener la ruta principal sin arriesgarte.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812>-Si decides seguir el rastro, intentarás encontrar un Atajo.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812>-Si decides mantener la ruta, la visión del sendero levantará el ánimo. +4 Esperanza.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Seguir el rastro");
            textBotonB.text = TRADU.i.Traducir("Mantener la ruta");
        }
        if (ID == 285) // Cielo Abierto
        {
            imRetrato.sprite = Evento209;
            txtTitulo.text = TRADU.i.Traducir("Cielo Abierto");

            txtDescripcion.text = TRADU.i.Traducir("Por un momento, la niebla se abre y desde una altura se alcanza a ver con claridad buena parte del Paso.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("La Caravana aprovecha para orientarse mejor antes de seguir.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>Se revelarán nodos cercanos.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 286) // Efigie Derribada
        {
            imRetrato.sprite = Evento201;
            txtTitulo.text = TRADU.i.Traducir("Efigie Derribada");

            txtDescripcion.text = TRADU.i.Traducir("Una efigie Kale'Tav yace derribada a un lado del camino, partida por la mitad y cubierta de nieve.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("La imagen corre rápido entre los Civiles: por una vez, algo del Paso parece menos invencible.\n\n");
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
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>Se revelarán nodos cercanos.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 290) // Barricada Todavía en Pie
        {
            imRetrato.sprite = Evento207;
            txtTitulo.text = TRADU.i.Traducir("Barricada Todavía en Pie");

            txtDescripcion.text = TRADU.i.Traducir("Una vieja barricada de muebles, carros y vigas todavía sigue en pie y ofrece un breve reparo contra ataques y miradas desde las ruinas.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("No es segura a largo plazo, pero alcanza para que la Caravana recupere el aliento antes de seguir.\n\n");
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
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>+6-12 Civiles, +4 Esperanza</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 292) // Señales de Tiza
        {
            imRetrato.sprite = Evento209;
            txtTitulo.text = TRADU.i.Traducir("Señales de Tiza");

            txtDescripcion.text = TRADU.i.Traducir("En cercos, muros y postes derruidos aparecen marcas de tiza hechas a toda prisa: flechas, cruces y advertencias.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Alguien estuvo guiando a otros supervivientes entre caminos, puestos y asentamientos en ruinas. Puedes seguir esas señales o reforzarlas para los que vengan detrás.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812>-Si decides seguirlas, se revelarán nodos cercanos.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812>-Si decides reforzar el camino, el gesto levantará el ánimo. +5 Esperanza.</color>\n\n");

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

            txtDescripcion.text += TRADU.i.Traducir("El ejemplo no cambia la guerra, pero sí la forma en que retoma la marcha.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>Gana 45 Experiencia y Alta Moral por 3 días.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 294) // Campamento entre Columnas
        {
            imRetrato.sprite = Evento207;
            txtTitulo.text = TRADU.i.Traducir("Campamento entre Columnas");

            txtDescripcion.text = TRADU.i.Traducir("Al atravesar un viejo puesto de paso derruido, la Caravana encuentra un tramo cubierto entre columnas caídas y muros aún firmes, bastante más seguro que el terreno abierto.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Por un momento, avanzar deja de sentirse como exponerse a cada sombra.\n\n");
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
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>+1 Fatiga, -3 Esperanza</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 102) // Guardia Somnolienta
        {
            imRetrato.sprite = Evento010;
            txtTitulo.text = TRADU.i.Traducir("Guardia Somnolienta");

            txtDescripcion.text = TRADU.i.Traducir("Una parte de la guardia nocturna se quedó dormida por momentos. No pasó nada grave, pero el campamento amaneció inquieto.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Puedes despertar a más gente para reforzar la vigilancia o dejar que el resto siga durmiendo y recuperar el tiempo al amanecer.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides doblar guardia, varios caravaneros descansarán peor. +1 Fatiga.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides dejarlos dormir, la salida será más lenta. Aliento Negro +5 h.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Doblar guardia");
            textBotonB.text = TRADU.i.Traducir("Dejarlos dormir");
        }
        if (ID == 103) // Raciones Mojadas
        {
            imRetrato.sprite = Evento007;
            txtTitulo.text = TRADU.i.Traducir("Raciones Mojadas");

            txtDescripcion.text = TRADU.i.Traducir("Durante la noche se filtró agua en uno de los carros de comida y parte de las raciones quedó inutilizable.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Puedes secar lo salvable junto al fuego antes de partir o desecharlo y seguir adelante.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides secarlas, partirán más tarde. Retraso de 5 horas.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides desecharlas, perderás 18 Suministros.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Secarlas");
            textBotonB.text = TRADU.i.Traducir("Desecharlas");
        }
        if (ID == 104) // Discusión en la Fogata
        {
            imRetrato.sprite = Evento009;
            txtTitulo.text = TRADU.i.Traducir("Discusión en la Fogata");

            txtDescripcion.text = TRADU.i.Traducir("Una discusión menor cerca de la fogata fue subiendo de tono y terminó dejando al campamento entero de mal humor.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Nadie salió herido, pero el descanso se sintió más pesado de lo normal.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>-5 Esperanza</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 105) // Herramientas Perdidas
        {
            imRetrato.sprite = Evento007;
            txtTitulo.text = TRADU.i.Traducir("Herramientas Perdidas");

            txtDescripcion.text = TRADU.i.Traducir("Al levantar el campamento, varios Civiles notan que faltan herramientas básicas de trabajo. Puede que hayan quedado tiradas en la oscuridad.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Puedes ordenar una búsqueda rápida o reemplazarlas con lo que quede en reserva.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides buscarlas, partirán más tarde. Retraso de 5 horas.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides reemplazarlas, perderás 12 Materiales.</color>\n\n");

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

            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>Obtiene Enfermo por 3 días.</b></color>");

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

            txtDescripcion.text += TRADU.i.Traducir("Al amanecer se lo ve agotado y le cuesta seguir el ritmo del resto.\n\n");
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

            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>Obtiene Herida.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 109) // Brasas Errantes
        {
            imRetrato.sprite = Evento001;
            txtTitulo.text = TRADU.i.Traducir("Brasas Errantes");

            txtDescripcion.text = TRADU.i.Traducir("El viento nocturno arrastra brasas encendidas desde los árboles caídos y obliga a mover parte del campamento una y otra vez.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Nadie duerme del todo tranquilo en el Bosque Ardiente.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>+1 Fatiga, -4 Esperanza</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 110) // Tronco Reavivado
        {
            imRetrato.sprite = Evento001;
            txtTitulo.text = TRADU.i.Traducir("Tronco Reavivado");

            txtDescripcion.text = TRADU.i.Traducir("Ya entrada la noche, un tronco que parecía apagado vuelve a encenderse cerca de los carros.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Logran contenerlo antes de que pase a mayores, pero se consumen recursos en el apuro.\n\n");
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
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>+1 Fatiga, -4 Esperanza</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 112) // Huellas alrededor del Campamento
        {
            imRetrato.sprite = Evento007;
            txtTitulo.text = TRADU.i.Traducir("Huellas alrededor del Campamento");

            txtDescripcion.text = TRADU.i.Traducir("Al amanecer encuentran huellas frescas marcando un círculo incompleto alrededor del campamento.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("No parece un ataque fallido. Más bien un mensaje. Puedes revisar bien el perímetro o mantener la calma y evitar que el rumor corra entre los Civiles.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides revisar, partirán más tarde. Retraso de 5 horas.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides mantener la calma, los rumores igual harán mella. -9 Esperanza.</color>\n\n");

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

            txtDescripcion.text = TRADU.i.Traducir("El hollín, la humedad y el viento apagaron varias luces del campamento una y otra vez hasta volver la oscuridad insoportable.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Nadie llega a descansar del todo bien cuando Nedukazal vuelve a tragarse la poca luz disponible.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>+1 Fatiga, -3 Esperanza</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 116) // Techo Inestable
        {
            imRetrato.sprite = Evento007;
            txtTitulo.text = TRADU.i.Traducir("Techo Inestable");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            txtDescripcion.text = TRADU.i.Traducir("La Caravana arma un descanso precario bajo el techo vencido de un galpón saqueado. Cada crujido hace mirar hacia arriba.\n\n");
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

            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides mover el campamento, la noche será más larga. +1 Fatiga.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Asegurarlo");
            textBotonB.text = TRADU.i.Traducir("Mover campamento");
        }
        if (ID == 117) // Ruidos en la Bodega
        {
            imRetrato.sprite = Evento005;
            txtTitulo.text = TRADU.i.Traducir("Ruidos en la Bodega");

            txtDescripcion.text = TRADU.i.Traducir("Durante el descanso, desde una bodega cerrada cercana llegan golpes irregulares, respiraciones ásperas y algo arrastrándose entre cajones y barriles rotos.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Puedes investigar antes de que eso venga hacia el campamento o atrancar la entrada y pasar la noche en tensión.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides investigar, comenzará una batalla.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides atrancar la bodega, +1 Fatiga.</color>\n\n");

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

            txtDescripcion.text += TRADU.i.Traducir("Después de leerla, el descanso ya no consigue apartarle esa imagen de la cabeza.\n\n");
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
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>-1 Fatiga</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 302) // Fogón Compartido
        {
            imRetrato.sprite = Evento202;
            txtTitulo.text = TRADU.i.Traducir("Fogón Compartido");

            txtDescripcion.text = TRADU.i.Traducir("Alrededor del fogón, algunos Civiles y Héroes comparten historias simples, comida caliente y un rato de charla.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("No soluciona nada, pero por unas horas la Caravana vuelve a sentirse un poco más unida.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>+6 Esperanza</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 303) // Manos Voluntariosas
        {
            imRetrato.sprite = Evento204;
            txtTitulo.text = TRADU.i.Traducir("Manos Voluntariosas");

            txtDescripcion.text = TRADU.i.Traducir("Antes de dormir, un grupo de Civiles se ofrece a ayudar con tareas atrasadas del campamento.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Puedes organizar una pequeña ronda de reparaciones o agradecer el gesto y dejarlos descansar.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812>-Si decides organizar, la Caravana ganará 15 Materiales.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812>-Si decides dejarlos descansar, +4 Esperanza.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Organizar");
            textBotonB.text = TRADU.i.Traducir("Descansar");
        }
        if (ID == 304) // Sueño Reparador
        {
            imRetrato.sprite = Evento210;
            txtTitulo.text = TRADU.i.Traducir("Sueño Reparador");

            txtDescripcion.text = TRADU.i.Traducir("El cansancio pesa, pero esta vez el campamento logra dormir sin interrupciones. Incluso quienes suelen despertarse con cualquier ruido descansan mejor.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Al amanecer, el ánimo acompaña.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>-1 Fatiga, +3 Esperanza</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 305) // Hallazgo entre los Carros
        {
            imRetrato.sprite = Evento203;
            txtTitulo.text = TRADU.i.Traducir("Hallazgo entre los Carros");

            txtDescripcion.text = TRADU.i.Traducir("Al ordenar los carros antes de partir, encuentran un pequeño lote de provisiones que había quedado mal inventariado.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("No es mucho, pero alcanza para decidir entre guardarlo para el camino o repartirlo enseguida.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812>-Si decides guardarlo, +20 Suministros.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812>-Si decides repartirlo, +5 Esperanza.</color>\n\n");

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

            txtDescripcion.text += TRADU.i.Traducir("La charla termina dándole una idea útil para lo que venga.\n\n");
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

            txtDescripcion.text += TRADU.i.Traducir("No cambia el camino, pero sí la forma en que piensa enfrentarlo al día siguiente.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>Obtiene Alta Moral por 4 días.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 309) // Calor de las Cenizas
        {
            imRetrato.sprite = Evento207;
            txtTitulo.text = TRADU.i.Traducir("Calor de las Cenizas");

            txtDescripcion.text = TRADU.i.Traducir("El suelo todavía guarda un calor tenue bajo la ceniza y por una vez el descanso no se siente hostil.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("El campamento logra dormir mejor de lo esperado.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>-1 Fatiga</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 310) // Hongos del Carbón
        {
            imRetrato.sprite = Evento203;
            txtTitulo.text = TRADU.i.Traducir("Hongos del Carbón");

            txtDescripcion.text = TRADU.i.Traducir("Entre raíces chamuscadas y troncos huecos, algunos Civiles encuentran hongos resistentes al calor todavía aprovechables.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("No es un gran banquete, pero alcanza para reforzar las reservas antes de partir.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>+18 Suministros</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 314) // Paredón contra el Viento
        {
            imRetrato.sprite = Evento207;
            txtTitulo.text = TRADU.i.Traducir("Paredón contra el Viento");

            txtDescripcion.text = TRADU.i.Traducir("La Caravana logra montar el campamento al abrigo de un paredón de roca que corta las peores ráfagas del Paso.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Por una noche, dormir no se siente como resistir una agresión constante.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>-1 Fatiga</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 315) // Paso en Silencio
        {
            imRetrato.sprite = Evento202;
            txtTitulo.text = TRADU.i.Traducir("Paso en Silencio");

            txtDescripcion.text = TRADU.i.Traducir("La noche cae y, contra toda costumbre del lugar, no se oyen tambores, cuervos ni cánticos a la distancia.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Ese silencio extraño no inspira confianza, pero sí regala unas horas de paz que la Caravana necesitaba.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>+5 Esperanza</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 316) // Rastro del Rebaño
        {
            imRetrato.sprite = Evento209;
            txtTitulo.text = TRADU.i.Traducir("Rastro del Rebaño");

            txtDescripcion.text = TRADU.i.Traducir("Antes de levantar el campamento, encuentran un rastro de animales que cruza una ladera más amable que la ruta habitual.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Puedes seguirlo para intentar encontrar un paso mejor o estudiarlo con calma para orientarte antes de partir.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812>-Si decides seguirlo, intentarás encontrar un Atajo.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812>-Si decides estudiarlo, se revelarán nodos cercanos.</color>\n\n");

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

            txtDescripcion.text += TRADU.i.Traducir("La imagen queda grabada con fuerza y le devuelve algo de ánimo para lo que viene.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>Gana 35 Experiencia y Alta Moral por 3 días.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 318) // Ventana Vigilante
        {
            imRetrato.sprite = Evento209;
            txtTitulo.text = TRADU.i.Traducir("Ventana Vigilante");

            txtDescripcion.text = TRADU.i.Traducir("Desde un alto todavía firme, parte de la guardia consigue observar caminos, corrales y techos que desde abajo resultaban imposibles de leer.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("A la mañana siguiente, la Caravana parte con una idea mucho más clara del terreno inmediato.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>Se revelarán nodos cercanos.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 319) // Fogón entre Escombros
        {
            imRetrato.sprite = Evento207;
            txtTitulo.text = TRADU.i.Traducir("Fogón entre Escombros");

            txtDescripcion.text = TRADU.i.Traducir("Entre muros caídos, carretas rotas y lonas viejas, la Caravana consigue armar un fogón protegido del viento y de las miradas del terreno abierto.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("No es cómodo, pero sí lo bastante estable como para dormir mejor de lo esperado.\n\n");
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

            txtDescripcion.text += TRADU.i.Traducir("Leerla durante el descanso le devuelve perspectiva sobre por qué todavía vale la pena seguir.\n\n");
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
            txtDescripcion.text += TRADU.i.Traducir("Cuenta que perdió a su grupo en el camino y pide un lugar en la Caravana. No promete milagros, pero sí pelear mientras le queden fuerzas.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812>-Si decides aceptar, un Héroe aleatorio se unirá a la Caravana.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#d6d6d6>-Si decides rechazar, seguirá su camino por su cuenta.</color>");

            textBotonA.text = TRADU.i.Traducir("Aceptar");
            textBotonB.text = TRADU.i.Traducir("Rechazar");
        }
        if (ID == 313) // Mensaje desde Serria
        {
            imRetrato.sprite = Evento201;
            txtTitulo.text = TRADU.i.Traducir("Mensaje desde Serria");

            txtDescripcion.text = TRADU.i.Traducir("En mitad del descanso, un ave desciende sobre uno de los carros con un mensaje atado a la pata.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("La nota viene de Serria: han enviado una misión de salvamento para asistir a la Caravana y marcan un punto de encuentro más adelante en el camino.\n\n");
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

            txtDescripcion.text = claro.Relato + claro.Efectos;
            botonA.SetActive(false);

            textBotonB.text = TRADU.i.Traducir("Continuar");


        }
        if (ID == 402) //
        {
            imRetrato.sprite = Evento201;
            txtTitulo.text = TRADU.i.Traducir("Asentamiento");

            txtDescripcion.text = TRADU.i.Traducir("Has llegado a un pequeño asentamiento. Los Civiles están desorganizados y necesitan liderazgo para sobrevivir al Aliento Negro.");
            txtDescripcion.text += TRADU.i.Traducir("\nSe unirán 15-25 Civiles a la Caravana y aportarán 50-60 Suministros, 6-8 Materiales, 2-4 Bueyes y 60-70 Oro.");
            txtDescripcion.text += TRADU.i.Traducir("\nUn Héroe aleatorio se sumará a tus fuerzas.\n\n\n\n\n");



            //El efecto de los eventos se aplica al apretar el boton de salir o de opcion
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>\nDescansar en este lugar tendrá beneficios adicionales: +20% curación recibida.</b></color>");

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
            recursos.Descanso = TRADU.i.Traducir("<color=#a0e812><b>\n\nDescansar en este lugar tendrá beneficios adicionales: +20% efectividad a tareas de Recolección.</b></color>");

            txtDescripcion.text = recursos.Relato + recursos.Botin + recursos.Descanso;
            botonA.SetActive(false);

            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 404) //Mision de Rescate solicitada en menu descanso
        {
            imRetrato.sprite = Evento201;
            txtTitulo.text = TRADU.i.Traducir("Misión de Salvamento");

            txtDescripcion.text = TRADU.i.Traducir("El ave mensajera regresa con un mensaje atado a las patas. Indica el punto exacto donde la Caravana deberá encontrarse con el equipo de salvamento y los recursos cedidos por la ciudad de Serria.\n");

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
            int randomHeroe = UnityEngine.Random.Range(1, 101); ;
            if (randomHeroe <= 50)
            { CampaignManager.Instance.CrearAcechador(); }
            else { CampaignManager.Instance.CrearExplorador(); }
            botonA.SetActive(false);

            textBotonB.text = TRADU.i.Traducir("Continuar");
        }

        if (ID == 16) // Siluetas entre los Árboles
        {
            imRetrato.sprite = Evento010;
            txtTitulo.text = TRADU.i.Traducir("Siluetas entre los Árboles");

            txtDescripcion.text = TRADU.i.Traducir("Al costado del camino, varias siluetas se mueven entre la maleza justo fuera del alcance de la vista. Nadie logra confirmar si hay una amenaza real o solo trucos de la mente.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("Los rumores corren rápido entre los carros y varios Civiles ya esperan un ataque inminente.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si ordenas cerrar filas y seguir, la Caravana obtendrá Acobardados para el próximo combate. -2 VAL a todos.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides frenar para revisar, sumarás un retraso de 5 horas.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Cerrar filas");
            textBotonB.text = TRADU.i.Traducir("Revisar");
        }
        if (ID == 17) // Barro que Retiene
        {
            imRetrato.sprite = Evento007;
            txtTitulo.text = TRADU.i.Traducir("Barro Espeso");

            txtDescripcion.text = TRADU.i.Traducir("Un tramo de barro pegajoso se agarra a ruedas, botas y arreos. Cada metro parece costar el doble, y la columna entera empieza a moverse con una pesadez desesperante.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si fuerzas la marcha igual, la Caravana obtendrá Aletargados, reduciendo su velocidad por el próximo viaje.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si ordenas reacomodar la marcha, la Caravana ganará +1 Fatiga.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Forzar");
            textBotonB.text = TRADU.i.Traducir("Reacomodar");
        }
        if (ID == 18) // Promesa Incumplida
        {
            imRetrato.sprite = Evento001;
            txtTitulo.text = TRADU.i.Traducir("Promesa Incumplida");

            txtDescripcion.text = TRADU.i.Traducir("Encuentran un punto de espera abandonado: una manta, un fogón apagado y una señal vieja que promete ayuda que nunca llegó. La escena pesa sobre la Caravana.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides seguir sin detenerte, la Caravana obtendrá Desmotivación. Ganará 20% menos Experiencia en el próximo combate.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si haces una breve parada para ordenar el paso, sumarás un retraso de 5 horas.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Seguir");
            textBotonB.text = TRADU.i.Traducir("Detenerse");
        }
        if (ID == 19) // Rutina Floja
        {
            imRetrato.sprite = Evento009;
            txtTitulo.text = TRADU.i.Traducir("Rutina Floja");

            txtDescripcion.text = TRADU.i.Traducir("Tras varias horas sin sobresaltos, parte de la Caravana empieza a moverse por pura costumbre. Se aflojan formaciones, cambian relevos tarde y más de uno deja de mirar el terreno con atención.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si no dices nada, la Caravana obtendrá Descuidados por 1 viaje. -10% Exploración y +10% emboscadas.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si reorganizas puestos y ritmo, la Caravana ganará +1 Fatiga.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Dejarla");
            textBotonB.text = TRADU.i.Traducir("Ordenar");
        }
        if (ID == 119) // Pesadillas Compartidas
        {
            imRetrato.sprite = Evento010;
            txtTitulo.text = TRADU.i.Traducir("Pesadillas Compartidas");

            txtDescripcion.text = TRADU.i.Traducir("Durante la noche, gritos ahogados despiertan a medio campamento. Al amanecer nadie logra explicar lo que soñó, pero el miedo sigue flotando entre las tiendas.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>La Caravana queda Acobardada para el próximo combate.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 120) // Descanso Incompleto
        {
            imRetrato.sprite = Evento007;
            txtTitulo.text = TRADU.i.Traducir("Descanso Incompleto");

            txtDescripcion.text = TRADU.i.Traducir("El suelo es incómodo, el viento no afloja y los carros crujen toda la noche. Nadie descansa de verdad; la Caravana se levanta como si apenas hubiera dormido.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>La Caravana queda Aletargada.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 121) // Quejas en Voz Baja
        {
            imRetrato.sprite = Evento001;
            txtTitulo.text = TRADU.i.Traducir("Quejas en Voz Baja");

            txtDescripcion.text = TRADU.i.Traducir("Lo que empieza como un murmullo recorre todo el campamento: cansancio, dudas y recuerdos de días mejores. No hay desbande, solo una erosión lenta del ánimo.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si dejas que se descarguen, la Caravana quedará Desmotivada para el próximo combate.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si cortas la charla y apagas el fuego, la Caravana perderá 9 Esperanza.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Escucharlas");
            textBotonB.text = TRADU.i.Traducir("Cortarlas");
        }
        if (ID == 122) // Fogatas Demasiado Lejos
        {
            imRetrato.sprite = Evento007;
            txtTitulo.text = TRADU.i.Traducir("Fogatas Demasiado Lejos");

            txtDescripcion.text = TRADU.i.Traducir("El campamento queda demasiado disperso. Las fogatas no se cubren entre sí, los llamados tardan en llegar y nadie sabe quién sigue atento.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef><b>La Caravana queda Descuidada por 1 viaje.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 216) // Arenga en la Lluvia
        {
            imRetrato.sprite = Evento010;
            txtTitulo.text = TRADU.i.Traducir("Arenga en la Lluvia");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            txtDescripcion.text = TRADU.i.Traducir("La marcha se sostiene bajo una lluvia pesada y muda. Los Civiles avanzan con la cabeza gacha, hasta que alguien propone decir unas palabras antes de que el desaliento se vuelva costumbre.\n\n");
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text += TRADU.i.Traducir("<b><color=#d1006f>") + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> puede intentar levantar a la Caravana.\n\n");
            }
            AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Mental, ObtenerTSMentalTotal(participanteEvento1), DificultadArengaEnLaLluvia,
                "Inspiración para el próximo combate y +30 Experiencia.", "Inspiration for the next battle and +30 Experience.", "Inspiração para o próximo combate e +30 de Experiência.",
                "+2 Esperanza.", "+2 Hope.", "+2 de Esperança.",
                "为下一场战斗获得鼓舞，+30 经验。",
                "+2 希望。",
                ColorBeneficio, ColorBeneficio);
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812>-Si decides no detener la marcha, +3 Esperanza.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Hablar");
            textBotonB.text = TRADU.i.Traducir("Seguir");
        }
        if (ID == 217) // Camino a Favor
        {
            imRetrato.sprite = Evento201;
            txtTitulo.text = TRADU.i.Traducir("Camino a Favor");

            txtDescripcion.text = TRADU.i.Traducir("La Caravana encuentra un tramo de camino firme, bien orientado y sorprendentemente limpio. No durará mucho, pero alcanza para ordenar la columna y pensar en un próximo avance veloz.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812>-Si aprovechas el ritmo que da el terreno, la Caravana obtendrá Presteza: +20% velocidad de caravana en el próximo viaje.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812>-Si prefieres revisar bien los bordes del camino, +3 Esperanza.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Aprovecharlo");
            textBotonB.text = TRADU.i.Traducir("Revisar");
        }
        if (ID == 218) // Juramento de la Escolta
        {
            imRetrato.sprite = Evento201;
            txtTitulo.text = TRADU.i.Traducir("Juramento de la Escolta");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            participanteEvento2 = CampaignManager.Instance.ObtenerPersonajeAleatorio(participanteEvento1 != null ? new List<Personaje> { participanteEvento1 } : null);
            retratoParticipante1.SetActive(participanteEvento1 != null);
            retratoParticipante2.SetActive(participanteEvento2 != null);
            txtDescripcion.text = TRADU.i.Traducir("Antes de retomar la marcha, dos Héroes se ofrecen a formalizar delante de la Caravana un juramento sencillo: no ceder terreno mientras quede alguien a quien proteger.\n\n");
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
            }
            if (participanteEvento2 != null)
            {
                retratoParticipante2.GetComponent<Image>().sprite = participanteEvento2.spRetrato;
            }
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812>-Si aceptas el juramento, la Caravana obtendrá Compromiso. Ganará 20% más Experiencia en el próximo combate.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812>-Si les pides reservar fuerzas y seguir, +4 Esperanza.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Aceptar");
            textBotonB.text = TRADU.i.Traducir("Reservarse");
        }
        if (ID == 219) // Rastro Sospechoso
        {
            imRetrato.sprite = Evento008;
            txtTitulo.text = TRADU.i.Traducir("Rastro Sospechoso");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            txtDescripcion.text = TRADU.i.Traducir("Unas marcas recientes junto al camino sugieren que alguien o algo sigue a la columna. La noticia corre rápido entre los carros traseros.\n\n");
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text += TRADU.i.Traducir("<b><color=#d1006f>") + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> puede leer el rastro y ordenar a tiempo la vigilancia.\n\n");
            }
            AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, ObtenerTSReflejosTotal(participanteEvento1), DificultadRastroSospechoso,
                "Vigilante por 1 viaje y +30 Experiencia.", "Vigilant for 1 journey and +30 Experience.", "Vigilante por 1 viagem e +30 de Experiência.",
                "Descuidados por 3 viajes.", "Careless for 3 journeys.", "Descuidada por 3 viagens.",
            "获得警戒状态，持续1次旅程，+30 经验。",
            "陷入疏于防备，持续3次旅程。");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812>-Si decides no detenerte, +2 Esperanza.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Leer el rastro");
            textBotonB.text = TRADU.i.Traducir("Seguir");
        }
        if (ID == 322) // Círculo de Historias
        {
            imRetrato.sprite = Evento201;
            txtTitulo.text = TRADU.i.Traducir("Círculo de Historias");

            txtDescripcion.text = TRADU.i.Traducir("Alguien empieza a contar una historia vieja junto al fuego. Otra voz corrige un detalle, otra suma un recuerdo, y pronto media Caravana está escuchando con una sonrisa cansada.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>La Caravana obtiene Inspiración para el próximo combate. +2 VAL a todos.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 323) // Campamento Ligero
        {
            imRetrato.sprite = Evento007;
            txtTitulo.text = TRADU.i.Traducir("Campamento Ligero");

            txtDescripcion.text = TRADU.i.Traducir("Sin que nadie lo ordene demasiado, el campamento se arma con lo justo y queda listo para levantarse en minutos. Hay una sensación compartida de que hoy convendrá moverse rápido.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>La Caravana obtiene Presteza: +20% velocidad de caravana en el próximo viaje.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 324) // Repaso de Maniobras
        {
            imRetrato.sprite = Evento201;
            txtTitulo.text = TRADU.i.Traducir("Repaso de Maniobras");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            txtDescripcion.text = TRADU.i.Traducir("Antes de dormir, un Héroe propone repasar señales, posiciones y respuestas rápidas. Podría dejar a todos mejor preparados para el próximo choque.\n\n");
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
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812>-Si prefieres descansar de inmediato, +2 Esperanza.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Repasar");
            textBotonB.text = TRADU.i.Traducir("Descansar");
        }
        if (ID == 325) // Guardias Relevados
        {
            imRetrato.sprite = Evento007;
            txtTitulo.text = TRADU.i.Traducir("Guardias Relevados");

            txtDescripcion.text = TRADU.i.Traducir("Los turnos de guardia salen mejor de lo esperado. Nadie queda de más, nadie llega tarde y el campamento entero se siente más atento sin perder descanso.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812><b>La Caravana obtiene Vigilante por 1 viaje. +10% Exploración y -10% emboscadas.</b></color>");

            botonA.SetActive(false);
            textBotonB.text = TRADU.i.Traducir("Continuar");
        }
        if (ID == 96) // Humo Inquieto
        {
            imRetrato.sprite = Evento001;
            txtTitulo.text = TRADU.i.Traducir("Humo Inquieto");

            txtDescripcion.text = TRADU.i.Traducir("En el Bosque Ardiente, el humo cambia de dirección de golpe y se mete bajo telas, capuchas y lonas. La Caravana avanza entre toses y ojos llorosos, cada vez más lenta.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides avanzar igual, la Caravana obtendrá Aletargados.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si haces una parada corta hasta que abra el aire, sumarás un retraso de 5 horas.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Avanzar");
            textBotonB.text = TRADU.i.Traducir("Esperar");
        }
        if (ID == 97) // Cuervos del Paso
        {
            imRetrato.sprite = Evento010;
            txtTitulo.text = TRADU.i.Traducir("Cuervos del Paso");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            txtDescripcion.text = TRADU.i.Traducir("Un círculo de cuervos se posa junto al camino y no se mueve cuando la Caravana se acerca. Su quietud pesa más que cualquier graznido, y el presagio corre rápido entre los Civiles.\n\n");
            if (participanteEvento1 != null)
            {
                retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
                txtDescripcion.text += TRADU.i.Traducir("<b><color=#d1006f>") + participanteEvento1.sNombre + TRADU.i.Traducir("</color></b> puede romper el malestar antes de que prenda.\n\n");
            }
            AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Mental, ObtenerTSMentalTotal(participanteEvento1), DificultadCuervosDelPaso,
                "+2 Esperanza.", "+2 Hope.", "+2 de Esperança.",
                "Acobardados para el próximo combate.", "Doubtful for the next battle.", "Acobardada para o próximo combate.",
            "+2 希望。",
            "下一场战斗陷入怯战状态。");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si decides seguir sin mirarlos, la Caravana obtendrá Acobardados.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Romper el clima");
            textBotonB.text = TRADU.i.Traducir("Seguir");
        }
        if (ID == 98) // Eco Bajo los Pies
        {
            imRetrato.sprite = Evento001;
            txtTitulo.text = TRADU.i.Traducir("Eco Bajo los Pies");

            txtDescripcion.text = TRADU.i.Traducir("En Nedukazal, un golpeteo hueco sube desde abajo de la tierra y vuelve a cortarse antes de que alguien lo ubique. La reacción inmediata es apurar el paso, pero no todos conservan la disciplina al hacerlo.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si ordenas avanzar sin mirar atrás, la Caravana obtendrá Descuidados por 1 viaje.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#ba3fef>-Si impones una marcha más cerrada y cauta, la Caravana ganará +1 Fatiga.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Apurar");
            textBotonB.text = TRADU.i.Traducir("Cerrar filas");
        }
        if (ID == 295) // Veta de Resina
        {
            imRetrato.sprite = Evento201;
            txtTitulo.text = TRADU.i.Traducir("Veta de Resina");

            txtDescripcion.text = TRADU.i.Traducir("Una veta de resina endurecida marca un paso firme entre raíces y tierra negra. La ruta apenas se sostiene, pero si la toman bien podría regalarle a la Caravana una salida rápida del sector.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812>-Si la aprovechas, la Caravana obtendrá Presteza.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812>-Si prefieres cruzar con máxima cautela, +3 Esperanza.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Aprovechar");
            textBotonB.text = TRADU.i.Traducir("Cautela");
        }
        if (ID == 296) // Vigía del Hielo
        {
            imRetrato.sprite = Evento008;
            txtTitulo.text = TRADU.i.Traducir("Vigía del Hielo");

            participanteEvento1 = CampaignManager.Instance.ObtenerPersonajeAleatorio();
            retratoParticipante1.SetActive(participanteEvento1 != null);
            txtDescripcion.text = TRADU.i.Traducir("Un filo de roca y hielo ofrece un mirador excepcional sobre el Paso. Desde ahí, un ojo atento podría leer el terreno antes de que llegue el peligro.\n\n");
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
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812>-Si decides no exponer a nadie, +2 Esperanza.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Subir");
            textBotonB.text = TRADU.i.Traducir("No subir");
        }
        if (ID == 297) // Señal de los Resistentes
        {
            imRetrato.sprite = Evento201;
            txtTitulo.text = TRADU.i.Traducir("Señal de los Resistentes");

            txtDescripcion.text = TRADU.i.Traducir("En una pared semiderruida aparecen marcas recientes: no son de Zarkil ni de viejas rutas, sino señales de gente que todavía resiste y se niega a entregar el reino.\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812>-Si sigues la señal y la tomas como ejemplo, la Caravana obtendrá Compromiso.</color>\n\n");
            txtDescripcion.text += TRADU.i.Traducir("<color=#a0e812>-Si dejas una respuesta para quienes pasen después, la Caravana obtendrá Inspiración.</color>\n\n");

            textBotonA.text = TRADU.i.Traducir("Seguirla");
            textBotonB.text = TRADU.i.Traducir("Responder");
        }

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
            panelNodoRecursos = PanelNodoRecursos.Crear(this, txtDescripcion.font, spriteAssetRecursos);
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
            ? (new Vector2Int(25, 40), new Vector2Int(60, 85))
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

        panelEventos.Mostrar(txtTitulo.text, AdaptarTintaAlPapiro(relato),
            accionA, AdaptarTintaAlPapiro(detalleA), accionB, AdaptarTintaAlPapiro(detalleB),
            retratoParticipante1.activeSelf ? participanteEvento1?.spRetrato : null, participanteEvento1?.sNombre,
            retratoParticipante2.activeSelf ? participanteEvento2?.spRetrato : null, participanteEvento2?.sNombre);
    }

    private static bool TieneConsecuenciasEnOrdenDeOpciones(int id)
    {
        return id is 3 or 4 or 6 or 7 or 8 or 10 or 11 or 12 or 13 or 14 or 15 or 16 or 17 or 18 or 19
            or 81 or 82 or 83 or 84 or 85 or 87 or 91 or 92 or 94 or 96 or 97 or 98
            or 102 or 103 or 105 or 112 or 116 or 117 or 121
            or 211 or 212 or 213 or 214 or 215 or 216 or 217 or 218 or 219
            or 282 or 284 or 292 or 295 or 296 or 297 or 303 or 305 or 312 or 316 or 324;
    }

    private static string AdaptarTintaAlPapiro(string texto)
    {
        return texto?
            .Replace(ColorBeneficio, "#273513")
            .Replace(ColorPerjuicio, "#4A2635")
            .Replace(ColorRiesgo, "#422713")
            .Replace(ColorNeutral, "#2E261E")
            .Replace("#d1006f", "#4A2821");
    }

    private void Awake()
    {
        AplicarSpriteAssetRecursos();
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

        CampaignManager.Instance.EscribirLog(textoLog, true);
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

        CampaignManager.Instance.EscribirLog(
            "—" + accion + ". " + nombreTirada + ": " + tirada + "/100 vs " + umbral + " % "
            + descripcionUmbral + ". " + resultado,
            true);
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
            CampaignManager.Instance.EscribirLog(TRADU.i.Traducir(textoLog));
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
            CampaignManager.Instance.EscribirLog(TRADU.i.Traducir(textoLog) + " +" + EstadosCaravana.ObtenerNombreVisible(estado) + ".");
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

    public void ElegirOpcionA()
    {
        // Eventos de nodo malos
        if (eventoActual == 3)
        {
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(5f);
            CampaignManager.Instance.CambiarBueyesActuales(-1);
            gameObject.SetActive(false);
        }
        if (eventoActual == 4)
        {
            CampaignManager.Instance.CambiarOroActual((int)(CampaignManager.Instance.GetCivilesActual() * -1));
            gameObject.SetActive(false);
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
            gameObject.SetActive(false);
        }
        if (eventoActual == 6)
        {
            int random = UnityEngine.Random.Range(1, 101);
            int seguridad = LimitarProbabilidad(40 + (int)CampaignManager.Instance.GetMiliciasActual());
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

            gameObject.SetActive(false);
        }
        if (eventoActual == 7)
        {
            CampaignManager.Instance.CambiarSuministrosActuales(-60);
            gameObject.SetActive(false);
        }
        if (eventoActual == 8)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(-15);
            gameObject.SetActive(false);
        }
        if (eventoActual == 9)
        {
            participanteEvento2.AplicarMoralBajaHoras(120f); //Baja Moral
            gameObject.SetActive(false);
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
            gameObject.SetActive(false);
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

            gameObject.SetActive(false);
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

            gameObject.SetActive(false);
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
                participanteEvento1.AplicarMoralBajaHoras(72f);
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

            gameObject.SetActive(false);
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

            gameObject.SetActive(false);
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

            gameObject.SetActive(false);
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
            gameObject.SetActive(false);
        }
        if (eventoActual == 83)
        {
            CampaignManager.Instance.CambiarSuministrosActuales(-15);
            CampaignManager.Instance.CambiarEsperanzaActual(3);
            gameObject.SetActive(false);
        }
        if (eventoActual == 84)
        {
            CampaignManager.Instance.CambiarFatigaActual(1);
            gameObject.SetActive(false);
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

            gameObject.SetActive(false);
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

            gameObject.SetActive(false);
        }
        if (eventoActual == 87)
        {
            gameObject.SetActive(false);
            CampaignManager.Instance.scMenuBatallas.EventoBatallaNormal(0, 0);
        }
        if (eventoActual == 92)
        {
            gameObject.SetActive(false);
            CampaignManager.Instance.scMenuBatallas.EventoBatallaNormal(0, 0);
        }
        if (eventoActual == 81)
        {
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(5f);
            gameObject.SetActive(false);
        }
        if (eventoActual == 94)
        {
            CampaignManager.Instance.CambiarFatigaActual(1);
            gameObject.SetActive(false);
        }
        if (eventoActual == 282)
        {
            CampaignManager.Instance.CambiarMaterialesActuales(UnityEngine.Random.Range(15, 31));
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(5f);
            gameObject.SetActive(false);
        }
        if (eventoActual == 284)
        {
            CampaignManager.Instance.scMapaManager.nodoActual.EncontrarAtajo(2, 3);
            gameObject.SetActive(false);
        }

        // Eventos de nodo buenos
        if (eventoActual == 203)
        {
            CampaignManager.Instance.CambiarSuministrosActuales(UnityEngine.Random.Range(21, 36));
            CampaignManager.Instance.CambiarMaterialesActuales(UnityEngine.Random.Range(5, 12));
            CampaignManager.Instance.CambiarOroActual(UnityEngine.Random.Range(15, 36));
            CampaignManager.Instance.CambiarEsperanzaActual(-5);

            gameObject.SetActive(false);
        }
        if (eventoActual == 204)
        {
            CampaignManager.Instance.CambiarMaterialesActuales(UnityEngine.Random.Range(65, 91));
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(5f);
            CampaignManager.Instance.CambiarFatigaActual(1);

            gameObject.SetActive(false);
        }
        if (eventoActual == 205)
        {
            int chances = LimitarProbabilidad(60 + (int)(participanteEvento1.fNivelActual * 5));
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
            gameObject.SetActive(false);
        }
        if (eventoActual == 206)
        {
            gameObject.SetActive(false);

            CampaignManager.Instance.CambiarCivilesActuales(UnityEngine.Random.Range(18, 27));
            CampaignManager.Instance.scMenuBatallas.EventoBatallaNormal(-206, 0); // Forzar encuentro de facción Bandidos
        }
        if (eventoActual == 208)
        {
            participanteEvento1.RecibirExperiencia(55);
            participanteEvento1.AplicarMoralAltaHoras(96f);

            gameObject.SetActive(false);

        }
        if (eventoActual == 209)
        {
            CampaignManager.Instance.scMapaManager.nodoActual.EncontrarAtajo(2, 3);

            gameObject.SetActive(false);

        }
        if (eventoActual == 210)
        {
            
            participanteEvento1.RecibirExperiencia(150);
            participanteEvento1.AplicarMoralAltaHoras(120f);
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
            gameObject.SetActive(false);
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
            gameObject.SetActive(false);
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
            gameObject.SetActive(false);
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
            gameObject.SetActive(false);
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
            gameObject.SetActive(false);
        }

        // Eventos de descanso malos
        if (eventoActual == 102)
        {
            CampaignManager.Instance.CambiarFatigaActual(1);
            gameObject.SetActive(false);
        }
        if (eventoActual == 103)
        {
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(5f);
            gameObject.SetActive(false);
        }
        if (eventoActual == 105)
        {
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(5f);
            gameObject.SetActive(false);
        }
        if (eventoActual == 112)
        {
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(5f);
            gameObject.SetActive(false);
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
            gameObject.SetActive(false);
        }
        if (eventoActual == 117)
        {
            gameObject.SetActive(false);
            CampaignManager.Instance.scMenuBatallas.EventoBatallaNormal(0, 0);
        }

        // Eventos de descanso buenos
        if (eventoActual == 303)
        {
            CampaignManager.Instance.CambiarMaterialesActuales(15);
            gameObject.SetActive(false);
        }
        if (eventoActual == 305)
        {
            CampaignManager.Instance.CambiarSuministrosActuales(20);
            gameObject.SetActive(false);
        }
        if (eventoActual == 316)
        {
            CampaignManager.Instance.scMapaManager.nodoActual.EncontrarAtajo(2, 3);
            gameObject.SetActive(false);
        }
        if (eventoActual == 16)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Acobardados, "-La Caravana cerró filas, pero el miedo quedó instalado. Acobardados para el próximo combate.");
            gameObject.SetActive(false);
        }
        if (eventoActual == 17)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Aletargados, "-La Caravana forzó el paso entre el barro y quedó Aletargada.");
            gameObject.SetActive(false);
        }
        if (eventoActual == 18)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Desmotivacion, "-La escena de la promesa incumplida dejó a la Caravana desmotivada.");
            gameObject.SetActive(false);
        }
        if (eventoActual == 19)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Descuidados, "-La rutina floja se impuso y la Caravana quedó Descuidados por 1 viaje.");
            gameObject.SetActive(false);
        }
        if (eventoActual == 121)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Desmotivacion, "-Las quejas en voz baja drenaron el ánimo. Desmotivación para el próximo combate.");
            gameObject.SetActive(false);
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
            gameObject.SetActive(false);
        }
        if (eventoActual == 217)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Presteza, "-La Caravana aprovechó el buen tramo de camino y obtuvo Presteza.");
            gameObject.SetActive(false);
        }
        if (eventoActual == 218)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Compromiso, "-El juramento de la escolta reforzó el Compromiso de la Caravana.");
            gameObject.SetActive(false);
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
            gameObject.SetActive(false);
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
            gameObject.SetActive(false);
        }
        if (eventoActual == 96)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Aletargados, "-El humo inquieto dejó a la Caravana Aletargada.");
            gameObject.SetActive(false);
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
            gameObject.SetActive(false);
        }
        if (eventoActual == 98)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Descuidados, "-El eco bajo los pies desordenó la marcha. Descuidados por 1 viaje.");
            gameObject.SetActive(false);
        }
        if (eventoActual == 295)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Presteza, "-La veta de resina permitió ordenar una salida rápida. Presteza.");
            gameObject.SetActive(false);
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
            gameObject.SetActive(false);
        }
        if (eventoActual == 297)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Compromiso, "-La señal de los resistentes reforzó el Compromiso de la Caravana.");
            gameObject.SetActive(false);
        }
        if (eventoActual == 292)
        {
            CampaignManager.Instance.scMapaManager.nodoActual.TiradaExploracion(100, true);
            gameObject.SetActive(false);
        }
        if (eventoActual == 312)
        {
            CampaignManager.Instance.AgregarHeroe(0);
            gameObject.SetActive(false);
        }

    }
    public void ElegirOpcionB()
    {
        if (CampaignManager.Instance.scTutorialManager.tutorialActivo && (CampaignManager.Instance.scTutorialManager.pasoActual == 12 || CampaignManager.Instance.scTutorialManager.pasoActual == 22))
        {
            CampaignManager.Instance.scTutorialManager.SiguientePaso();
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
            gameObject.SetActive(false);
        }
        if (eventoActual == 4)
        {
            gameObject.SetActive(false);

            CampaignManager.Instance.scMenuBatallas.EventoBatallaNormal(502, 0);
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
            gameObject.SetActive(false);
        }
        if (eventoActual == 6)
        {
            int oroRobado = CampaignManager.Instance.GetOroActuales() / 4; //25% del oro actual
            if (oroRobado > CampaignManager.Instance.GetOroActuales()) { oroRobado = CampaignManager.Instance.GetOroActuales(); }
            CampaignManager.Instance.CambiarOroActual(-oroRobado);
            int idioma = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
            CampaignManager.Instance.EscribirLog(SeleccionarTextoLocal(
                "—La Caravana renunció al interrogatorio. El ladrón escapó con " + oroRobado + " Oro.",
                "—The Caravan declined the interrogation. The thief escaped with " + oroRobado + " Gold.",
                "—A Caravana desistiu do interrogatório. O ladrão fugiu com " + oroRobado + " de Ouro.",
                idioma,
                "—车队放弃了审问。窃贼带着 " + oroRobado + " 金币逃走了。"), true);

            gameObject.SetActive(false);
        }
        if (eventoActual == 7)
        {
            CampaignManager.Instance.CambiarMaterialesActuales(-20);
            gameObject.SetActive(false);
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
            gameObject.SetActive(false);
        }
        if (eventoActual == 9)
        {
            participanteEvento1.AplicarMoralBajaHoras(120f); //Baja Moral
            gameObject.SetActive(false);
        }
        if (eventoActual == 10)
        {

            CampaignManager.Instance.CambiarEsperanzaActual(-10);
            CampaignManager.Instance.CambiarOroActual(-65);
            CampaignManager.Instance.CambiarCivilesActuales(-8);

            gameObject.SetActive(false);
        }
        if (eventoActual == 11)
        {
            CampaignManager.Instance.CambiarFatigaActual(1);
            gameObject.SetActive(false);
        }
        if (eventoActual == 12)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(-12);
            gameObject.SetActive(false);
        }
        if (eventoActual == 13)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(-10);
            gameObject.SetActive(false);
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
            gameObject.SetActive(false);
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
            gameObject.SetActive(false);
        }
        if (eventoActual == 82)
        {
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(5f);
            gameObject.SetActive(false);
        }
        if (eventoActual == 83)
        {
            CampaignManager.Instance.CambiarMaterialesActuales(-UnityEngine.Random.Range(15, 26));
            gameObject.SetActive(false);
        }
        if (eventoActual == 84)
        {
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(5f);
            gameObject.SetActive(false);
        }
        if (eventoActual == 85)
        {
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(5f);
            gameObject.SetActive(false);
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
            gameObject.SetActive(false);
        }
        if (eventoActual == 92)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(-5);
            gameObject.SetActive(false);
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
            gameObject.SetActive(false);
        }
        if (eventoActual == 95)
        {
            if (participanteEvento1 != null)
            {
                participanteEvento1.AplicarMoralBajaHoras(72f);
            }
            gameObject.SetActive(false);
        }
        if (eventoActual == 87)
        {
            CampaignManager.Instance.CambiarFatigaActual(1);
            CampaignManager.Instance.CambiarEsperanzaActual(-3);
            gameObject.SetActive(false);
        }
        if (eventoActual == 81)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(-5);
            CampaignManager.Instance.CambiarFatigaActual(1);
            gameObject.SetActive(false);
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
            participanteEvento1.AplicarMoralAltaHoras(72f); //Buena Moral
            participanteEvento2.AplicarMoralAltaHoras(72f); //Buena Moral
            gameObject.SetActive(false);
        }
        if (eventoActual == 203)
        {


            CampaignManager.Instance.CambiarEsperanzaActual(15);

            gameObject.SetActive(false);
        }
        if (eventoActual == 204)
        {
            CampaignManager.Instance.CambiarMaterialesActuales(UnityEngine.Random.Range(15, 27));
            gameObject.SetActive(false);
        }
        if (eventoActual == 205)
        {
            CampaignManager.Instance.CambiarBueyesActuales(UnityEngine.Random.Range(2, 4));
            gameObject.SetActive(false);
        }
        if (eventoActual == 206)
        {
            gameObject.SetActive(false);

            CampaignManager.Instance.CambiarCivilesActuales(UnityEngine.Random.Range(5, 11));
            CampaignManager.Instance.CambiarEsperanzaActual(-5);

        }
        if (eventoActual == 207)
        {
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(-10f);
            gameObject.SetActive(false);
        }
        if (eventoActual == 208)
        {
            CampaignManager.Instance.CambiarOroActual(UnityEngine.Random.Range(120, 161));
            gameObject.SetActive(false);

        }
        if (eventoActual == 209)
        {
            CampaignManager.Instance.scMapaManager.nodoActual.TiradaExploracion(100, true);

            gameObject.SetActive(false);

        }
        if (eventoActual == 210)
        {
            participanteEvento1.RecibirExperiencia(150);
            participanteEvento1.AplicarMoralAltaHoras(120f);
            gameObject.SetActive(false);
        }
        if (eventoActual == 211)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(3);
            gameObject.SetActive(false);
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
            gameObject.SetActive(false);
        }
        if (eventoActual == 213)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(-5);
            CampaignManager.Instance.CambiarCivilesActuales(-1);
            gameObject.SetActive(false);
        }
        if (eventoActual == 214)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(-10);
            gameObject.SetActive(false);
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
            gameObject.SetActive(false);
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
            gameObject.SetActive(false);
        }
        if (eventoActual == 284)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(4);
            gameObject.SetActive(false);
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
                participanteEvento1.AplicarMoralAltaHoras(72f);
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
            gameObject.SetActive(false);
        }
        if (eventoActual == 293)
        {
            if (participanteEvento1 != null)
            {
                participanteEvento1.RecibirExperiencia(45);
                participanteEvento1.AplicarMoralAltaHoras(72f);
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
            gameObject.SetActive(false);
        }
        if (eventoActual == 103)
        {
            CampaignManager.Instance.CambiarSuministrosActuales(-18);
            gameObject.SetActive(false);
        }
        if (eventoActual == 104)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(-5);
            gameObject.SetActive(false);
        }
        if (eventoActual == 105)
        {
            CampaignManager.Instance.CambiarMaterialesActuales(-12);
            gameObject.SetActive(false);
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
            gameObject.SetActive(false);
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
            gameObject.SetActive(false);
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
                participanteEvento1.AplicarMoralAltaHoras(96f);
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
            gameObject.SetActive(false);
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
                participanteEvento1.AplicarMoralBajaHoras(72f);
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
            gameObject.SetActive(false);
        }
        if (eventoActual == 117)
        {
            CampaignManager.Instance.CambiarFatigaActual(1);
            gameObject.SetActive(false);
        }
        if (eventoActual == 118)
        {
            if (participanteEvento1 != null)
            {
                participanteEvento1.AplicarMoralBajaHoras(72f);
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
            gameObject.SetActive(false);
        }
        if (eventoActual == 317)
        {
            if (participanteEvento1 != null)
            {
                participanteEvento1.RecibirExperiencia(35);
                participanteEvento1.AplicarMoralAltaHoras(72f);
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
                participanteEvento1.AplicarMoralAltaHoras(72f);
            }
            gameObject.SetActive(false);
        }
        if (eventoActual == 312)
        {
            gameObject.SetActive(false);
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
            gameObject.SetActive(false);
        }
        if (eventoActual == 17)
        {
            CampaignManager.Instance.CambiarFatigaActual(1);
            gameObject.SetActive(false);
        }
        if (eventoActual == 18)
        {
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(5f);
            gameObject.SetActive(false);
        }
        if (eventoActual == 19)
        {
            CampaignManager.Instance.CambiarFatigaActual(1);
            gameObject.SetActive(false);
        }
        if (eventoActual == 119)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Acobardados,
                "-Las pesadillas dejaron a la Caravana Acobardada para el próximo combate.");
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
            gameObject.SetActive(false);
        }
        if (eventoActual == 122)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Descuidados,
                "-La dispersión de las fogatas dejó a la Caravana Descuidada por 1 viaje.");
            gameObject.SetActive(false);
        }
        if (eventoActual == 216)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(3);
            gameObject.SetActive(false);
        }
        if (eventoActual == 217)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(3);
            gameObject.SetActive(false);
        }
        if (eventoActual == 218)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(4);
            gameObject.SetActive(false);
        }
        if (eventoActual == 219)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(2);
            gameObject.SetActive(false);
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
            gameObject.SetActive(false);
        }
        if (eventoActual == 325)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Vigilante, "-Los guardias relevados dejaron a la Caravana Vigilante.");
            gameObject.SetActive(false);
        }
        if (eventoActual == 96)
        {
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(5f);
            gameObject.SetActive(false);
        }
        if (eventoActual == 97)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Acobardados, "-El presagio de los cuervos dejó a la Caravana Acobardada.");
            gameObject.SetActive(false);
        }
        if (eventoActual == 98)
        {
            CampaignManager.Instance.CambiarFatigaActual(1);
            gameObject.SetActive(false);
        }
        if (eventoActual == 295)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(3);
            gameObject.SetActive(false);
        }
        if (eventoActual == 296)
        {
            CampaignManager.Instance.CambiarEsperanzaActual(2);
            gameObject.SetActive(false);
        }
        if (eventoActual == 297)
        {
            OtorgarEstadoCaravana(TipoEstadoCaravana.Inspiracion, "-La respuesta dejada en Nedukazal inspiró a la Caravana.");
            gameObject.SetActive(false);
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

            CampaignManager.Instance.AgregarHeroe(0);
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

            if (nedukazal)
                gameObject.SetActive(false);

            TutorialEvents.Emit(new TutorialEventPayload(TutorialEventNames.CampaignResourceNodeContinued, gameObject)
                .Add("campaignEventId", eventoActual)
                .Add("type", 5));
            gameObject.SetActive(false);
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
