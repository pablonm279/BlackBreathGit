// Simulador de balance - El Aliento Negro
// Decisiones: la IA enemiga copia a IAUnidad (prioridad, 1 PA de tolerancia, avanzar si no llega);
// los héroes usan una IA codiciosa por valor esperado (el juego no tiene IA de héroes).

namespace SimBalance
{
  using System;
  using System.Collections.Generic;
  using System.Linq;

  public static class SimIA
  {
    const int MaxIntentosPorTurno = 8;   // IAUnidad.MaxIntentosPorTurno

    /// <summary>IAUnidad.RealizarTurnoIAAsync (simplificado: sin animaciones ni obstáculos).</summary>
    public static void JugarTurnoIA(SimBatalla b, SimUnidad u)
    {
      int intentos = MaxIntentosPorTurno;
      var visitadas = new HashSet<(int, int)> { (u.PosX, u.PosY) };
      while (u.Viva && u.AP > 0 && intentos-- > 0 && !b.Terminada)
      {
        SimHabilidad elegida = null;
        List<SimUnidad> objetivos = null;
        foreach (SimHabilidad h in u.Habilidades.Where(x => !x.EsPasiva).OrderByDescending(x => x.Prioridad))
        {
          if (!h.Disponible(b)) continue;
          var obj = h.Objetivos(b);
          if (!h.RequiereObjetivo || obj.Count > 0 || h is AtaqueIA ataque && ataque.ObstaculoObjetivo(b) != null)
          {
            elegida = h;
            objetivos = obj;
            break;
          }
        }

        if (elegida == null)
        {
          if (u.EsInmovilNativo || u.Inmovil > 0) break;
          if (!MoverIA(b, u, visitadas)) break;
          continue;
        }

        SimUnidad objetivo = elegida.RequiereObjetivo ? elegida.ObjetivoPrioritarioIA(b, objetivos) : null;
        bool usada = objetivo == null && elegida is AtaqueIA ataqueObst
          ? ataqueObst.UsarContraObstaculo(b) : elegida.Usar(b, objetivo);
        if (!usada)
        {
          u.AP = 0;   // "no se pudo ejecutar ninguna habilidad disponible": termina el turno
          break;
        }
      }
    }

    /// <summary>Movimiento de IAUnidad: avanza si una habilidad se quedó corta, si no se acerca en fila al rival más cercano.</summary>
    static bool MoverIA(SimBatalla b, SimUnidad u, HashSet<(int, int)> visitadas)
    {
      if (u.AP < u.CostoMovimientoAP) return false;
      bool esRango = !u.Habilidades.Any(h => !h.EsPasiva && h.EsHostil && h.EsMelee);
      int tendX = 0, tendY = 0;
      int mejorVert = int.MaxValue;
      foreach (SimHabilidad h in u.Habilidades)
      {
        if (h.EsPasiva || !h.EsHostil) continue;
        int alcanceReal = h.Alcance + h.BonusAlcanceMelee(b);
        foreach (SimUnidad t in b.Rivales(u))
        {
          SimBatalla.Distancia(u, t.Lado, t.PosX, t.PosY, out int vert, out int hor);
          int control = Math.Abs(vert) + (h.EsMelee ? hor * 3 : 0);
          if (control < mejorVert)
          {
            mejorVert = control;
            tendY = vert;
          }

          if (Math.Abs(vert) <= h.Ancho && Math.Abs(hor) > alcanceReal) tendX = 1;
        }
      }

      var candidatos = new List<(int, int)>();
      if (tendX > 0 && u.PosX < 3 && !(esRango && u.PosX != 1)) candidatos.Add((u.PosX + 1, u.PosY));
      if (tendY != 0)
      {
        // vert = mi fila - fila objetivo: positivo = el objetivo está más abajo en índice
        int paso = tendY > 0 ? -1 : 1;
        candidatos.Add((u.PosX, u.PosY + paso));
      }

      if (candidatos.Count == 0 && tendX > 0)
      {
        // Reposición lateral genérica: probar filas vecinas.
        candidatos.Add((u.PosX, u.PosY - 1));
        candidatos.Add((u.PosX, u.PosY + 1));
      }

      foreach (var (x, y) in candidatos)
      {
        if (visitadas.Contains((x, y))) continue;
        if (b.MoverConEfectos(u, x, y))
        {
          u.AP -= u.CostoMovimientoAP;
          visitadas.Add((x, y));
          b.L(u + " se mueve a " + x + "," + y);
          return true;
        }
      }

      return false;
    }

    // ---------- Héroes ----------
    /// <summary>Elige en cada paso la acción de mayor valor; si nada alcanza, intenta acercarse.</summary>
    public static void JugarTurnoHeroe(SimBatalla b, SimUnidad u)
    {
      for (int paso = 0; paso < 10 && u.Viva && !b.Terminada && u.AP > 0; paso++)
      {
        SimHabilidad mejorH = null;
        SimUnidad mejorT = null;
        double mejorV = 0.01;
        foreach (SimHabilidad h in u.Habilidades)
        {
          if (h.EsPasiva || !h.Disponible(b)) continue;
          h.TieneAP(out int esfuerzo);
          double castigo = esfuerzo * 4.0;
          if (!h.RequiereObjetivo)
          {
            double v = h.Valor(b, null) - castigo;
            if (v > mejorV) { mejorV = v; mejorH = h; mejorT = null; }
            continue;
          }

          foreach (SimUnidad t in h.Objetivos(b))
          {
            double v = h.Valor(b, t) - castigo;
            if (v > mejorV) { mejorV = v; mejorH = h; mejorT = t; }
          }
        }

        if (mejorH != null)
        {
          mejorH.Usar(b, mejorT);
          continue;
        }

        if (!MoverHeroe(b, u)) break;
      }
    }

    /// <summary>Si ninguna habilidad hostil llega, se mueve 1 casilla (1 PA) hacia donde sí llegaría.</summary>
    static bool MoverHeroe(SimBatalla b, SimUnidad u)
    {
      if (u.Inmovil > 0 || u.AP < 2) return false;
      var hostiles = u.Habilidades.Where(h => !h.EsPasiva && h.EsHostil && h.CooldownActual == 0).ToList();
      if (hostiles.Count == 0) return false;
      if (hostiles.Any(h => h.Objetivos(b).Count > 0)) return false; // ya llega con algo (no le convino usarlo)
      int ox = u.PosX, oy = u.PosY;
      var opciones = new List<(int, int)> { (ox + 1, oy), (ox, oy - 1), (ox, oy + 1) };
      foreach (var (x, y) in opciones)
      {
        if (!b.Mover(u, x, y)) continue;
        bool llega = hostiles.Any(h => h.Objetivos(b).Count > 0);
        if (llega)
        {
          b.DispararTrampas(u);
          u.AP -= 1;
          b.L(u + " se mueve a " + x + "," + y);
          foreach (SimHabilidad h in u.Habilidades.ToList()) h.AlMoverseVoluntario();
          return true;
        }

        b.Mover(u, ox, oy);
      }

      // Nada llega en un paso: avanzar igual hacia el frente.
      if (ox < 3 && b.MoverConEfectos(u, ox + 1, oy))
      {
        u.AP -= 1;
        foreach (SimHabilidad h in u.Habilidades.ToList()) h.AlMoverseVoluntario();
        return true;
      }

      return false;
    }
  }
}
