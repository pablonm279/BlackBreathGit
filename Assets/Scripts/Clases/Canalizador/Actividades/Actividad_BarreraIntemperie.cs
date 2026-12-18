using System.Collections.Generic;
using UnityEngine;

// Canalizador: Barrera contra la Intemperie (reemplaza a Crear Símbolo Arcano, 2026-12-15).
// Reutiliza el ID 18 y el slot 3 de clase, así las partidas guardadas pasan solas a la Barrera.
public class Actividad_BarreraIntemperie : Actividad
{
    void Awake()
    {
      IDActividad = BarreraIntemperie.IDActividad;

      desc = "Barrera contra la Intemperie";
    }

    public override string ObtenerDescripcion(Personaje personaje = null)
    {
      string texto = BarreraIntemperie.T(
        "<color=#0cca74><b>Barrera contra la Intemperie: </b></color><color=#d3d3d3><i>El Canalizador sostiene un campo de energía alrededor de la caravana que la resguarda del clima.</color></i>\n\nReduce los efectos negativos del clima. Puede elegirse durante la Tormenta de Nieve. El Canalizador queda Fatigado mientras la mantiene.",
        "<color=#0cca74><b>Weather Ward: </b></color><color=#d3d3d3><i>The Channeler sustains a field of energy around the caravan, sheltering it from the weather.</color></i>\n\nReduces the negative effects of weather. Can be chosen during a Snowstorm. The Channeler is Tired while sustaining it.",
        "<color=#0cca74><b>Barreira contra as Intempéries: </b></color><color=#d3d3d3><i>O Canalizador sustenta um campo de energia ao redor da caravana, protegendo-a do clima.</color></i>\n\nReduz os efeitos negativos do clima. Pode ser escolhida durante a Tempestade de Neve. O Canalizador fica Fatigado enquanto a mantém.",
        "<color=#0cca74><b>风雨屏障: </b></color><color=#d3d3d3><i>引导者在车队周围维持一道能量力场，为其抵挡恶劣天气。</color></i>\n\n降低天气的负面效果。暴风雪期间也可选择。维持期间引导者处于疲劳状态。");

      int clima = CampaignManager.Instance != null ? CampaignManager.Instance.intTipoClima : 1;
      texto += "\n\n" + BarreraIntemperie.T("Clima actual: ", "Current weather: ", "Clima atual: ", "当前天气：")
        + ClimaPreparacionBatalla.NombreClima(clima, false);

      List<string> lineas = BarreraIntemperie.LineasEfecto(clima);
      if (lineas.Count == 0)
      {
        texto += "\n<color=#8a8a8a>" + BarreraIntemperie.T(
          "Con el clima actual no tiene efecto.",
          "No effect with the current weather.",
          "Sem efeito com o clima atual.",
          "当前天气下无效果。") + "</color>";
      }
      else
      {
        texto += "\n" + string.Join("\n", lineas);
      }

      return AplicarColorDescripcionSuperior(texto);
    }
}

public static class BarreraIntemperie
{
    public const int IDActividad = 18;

    public static string T(string es, string en, string pt, string zh)
    {
      return BitacoraTextos.T(es, en, pt, zh);
    }

    // Primer personaje que sostiene la Barrera de forma efectiva. No se acumula: con uno alcanza.
    public static Personaje ObtenerProtector()
    {
      CampaignManager cm = CampaignManager.Instance;
      if (cm == null || cm.scMenuPersonajes == null || cm.scMenuPersonajes.listaPersonajes == null)
      {
        return null;
      }

      foreach (Personaje pers in cm.scMenuPersonajes.listaPersonajes)
      {
        if (pers != null
          && !pers.Camp_Muerto
          && pers.PuedeRealizarActividades()
          && pers.ActividadSeleccionada == IDActividad
          && cm.EsActividadPermitidaPorClimaCampania(IDActividad)
          && ObituarioHomenajes.ActividadPermitida(pers, IDActividad))
        {
          return pers;
        }
      }

      return null;
    }

    public static bool Activa => ObtenerProtector() != null;

    // El personaje queda Fatigado mientras tiene la actividad elegida (igual que Entrenar).
    public static bool FatigaAlPersonaje(Personaje pers)
    {
      return pers != null && pers.PuedeRealizarActividades() && pers.ActividadSeleccionada == IDActividad;
    }

    // ---- Valores (tabla aprobada por Pablo 2026-12-15) ----

    public static float MultiplicadorVelocidadViaje(int clima, bool barrera)
    {
      if (clima == ClimaZonaCatalog.ClimaNieve) return barrera ? 0.92f : 0.85f;
      if (clima == ClimaZonaCatalog.ClimaTormentaNieve) return barrera ? 0.90f : 0.80f;
      return 1f;
    }

    public static float DivisorDuracionDerrumbe(bool barrera)
    {
      return barrera ? 1.05f : 1.10f;
    }

    // Recolecciones del descanso (suministros y materiales). La Niebla no se reduce.
    public static float MultiplicadorRecoleccion(int clima, bool barrera)
    {
      if (clima == ClimaZonaCatalog.ClimaLluvia || clima == ClimaZonaCatalog.ClimaNieve) return barrera ? 0.92f : 0.85f;
      if (clima == ClimaZonaCatalog.ClimaTormentaNieve) return barrera ? 0.90f : 0.80f;
      return 1f;
    }

    public static int EsperanzaPorTramoNieve(int clima, bool barrera)
    {
      if (!barrera) return 3;
      return clima == ClimaZonaCatalog.ClimaTormentaNieve ? 2 : 1;
    }

    public static int EsperanzaPorLluvia(bool barrera) { return barrera ? 2 : 5; }
    public static int FatigaPorCalor(bool barrera) { return barrera ? 0 : 1; }
    public static int EsperanzaPorTrabajarConCalor(bool barrera) { return barrera ? 1 : 3; }

    // ---- Textos ----

    static string Linea(string etiqueta, string antes, string despues)
    {
      return etiqueta + ": <color=#8a8a8a><s>" + antes + "</s></color> → <color=#0cca74>" + despues + "</color>";
    }

    public static List<string> LineasEfecto(int clima)
    {
      List<string> lineas = new List<string>();
      string velocidad = T("Velocidad de viaje", "Travel speed", "Velocidade de viagem", "旅行速度");
      string recolecciones = T("Recolecciones", "Gathering", "Coletas", "采集");
      string esperanzaTramo = T("Esperanza por tramo", "Hope per segment", "Esperança por trecho", "每段路程希望");

      switch (clima)
      {
        case ClimaZonaCatalog.ClimaCalor:
          lineas.Add(Linea(T("Fatiga al llegar", "Fatigue on arrival", "Fadiga na chegada", "天气到来时疲劳"), "+1", "+0"));
          lineas.Add(Linea(T("Esperanza por trabajar en el descanso", "Hope for working during rest", "Esperança por trabalhar no descanso", "休整时工作的希望"), "-3", "-1"));
          break;
        case ClimaZonaCatalog.ClimaLluvia:
          lineas.Add(Linea(T("Esperanza al llegar", "Hope on arrival", "Esperança na chegada", "天气到来时希望"), "-5", "-2"));
          lineas.Add(Linea(recolecciones, "-15%", "-8%"));
          break;
        case ClimaZonaCatalog.ClimaNieve:
          lineas.Add(Linea(velocidad, "-15%", "-8%"));
          lineas.Add(Linea(recolecciones, "-15%", "-8%"));
          lineas.Add(Linea(esperanzaTramo, "-3", "-1"));
          break;
        case ClimaZonaCatalog.ClimaTormentaNieve:
          lineas.Add(Linea(velocidad, "-20%", "-10%"));
          lineas.Add(Linea(recolecciones, "-20%", "-10%"));
          lineas.Add(Linea(esperanzaTramo, "-3", "-2"));
          break;
        case CampaignManager.ClimaDerrumbe:
          lineas.Add(Linea(T("Duración de los viajes", "Travel time", "Duração das viagens", "旅行耗时"), "+10%", "+5%"));
          break;
      }

      return lineas;
    }

    // Agregado al tooltip del ícono de clima del mapa. Vacío si nadie sostiene la Barrera o si el clima no tiene efecto que reducir.
    public static string TextoTooltipClima(int clima)
    {
      Personaje protector = ObtenerProtector();
      List<string> lineas = LineasEfecto(clima);
      if (protector == null || lineas.Count == 0)
      {
        return string.Empty;
      }

      string nombre = protector.sNombre;
      return "\n\n<color=#0cca74>" + T(
        "Barrera contra la Intemperie (" + nombre + "): efectos reducidos.",
        "Weather Ward (" + nombre + "): reduced effects.",
        "Barreira contra as Intempéries (" + nombre + "): efeitos reduzidos.",
        "风雨屏障（" + nombre + "）：效果降低。") + "</color>\n" + string.Join("\n", lineas);
    }

    public static string LogTramo(Personaje protector, int perdida, int perdidaSinBarrera)
    {
      string nombre = protector != null ? protector.sNombre : string.Empty;
      return T(
        "-La Barrera de " + nombre + " resguarda la marcha. -" + perdida + " Esperanza en lugar de -" + perdidaSinBarrera + ".",
        "-" + nombre + "'s Ward shelters the march. -" + perdida + " Hope instead of -" + perdidaSinBarrera + ".",
        "-A Barreira de " + nombre + " protege a marcha. -" + perdida + " Esperança em vez de -" + perdidaSinBarrera + ".",
        "-" + nombre + "的屏障护住了行军。-" + perdida + " 希望，而非 -" + perdidaSinBarrera + "。");
    }

    public static string LogLluvia(Personaje protector)
    {
      string nombre = protector != null ? protector.sNombre : string.Empty;
      return T(
        "-La Barrera de " + nombre + " protege a la caravana de la Lluvia. -2 Esperanza en lugar de -5.",
        "-" + nombre + "'s Ward shields the caravan from the Rain. -2 Hope instead of -5.",
        "-A Barreira de " + nombre + " protege a caravana da Chuva. -2 Esperança em vez de -5.",
        "-" + nombre + "的屏障为车队挡住了雨水。-2 希望，而非 -5。");
    }

    public static string LogCalor(Personaje protector)
    {
      string nombre = protector != null ? protector.sNombre : string.Empty;
      return T(
        "-La Barrera de " + nombre + " mitiga la Ola de Calor. La caravana no suma Fatiga.",
        "-" + nombre + "'s Ward tempers the Heat Wave. The caravan gains no Fatigue.",
        "-A Barreira de " + nombre + " ameniza a Onda de Calor. A caravana não ganha Fadiga.",
        "-" + nombre + "的屏障缓和了热浪。车队未增加疲劳。");
    }

    public static string LogTrabajoCalor(Personaje protector)
    {
      string nombre = protector != null ? protector.sNombre : string.Empty;
      return T(
        "-La Barrera de " + nombre + " alivia el trabajo bajo la Ola de Calor. -1 Esperanza en lugar de -3.",
        "-" + nombre + "'s Ward eases work under the Heat Wave. -1 Hope instead of -3.",
        "-A Barreira de " + nombre + " alivia o trabalho sob a Onda de Calor. -1 Esperança em vez de -3.",
        "-" + nombre + "的屏障减轻了热浪下的劳作。-1 希望，而非 -3。");
    }
}
