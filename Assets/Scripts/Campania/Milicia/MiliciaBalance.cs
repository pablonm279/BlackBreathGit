using System;
using UnityEngine;

// Tipos de miliciano de la caravana. El valor numerico se guarda en el save: no reordenar.
public enum TipoMiliciano
{
  Lancero = 1,    // prefab ContenedorPrefabs.Miliciano1
  Ballestero = 2  // prefab ContenedorPrefabs.Miliciano2
}

// Bonificacion colectiva sobre las estadisticas base del prefab del miliciano.
// "ataque" suma a mod_Ataque (tirada para impactar); "danioPorcentaje" suma a mod_DanioPorcentaje (daño infligido);
// "defensa" suma a mod_Defensa.
[Serializable]
public struct BonificacionMilicia
{
  public int vidaMaxima;
  public int ataque;
  public int danioPorcentaje;
  public int defensa;

  public BonificacionMilicia(int vidaMaxima, int ataque, int danioPorcentaje, int defensa = 0)
  {
    this.vidaMaxima = vidaMaxima;
    this.ataque = ataque;
    this.danioPorcentaje = danioPorcentaje;
    this.defensa = defensa;
  }

  public static BonificacionMilicia Ninguna => new BonificacionMilicia(0, 0, 0);

  public bool EsNula => vidaMaxima == 0 && ataque == 0 && danioPorcentaje == 0 && defensa == 0;

  public static BonificacionMilicia operator +(BonificacionMilicia a, BonificacionMilicia b)
  {
    return new BonificacionMilicia(a.vidaMaxima + b.vidaMaxima, a.ataque + b.ataque, a.danioPorcentaje + b.danioPorcentaje, a.defensa + b.defensa);
  }

  public override string ToString()
  {
    return $"+{vidaMaxima} Vida, +{ataque} Ataque, +{danioPorcentaje}% Daño" + (defensa != 0 ? $", +{defensa} Defensa" : "");
  }
}

// Valores de balance del sistema de milicia. Todo ajuste de numeros se hace aca.
// Documentacion completa: SISTEMA_MILICIA.md (raiz del proyecto).
public static class MiliciaBalance
{
  // --- Campaña nueva (y migracion unica de partidas sin datos de milicia) ---
  public static readonly TipoMiliciano[] MilicianosIniciales =
  {
    TipoMiliciano.Lancero,
    TipoMiliciano.Lancero,
    TipoMiliciano.Ballestero
  };

  // --- Capacidad (mejora de caravana Tiendas de campaña) ---
  // Nivel I = CapacidadBase; cada nivel adicional suma CapacidadPorNivelTiendas (I:5, II:6, III:7, IV:8, V:9).
  public const int CapacidadBase = 5;
  public const int CapacidadPorNivelTiendas = 1;

  // --- Reclutamiento: 1 civil se transforma en 1 miliciano ---
  public const int CostoCiviles = 1;
  public const int CostoOro = 20;
  public const int CostoOroConDesertores = 15;
  public const int CostoEsperanza = 5;
  // El reclutamiento nunca puede dejar la caravana en condicion de derrota (civiles <= 0 o Esperanza <= 0).
  public const int CivilesMinimosTrasReclutar = 1;
  public const int EsperanzaMinimaTrasReclutar = 1;

  // --- Comida: cada miliciano come lo mismo que un civil ---
  public const int ConsumoComidaPorMiliciano = 1;

  // --- Mejora de caravana Defensas: bonificacion TOTAL por nivel (no acumulativa entre niveles) ---
  // Indice = nivel de Defensas (0 sin uso). Nota de diseño: el nivel IV no repite el +1 de Ataque del nivel III,
  // tal como se pidio; si se decide conservarlo, cambiar solo esta tabla.
  static readonly BonificacionMilicia[] bonificacionPorNivelDefensas =
  {
    BonificacionMilicia.Ninguna,              // (sin uso)
    new BonificacionMilicia(0, 0, 0),         // Nivel I
    new BonificacionMilicia(2, 0, 0),         // Nivel II
    new BonificacionMilicia(3, 1, 0),         // Nivel III
    new BonificacionMilicia(4, 0, 5),         // Nivel IV
    new BonificacionMilicia(4, 1, 5),         // Nivel V
  };

  // --- Sequito de Desertores (se suma a la de Defensas mientras el sequito este en la caravana) ---
  public const int IdSequitoDesertores = 6;
  public static readonly BonificacionMilicia BonificacionDesertores = new BonificacionMilicia(5, 1, 5);

  // --- Actividad Relatos de Batalla (Caballero): mientras al menos un personaje la tenga activa. No se acumula por cantidad. ---
  public const int IdActividadRelatosDeBatalla = 4;
  public static readonly BonificacionMilicia BonificacionRelatosDeBatalla = new BonificacionMilicia(0, 1, 0, 1);

  // --- Despliegue en combate (columna inicial: 3 = frente, 1 = retaguardia) ---
  public const int ColumnaLancero = 3;
  public const int ColumnaBallestero = 1;

  // --- Eventos ---
  // Arcas Robadas: probabilidad base + puntos por miliciano (luego se limita a 0-100 como el resto de tiradas).
  public const int ArcasRobadasProbabilidadBase = 40;
  public const int ArcasRobadasPorMiliciano = 5;
  // Objecion "Desprotegidos" de la plaza del asentamiento (todavia no implementada): requisito de milicianos.
  public const int RequisitoObjecionDesprotegidos = 4;

  public static BonificacionMilicia ObtenerBonificacionDefensas(int nivelDefensas)
  {
    int nivel = Mathf.Clamp(nivelDefensas, 1, bonificacionPorNivelDefensas.Length - 1);
    return bonificacionPorNivelDefensas[nivel];
  }

  public static int NivelMaximoDefensasTabulado => bonificacionPorNivelDefensas.Length - 1;

  public static int ObtenerCapacidadPorNivelTiendas(int nivelTiendas)
  {
    return CapacidadBase + Mathf.Max(0, nivelTiendas - 1) * CapacidadPorNivelTiendas;
  }

  public static int ObtenerProbabilidadArcasRobadas(int cantidadMilicianos)
  {
    return ArcasRobadasProbabilidadBase + ArcasRobadasPorMiliciano * Mathf.Max(0, cantidadMilicianos);
  }

  public static int ObtenerColumnaInicial(TipoMiliciano tipo)
  {
    return tipo == TipoMiliciano.Ballestero ? ColumnaBallestero : ColumnaLancero;
  }

  public static bool EsTipoValido(TipoMiliciano tipo)
  {
    return tipo == TipoMiliciano.Lancero || tipo == TipoMiliciano.Ballestero;
  }
}
