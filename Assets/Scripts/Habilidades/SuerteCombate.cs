using UnityEngine;

public enum ModoSuerteCombate { Normal, Buena, Mala }

/// <summary>Toma partido sólo para tiradas de la unidad afectada, nunca vuelve a ejecutar una acción.</summary>
public static class SuerteCombate
{
   public const string Buena = "Buena Suerte";
   public const string Mala = "Mala Suerte";
   public const int TurnosPorDefecto = 2;

   public static ModoSuerteCombate Modo(Unidad unidad)
   {
      if (!unidad) return ModoSuerteCombate.Normal;
      bool buena = Vigente(unidad.ObtenerBuffPorNombre(Buena));
      bool mala = Vigente(unidad.ObtenerBuffPorNombre(Mala));
      return buena == mala ? ModoSuerteCombate.Normal : buena ? ModoSuerteCombate.Buena : ModoSuerteCombate.Mala;
   }

   static bool Vigente(Buff buff) => buff != null && !buff.RemocionAplicada && buff.DuracionBuffRondas != 0;

   internal static int Elegir(int a, int b, ModoSuerteCombate modo, bool ganaMayor = true)
   {
      if (modo == ModoSuerteCombate.Normal) return a;
      return (modo == ModoSuerteCombate.Buena) == ganaMayor ? Mathf.Max(a, b) : Mathf.Min(a, b);
   }

   public static int TirarD20(Unidad duenio)
   {
      return AjustarD20YaTirado(duenio, UnityEngine.Random.Range(1, 21));
   }

   internal static int AjustarD20YaTirado(Unidad duenio, int primerDado)
   {
      primerDado = EstudioBatalla.ModoEstudio.AjustarD20(duenio, primerDado); // Estudio de Batalla
      var modo = Modo(duenio);
      return modo == ModoSuerteCombate.Normal ? primerDado
         : Elegir(primerDado, UnityEngine.Random.Range(1, 21), modo);
   }

   // Mantiene el RNG Unity de las pocas fórmulas de daño que ya lo utilizaban.
   // Ambos intentos suman el grupo completo: no se selecciona dado por dado.
   public static int TirarDanioUnity(Unidad duenio, int cantidad, int caras)
   {
      int TirarGrupo()
      {
         int total = 0;
         for (int i = 0; i < cantidad; i++) total += UnityEngine.Random.Range(1, caras + 1);
         return total;
      }

      int a = TirarGrupo();
      var modo = Modo(duenio);
      return modo == ModoSuerteCombate.Normal ? a : Elegir(a, TirarGrupo(), modo);
   }

   public static void Aplicar(Unidad objetivo, Unidad origen, bool buena, int turnos = TurnosPorDefecto,
      bool garantizarTurnoCompleto = false)
   {
      if (!objetivo || objetivo.HP_actual <= 0 || turnos <= 0) return;
      string nombre = buena ? Buena : Mala;
      bool omitirTickActual = garantizarTurnoCompleto && BattleManager.Instance != null
         && BattleManager.Instance.unidadActiva == objetivo;
      var existente = objetivo.ObtenerBuffPorNombre(nombre);
      if (Vigente(existente))
      {
         int restantes = existente.DuracionBuffRondas;
         if (restantes >= 0 && turnos + (omitirTickActual ? 1 : 0) > restantes + (existente.omitirSiguienteReduccionDuracion ? 1 : 0))
         {
            existente.DuracionBuffRondas = turnos;
            existente.omitirSiguienteReduccionDuracion = omitirTickActual;
         }
         return;
      }

      var buff = objetivo.gameObject.AddComponent<Buff>();
      buff.buffNombre = nombre;
      buff.buffDescr = Descripcion(buena);
      buff.boolfDebufftBuff = buena;
      buff.DuracionBuffRondas = turnos;
      buff.omitirSiguienteReduccionDuracion = omitirTickActual;
      // AplicarBuff inspecciona los componentes ya adjuntos: mientras se inicializa
      // no se debe interpretar el nuevo como un duplicado de sí mismo.
      buff.AplicarBuff(objetivo, origen);
      buff.esStackeable = false;
   }

   static string Descripcion(bool buena) => buena
      ? BitacoraTextos.T("Tira dos veces sus ataques, defensas activas y dados de daño; conserva el mejor resultado. Se neutraliza con Mala Suerte.",
         "Rolls twice for its attacks, active defenses, and damage dice; keeps the better result. Cancels with Bad Luck.",
         "Rola duas vezes nos ataques, nas defesas ativas e nos dados de dano; fica com o melhor resultado. Anula-se com Má Sorte.",
         "自身的攻击、主动防御和伤害骰掷两次，取较好的结果。与厄运相互抵消。")
      : BitacoraTextos.T("Tira dos veces sus ataques, defensas activas y dados de daño; conserva el peor resultado. Se neutraliza con Buena Suerte.",
         "Rolls twice for its attacks, active defenses, and damage dice; keeps the worse result. Cancels with Good Luck.",
         "Rola duas vezes nos ataques, nas defesas ativas e nos dados de dano; fica com o pior resultado. Anula-se com Boa Sorte.",
         "自身的攻击、主动防御和伤害骰掷两次，取较差的结果。与好运相互抵消。");
}

