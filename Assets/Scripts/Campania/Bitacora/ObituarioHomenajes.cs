using System;
using System.Collections.Generic;
using UnityEngine;

// Duelo y homenaje de los caidos.
// - Al morir un personaje en batalla, cada miembro vivo de la caravana tira TS Mental contra 10 + nivel del caido.
//   Quien falla queda Angustiado por ese caido (solo se puede tener 1 angustia a la vez): -2 a todas las TS
//   y solo acepta las actividades Descansar o Guardia.
// - La angustia dura hasta que se rinde homenaje al caido. El homenaje se programa durante el descanso
//   (desde el Obituario) y se realiza al confirmar el descanso: cuesta oro y suministros, suma chance de
//   emboscada, cura a los angustiados (que pasan a odiar a la faccion que lo mato) y da Alta Moral al resto.
// El estado vive en el Obituario (ObituarioRegistroSaveData), asi que viaja con el guardado de la bitacora.
public static class ObituarioHomenajes
{
    public const int DificultadBase = 10;
    public const int PenalizacionTS = -2;
    public const int CostoOro = 150;
    public const int CostoSuministros = 30;
    public const int ChanceEmboscadaPorHomenaje = 10;
    public const float HorasAltaMoral = 96f; // 4 dias
    public const int ActividadDescansar = 1;
    public const int ActividadGuardia = 3;

    public const string FaccionSubterraneos = "Subterraneos";

    // Faccion (id estable) -> rasgo "Odia a ...".
    private static readonly Dictionary<string, int> OdioPorFaccion = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
    {
        { "Bandidos", PersonajeTraitCatalog.TraitOdiaBandidos },
        { "Corruptos", PersonajeTraitCatalog.TraitOdiaCorruptosFaccion },
        { "Criaturas del Bosque", PersonajeTraitCatalog.TraitOdiaCriaturasDelBosque },
        { "Criaturas del Paso", PersonajeTraitCatalog.TraitOdiaCriaturasDelPaso },
        { "Etereos", PersonajeTraitCatalog.TraitOdiaEtereos },
        { "Kale'Tav", PersonajeTraitCatalog.TraitOdiaKaleTav },
        { "Lobos del Bosque", PersonajeTraitCatalog.TraitOdiaLobosDelBosque },
        { "Vagranilos", PersonajeTraitCatalog.TraitOdiaVagranilos },
        { "Vengadores de Kadryn", PersonajeTraitCatalog.TraitOdiaVengadoresDeKadryn },
        { "Zarkil", PersonajeTraitCatalog.TraitOdiaZarkil },
        { FaccionSubterraneos, PersonajeTraitCatalog.TraitOdiaSubterraneos },
    };

    // Homenajes elegidos en el descanso abierto; se pierden si el descanso se cierra sin confirmar.
    private static readonly List<ObituarioRegistroSaveData> programados = new List<ObituarioRegistroSaveData>();

    // Gancho para la animacion del descanso (retrato difuminado + velas): se dispara al confirmar el descanso.
    public static event Action<IReadOnlyList<ObituarioRegistroSaveData>> AlRealizarHomenajes;

    public static MenuDescanso DescansoAbierto { get; private set; }
    public static int CantidadProgramados => programados.Count;
    public static int ModificadorEmboscadaDescanso => programados.Count * ChanceEmboscadaPorHomenaje;

    // ---------- Facciones ----------

    public static string NormalizarFaccion(string factionId)
    {
        if (string.IsNullOrWhiteSpace(factionId))
        {
            return string.Empty;
        }

        string id = factionId.Trim();
        if (string.Equals(id, "Vagranilo", StringComparison.OrdinalIgnoreCase))
        {
            return "Vagranilos";
        }

        foreach (string clave in OdioPorFaccion.Keys)
        {
            if (string.Equals(clave, id, StringComparison.OrdinalIgnoreCase))
            {
                return clave;
            }
        }

        return id;
    }

    public static int RasgoOdioDeFaccion(string factionId)
    {
        string id = NormalizarFaccion(factionId);
        return !string.IsNullOrEmpty(id) && OdioPorFaccion.TryGetValue(id, out int rasgo) ? rasgo : 0;
    }

    public static string NombreFaccion(string factionId)
    {
        string id = NormalizarFaccion(factionId);
        if (string.IsNullOrEmpty(id))
        {
            return string.Empty;
        }

        if (id == FaccionSubterraneos)
        {
            return Bitacora.ObtenerNombreAmenazaSubterraneaBitacora();
        }

        MenuBatallas menu = CampaignManager.Instance != null ? CampaignManager.Instance.scMenuBatallas : null;
        return menu != null ? menu.ObtenerNombreFaccionTraducido(id, id) : id;
    }

    // ---------- Angustia ----------

    public static ObituarioRegistroSaveData ObtenerCaidoQueAngustia(Personaje personaje)
    {
        if (personaje == null || personaje.Camp_Muerto)
        {
            return null;
        }

        string id = personaje.GetPersistentId();
        if (string.IsNullOrEmpty(id))
        {
            return null;
        }

        IReadOnlyList<ObituarioRegistroSaveData> archivo = BitacoraArchivo.Obituario;
        for (int i = 0; i < archivo.Count; i++)
        {
            ObituarioRegistroSaveData registro = archivo[i];
            if (registro != null && !registro.homenajeRealizado && registro.angustiados != null && registro.angustiados.Contains(id))
            {
                return registro;
            }
        }

        return null;
    }

    public static bool EstaAngustiado(Personaje personaje)
    {
        return ObtenerCaidoQueAngustia(personaje) != null;
    }

    public static int PenalizacionTSDe(Personaje personaje)
    {
        return EstaAngustiado(personaje) ? PenalizacionTS : 0;
    }

    public static bool ActividadPermitida(Personaje personaje, int idActividad)
    {
        return idActividad == ActividadDescansar || idActividad == ActividadGuardia || !EstaAngustiado(personaje);
    }

    public static string MensajeActividadBloqueada(Personaje personaje)
    {
        ObituarioRegistroSaveData caido = ObtenerCaidoQueAngustia(personaje);
        string nombre = personaje != null ? personaje.sNombre : string.Empty;
        string caidoNombre = caido != null ? caido.nombre : string.Empty;
        return "<color=#FF6666>" + BitacoraTextos.T(
            "-" + nombre + " está angustiado/a por " + caidoNombre + " y solo acepta Descansar o Guardia.",
            "-" + nombre + " is grieving " + caidoNombre + " and will only Rest or keep Watch.",
            "-" + nombre + " está angustiado(a) por " + caidoNombre + " e só aceita Descansar ou Vigiar.",
            "-" + nombre + " 因" + caidoNombre + "之死而悲恸，只愿意休息或守夜。") + "</color>";
    }

    // Tirada de duelo por cada caido nuevo de la batalla.
    public static void ResolverDuelo(IList<ObituarioRegistroSaveData> caidosNuevos, IList<Personaje> personajes)
    {
        CampaignManager campania = CampaignManager.Instance;
        if (caidosNuevos == null || caidosNuevos.Count == 0 || personajes == null || campania == null
            || campania.DebeUsarConfiguracionTutorial())
        {
            return;
        }

        bool huboCambios = false;
        var fallaron = new List<string>();
        var resistieron = new List<string>();
        for (int c = 0; c < caidosNuevos.Count; c++)
        {
            ObituarioRegistroSaveData caido = caidosNuevos[c];
            if (caido == null)
            {
                continue;
            }

            caido.angustiados ??= new List<string>();
            int dificultad = DificultadBase + Mathf.Max(1, caido.nivel);
            fallaron.Clear();
            resistieron.Clear();
            for (int i = 0; i < personajes.Count; i++)
            {
                Personaje personaje = personajes[i];
                if (personaje == null || personaje.Camp_Muerto)
                {
                    continue;
                }

                string id = personaje.EnsurePersistentId();
                if (id == caido.personajeId) continue;
                if (EstaAngustiado(personaje))
                {
                    DiarioPersonal.Perdida(personaje, caido.nombre, false);
                    continue; // solo 1 angustia a la vez
                }

                int tirada = UnityEngine.Random.Range(1, 21);
                if (dificultad > tirada + personaje.ObtenerTSMentalTotalCampania())
                {
                    caido.angustiados.Add(id);
                    DiarioPersonal.Perdida(personaje, caido.nombre, true);
                    fallaron.Add(personaje.sNombre);
                    ForzarActividadPermitida(personaje);
                }
                else
                {
                    DiarioPersonal.Perdida(personaje, caido.nombre, false);
                    resistieron.Add(personaje.sNombre);
                }
            }

            huboCambios = true;
            campania.EscribirLog(TextoDuelo(caido.nombre, dificultad, fallaron, resistieron));
        }

        if (huboCambios)
        {
            BitacoraArchivo.MarcarCambio();
            campania.RefrescarBarraPersonajesCampania(true);
        }
    }

    private static void ForzarActividadPermitida(Personaje personaje)
    {
        if (personaje != null && !ActividadPermitida(personaje, personaje.ActividadSeleccionada))
        {
            personaje.ActividadSeleccionada = ActividadDescansar;
        }
    }

    private static string TextoDuelo(string caido, int dificultad, List<string> fallaron, List<string> resistieron)
    {
        string texto = BitacoraTextos.T(
            "-La caravana llora a " + caido + " (TS Mental CD " + dificultad + ").",
            "-The caravan mourns " + caido + " (Mental Save DC " + dificultad + ").",
            "-A caravana chora por " + caido + " (TS Mental CD " + dificultad + ").",
            "-车队为" + caido + "哀悼（心智豁免 DC " + dificultad + "）。");
        if (fallaron.Count > 0)
        {
            string nombres = string.Join(", ", fallaron);
            texto += BitacoraTextos.T(
                " Angustiados hasta rendirle homenaje: " + nombres + ".",
                " Grieving until they honour the fallen: " + nombres + ".",
                " Angustiados até prestar homenagem: " + nombres + ".",
                " 在举行悼念前陷入悲恸：" + nombres + "。");
        }

        if (resistieron.Count > 0)
        {
            string nombres = string.Join(", ", resistieron);
            texto += BitacoraTextos.T(
                " Se sobreponen: " + nombres + ".",
                " Holding firm: " + nombres + ".",
                " Superam a perda: " + nombres + ".",
                " 挺过了悲痛：" + nombres + "。");
        }

        return texto;
    }

    // ---------- Homenajes ----------

    public static bool HayHomenajesPendientes
    {
        get
        {
            IReadOnlyList<ObituarioRegistroSaveData> archivo = BitacoraArchivo.Obituario;
            for (int i = 0; i < archivo.Count; i++)
            {
                if (archivo[i] != null && !archivo[i].homenajeRealizado)
                {
                    return true;
                }
            }

            return false;
        }
    }

    public static int CantidadPendientes
    {
        get
        {
            int cantidad = 0;
            IReadOnlyList<ObituarioRegistroSaveData> archivo = BitacoraArchivo.Obituario;
            for (int i = 0; i < archivo.Count; i++)
            {
                if (archivo[i] != null && !archivo[i].homenajeRealizado)
                {
                    cantidad++;
                }
            }

            return cantidad;
        }
    }

    // Nombres de los vivos angustiados por ese caido.
    public static List<string> NombresAngustiados(ObituarioRegistroSaveData caido)
    {
        var nombres = new List<string>();
        CampaignManager campania = CampaignManager.Instance;
        if (caido?.angustiados == null || campania == null || campania.scMenuPersonajes == null
            || campania.scMenuPersonajes.listaPersonajes == null)
        {
            return nombres;
        }

        foreach (Personaje personaje in campania.scMenuPersonajes.listaPersonajes)
        {
            if (personaje != null && !personaje.Camp_Muerto && caido.angustiados.Contains(personaje.GetPersistentId()))
            {
                nombres.Add(personaje.sNombre);
            }
        }

        return nombres;
    }

    public static void RegistrarDescanso(MenuDescanso menu, bool abierto)
    {
        if (abierto)
        {
            DescansoAbierto = menu;
            programados.Clear();
            BitacoraArchivo.MarcarCambio();
            return;
        }

        if (DescansoAbierto == menu)
        {
            DescansoAbierto = null;
            programados.Clear();
            BitacoraArchivo.MarcarCambio();
        }
    }

    public static bool EstaProgramado(ObituarioRegistroSaveData caido)
    {
        return caido != null && programados.Contains(caido);
    }

    public static bool PuedeProgramar(ObituarioRegistroSaveData caido, out string motivo)
    {
        motivo = string.Empty;
        CampaignManager campania = CampaignManager.Instance;
        if (caido == null || caido.homenajeRealizado || campania == null)
        {
            return false;
        }

        if (DescansoAbierto == null)
        {
            motivo = BitacoraTextos.T("El homenaje se realiza durante el descanso.", "Tributes are held during a rest.",
                "A homenagem é realizada durante o descanso.", "悼念需在休整时举行。");
            return false;
        }

        int cantidad = programados.Count + 1;
        if (campania.GetOroActuales() < CostoOro * cantidad || campania.GetSuministrosActuales() < CostoSuministros * cantidad)
        {
            motivo = BitacoraTextos.T("No alcanzan el oro o los suministros.", "Not enough gold or supplies.",
                "Ouro ou suprimentos insuficientes.", "金币或补给不足。");
            return false;
        }

        return true;
    }

    public static void AlternarProgramado(ObituarioRegistroSaveData caido)
    {
        if (caido == null)
        {
            return;
        }

        if (programados.Contains(caido))
        {
            programados.Remove(caido);
        }
        else if (PuedeProgramar(caido, out _))
        {
            programados.Add(caido);
        }

        BitacoraArchivo.MarcarCambio();
        if (DescansoAbierto != null)
        {
            DescansoAbierto.RefrescarPorHomenajes();
        }
    }

    // Homenajes realizados al confirmar el ultimo descanso. Si una emboscada interrumpe ese descanso, la caravana pelea
    // Furiosa (MenuDescanso activa HomenajeInterrumpido durante esa batalla; el homenaje igual cuenta como hecho).
    public static IReadOnlyList<ObituarioRegistroSaveData> RealizadosEnUltimoDescanso { get; private set; } =
        new List<ObituarioRegistroSaveData>();
    public static bool HomenajeInterrumpido { get; set; }

    // Se llama al confirmar el descanso, antes de que transcurran las horas.
    public static void EjecutarProgramados()
    {
        RealizadosEnUltimoDescanso = new List<ObituarioRegistroSaveData>();
        CampaignManager campania = CampaignManager.Instance;
        if (programados.Count == 0 || campania == null || campania.scMenuPersonajes == null)
        {
            programados.Clear();
            return;
        }

        int asequibles = Mathf.Min(programados.Count,
            Mathf.Min(campania.GetOroActuales() / CostoOro, campania.GetSuministrosActuales() / CostoSuministros));
        var realizados = new List<ObituarioRegistroSaveData>();
        List<Personaje> personajes = campania.scMenuPersonajes.listaPersonajes;
        for (int i = 0; i < programados.Count && realizados.Count < asequibles; i++)
        {
            ObituarioRegistroSaveData caido = programados[i];
            if (caido == null || caido.homenajeRealizado || !ContieneRegistro(caido))
            {
                continue;
            }

            caido.homenajeRealizado = true;
            caido.diaHomenaje = Mathf.Max(1, campania.numeroTurno);
            caido.angustiados ??= new List<string>();
            caido.consolados ??= new List<string>();
            int rasgoOdio = RasgoOdioDeFaccion(caido.factionId);
            var consolados = new List<string>();
            if (personajes != null)
            {
                foreach (Personaje personaje in personajes)
                {
                    if (personaje == null || personaje.Camp_Muerto)
                    {
                        continue;
                    }

                    bool consuelo = caido.angustiados.Contains(personaje.GetPersistentId());
                    string odio = null;
                    if (consuelo)
                    {
                        consolados.Add(personaje.sNombre);
                        if (rasgoOdio > 0 && !personaje.TieneRasgo(rasgoOdio))
                        {
                            personaje.AgregarRasgo(rasgoOdio);
                            if (personaje.TieneRasgo(rasgoOdio)) odio = NombreFaccion(caido.factionId);
                        }
                    }
                    else
                    {
                        personaje.AplicarMoralAltaHoras(HorasAltaMoral);
                    }
                    DiarioPersonal.Homenaje(personaje, caido.nombre, consuelo, odio);
                }
            }

            caido.angustiados.Clear();
            caido.consolados.AddRange(consolados);
            realizados.Add(caido);
            campania.EscribirLog(TextoHomenaje(caido, consolados, rasgoOdio > 0));
        }

        programados.Clear();
        RealizadosEnUltimoDescanso = realizados;
        if (realizados.Count == 0)
        {
            return;
        }

        campania.CambiarOroActual(-CostoOro * realizados.Count);
        campania.CambiarSuministrosActuales(-CostoSuministros * realizados.Count);
        BitacoraArchivo.MarcarCambio();
        campania.RefrescarBarraPersonajesCampania(true);
        AlRealizarHomenajes?.Invoke(realizados);
    }

    private static bool ContieneRegistro(ObituarioRegistroSaveData caido)
    {
        IReadOnlyList<ObituarioRegistroSaveData> archivo = BitacoraArchivo.Obituario;
        for (int i = 0; i < archivo.Count; i++)
        {
            if (archivo[i] == caido)
            {
                return true;
            }
        }

        return false;
    }

    private static string TextoHomenaje(ObituarioRegistroSaveData caido, List<string> consolados, bool hayOdio)
    {
        string texto = BitacoraTextos.T(
            "-La caravana rinde homenaje a " + caido.nombre + " y enciende velas en su memoria.",
            "-The caravan pays tribute to " + caido.nombre + " and lights candles in their memory.",
            "-A caravana presta homenagem a " + caido.nombre + " e acende velas em sua memória.",
            "-车队悼念" + caido.nombre + "，为其点起烛火。");
        if (consolados.Count > 0)
        {
            string nombres = string.Join(", ", consolados);
            string faccion = NombreFaccion(caido.factionId);
            texto += hayOdio
                ? BitacoraTextos.T(
                    " " + nombres + " encuentran consuelo y juran odio a " + faccion + ".",
                    " " + nombres + " find solace and swear hatred against " + faccion + ".",
                    " " + nombres + " encontram consolo e juram ódio a " + faccion + ".",
                    " " + nombres + "得到慰藉，并发誓憎恨" + faccion + "。")
                : BitacoraTextos.T(
                    " " + nombres + " encuentran consuelo.",
                    " " + nombres + " find solace.",
                    " " + nombres + " encontram consolo.",
                    " " + nombres + "得到慰藉。");
        }

        texto += BitacoraTextos.T(
            " El resto recupera el ánimo (Alta Moral, 4 días).",
            " The rest regain their spirits (High Morale, 4 days).",
            " Os demais recuperam o ânimo (Moral Alta, 4 dias).",
            " 其余人重振士气（士气高涨，4天）。");
        return texto;
    }

    public static string TextoBotonDescanso()
    {
        int pendientes = CantidadPendientes;
        int elegidos = programados.Count;
        string texto = BitacoraTextos.T("Homenajes pendientes: ", "Pending tributes: ", "Homenagens pendentes: ", "待举行的悼念：") + pendientes;
        if (elegidos > 0)
        {
            texto += BitacoraTextos.T(
                "  ·  " + elegidos + " elegido(s): -" + (CostoOro * elegidos) + " oro, -" + (CostoSuministros * elegidos)
                    + " suministros, +" + ModificadorEmboscadaDescanso + "% emboscada",
                "  ·  " + elegidos + " chosen: -" + (CostoOro * elegidos) + " gold, -" + (CostoSuministros * elegidos)
                    + " supplies, +" + ModificadorEmboscadaDescanso + "% ambush",
                "  ·  " + elegidos + " escolhida(s): -" + (CostoOro * elegidos) + " ouro, -" + (CostoSuministros * elegidos)
                    + " suprimentos, +" + ModificadorEmboscadaDescanso + "% emboscada",
                "  ·  已选 " + elegidos + "：-" + (CostoOro * elegidos) + " 金币，-" + (CostoSuministros * elegidos)
                    + " 补给，伏击 +" + ModificadorEmboscadaDescanso + "%");
        }

        return texto;
    }
}
