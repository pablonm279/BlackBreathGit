#if UNITY_EDITOR || ESTUDIO_BATALLA
using System;
using System.Collections.Generic;
using UnityEngine;

namespace EstudioBatalla
{
  /// <summary>Crear, mover y quitar cosas del campo de batalla, antes o durante la pelea.</summary>
  public static class EstudioSpawner
  {
    static int indiceFondo = -1;
    public const int IndiceLamentosBosque = 3; // Indice guardado; los fondos comunes conservan 0..2.
    public const string NombreLamentos = "Árbol de los Lamentos";
    const string RutaFondoLamentos = "Glain/Lamentos";

    static BattleManager BM => BattleManager.Instance;
    static AdministradorEscenas Adm => CampaignManager.Instance != null ? CampaignManager.Instance.scAdministradorEscenas : null;

    public static bool BatallaEnCurso => BM != null && BM.RondaNro >= 1 && BM.unidadActiva != null && !BM.IntroBatallaActiva;

    // ---------- Héroes ----------

    public static Personaje CrearPersonaje(EstudioHeroe h)
    {
      CampaignManager cm = CampaignManager.Instance;
      if (cm == null || h == null)
      {
        return null;
      }

      int clase = Mathf.Clamp(h.clase, 1, 7);
      Personaje p = cm.CrearPersonajeCandidato(clase, Mathf.Clamp(h.nivel, 1, 11));
      if (p == null)
      {
        Debug.LogWarning("[Estudio] No se pudo crear un " + EstudioCatalogo.NombreClase(clase));
        return null;
      }

      if (!string.IsNullOrWhiteSpace(h.nombre))
      {
        p.sNombre = h.nombre.Trim();
      }

      if (h.apariencia >= 0)
      {
        p.indiceAparienciaAlternativa = h.apariencia;
        p.aparienciaAlternativaResuelta = true;
      }

      p.iPuestoDeseado = Mathf.Clamp(h.columna, 1, 3);
      p.sinCooldownDebug = h.sinCooldown;
      p.Camp_Muerto = false;
      p.fVidaActual = p.fVidaMaxima;

      List<Type> tipos = EstudioCatalogo.HabilidadesDeClase(clase);
      if (h.todasLasHabilidades)
      {
        for (int slot = 1; slot <= tipos.Count; slot++)
        {
          if (tipos[slot - 1] != null)
          {
            EstudioReflexion.Llamar(cm, "AgregarHabilidadDebug", p, slot, tipos[slot - 1], Mathf.Max(1, h.nivelHabilidades));
          }
        }
      }
      else if (h.habilidades != null && h.habilidades.Count > 0)
      {
        HashSet<int> pedidas = new HashSet<int>();
        foreach (EstudioHabilidad hab in h.habilidades)
        {
          if (hab.slot >= 1 && hab.slot <= tipos.Count && tipos[hab.slot - 1] != null)
          {
            pedidas.Add(hab.slot);
            EstudioReflexion.Llamar(cm, "AgregarHabilidadDebug", p, hab.slot, tipos[hab.slot - 1], Mathf.Max(1, hab.nivel));
          }
        }

        // Solo las pedidas: se quitan las que el candidato trajo al azar.
        for (int slot = 1; slot <= tipos.Count; slot++)
        {
          if (pedidas.Contains(slot) || tipos[slot - 1] == null)
          {
            continue;
          }

          Component c = p.GetComponent(tipos[slot - 1]);
          if (c != null)
          {
            UnityEngine.Object.DestroyImmediate(c);
          }

          EstudioReflexion.Escribir(p, "Habilidad_" + slot, 0);
        }
      }

      return p;
    }

    /// <summary>Agrega un héroe en plena batalla.</summary>
    public static Unidad SpawnHeroe(EstudioHeroe h, int columna, int fila)
    {
      BattleManager bm = BM;
      AdministradorEscenas adm = Adm;
      if (bm == null || adm == null)
      {
        return null;
      }

      Personaje p = CrearPersonaje(h);
      if (p == null)
      {
        return null;
      }

      int antes = bm.aliadosRefuerzos.Count;
      adm.ColocarPersonajecomoUnidad(p, 1);
      if (bm.aliadosRefuerzos.Count <= antes)
      {
        return null;
      }

      GameObject go = bm.aliadosRefuerzos[bm.aliadosRefuerzos.Count - 1];
      bm.aliadosRefuerzos.RemoveAt(bm.aliadosRefuerzos.Count - 1);
      bm.ActualizarAliadosRefUI();
      go.SetActive(true);
      Unidad u = go.GetComponent<Unidad>();
      if (!Colocar(go, bm.ladoB, columna, fila))
      {
        UnityEngine.Object.Destroy(go);
        return null;
      }

      FijarVida(u, h.vida);
      Integrar(u, bm.ladoB, false, BatallaEnCurso);
      EstudioMarcadores.Registrar("spawn", u, null, "heroe");
      return u;
    }

    // ---------- Enemigos y milicianos ----------

    public static Unidad SpawnEnemigo(EntradaEnemigo entrada, int columna, int fila)
    {
      BattleManager bm = BM;
      if (bm == null || entrada == null || entrada.prefab == null)
      {
        return null;
      }

      GameObject go = UnityEngine.Object.Instantiate(entrada.prefab);
      if (!Colocar(go, bm.ladoA, columna, fila))
      {
        UnityEngine.Object.Destroy(go);
        return null;
      }

      Unidad u = go.GetComponent<Unidad>();
      u.HP_actual = u.mod_maxHP;
      Integrar(u, bm.ladoA, true, BatallaEnCurso);
      EstudioMarcadores.Registrar("spawn", u, null, "enemigo");
      return u;
    }

    public static Unidad SpawnMiliciano(int tipo, int columna, int fila, bool enBatalla)
    {
      BattleManager bm = BM;
      AdministradorEscenas adm = Adm;
      if (bm == null || adm == null || adm.ContenedorPrefabsBatalla == null)
      {
        return null;
      }

      TipoMiliciano t = tipo == 2 ? TipoMiliciano.Ballestero : TipoMiliciano.Lancero;
      GameObject prefab = MiliciaCaravana.ObtenerPrefab(t, adm.ContenedorPrefabsBatalla);
      if (prefab == null)
      {
        return null;
      }

      GameObject go = UnityEngine.Object.Instantiate(prefab);
      if (columna <= 0)
      {
        columna = MiliciaBalance.ObtenerColumnaInicial(t);
      }

      if (!Colocar(go, bm.ladoB, columna, fila))
      {
        UnityEngine.Object.Destroy(go);
        return null;
      }

      Unidad u = go.GetComponent<Unidad>();
      u.entroComoAliado = true;
      u.HP_actual = u.mod_maxHP;
      Integrar(u, bm.ladoB, false, enBatalla || BatallaEnCurso, esMiliciano: true);
      EstudioMarcadores.Registrar("spawn", u, null, "miliciano");
      return u;
    }

    /// <summary>Coloca en la casilla pedida o, si es 0 o está ocupada, en una libre de esa columna o del lado.</summary>
    static bool Colocar(GameObject go, LadoManager lado, int columna, int fila)
    {
      if (go == null || lado == null)
      {
        return false;
      }

      List<Vector2Int> candidatas = new List<Vector2Int>();
      if (columna > 0 && fila > 0)
      {
        candidatas.Add(new Vector2Int(columna, fila));
      }

      List<int> filas = new List<int> { 3, 2, 4, 1, 5 };
      if (columna > 0)
      {
        foreach (int f in filas)
        {
          candidatas.Add(new Vector2Int(columna, f));
        }
      }

      foreach (int c in new[] { 2, 3, 1 })
      {
        foreach (int f in filas)
        {
          candidatas.Add(new Vector2Int(c, f));
        }
      }

      foreach (Vector2Int v in candidatas)
      {
        Casilla cas = lado.ObtenerCasillaPorIndex(Mathf.Clamp(v.x, 1, 3), Mathf.Clamp(v.y, 1, 5));
        if (cas == null || cas.Presente != null)
        {
          continue;
        }

        if (lado.ColocarEnCasilla(go, cas.posX, cas.posY))
        {
          return true;
        }
      }

      return false;
    }

    static void Integrar(Unidad u, LadoManager lado, bool esEnemigo, bool enBatalla, bool esMiliciano = false)
    {
      BattleManager bm = BM;
      if (u == null || bm == null)
      {
        return;
      }

      bm.AplicarTamanioUnidadBatalla(u);
      EstudioReflexion.Llamar(Adm, "ColocarunidadesEnCanvasUnidades");
      lado.ActualizarListaDeUnidadesEnLado();
      u.TirarIniciativa();
      if (esEnemigo)
      {
        u.ComienzoBatallaEnemigo();
      }
      else if (!esMiliciano && enBatalla)
      {
        u.ComienzoBatallaClase();
      }

      if (enBatalla)
      {
        EstudioReflexion.Llamar(bm, "AplicarEfectosInicioCombate", u);
        bm.InicializarRecargasDeUnidad(u);
        if (!bm.lUnidadesTotal.Contains(u))
        {
          bm.lUnidadesTotal.Add(u); // actúa al final de la ronda en curso
        }

        bm.NotificarCambioValourGlobal(true);
      }

      bm.ActualizarCasillasMelee();
      bm.RefrescarOrdenVisualBatalla();
      EstudioReflexion.Llamar(bm, "ReordenarTodoPorY");
    }

    // ---------- Mover, vida, quitar ----------

    public static bool Mover(Unidad u, LadoManager lado, int columna, int fila)
    {
      BattleManager bm = BM;
      if (u == null || lado == null || bm == null)
      {
        return false;
      }

      columna = Mathf.Clamp(columna, 1, 3);
      fila = Mathf.Clamp(fila, 1, 5);
      Casilla destino = lado.ObtenerCasillaPorIndex(columna, fila);
      if (destino == null || destino == u.CasillaPosicion)
      {
        return destino != null;
      }

      Casilla origen = u.CasillaPosicion;
      Unidad otra = null;
      if (destino.Presente != null && destino.Presente != u.gameObject)
      {
        otra = destino.Presente.GetComponent<Unidad>();
        if (otra == null)
        {
          // Un obstáculo en el camino: se retira.
          UnityEngine.Object.Destroy(destino.Presente);
          destino.Presente = null;
        }
        else
        {
          Liberar(otra);
        }
      }

      Liberar(u);
      bool ok = lado.ColocarEnCasilla(u.gameObject, columna, fila);
      if (!ok && origen != null)
      {
        origen.PonerObjetoEnCasilla(u.gameObject);
      }

      if (otra != null)
      {
        LadoManager ladoOrigen = origen != null && bm.ladoA.ObtenerCasillaPorIndex(origen.posX, origen.posY) == origen ? bm.ladoA : bm.ladoB;
        bool colocada = ok && origen != null && ladoOrigen == lado && lado.ColocarEnCasilla(otra.gameObject, origen.posX, origen.posY);
        if (!colocada)
        {
          Colocar(otra.gameObject, lado, 0, 0);
        }

        bm.AplicarTamanioUnidadBatalla(otra);
      }

      bm.AplicarTamanioUnidadBatalla(u);
      bm.ActualizarCasillasMelee();
      bm.RefrescarOrdenVisualBatalla();
      EstudioReflexion.Llamar(bm, "ReordenarTodoPorY");
      return ok;
    }

    static void Liberar(Unidad u)
    {
      BattleManager bm = BM;
      if (u == null || bm == null)
      {
        return;
      }

      foreach (LadoManager lado in new[] { bm.ladoA, bm.ladoB })
      {
        for (int x = 1; x <= 3; x++)
        {
          for (int y = 1; y <= 5; y++)
          {
            Casilla c = lado.ObtenerCasillaPorIndex(x, y);
            if (c != null && c.Presente == u.gameObject)
            {
              c.Presente = null;
            }
          }
        }
      }
    }

    public static void FijarVida(Unidad u, float fraccion)
    {
      if (u == null)
      {
        return;
      }

      u.HP_actual = Mathf.Max(1f, Mathf.Round(u.mod_maxHP * Mathf.Clamp01(fraccion <= 0f ? 1f : fraccion)));
    }

    public static void Curar(Unidad u)
    {
      if (u != null && u.HP_actual > 0f)
      {
        u.HP_actual = u.mod_maxHP;
      }
    }

    public static void Matar(Unidad u)
    {
      if (u == null || u.HP_actual <= 0f)
      {
        return;
      }

      u.HP_actual = 0f;
      u.UnidadMuere();
      BM?.ChequearFinBatalla();
    }

    /// <summary>Saca la unidad del campo sin que cuente como muerte.</summary>
    public static void Quitar(Unidad u)
    {
      BattleManager bm = BM;
      if (u == null || bm == null)
      {
        return;
      }

      if (bm.unidadActiva == u)
      {
        Debug.LogWarning("[Estudio] No se quita a la unidad que está jugando su turno.");
        return;
      }

      Liberar(u);
      bm.RemoverUnidadDeOrdenTurno(u);
      u.gameObject.SetActive(false);
      bm.ladoA.ActualizarListaDeUnidadesEnLado();
      bm.ladoB.ActualizarListaDeUnidadesEnLado();
      bm.ActualizarCasillasMelee();
      UnityEngine.Object.Destroy(u.gameObject, 0.1f);
    }

    public static void QuitarObstaculos()
    {
      BattleManager bm = BM;
      if (bm == null)
      {
        return;
      }

      foreach (LadoManager lado in new[] { bm.ladoA, bm.ladoB })
      {
        for (int x = 1; x <= 3; x++)
        {
          for (int y = 1; y <= 5; y++)
          {
            Casilla c = lado.ObtenerCasillaPorIndex(x, y);
            if (c == null || c.Presente == null)
            {
              continue;
            }

            if (c.Presente.GetComponent<Obstaculo>() != null && c.Presente.GetComponent<Unidad>() == null)
            {
              UnityEngine.Object.Destroy(c.Presente);
              c.Presente = null;
            }
          }
        }
      }

      bm.ActualizarCasillasMelee();
    }

    // ---------- Fondo ----------

    static List<FondoBatalla> FondosZonaActual()
    {
      AdministradorEscenas adm = Adm;
      if (adm == null)
      {
        return null;
      }

      EncounterZoneType zona = EstudioReflexion.Leer(adm, "zonaVisualBatallaActual", EncounterZoneType.BosqueAngustiante);
      switch (zona)
      {
        case EncounterZoneType.PasoVientoHelado: return adm.fondosPasoVientoHelado;
        case EncounterZoneType.Nedukazal: return adm.fondosNedukazal;
        case EncounterZoneType.Subterraneo: return adm.fondosSubterraneos;
        default:
          Material lamentos = Resources.Load<Material>(RutaFondoLamentos);
          if (lamentos == null) return adm.fondosBosqueLamentos;
          // Copia exclusiva del catalogo del Estudio: no altera los pools ni sus indices anteriores.
          var bosque = new List<FondoBatalla>(adm.fondosBosqueLamentos ?? new List<FondoBatalla>());
          if (!bosque.Exists(f => f != null && f.fondo == lamentos))
            bosque.Add(new FondoBatalla { fondo = lamentos });
          return bosque;
      }
    }

    public static int CantidadFondos => FondosZonaActual()?.Count ?? 0;
    public static int IndiceFondo => indiceFondo;
    public static bool FondoLamentosActivo
    {
      get
      {
        var adm = Adm;
        if (adm == null || adm.mrFondoBatalla == null) return false;
        var material = adm.mrFondoBatalla.sharedMaterial;
        return material != null && material.name == "Lamentos";
      }
    }

    public static void RestablecerSeleccionFondo() => indiceFondo = -1;

    public static bool AplicarFondo(int indice)
    {
      AdministradorEscenas adm = Adm;
      List<FondoBatalla> fondos = FondosZonaActual();
      if (adm == null || adm.mrFondoBatalla == null || fondos == null || fondos.Count == 0)
      {
        return false;
      }

      indice = ((indice % fondos.Count) + fondos.Count) % fondos.Count;
      FondoBatalla f = fondos[indice];
      if (f == null || f.fondo == null)
      {
        return false;
      }

      indiceFondo = indice;
      adm.mrFondoBatalla.sharedMaterial = f.fondo;
      Transform frente = adm.mrFondoBatalla.transform.Find("FondoFrente");
      MeshRenderer mrFrente = frente != null ? frente.GetComponent<MeshRenderer>() : null;
      if (mrFrente != null)
      {
        mrFrente.sharedMaterial = f.fondoFrente;
        mrFrente.enabled = f.fondoFrente != null;
      }

      // El nuevo paisaje necesita renovar dosel, orillas y encuadre, conservando el azar de la pelea.
      var estadoAzar = UnityEngine.Random.state;
      try { EstudioReflexion.Llamar(adm, "ConfigurarAmbienteVidaBatalla"); }
      finally { UnityEngine.Random.state = estadoAzar; }
      var aplicado = adm.mrFondoBatalla.sharedMaterial;
      Debug.Log($"[Estudio] Fondo indice {indiceFondo}: {aplicado?.name}, textura {aplicado?.mainTexture?.name}");
      return true;
    }

    public static void CambiarFondo(int delta)
    {
      AplicarFondo(indiceFondo < 0 ? (delta < 0 ? -1 : 0) : indiceFondo + delta);
    }
  }
}
#endif
