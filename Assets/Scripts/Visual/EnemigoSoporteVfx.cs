using UnityEngine;

/// <summary>
/// VFX procedurales sutiles de habilidades enemigas que no son un ataque con tirada: gritos, auras de bufo,
/// invocaciones, rayos, marcas y trampas. Se suman como capa sobre los efectos que cada habilidad ya tenia.
/// </summary>
public static class EnemigoSoporteVfx
{
  private static readonly Color Hueso = new Color(0.95f, 0.92f, 0.85f);
  private static readonly Color RojoZarkil = new Color(0.9f, 0.18f, 0.2f);
  private static readonly Color SangreOscura = new Color(0.3f, 0.05f, 0.07f);
  private static readonly Color Espectro = new Color(0.72f, 0.9f, 1f);
  private static readonly Color EspectroProfundo = new Color(0.35f, 0.55f, 1f);
  private static readonly Color Necro = new Color(0.55f, 0.35f, 0.72f);
  private static readonly Color NecroVerde = new Color(0.5f, 0.85f, 0.45f);
  private static readonly Color Veneno = new Color(0.55f, 0.95f, 0.3f);
  private static readonly Color Brasa = new Color(1f, 0.62f, 0.25f);
  private static readonly Color Oro = new Color(1f, 0.82f, 0.45f);

  public static Color ColorRojoZarkil { get { return RojoZarkil; } }
  public static Color ColorEspectro { get { return Espectro; } }
  public static Color ColorNecro { get { return Necro; } }
  public static Color ColorBrasa { get { return Brasa; } }
  public static Color ColorOro { get { return Oro; } }
  public static Color ColorVeneno { get { return Veneno; } }

  // ------------------------------------------------------------------ gritos, auras e invocaciones

  /// <summary>Grito o aullido: ondas que salen de la boca y una onda baja que recorre el suelo.</summary>
  public static void Grito(Unidad emisor, Color color)
  {
    if (emisor == null) { return; }

    Vector3 boca = VfxKit.PuntoSalida(emisor);
    Vector3 pies = VfxKit.Pies(emisor);
    for (int i = 0; i < 3; i++)
    {
      VfxKit.AnilloVertical(boca, color, 0.2f, 0.9f + 0.28f * i, 0.5f, 0.24f - 0.05f * i, i * 0.12f);
        if(emisor.GetComponent<IAZarkilGrito>()!=null)
          VfxKit.AnilloVertical(boca,ColorBrasa,.06f,1.12f+.16f*i,.29f,.28f-.04f*i,.75f+i*.11f);
    }
    VfxKit.AnilloSuelo(pies, color, 0.3f, 2.4f, 0.75f, 0.2f, 0.1f);
    VfxKit.Rafaga(boca, color, Hueso, 4, new VfxKit.Particulas
    {
      radio = 0.1f, velMin = 0.3f, velMax = 0.9f, tamMin = 0.016f, tamMax = 0.034f,
      vidaMin = 0.4f, vidaMax = 0.7f, alphaPico = 0.7f
    }, 0.05f);
  }

  /// <summary>Aura breve sobre quien recibe un bufo: aro en el suelo, motas que ascienden y un velo suave.</summary>
  public static void AuraBuff(Unidad objetivo, Color color, float retraso = 0f)
  {
    if (objetivo == null) { return; }

    Vector3 pies = VfxKit.Pies(objetivo);
    float esc = VfxKit.Esc(objetivo);
    VfxKit.AnilloSuelo(pies, color, 0.25f, 0.95f * esc, 0.6f, 0.26f, retraso);
    VfxKit.Columna(pies, color, 0.5f * esc, 1.1f * esc, 0.6f, 0.14f, retraso + 0.05f);
    VfxKit.Rafaga(pies + new Vector3(0f, VfxKit.Cas * 0.1f, 0f), color, Hueso, 5, new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, horizontal = true, radio = 0.22f, velMin = 0.03f, velMax = 0.1f,
      tamMin = 0.016f, tamMax = 0.034f, vidaMin = 0.6f, vidaMax = 1.0f, alphaPico = 0.75f, ascenso = 0.7f
    }, retraso + 0.05f);
  }

  /// <summary>Invocacion de refuerzos: dos aros que se cierran sobre el invocador y una columna que se alza.</summary>
  public static void Invocacion(Unidad emisor, Color color, Color acento)
  {
    if (emisor == null) { return; }

    Vector3 pies = VfxKit.Pies(emisor);
    float esc = VfxKit.Esc(emisor);
    VfxKit.AnilloSuelo(pies, color, 1.8f, 0.5f, 0.7f, 0.26f);
      if(emisor.GetComponent<IALlamaDaZarkil>()!=null)
        VfxKit.AnilloVertical(VfxKit.PuntoSalida(emisor),Hueso,.08f,.68f,.26f,.36f,.45f);
    VfxKit.AnilloSuelo(pies, acento, 1.2f, 0.4f, 0.7f, 0.2f, 0.18f);
    VfxKit.Columna(pies, color, 0.55f * esc, 1.5f * esc, 0.9f, 0.16f, 0.35f);
    VfxKit.Destello(VfxKit.Pecho(emisor, 0.9f), acento, 0.15f, 0.7f, 0.5f, 0.22f, 0.45f);
    VfxKit.Rafaga(pies + new Vector3(0f, VfxKit.Cas * 0.1f, 0f), color, acento, 8, new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, horizontal = true, radio = 0.45f, velMin = -0.3f, velMax = -0.1f,
      tamMin = 0.016f, tamMax = 0.036f, vidaMin = 0.6f, vidaMax = 0.9f, alphaPico = 0.75f, ascenso = 0.5f
    }, 0.1f);
  }

  // ------------------------------------------------------------------ rayos y marcas

  /// <summary>Rayo: se carga un destello en el emisor y revienta una onda en el objetivo.</summary>
  public static void Rayo(Unidad emisor, Unidad objetivo, Color color, Color acento)
  {
    if (objetivo == null) { return; }

    float cas = VfxKit.Cas;
    if (emisor != null)
    {
      Vector3 origen = VfxKit.PuntoSalida(emisor);
      VfxKit.AnilloVertical(origen, color, 0.7f, 0.1f, 0.25f, 0.28f);
      VfxKit.Destello(origen, acento, 0.1f, 0.5f, 0.3f, 0.3f);
    }

    Vector3 destino = VfxKit.PuntoEntrada(objetivo);
    VfxKit.AnilloVertical(destino, color, 0.15f, 0.9f, 0.35f, 0.3f, 0.1f);
    VfxKit.Destello(destino, acento, 0.15f, 0.65f, 0.35f, 0.32f, 0.1f);
    VfxKit.AnilloSuelo(VfxKit.Pies(objetivo), color, 0.2f, 0.9f, 0.45f, 0.2f, 0.12f);
    VfxKit.Rafaga(destino, color, acento, 6, new VfxKit.Particulas
    {
      radio = 0.08f, velMin = 0.3f, velMax = 1.0f, tamMin = 0.016f, tamMax = 0.036f,
      vidaMin = 0.3f, vidaMax = 0.6f, gravedad = 0.5f, alphaPico = 0.8f
    }, 0.1f);
  }

  public static void RayoZarkil(Unidad emisor, Unidad objetivo)
  {
    Rayo(emisor, objetivo, RojoZarkil, Hueso);
      if(emisor!=null && objetivo!=null)
      {
        bool mando=emisor.GetComponent<IARayoZarkilComandante>()!=null;
        VfxKit.AnilloVertical(VfxKit.Pecho(objetivo,.58f),mando?ColorBrasa:RojoZarkil,.67f,.08f,.21f,.44f);
        VfxKit.Destello(VfxKit.PuntoSalida(emisor),Hueso,.08f,.39f,.17f,.19f);
      }
  }

  public static void RayoNecrotico(Unidad emisor, Unidad objetivo)
  {
    Rayo(emisor, objetivo, Necro, NecroVerde);
    if(objetivo!=null){
      Vector3 marca=VfxKit.Pecho(objetivo,.58f);
      VfxKit.AnilloVertical(marca,Necro,.52f,.055f,.2f,.49f);
      VfxKit.Destello(marca,NecroVerde,.08f,.46f,.13f,.4f,.14f);
    }
  }

  /// <summary>Marca ominosa sobre la victima: aro rojo que se cierra y motas que caen como ceniza.</summary>
  public static void Marca(Unidad objetivo)
  {
    if (objetivo == null) { return; }

    Vector3 pies = VfxKit.Pies(objetivo);
    Vector3 cabeza = VfxKit.Pecho(objetivo, 0.95f);
    VfxKit.AnilloSuelo(pies, RojoZarkil, 1.2f, 0.5f, 0.55f, 0.28f);
      VfxKit.Destello(cabeza,ColorBrasa,.04f,.32f,.2f,.34f,.38f);
    VfxKit.AnilloVertical(cabeza, RojoZarkil, 0.7f, 0.2f, 0.5f, 0.24f, 0.1f);
    VfxKit.Rafaga(cabeza, RojoZarkil, SangreOscura, 5, new VfxKit.Particulas
    {
      radio = 0.2f, velMin = 0.02f, velMax = 0.1f, tamMin = 0.016f, tamMax = 0.034f,
      vidaMin = 0.7f, vidaMax = 1.1f, gravedad = 0.2f, alphaPico = 0.7f
    }, 0.1f);
  }

  /// <summary>Liturgia de putrefaccion: un velo violeta cae sobre el objetivo y motas enfermizas descienden.</summary>
  public static void Liturgia(Unidad objetivo)
  {
    if (objetivo == null) { return; }

    Vector3 pies = VfxKit.Pies(objetivo);
    Vector3 cabeza = VfxKit.Pecho(objetivo, 1.0f);
    float esc = VfxKit.Esc(objetivo);
    VfxKit.Columna(pies, Necro, 0.6f * esc, 1.4f * esc, 0.9f, 0.16f);
    VfxKit.AnilloVertical(cabeza,NecroVerde,.09f,.49f,.32f,.34f,.1f);
    VfxKit.AnilloSuelo(pies,Necro,.68f,.19f,.32f,.4f,.27f);
    VfxKit.AnilloSuelo(pies, Necro, 0.3f, 1.0f * esc, 0.7f, 0.24f);
    VfxKit.Humo(cabeza, Necro, 3, 0.15f, 0.16f, 0.28f, 0.25f, 0.05f, 0.1f);
    VfxKit.Rafaga(cabeza, NecroVerde, Necro, 6, new VfxKit.Particulas
    {
      radio = 0.18f, velMin = 0.02f, velMax = 0.1f, tamMin = 0.016f, tamMax = 0.034f,
      vidaMin = 0.7f, vidaMax = 1.1f, gravedad = 0.5f, alphaPico = 0.75f
    }, 0.1f);
  }

  /// <summary>Oracion del Predicador: luz fria que se alza del suelo del predicador.</summary>
  public static void Oracion(Unidad emisor)
  {
    if (emisor == null) { return; }

    Vector3 pies = VfxKit.Pies(emisor);
    VfxKit.AnilloSuelo(pies, Necro, 0.3f, 1.4f, 0.7f, 0.26f);
    VfxKit.AnilloSuelo(pies,NecroVerde,1.28f,.08f,.54f,.33f,.06f);
    VfxKit.Destello(VfxKit.Pecho(emisor,.85f),NecroVerde,.09f,.43f,.16f,.44f,.57f);
    VfxKit.Columna(pies, Necro, 0.55f, 1.3f, 0.8f, 0.16f, 0.1f);
    VfxKit.Rafaga(pies + new Vector3(0f, VfxKit.Cas * 0.1f, 0f), NecroVerde, Necro, 6, new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, horizontal = true, radio = 0.3f, velMin = 0.03f, velMax = 0.1f,
      tamMin = 0.016f, tamMax = 0.034f, vidaMin = 0.6f, vidaMax = 1.0f, alphaPico = 0.7f, ascenso = 0.7f
    }, 0.1f);
  }

  /// <summary>Casilla cubierta por el Aliento Negro: vaho oscuro violeta que se expande por el suelo.</summary>
  public static void AlientoNegro(Casilla casilla, float retraso)
  {
    if (casilla == null) { return; }

    Vector3 suelo = casilla.transform.position;
    VfxKit.AnilloSuelo(suelo, Necro, 0.2f, 1.0f, 0.7f, 0.28f, retraso);
    VfxKit.Humo(suelo + new Vector3(0f, VfxKit.Cas * 0.12f, 0f), Necro, 4, 0.22f, 0.22f, 0.4f, 0.28f, 0.1f, retraso);
    VfxKit.Rafaga(suelo, NecroVerde, Necro, 4, new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, horizontal = true, radio = 0.25f, velMin = 0.02f, velMax = 0.08f,
      tamMin = 0.016f, tamMax = 0.034f, vidaMin = 0.6f, vidaMax = 1.0f, alphaPico = 0.7f, ascenso = 0.4f
    }, retraso);
  }

  /// <summary>Raices que brotan del suelo bajo el objetivo: varias puas oscuras suben en abanico.</summary>
  public static void Raices(Unidad objetivo, Color color, Color acento)
  {
    if (objetivo == null) { return; }

    float cas = VfxKit.Cas;
    Vector3 pies = VfxKit.Pies(objetivo);
    float esc = VfxKit.Esc(objetivo);
    VfxKit.AnilloSuelo(pies, acento, 0.2f, 1.0f * esc, 0.5f, 0.24f);
    for (int i = 0; i < 4; i++)
    {
      float lado = (i - 1.5f) * 0.14f * cas;
      Vector3 b = pies + new Vector3(lado, cas * 0.04f, 0f);
      Vector3 a = b + new Vector3(lado * 0.8f, cas * (0.5f + 0.1f * (i % 2)) * esc, 0f);
      VfxKit.Linea(b, a, color, 0.05f, 0.4f, 0.7f, i * 0.04f);
    }
    GulekGulVfx.PolvoYEscombros(pies, 0.4f, 0.6f);
  }

  /// <summary>Condena: un sello se cierra sobre la cabeza y motas apagadas caen.</summary>
  public static void Condena(Unidad objetivo, Color color, Color acento)
  {
    if (objetivo == null) { return; }

    Vector3 pies = VfxKit.Pies(objetivo);
    Vector3 cabeza = VfxKit.Pecho(objetivo, 1.0f);
    VfxKit.AnilloSuelo(pies, color, 1.3f, 0.45f, 0.55f, 0.28f);
    VfxKit.AnilloVertical(cabeza, color, 0.8f, 0.2f, 0.55f, 0.24f, 0.1f);
    VfxKit.Destello(cabeza, acento, 0.1f, 0.45f, 0.45f, 0.2f, 0.4f);
    VfxKit.Rafaga(cabeza, color, acento, 5, new VfxKit.Particulas
    {
      radio = 0.18f, velMin = 0.02f, velMax = 0.1f, tamMin = 0.016f, tamMax = 0.034f,
      vidaMin = 0.7f, vidaMax = 1.1f, gravedad = 0.4f, alphaPico = 0.75f
    }, 0.1f);
  }

  /// <summary>Brote de una raiz invocada en una casilla: la tierra se abre y salta.</summary>
  public static void Brote(Casilla casilla)
  {
    if (casilla == null) { return; }

    float cas = VfxKit.Cas;
    Vector3 suelo = casilla.transform.position;
    VfxKit.AnilloSuelo(suelo, SangreOscura, 0.2f, 1.1f, 0.6f, 0.3f);
    VfxKit.AnilloSuelo(suelo, Brasa, 0.15f, 0.7f, 0.5f, 0.2f, 0.1f);
    GulekGulVfx.PolvoYEscombros(suelo, 0.6f, 0.7f);
    VfxKit.Rafaga(suelo + new Vector3(0f, cas * 0.1f, 0f), Brasa, SangreOscura, 6, new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, horizontal = true, radio = 0.25f, velMin = 0.05f, velMax = 0.2f,
      tamMin = 0.02f, tamMax = 0.045f, vidaMin = 0.5f, vidaMax = 0.9f, alphaPico = 0.8f, ascenso = 0.6f
    });
  }

  /// <summary>Llamarada de la raiz: un rayo de brasas con humo suelto en el impacto.</summary>
  public static void Llamarada(Unidad emisor, Unidad objetivo)
  {
    if (objetivo == null) { return; }

    Rayo(emisor, objetivo, Brasa, Oro);
    VfxKit.Humo(VfxKit.PuntoEntrada(objetivo), SangreOscura, 3, 0.12f, 0.18f, 0.3f, 0.25f, 0.15f, 0.15f);
  }

  // ------------------------------------------------------------------ bufos propios

  /// <summary>Arma envenenada: gotas verdes caen del filo y un aro enfermizo ronda al ladron.</summary>
  public static void Envenenar(Unidad objetivo)
  {
    if (objetivo == null) { return; }

    Vector3 pies = VfxKit.Pies(objetivo);
    Vector3 mano = VfxKit.Pecho(objetivo, 0.55f);
    if(objetivo is EnemigoUnidadLadron)
    {
      mano+=new Vector3(-.18f,.11f,0f)*VfxKit.Cas;
      VfxKit.Linea(mano,mano+new Vector3(-.1f,.24f,0f)*VfxKit.Cas,Veneno,.014f,.38f,.75f,.05f);
    }
    VfxKit.AnilloSuelo(pies, Veneno, 0.25f, 0.9f, 0.55f, 0.24f);
    VfxKit.Destello(mano, Veneno, 0.1f, 0.5f, 0.4f, 0.26f);
    VfxKit.Rafaga(mano, Veneno, NecroVerde, 6, new VfxKit.Particulas
    {
      radio = 0.1f, velMin = 0.02f, velMax = 0.15f, tamMin = 0.016f, tamMax = 0.036f,
      vidaMin = 0.5f, vidaMax = 0.9f, gravedad = 1.3f, alphaPico = 0.8f
    }, 0.05f);
  }

  /// <summary>Frenesi: pulsos rojos rapidos y motas furiosas que suben.</summary>
  public static void Frenesi(Unidad objetivo)
  {
    if (objetivo == null) { return; }

    Vector3 pies = VfxKit.Pies(objetivo);
    Vector3 pecho = VfxKit.Pecho(objetivo, 0.5f);
    VfxKit.AnilloSuelo(pies, RojoZarkil, 0.3f, 1.0f, 0.4f, 0.28f);
    VfxKit.AnilloSuelo(pies, RojoZarkil, 0.3f, 1.2f, 0.4f, 0.2f, 0.18f);
    VfxKit.AnilloVertical(pecho, RojoZarkil, 0.2f, 0.9f, 0.35f, 0.18f, 0.08f);
    VfxKit.Rafaga(pies + new Vector3(0f, VfxKit.Cas * 0.1f, 0f), RojoZarkil, SangreOscura, 6, new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, horizontal = true, radio = 0.25f, velMin = 0.03f, velMax = 0.12f,
      tamMin = 0.016f, tamMax = 0.036f, vidaMin = 0.5f, vidaMax = 0.9f, alphaPico = 0.8f, ascenso = 1.0f
    }, 0.05f);
  }

  /// <summary>Debatir tacticas: un destello calido de mando sobre el grupo, con motas doradas.</summary>
  public static void Tacticas(Unidad emisor)
  {
    if (emisor == null) { return; }

    Vector3 pies = VfxKit.Pies(emisor);
    VfxKit.AnilloSuelo(pies, Oro, 0.3f, 2.2f, 0.7f, 0.22f);
    VfxKit.AnilloVertical(VfxKit.Pecho(emisor, 0.8f), Oro, 0.2f, 1.1f, 0.5f, 0.2f, 0.1f);
    VfxKit.Rafaga(VfxKit.Pecho(emisor, 0.8f), Oro, Brasa, 6, new VfxKit.Particulas
    {
      radio = 0.15f, velMin = 0.2f, velMax = 0.6f, tamMin = 0.016f, tamMax = 0.036f,
      vidaMin = 0.5f, vidaMax = 0.9f, alphaPico = 0.8f, ascenso = 0.3f
    }, 0.1f);
  }
}
