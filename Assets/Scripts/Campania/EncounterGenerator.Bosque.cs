using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

public static partial class EncounterGenerator
{
   const int MaxInicialesComposicion = 4;
   const int CopiasPorNombreComposicion = 3;
   const float RebajaPrimeraNormalRegion = 0.20f;

   sealed class UnidadCandidata
   {
      public GameObject prefab;
      public int clave;
   }

   sealed class PerfilComposicion
   {
      public EnemyFactionConfig faccion;
      public int presupuesto;
      public int maxUnidades;
      public readonly List<UnidadCandidata>[] tiers = new List<UnidadCandidata>[6];
      public readonly List<int> limites = new List<int>();
      public int[] ordenAsignacion;
   }

   sealed class ComposicionPorTier
   {
      public int[] cantidades;
      public int coste;
   }

   sealed class PlanComposicion
   {
      public PerfilComposicion perfil;
      public List<ComposicionPorTier> composiciones;
      public int mejorCoste;
   }

   static readonly HashSet<string> avisosTopeElite = new HashSet<string>();

   static bool TryGenerarComposicionVariada(
      AtributosZona atributos, EncounterZoneType primeraZona, BattleEncounterType tipo, int fase,
      List<EnemyFactionConfig> primerasFacciones, Predicate<EnemyFactionConfig> filtro,
      int modificador, bool primeraNormal, out EncounterDefinition encuentro)
   {
      encuentro = null;
      int faseActiva = Mathf.Max(1, fase);
      int topeFase = Mathf.Clamp(faseActiva + 2, 1, 5);
      int puntosBase = GetBaseBudget(tipo);
      int azar = RollBudgetBonus(tipo, faseActiva);
      int puntos = puntosBase * faseActiva + azar + Sistema.HandicapDificultad.AjustePuntosEnemigos + modificador;
      bool elite = tipo == BattleEncounterType.Elite;

      var primeras = CrearPerfilesComposicion(primerasFacciones, topeFase, tipo, faseActiva, puntos, modificador, primeraNormal);
      EncounterZoneType zonaActiva = atributos.GetZoneTypeById(atributos.ID);
      EncounterZoneType zonaAlterna = primeraZona == EncounterZoneType.Generico
         ? zonaActiva : EncounterZoneType.Generico;
      // En élite los dos orígenes compiten por cumplir el tope, con la misma restricción de facción.
      // En defensa de campamento el pool Normal se puede usar como fuente, con presupuesto de defensa.
      List<PerfilComposicion> otras = null;
      if (elite && zonaAlterna != primeraZona)
      {
         var candidatas = ObtenerFaccionesCandidatas(atributos.GetEncounterConfig(zonaAlterna)?.GetPool(tipo), filtro);
         otras = CrearPerfilesComposicion(candidatas, topeFase, tipo, faseActiva, puntos, modificador, false);
      }
      int menorTope = elite ? 1 : topeFase;
      for (int tope = topeFase; tope >= menorTope; tope--)
      {
         var planes = CrearPlanesComposicion(primeras, tope, elite);
         EncounterZoneType zonaElegida = primeraZona;
         if (planes.Count == 0 && otras != null)
         {
            planes = CrearPlanesComposicion(otras, tope, true);
            zonaElegida = zonaAlterna;
         }

         if (planes.Count == 0)
         {
            continue;
         }

         // Conserva el sorteo entre perfiles del Inspector, no mezcla subgrupos ni pondera por
         // cantidad de composiciones. Recorremos todas las facciones válidas para el mismo tope.
         // Reutiliza también la probabilidad climática de Espectros de Escarcha
         // cuando hay alternativas factibles en el pool propio del Paso.
         var faccion = ElegirFaccion(planes.ConvertAll(p => p.perfil.faccion), zonaElegida);
         var plan = planes.Find(p => p.perfil.faccion == faccion);
         var composicion = SortearComposicionPorTier(plan);
         var unidades = new List<EncounterUnitSlot>();
         if (!AsignarComposicionPorTier(plan.perfil, (int[])composicion.cantidades.Clone(),
               new int[plan.perfil.limites.Count], unidades))
         {
            // Sólo un pool mutado durante el mismo sorteo podría invalidar la composición verificada.
            Debug.LogError("[Encuentro variado] Una composición verificada ya no se pudo materializar.");
            return false;
         }

         encuentro = new EncounterDefinition
         {
            zoneType = zonaElegida,
            battleType = tipo,
            factionId = faccion.factionId,
            factionName = string.IsNullOrWhiteSpace(faccion.displayName) ? faccion.factionId : faccion.displayName,
            fase = faseActiva,
            baseBudget = puntosBase,
            randomBonus = azar,
            totalBudget = composicion.coste,
            initialCap = MaxInicialesComposicion,
            reinforcementDelay = unidades.Count > MaxInicialesComposicion ? GetReinforcementDelay(tipo, faseActiva) : 0,
            units = unidades,
            perfilComposicionVariada = faccion,
            topeTierComposicion = tope,
            limitePresupuestoComposicion = plan.perfil.presupuesto,
            primeraNormalRegionId = primeraNormal ? atributos.ID : 0
         };
         // Misma selección inicial (tiers altos al frente del reparto) y misma colocación por
         // rol de IA. El plan élite pone al líder en el arranque, no como refuerzo.
         MarkReinforcements(encuentro, MaxInicialesComposicion);
         if (elite && tope < topeFase)
         {
            string aviso = $"{atributos.ID}/{faseActiva}/{faccion.factionId}/T{tope}";
            if (avisosTopeElite.Add(aviso))
            {
               string detalle = tope == 1 ? " Sólo hay T1 elegibles: escolta T1, sin añadir otro tier." : "";
               Debug.LogWarning($"[Encuentro variado] Región {atributos.ID}, élite fase {faseActiva}: T{topeFase} no factible; tope efectivo T{tope} ({faccion.factionId}).{detalle}");
            }
         }

         return true;
      }
      return false;
   }

   static List<PerfilComposicion> CrearPerfilesComposicion(List<EnemyFactionConfig> facciones, int tope,
      BattleEncounterType tipo, int fase, int puntos, int modificador, bool primeraNormal)
   {
      var perfiles = new List<PerfilComposicion>();
      foreach (var faccion in facciones)
      {
         var perfil = new PerfilComposicion { faccion = faccion };
         var claves = new Dictionary<string, int>(StringComparer.Ordinal);
         int minimoTier = 0, maximoTier = 0;
         for (int tier = 1; tier <= tope; tier++)
         {
            var opciones = perfil.tiers[tier] = new List<UnidadCandidata>();
            var lista = GetTierList(faccion, tier);
            if (lista == null)
            {
               continue;
            }
            foreach (GameObject prefab in lista)
            {
               if (prefab == null)
               {
                  continue;
               }
               string nombre = ClaveNombreProc(prefab);
               if (!claves.TryGetValue(nombre, out int clave))
               {
                  clave = claves.Count;
                  claves.Add(nombre, clave);
                  perfil.limites.Add(CopiasPorNombreComposicion);
               }
               if (!string.IsNullOrEmpty(GetUniqueEncounterKey(prefab)))
               {
                  perfil.limites[clave] = 1;
               }
               // Las repeticiones del prefab en la lista conservan su peso en el sorteo
               // de unidades; nunca cuentan como nombres distintos ni como otra composición.
               opciones.Add(new UnidadCandidata { prefab = prefab, clave = clave });
            }
            if (opciones.Count > 0)
            {
               minimoTier = minimoTier == 0 ? tier : minimoTier;
               maximoTier = tier;
            }
         }
         if (minimoTier == 0)
         {
            continue;
         }

         // Conserva los presupuestos, el bono por fase, los modificadores y los pisos calculados
         // con datos del perfil. El mínimo histórico sólo calcula el piso de presupuesto:
         // no invalida combinaciones legales como dos T2 o T3+T1.
         int minHistorico = GetMinUnitsFloor(tipo, fase);
         int piso = modificador < 0 ? minimoTier * minHistorico
            : GetMinBudgetFloor(tipo, fase, minimoTier, minHistorico, maximoTier);
         perfil.presupuesto = Mathf.Max(piso, puntos);
         if (primeraNormal)
         {
            perfil.presupuesto = Mathf.Max(minimoTier, perfil.presupuesto - Mathf.Clamp(Mathf.RoundToInt(GetBaseBudget(tipo) * fase * RebajaPrimeraNormalRegion), 1, 3));
         }
         perfil.maxUnidades = GetSoftMaxUnits(tipo, fase, perfil.presupuesto, minimoTier, minHistorico,
            perfil.presupuesto / minimoTier);
         var orden = new List<int>();
         for (int tier = 1; tier <= tope; tier++)
         {
            if (perfil.tiers[tier].Count > 0)
            {
               orden.Add(tier);
            }
         }
         // Asigna primero el tier más escaso para que una variante compartida no monopolice el cupo.
         orden.Sort((a, b) =>
         {
            int comparar = perfil.tiers[a].Count.CompareTo(perfil.tiers[b].Count);
            return comparar != 0 ? comparar : b.CompareTo(a);
         });
         perfil.ordenAsignacion = orden.ToArray();
         perfiles.Add(perfil);
      }
      return perfiles;
   }

   static List<PlanComposicion> CrearPlanesComposicion(List<PerfilComposicion> perfiles, int tope, bool elite)
   {
      var resultado = new List<PlanComposicion>();
      foreach (var perfil in perfiles)
      {
         if (tope < 1 || perfil.tiers[tope] == null
            || (elite && perfil.tiers[tope].Count == 0))
         {
            continue;
         }
         var plan = new PlanComposicion { perfil = perfil, composiciones = new List<ComposicionPorTier>() };
         var cantidades = new int[6];
         var usos = new int[perfil.limites.Count];
         EnumerarComposicionesBosque(plan, cantidades, usos, tope, tope, 0, 0, elite);
         if (plan.composiciones.Count > 0)
         {
            plan.composiciones.RemoveAll(c => c.coste < plan.mejorCoste - 1);
            resultado.Add(plan);
         }
      }
      return resultado;
   }

   static void EnumerarComposicionesBosque(PlanComposicion plan, int[] cantidades, int[] usos,
      int tier, int tope, int coste, int cantidad, bool elite)
   {
      if (tier == 0)
      {
         // No convertir una élite en un solitario cuando su propio perfil admite escolta.
         if (cantidad == 0 || (elite && cantidad < 2) || coste < plan.mejorCoste - 1
            || !AsignarComposicionPorTier(plan.perfil, cantidades, usos, null))
         {
            return;
         }
         plan.mejorCoste = Mathf.Max(plan.mejorCoste, coste);
         plan.composiciones.Add(new ComposicionPorTier { cantidades = (int[])cantidades.Clone(), coste = coste });
         return;
      }

      var perfil = plan.perfil;
      int max = perfil.tiers[tier].Count == 0 ? 0
         : Mathf.Min(perfil.maxUnidades - cantidad, (perfil.presupuesto - coste) / tier);
      int min = elite && tier == tope ? 1 : 0;
      // Sólo T1 no permite escolta de un tier inferior. Se admite escolta T1 bajo ese
      // filtro duro, sin relajar ningún otro límite ni elegir un solitario.
      if (min > 0 && tope > 1)
      {
         max = Mathf.Min(max, 1);
      }
      for (int n = max; n >= min; n--)
      {
         cantidades[tier] = n;
         EnumerarComposicionesBosque(plan, cantidades, usos, tier - 1, tope,
            coste + tier * n, cantidad + n, elite);
      }
      cantidades[tier] = 0;
   }

   static ComposicionPorTier SortearComposicionPorTier(PlanComposicion plan)
   {
      // Igual peso para todas las particiones de igual coste. A un punto de la mejor
      // factible se admite variedad adicional sin favorecer un tier ni forzar gastar todo.
      int boletos = 0;
      foreach (var c in plan.composiciones)
      {
         boletos += c.coste == plan.mejorCoste ? 3 : 1;
      }
      int azar = UnityEngine.Random.Range(0, boletos);
      foreach (var c in plan.composiciones)
      {
         azar -= c.coste == plan.mejorCoste ? 3 : 1;
         if (azar < 0) return c;
      }
      throw new InvalidOperationException("Sorteo sin composición.");
   }

   static bool AsignarComposicionPorTier(PerfilComposicion perfil, int[] cantidades, int[] usos,
      List<EncounterUnitSlot> resultado)
   {
      int tier = 0;
      foreach (int ordenado in perfil.ordenAsignacion)
      {
         if (cantidades[ordenado] > 0)
         {
            tier = ordenado;
            break;
         }
      }
      if (tier == 0)
      {
         return true;
      }

      var opciones = perfil.tiers[tier];
      int[] orden = null;
      if (resultado != null)
      {
         orden = new int[opciones.Count];
         for (int i = 0; i < orden.Length; i++) orden[i] = i;
         for (int i = orden.Length - 1; i > 0; i--)
         {
            int j = UnityEngine.Random.Range(0, i + 1);
            (orden[i], orden[j]) = (orden[j], orden[i]);
         }
      }
      else
      {
         // Poda barata: no hay suficientes cupos canónicos en este tier.
         int libres = 0;
         for (int i = 0; i < opciones.Count; i++)
         {
            int clave = opciones[i].clave;
            bool yaContada = false;
            for (int j = 0; j < i; j++)
            {
               if (opciones[j].clave == clave) { yaContada = true; break; }
            }
            if (!yaContada) libres += perfil.limites[clave] - usos[clave];
         }
         if (libres < cantidades[tier])
         {
            return false;
         }
      }
      cantidades[tier]--;
      for (int i = 0; i < opciones.Count; i++)
      {
         var opcion = opciones[orden != null ? orden[i] : i];
         if (usos[opcion.clave] >= perfil.limites[opcion.clave])
         {
            continue;
         }
         if (orden == null)
         {
            bool repetida = false;
            for (int j = 0; j < i; j++)
            {
               if (opciones[j].clave == opcion.clave) { repetida = true; break; }
            }
            if (repetida) continue;
         }
         usos[opcion.clave]++;
         if (resultado != null) resultado.Add(new EncounterUnitSlot { prefab = opcion.prefab, tierCost = tier });
         bool conf = AsignarComposicionPorTier(perfil, cantidades, usos, resultado);
         usos[opcion.clave]--;
         if (conf)
         {
            cantidades[tier]++;
            return true;
         }
         if (resultado != null) resultado.RemoveAt(resultado.Count - 1);
      }
      cantidades[tier]++;
      return false;
   }

   internal static string ClaveNombreProc(GameObject prefab)
   {
      var unidad = prefab != null ? prefab.GetComponent<Unidad>() : null;
      string nombre = unidad != null && !string.IsNullOrWhiteSpace(unidad.uNombre) ? unidad.uNombre
         : prefab != null ? prefab.name : "";
      var canonico = new StringBuilder(nombre.Length);
      foreach (char c in nombre.Normalize(NormalizationForm.FormD))
      {
         if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && char.IsLetterOrDigit(c))
         {
            canonico.Append(char.ToUpperInvariant(c));
         }
      }
      return canonico.Length != 0 ? canonico.ToString() : nombre.Trim().ToUpperInvariant();
   }

   internal static List<GameObject> ObtenerRefuerzosAmenazaSuperiorVariados(EncounterDefinition encuentro)
   {
      var resultado = new List<GameObject>();
      var usos = new Dictionary<string, int>(StringComparer.Ordinal);
      var unicos = new HashSet<string>(StringComparer.Ordinal);
      foreach (var slot in encuentro.units)
      {
         string clave = ClaveNombreProc(slot.prefab);
         usos[clave] = usos.TryGetValue(clave, out int n) ? n + 1 : 1;
         if (!string.IsNullOrEmpty(GetUniqueEncounterKey(slot.prefab))) unicos.Add(clave);
      }
      int tope = encuentro.topeTierComposicion;
      // Si una variante de un nombre es única, las otras apariencias no pueden
      // esquivar ese límite tampoco como refuerzo de un Presagio.
      for (int tier = 1; tier <= tope; tier++)
      {
         var lista = GetTierList(encuentro.perfilComposicionVariada, tier);
         if (lista == null) continue;
         foreach (var prefab in lista)
         {
            if (!string.IsNullOrEmpty(GetUniqueEncounterKey(prefab))) unicos.Add(ClaveNombreProc(prefab));
         }
      }
      if (encuentro.battleType == BattleEncounterType.Elite && tope > 1) tope--;
      int tierMin = Mathf.Min(tope, encuentro.fase);
      var candidatos = new List<GameObject>[tope + 1];
      for (int tier = 1; tier <= tope; tier++)
      {
         candidatos[tier] = ObtenerPrefabsNoUnicos(encuentro.perfilComposicionVariada, tier);
      }
      int cantidad = UnityEngine.Random.Range(1, 3);
      for (int i = 0; i < cantidad; i++)
      {
         List<GameObject> elegibles = null;
         for (int tier = tierMin; tier <= tope && elegibles == null; tier++)
         {
            elegibles = CandidatosAmenazaVariados(candidatos[tier], usos, unicos);
         }
         for (int tier = tierMin - 1; tier >= 1 && elegibles == null; tier--)
         {
            elegibles = CandidatosAmenazaVariados(candidatos[tier], usos, unicos);
         }
         if (elegibles == null) break;
         GameObject refuerzo = elegibles[UnityEngine.Random.Range(0, elegibles.Count)];
         string clave = ClaveNombreProc(refuerzo);
         usos[clave] = usos.TryGetValue(clave, out int n) ? n + 1 : 1;
         resultado.Add(refuerzo);
      }
      return resultado;
   }

   static List<GameObject> CandidatosAmenazaVariados(List<GameObject> origen,
      Dictionary<string, int> usos, HashSet<string> unicos)
   {
      var candidatos = origen.FindAll(prefab =>
      {
         string clave = ClaveNombreProc(prefab);
         return !unicos.Contains(clave) && (!usos.TryGetValue(clave, out int n) || n < CopiasPorNombreComposicion);
      });
      return candidatos.Count > 0 ? candidatos : null;
   }
}

