using UnityEngine;

/// <summary>
/// VFX procedurales sutiles de ataques enemigos genericos (tiradas de ataque). Cada estilo define color y forma
/// del golpe; los fallos muestran una version tenue y parcial.
/// resultado: -1 pifia, 0 fallo, 1 roce, 2 golpe, 3 critico.
/// </summary>
public static class EnemigoVfx
{
  // La textura de línea mide 128 x 16. Pasar el grosor en unidades de casilla.
  private static void Trazo(Vector3 a, Vector3 b, Color color, float grosor, float duracion, float alpha, float retraso=0f)
  {
    var rect=VfxKit.ObtenerSpriteLinea().rect;
    VfxKit.Linea(a,b,color,grosor*rect.width/rect.height,Mathf.Max(.16f,duracion),alpha,retraso);
  }

  public enum Estilo
  {
    Mordida, MordidaArdiente, Garra, GarraCorrupta, GarraEspectral, GarraPesada,
    Mazo, Empujon, Alabarda, Hoz, Hacha, Espada, Lanza, Baston, Picotazo, Saeta, Acido, RaizFuego, Sangre,
    Daga, GarraHielo, GarraZarkil, GarraBestia, Espectral, Fatuo, Latigo, Vaina, Lengua
  }

  private static readonly Color Hueso = new Color(0.95f, 0.92f, 0.85f);
  private static readonly Color Sangre = new Color(0.82f, 0.14f, 0.16f);
  private static readonly Color SangreOscura = new Color(0.3f, 0.05f, 0.07f);
  private static readonly Color Acero = new Color(0.84f, 0.88f, 0.95f);
  private static readonly Color Polvo = new Color(0.62f, 0.58f, 0.52f);
  private static readonly Color Brasa = new Color(1f, 0.55f, 0.2f);
  private static readonly Color Corrupto = new Color(0.58f, 0.85f, 0.38f);
  private static readonly Color CorruptoOscuro = new Color(0.3f, 0.12f, 0.4f);
  private static readonly Color Espectro = new Color(0.72f, 0.9f, 1f);
  private static readonly Color EspectroProfundo = new Color(0.35f, 0.55f, 1f);
  private static readonly Color Arcano = new Color(0.65f, 0.45f, 1f);
  private static readonly Color Madera = new Color(0.58f, 0.42f, 0.26f);
  private static readonly Color AcidoVerde = new Color(0.55f, 0.95f, 0.3f);
  private static readonly Color Hielo = new Color(0.7f, 0.9f, 1f);
  private static readonly Color Hoja = new Color(0.45f, 0.75f, 0.3f);
  private static readonly Color Rosado = new Color(0.9f, 0.45f, 0.5f);

  private static float Fuerza(int resultado)
  {
    return resultado >= 3 ? 1.3f : (resultado == 1 ? 0.65f : 1f);
  }

  public static void Golpe(Estilo estilo, Unidad atacante, Unidad objetivo, int resultado)
  {
    if (objetivo == null) { return; }

    float cas = VfxKit.Cas;
    float esc = VfxKit.Esc(objetivo);
    float frente = VfxKit.Frente(atacante);
    Vector3 pecho = VfxKit.Pecho(objetivo, 0.5f);
    Vector3 pies = VfxKit.Pies(objetivo);

    if (resultado <= 0)
    {
      if (estilo == Estilo.Lengua || (estilo == Estilo.Mordida && atacante != null &&
          atacante.GetComponent<IAGarraZarkilever>() != null))
      {
        // El fallo pasa de largo, sin marca, sangre ni corte sobre la víctima.
        Vector3 borde = pecho + Vector3.right * (frente * cas * .34f);
        VfxKit.Rafaga(borde, estilo == Estilo.Lengua ? Rosado : Hueso, Hueso, 3,
          new VfxKit.Particulas { radio = .04f, velMin = .22f, velMax = .52f, tamMin = .012f, tamMax = .024f,
            vidaMin = .16f, vidaMax = .28f, gravedad = .9f, alphaPico = .55f });
        return;
      }
      Fallo(estilo, pecho, frente, cas);
      return;
    }

    float k = Fuerza(resultado);
    switch (estilo)
    {
      case Estilo.Mordida:
        if (atacante != null && atacante.GetComponent<IAGarraZarkilever>() != null)
        {
          // Dos filas de colmillos convergen sobre el mismo punto que marcó la lengua.
          float r = cas * esc * .24f * k;
          for (int lado = -1; lado <= 1; lado += 2)
          {
            for (int d = -1; d <= 1; d++)
            {
              Vector3 raiz = pecho + new Vector3(frente * d * .62f, lado * (d == 0 ? 1f : .78f), 0) * r;
              Vector3 punta = pecho + new Vector3(frente * (d * .51f + .19f), lado * .08f, 0) * r;
              Trazo(raiz, punta, Hueso, d == 0 ? .046f : .032f, .17f, .92f, (d + 1) * .022f);
            }
          }
          VfxKit.Destello(pecho, Sangre, .06f, .36f * k, .19f, .42f, .055f);
          VfxKit.Rafaga(pecho, Sangre, SangreOscura, Mathf.RoundToInt(5 * k),
            new VfxKit.Particulas { radio = .06f, velMin = .35f, velMax = .95f, gravedad = 1.6f, vidaMin = .22f, vidaMax = .42f }, .055f);
          break;
        }
        if(atacante!=null && (atacante.GetComponent<IAMordidaVagranilo>()!=null || atacante.GetComponent<IAMordidaVagraniloMayor>()!=null)){
          bool mayor=atacante.GetComponent<IAMordidaVagraniloMayor>()!=null;
          Mordida(pecho,frente,cas,esc,k*(mayor?1.2f:.9f),Hueso,Sangre,Chirrido_,mayor?5:3);
          VfxKit.Destello(pecho,Chirrido_,.055f,.26f*k,.13f,.23f);
          break;
        }
        if(atacante!=null && atacante.GetComponent<IAMordidaPerroAdiestrado>()!=null)
        {
          Vector3 bajo=pecho-Vector3.up*.13f*cas;
          Mordida(bajo,frente,cas,esc,k,Hueso,Sangre,SangreOscura,3);
          VfxKit.Rafaga(VfxKit.Pies(atacante),Polvo,Madera,5,new VfxKit.Particulas{radio=.15f,velMin=.2f,velMax=.57f,tamMin=.01f,tamMax=.034f,vidaMin=.16f,vidaMax=.3f,alphaPico=.57f});
          break;
        }
        Mordida(pecho, frente, cas, esc, k, Hueso, Sangre, SangreOscura, 4);
        break;
      case Estilo.MordidaArdiente:
        if(atacante!=null && atacante.GetComponent<IAMordiscoArdiente>()!=null)
          VfxKit.AnilloVertical(pecho,Brasa,.32f,.06f,.26f,.55f);
        Mordida(pecho, frente, cas, esc, k, Brasa, Brasa, SangreOscura, 2);
        VfxKit.Rafaga(pecho, Brasa, Hueso, Mathf.RoundToInt(5 * k), new VfxKit.Particulas { radio = 0.08f, velMin = 0.3f, velMax = 0.9f, tamMin = 0.02f, tamMax = 0.04f, vidaMin = 0.4f, vidaMax = 0.7f, alphaPico = 0.8f, ascenso = 0.4f, gravedad = -0.05f });
        break;
      case Estilo.Garra:
        if(atacante!=null && atacante.GetComponent<GarraCanibalKaleTav>()!=null)
          VfxKit.Destello(pecho,Sangre,.05f,.43f,.15f,.24f,.46f);
        if(atacante!=null && atacante.GetComponent<IAGarraDevorador>()!=null)
        {
          Garras(pecho,frente,cas,esc,k,4,Hueso,CorruptoOscuro,4,Sangre,Corrupto);
          break;
        }
        Garras(pecho, frente, cas, esc, k, 3, Hueso, Sangre, 4, Sangre, SangreOscura);
        break;
      case Estilo.GarraCorrupta:
        if(atacante!=null && atacante.GetComponent<IAGarraGuerreroCorrompido>()!=null)
        {
          Garras(pecho,frente,cas,esc,k*1.18f,4,AcidoVerde,CorruptoOscuro,5,Corrupto,Hueso);
          VfxKit.AnilloSuelo(pies,Corrupto,.14f,.78f,.23f,.34f);
          break;
        }
        Garras(pecho, frente, cas, esc, k, 3, Corrupto, CorruptoOscuro, 5, Corrupto, CorruptoOscuro);
        break;
      case Estilo.GarraEspectral:
        if(atacante!=null && atacante.GetComponent<IAGarraEspectral>()!=null)
          VfxKit.Destello(pecho,Espectro,.045f,.31f,.13f,.22f,.42f);
        Garras(pecho, frente, cas, esc, k, 3, Espectro, EspectroProfundo, 4, Espectro, EspectroProfundo);
        break;
      case Estilo.GarraPesada:
        if(atacante!=null && atacante.GetComponent<IAGarraOsoEspectral>()!=null)
          VfxKit.Destello(pecho,Espectro,.045f,.57f,.13f,.22f,.42f);
        Garras(pecho, frente, cas, esc, k * 1.25f, 3, Espectro, EspectroProfundo, 5, Espectro, EspectroProfundo);
        GulekGulVfx.SacudirCamara(0.06f * k, 0.07f);
        break;
      case Estilo.Mazo:
        if(atacante!=null && atacante.GetComponent<IAGolpeMazoKadryn>()!=null){
          VfxKit.AnilloVertical(pecho,Acero,.06f,.45f,.2f,.38f);
          VfxKit.Destello(pecho,Corrupto,.075f,.39f*k,.15f,.35f);
        }
        if(atacante is EnemigoUnidadRufianMazo)
        {
          Vector3 alto=pecho+new Vector3(-frente*.20f,.34f,0f)*cas;
          Trazo(alto,pecho,Polvo,.067f,.12f,.67f,.025f);
          VfxKit.Destello(pecho,Hueso,.11f,.62f*k,.18f,.24f);
        }
        Contundente(pies, pecho, k, 1f);
        break;
      case Estilo.Empujon:
        if(atacante!=null && atacante.GetComponent<IAEmpujonRufian>()!=null)
        {
          VfxKit.Rafaga(pies,Polvo,Madera,7,new VfxKit.Particulas {radio=.18f,velMin=.19f,velMax=.69f,tamMin=.017f,tamMax=.043f,vidaMin=.2f,vidaMax=.42f,alphaPico=.68f});
        }
        Trazo(pecho + new Vector3(-frente * cas * 0.5f, cas * 0.08f, 0f), pecho + new Vector3(frente * cas * 0.1f, cas * 0.08f, 0f), Polvo, 0.05f, 0.25f, 0.3f);
        Trazo(pecho + new Vector3(-frente * cas * 0.45f, -cas * 0.1f, 0f), pecho + new Vector3(frente * cas * 0.1f, -cas * 0.1f, 0f), Polvo, 0.05f, 0.25f, 0.3f);
        VfxKit.AnilloSuelo(pies, Polvo, 0.2f, 0.8f * k, 0.4f, 0.2f);
        GulekGulVfx.PolvoYEscombros(pies, 0.35f * k, 0.5f);
        break;
      case Estilo.Alabarda:
        if(atacante!=null && atacante.GetComponent<IAGolpeAlabarda>()!=null){
          Trazo(pecho-Vector3.right*frente*cas*.55f,pecho,Hueso,.028f,.11f,.68f);
          VfxKit.Destello(pecho,Acero,.03f,.33f*k,.11f,.33f);
          break;
        }
        Tajo(pecho, frente, cas, esc, k, Acero, Acero, 0.75f, 0.034f);
        break;
      case Estilo.Hoz:
        if(atacante!=null && atacante.GetComponent<IACorteHozEfigie>()!=null)
          VfxKit.AnilloVertical(pecho,Espectro,.38f,.08f,.24f,.39f);
        Tajo(pecho, frente, cas, esc, k, Espectro, Hueso, 0.95f, 0.04f);
        break;
      case Estilo.Hacha:
        Tajo(pecho, frente, cas, esc, k, Acero, Hueso, 0.7f, 0.044f);
        Contundente(pies, pecho, k * 0.7f, 0.6f);
        break;
      case Estilo.Espada:
        if(atacante is EnemigoUnidadRufianEspadachin)
        {
          Vector3 eje=new Vector3(frente*.38f,-.32f,0f)*cas;
          Trazo(pecho-eje,pecho+eje,new Color(.28f,.14f,.10f),.052f,.15f,.64f,.028f);
          Trazo(pecho-eje*.86f,pecho+eje*.92f,Hueso,.021f,.115f,.96f,.022f);
          VfxKit.Destello(pecho,Acero,.12f,.44f*k,.14f,.18f);
          break;
        }
        Tajo(pecho, frente, cas, esc, k, Acero, Acero, 0.65f, 0.03f);
        break;
      case Estilo.Lanza:
        Estocada(pecho, frente, cas, k, Madera, Acero);
        break;
      case Estilo.Baston:
        VfxKit.Destello(pecho, Arcano, 0.15f, 0.55f * k, 0.25f, 0.3f);
        VfxKit.Rafaga(pecho, Arcano, Hueso, Mathf.RoundToInt(5 * k), new VfxKit.Particulas { radio = 0.07f, velMin = 0.4f, velMax = 1.0f, tamMin = 0.018f, tamMax = 0.04f, vidaMin = 0.3f, vidaMax = 0.5f, alphaPico = 0.8f });
        break;
      case Estilo.Picotazo:
        Trazo(pecho + new Vector3(-frente * cas * 0.1f, cas * 0.3f, 0f), pecho + new Vector3(frente * cas * 0.05f, -cas * 0.05f, 0f), Hueso, 0.04f, 0.18f, 0.7f);
        VfxKit.Rafaga(pecho, Hueso, Sangre, 3, new VfxKit.Particulas { radio = 0.05f, velMin = 0.3f, velMax = 0.8f, tamMin = 0.015f, tamMax = 0.03f, vidaMin = 0.25f, vidaMax = 0.45f, gravedad = 1.2f, alphaPico = 0.8f });
        break;
      case Estilo.Saeta:
        if(atacante!=null && atacante.GetComponent<IAArqueroVengador>()!=null)
        {
          Vector3 pista=new Vector3(frente*.57f,-.082f,0f)*cas;
          Trazo(pecho-pista,pecho,Corrupto,.025f,.12f,.69f);
          VfxKit.AnilloVertical(pecho,CorruptoOscuro,.055f,.32f,.14f,.35f);
        }
        if(atacante!=null && atacante.GetComponent<IABallestaRufian>()!=null)
        {
          Vector3 rastro=new Vector3(frente*.38f,-.04f,0f)*cas;
          Trazo(pecho-rastro,pecho,Hueso,.018f,.092f,.82f,.025f);
          VfxKit.Destello(pecho,Acero,.08f,.41f*k,.12f,.14f);
        }
        VfxKit.Destello(pecho, Hueso, 0.1f, 0.4f * k, 0.18f, 0.3f);
        VfxKit.Rafaga(pecho, Madera, Hueso, Mathf.RoundToInt(4 * k), new VfxKit.Particulas { radio = 0.05f, velMin = 0.4f, velMax = 1.1f, tamMin = 0.015f, tamMax = 0.035f, vidaMin = 0.25f, vidaMax = 0.45f, gravedad = 1.4f, alphaPico = 0.8f });
        break;
      case Estilo.Acido:
        if (atacante!=null && atacante.GetComponent<IAAlimaniaAcido>()!=null)
        {
          VfxKit.AnilloVertical(pecho,CorruptoOscuro,.09f,.41f,.23f,.49f);
          VfxKit.Destello(pecho,Hueso,.04f,.23f*k,.1f,.26f);
        }
        VfxKit.Destello(pecho, AcidoVerde, 0.15f, 0.6f * k, 0.3f, 0.3f);
        VfxKit.AnilloSuelo(pies, AcidoVerde, 0.2f, 0.8f * k, 0.5f, 0.2f);
        VfxKit.Rafaga(pecho, AcidoVerde, CorruptoOscuro, Mathf.RoundToInt(6 * k), new VfxKit.Particulas { radio = 0.08f, velMin = 0.3f, velMax = 0.9f, tamMin = 0.02f, tamMax = 0.045f, vidaMin = 0.35f, vidaMax = 0.6f, gravedad = 1.4f, alphaPico = 0.8f });
        break;
      case Estilo.RaizFuego:
        VfxKit.Destello(pecho, Brasa, 0.2f, 0.7f * k, 0.3f, 0.3f);
        VfxKit.AnilloSuelo(pies, Brasa, 0.2f, 0.9f * k, 0.5f, 0.22f);
        VfxKit.Rafaga(pies + new Vector3(0f, cas * 0.1f, 0f), Brasa, Hueso, Mathf.RoundToInt(7 * k), new VfxKit.Particulas { forma = ParticleSystemShapeType.Circle, horizontal = true, radio = 0.15f, velMin = 0.05f, velMax = 0.2f, tamMin = 0.02f, tamMax = 0.05f, vidaMin = 0.5f, vidaMax = 0.9f, alphaPico = 0.85f, ascenso = 0.9f, gravedad = -0.05f });
        break;
      case Estilo.Sangre:
        if(atacante!=null && atacante.GetComponent<IADevorarSangre>()!=null)
        {
          VfxKit.AnilloVertical(pecho,SangreOscura,.53f,.065f,.25f,.6f);
          VfxKit.Destello(pecho,Sangre,.045f,.32f*k,.14f,.29f);
        }
        Sangrado(atacante, pecho, k);
        break;
      case Estilo.Daga:
        if(atacante is EnemigoUnidadLadron)
        {
          Color tono=atacante.TieneBuffNombre("Arma Envenenada") ? new Color(.66f,.81f,.28f) : Hueso;
          Vector3 sesgo=new Vector3(frente*.28f,.12f,0f)*cas;
          Trazo(pecho-sesgo,pecho+sesgo,tono,.023f,.13f,.93f,.03f);
          VfxKit.Destello(pecho,tono,.09f,.35f*k,.15f,.19f);
          break;
        }
        if(atacante is EnemigoUnidadRufianEspadachin)
        {
          Vector3 rasante=new Vector3(frente*.24f,.022f,0f)*cas;
          Trazo(pecho-rasante,pecho+rasante,Hueso,.018f,.11f,.88f,.025f);
          VfxKit.Destello(pecho,Acero,.07f,.38f*k,.12f,.17f);
          break;
        }
        // Dos cortes cortos y rapidos, en cruz.
        Tajo(pecho, frente, cas, esc, k * 0.7f, Acero, Acero, 0.5f, 0.026f);
        Trazo(pecho + new Vector3(-frente * cas * 0.12f, -cas * 0.12f, 0f), pecho + new Vector3(frente * cas * 0.14f, cas * 0.1f, 0f), Acero, 0.02f, 0.16f, 0.85f, 0.06f);
        break;
      case Estilo.GarraHielo:
        Garras(pecho, frente, cas, esc, k * 1.15f, 3, Hielo, Hielo, 0, Hielo, Hielo);
        VfxKit.Rafaga(pecho, Hielo, Hueso, Mathf.RoundToInt(6 * k), new VfxKit.Particulas { radio = 0.09f, velMin = 0.3f, velMax = 1.0f, tamMin = 0.014f, tamMax = 0.032f, vidaMin = 0.3f, vidaMax = 0.55f, gravedad = 0.8f, alphaPico = 0.85f });
        break;
      case Estilo.GarraZarkil:
        if (SecuenciaNPC.De(atacante)!=null)
        {
          bool pesado=atacante.GetComponent<GarraZarkilGuerrero>()!=null;
          Garras(pecho, frente, cas, esc, k, pesado?4:3, Hueso, RojoOminoso, 3, RojoOminoso, SangreOscura);
          VfxKit.Destello(pecho,RojoOminoso,.07f,(pesado?.48f:.31f)*k,.16f,.25f);
          break;
        }
        Garras(pecho, frente, cas, esc, k, 2, Hueso, RojoOminoso, 4, RojoOminoso, SangreOscura);
        break;
      case Estilo.GarraBestia:
        Garras(pecho, frente, cas, esc, k * 1.2f, 3, Hueso, Polvo, 3, Sangre, SangreOscura);
        VfxKit.Humo(pies + new Vector3(0f, cas * 0.1f, 0f), Polvo, 2, 0.2f, 0.18f, 0.3f, 0.22f, 0.08f);
        GulekGulVfx.SacudirCamara(0.04f * k, 0.06f);
        break;
      case Estilo.Espectral:
        if(atacante!=null && atacante.GetComponent<GolpeEspectroBosque>()!=null){
          Garras(pecho,frente,cas,esc,k,3,Espectro,EspectroProfundo,3,Espectro,Hueso);
          VfxKit.AnilloVertical(pecho,Espectro,.13f,.52f,.21f,.36f);
          break;
        }
        // Un lamento etereo: velo que se abre y motas azules que ascienden.
        VfxKit.Destello(pecho, Espectro, 0.2f, 0.75f * k, 0.38f, 0.28f);
        Trazo(pecho + new Vector3(-frente * cas * 0.3f, cas * 0.12f, 0f), pecho + new Vector3(frente * cas * 0.2f, -cas * 0.1f, 0f), Espectro, 0.05f, 0.32f, 0.55f);
        VfxKit.Rafaga(pecho, Espectro, EspectroProfundo, Mathf.RoundToInt(6 * k), new VfxKit.Particulas { radio = 0.1f, velMin = 0.1f, velMax = 0.4f, tamMin = 0.016f, tamMax = 0.036f, vidaMin = 0.5f, vidaMax = 0.9f, alphaPico = 0.75f, ascenso = 0.35f, gravedad = -0.05f });
        break;
      case Estilo.Fatuo:
        // Una llamarada fria que se desvanece.
        VfxKit.Destello(pecho, new Color(0.55f, 1f, 0.85f), 0.15f, 0.65f * k, 0.3f, 0.32f);
        VfxKit.Destello(pecho + new Vector3(0f, cas * 0.15f, 0f), Espectro, 0.1f, 0.35f * k, 0.4f, 0.28f, 0.05f, 1.5f);
        VfxKit.Rafaga(pecho, new Color(0.55f, 1f, 0.85f), Espectro, Mathf.RoundToInt(5 * k), new VfxKit.Particulas { radio = 0.08f, velMin = 0.05f, velMax = 0.25f, tamMin = 0.016f, tamMax = 0.034f, vidaMin = 0.5f, vidaMax = 0.9f, alphaPico = 0.8f, ascenso = 0.5f, gravedad = -0.05f });
        break;
      case Estilo.Latigo:
        if(atacante!=null && atacante.GetComponent<GolpeEnredadera>()!=null){
          VfxKit.AnilloSuelo(pies,Hoja,.78f,.09f,.38f,.53f);
          VfxKit.Destello(pecho,Espectro,.05f,.33f*k,.16f,.28f);
        }
        if(atacante!=null && atacante.GetComponent<AtaqueRaiz>()!=null){
          VfxKit.AnilloSuelo(pies,Hoja,.6f,.14f,.25f,.47f);
          VfxKit.Destello(pecho,Hoja,.04f,.29f*k,.13f,.33f);
        }
        // Latigazo de liana: dos tramos que se doblan y hojas que saltan.
        {
          Vector3 a = pecho + new Vector3(-frente * cas * 0.55f, cas * 0.3f, 0f);
          Vector3 m = pecho + new Vector3(-frente * cas * 0.1f, cas * 0.18f, 0f);
          Vector3 b = pecho + new Vector3(frente * cas * 0.2f, -cas * 0.08f, 0f);
          Trazo(a, m, Hoja, 0.055f, 0.26f, 0.7f);
          Trazo(m, b, Hoja, 0.04f, 0.24f, 0.85f, 0.05f);
          VfxKit.Destello(b, Hoja, 0.1f, 0.4f * k, 0.22f, 0.25f, 0.06f);
          VfxKit.Rafaga(b, Hoja, Madera, Mathf.RoundToInt(5 * k), new VfxKit.Particulas { radio = 0.08f, velMin = 0.3f, velMax = 0.9f, tamMin = 0.02f, tamMax = 0.042f, vidaMin = 0.4f, vidaMax = 0.7f, gravedad = 0.6f, alphaPico = 0.8f }, 0.06f);
        }
        break;
      case Estilo.Vaina:
        // Vaina que revienta: nube de esporas verdes.
        VfxKit.Destello(pecho, AcidoVerde, 0.15f, 0.6f * k, 0.3f, 0.28f);
        VfxKit.Humo(pecho, Hoja, 3, 0.12f, 0.16f, 0.28f, 0.3f, 0.12f);
        VfxKit.Rafaga(pecho, AcidoVerde, Hoja, Mathf.RoundToInt(8 * k), new VfxKit.Particulas { radio = 0.1f, velMin = 0.1f, velMax = 0.5f, tamMin = 0.012f, tamMax = 0.028f, vidaMin = 0.6f, vidaMax = 1.0f, alphaPico = 0.8f, ascenso = 0.15f });
        break;
      case Estilo.Lengua:
        // La lengua ya está en el atlas. Solo dibujar la saliva al tocar el pecho.
        VfxKit.Destello(pecho, Rosado, .04f, .28f * k, .14f, .46f);
        VfxKit.AnilloVertical(pecho, Rosado, .06f, .36f * k, .23f, .52f);
        VfxKit.Rafaga(pecho, Rosado, Hueso, Mathf.RoundToInt(7 * k),
          new VfxKit.Particulas { radio = .045f, velMin = .32f, velMax = .92f, tamMin = .014f, tamMax = .034f,
            vidaMin = .21f, vidaMax = .43f, gravedad = 1.45f, alphaPico = .86f });
        break;
    }
  }

  public static void ConsumirSaboreado(Unidad presa, Unidad zarkilever)
  {
    if (presa == null || zarkilever == null) return;
    // El mismo aro de Saborear se contrae y reaparece sobre el que se cura.
    VfxKit.AnilloVertical(VfxKit.Pecho(presa), Rosado, .42f, .06f, .18f, .65f, .08f);
    VfxKit.AnilloVertical(VfxKit.Pecho(zarkilever), Rosado, .06f, .46f, .28f, .55f, .26f);
  }

  // ------------------------------------------------------------------ piezas reutilizables

  private static void Fallo(Estilo estilo, Vector3 pecho, float frente, float cas)
  {
    Color c = estilo == Estilo.GarraEspectral || estilo == Estilo.GarraPesada || estilo == Estilo.Espectral || estilo == Estilo.Fatuo ? Espectro
      : estilo == Estilo.GarraHielo ? Hielo
      : estilo == Estilo.GarraCorrupta || estilo == Estilo.Acido || estilo == Estilo.Vaina || estilo == Estilo.Latigo ? Corrupto
      : estilo == Estilo.MordidaArdiente || estilo == Estilo.RaizFuego ? Brasa
      : estilo == Estilo.GarraZarkil ? RojoOminoso
      : Acero;
    // Un tajo corto que pasa de largo y dos chispas.
    Vector3 a = pecho + new Vector3(-frente * cas * 0.3f, cas * 0.2f, 0f);
    Vector3 b = pecho + new Vector3(frente * cas * 0.05f, cas * 0.05f, 0f);
    Trazo(a, b, c, 0.025f, 0.15f, 0.38f);
    VfxKit.Rafaga(b, c, Hueso, 2, new VfxKit.Particulas { radio = 0.04f, velMin = 0.3f, velMax = 0.7f, tamMin = 0.012f, tamMax = 0.026f, vidaMin = 0.2f, vidaMax = 0.35f, gravedad = 1f, alphaPico = 0.6f });
  }

  /// <summary>Dientes que se cierran sobre el objetivo.</summary>
  private static void Mordida(Vector3 pecho, float frente, float cas, float esc, float k, Color colorDiente, Color gota, Color gotaOscura, int gotas)
  {
    float lado = cas * 0.3f * esc * k;
    Vector3 centro = pecho + new Vector3(frente * cas * 0.02f, 0f, 0f);
    Trazo(centro + new Vector3(-frente * lado * 0.4f, lado, 0f), centro + new Vector3(frente * lado * 0.2f, lado * 0.1f, 0f), colorDiente, 0.04f, 0.2f, 0.8f);
    Trazo(centro + new Vector3(-frente * lado * 0.4f, -lado, 0f), centro + new Vector3(frente * lado * 0.2f, -lado * 0.1f, 0f), colorDiente, 0.04f, 0.2f, 0.8f);
    VfxKit.Destello(centro, colorDiente, 0.1f, 0.4f * k, 0.18f, 0.25f);
    VfxKit.Rafaga(centro, gota, gotaOscura, Mathf.RoundToInt(gotas * k), new VfxKit.Particulas { radio = 0.06f, velMin = 0.3f, velMax = 0.9f, tamMin = 0.02f, tamMax = 0.04f, vidaMin = 0.3f, vidaMax = 0.55f, gravedad = 1.5f, alphaPico = 0.75f });
  }

  /// <summary>Tres zarpazos paralelos en diagonal.</summary>
  private static void Garras(Vector3 pecho, float frente, float cas, float esc, float k, int cantidad, Color nucleo, Color halo, int gotas, Color gota, Color gotaOscura)
  {
    float largo = cas * 0.5f * esc * k;
    for (int i = 0; i < cantidad; i++)
    {
      float d = (i - (cantidad - 1) * 0.5f) * cas * 0.11f;
      Vector3 a = pecho + new Vector3(-frente * largo * 0.55f + d * 0.5f, largo * 0.55f + d, 0f);
      Vector3 b = pecho + new Vector3(frente * largo * 0.55f + d * 0.5f, -largo * 0.55f + d, 0f);
      float retraso = i * 0.035f;
      Trazo(a, b, halo, 0.07f, 0.28f, 0.3f, retraso);
      Trazo(a, b, nucleo, 0.028f, 0.22f, 0.95f, retraso);
    }
    VfxKit.Destello(pecho, nucleo, 0.15f, 0.5f * k, 0.22f, 0.2f);
    VfxKit.Rafaga(pecho, gota, gotaOscura, Mathf.RoundToInt(gotas * k), new VfxKit.Particulas { radio = 0.08f, velMin = 0.3f, velMax = 1.0f, tamMin = 0.02f, tamMax = 0.042f, vidaMin = 0.3f, vidaMax = 0.55f, gravedad = 1.4f, alphaPico = 0.75f });
  }

  /// <summary>Un tajo diagonal con halo, para armas de filo.</summary>
  private static void Tajo(Vector3 pecho, float frente, float cas, float esc, float k, Color halo, Color nucleo, float largoCas, float grosor)
  {
    float l = cas * largoCas * esc * k * 0.5f;
    Vector3 a = pecho + new Vector3(-frente * l * 0.7f, l, 0f);
    Vector3 b = pecho + new Vector3(frente * l * 0.7f, -l, 0f);
    Trazo(a, b, halo, grosor * 2.6f, 0.28f, 0.3f);
    Trazo(a, b, nucleo, grosor, 0.2f, 1f);
    VfxKit.Destello(pecho, nucleo, 0.12f, 0.45f * k, 0.2f, 0.25f);
    VfxKit.Rafaga(pecho, Hueso, halo, Mathf.RoundToInt(4 * k), new VfxKit.Particulas { radio = 0.06f, velMin = 0.4f, velMax = 1.1f, tamMin = 0.015f, tamMax = 0.035f, vidaMin = 0.25f, vidaMax = 0.45f, gravedad = 1.2f, alphaPico = 0.8f });
  }

  /// <summary>Golpe pesado: onda en el suelo, polvo y un temblor leve.</summary>
  private static void Contundente(Vector3 pies, Vector3 pecho, float k, float fuerzaTemblor)
  {
    VfxKit.AnilloSuelo(pies, Polvo, 0.2f, 0.95f * k, 0.45f, 0.24f);
    VfxKit.Destello(pecho, Hueso, 0.12f, 0.5f * k, 0.2f, 0.25f);
    GulekGulVfx.PolvoYEscombros(pies, 0.45f * k, 0.55f);
    GulekGulVfx.SacudirCamara(0.07f * k * fuerzaTemblor, 0.08f);
  }

  /// <summary>Estocada horizontal que cruza al objetivo.</summary>
  private static void Estocada(Vector3 pecho, float frente, float cas, float k, Color asta, Color punta)
  {
    Vector3 desde = pecho + new Vector3(-frente * cas * 0.8f * k, -cas * 0.02f, 0f);
    Vector3 hasta = pecho + new Vector3(frente * cas * 0.15f, 0f, 0f);
    Trazo(desde, hasta, asta, 0.09f, 0.24f, 0.3f);
    Trazo(desde, hasta, punta, 0.036f, 0.18f, 1f);
    VfxKit.Destello(hasta, punta, 0.1f, 0.4f * k, 0.18f, 0.3f);
    VfxKit.Rafaga(hasta, Hueso, asta, Mathf.RoundToInt(4 * k), new VfxKit.Particulas { radio = 0.05f, velMin = 0.4f, velMax = 1.1f, tamMin = 0.014f, tamMax = 0.032f, vidaMin = 0.25f, vidaMax = 0.45f, gravedad = 1.2f, alphaPico = 0.8f });
  }

  /// <summary>Drenaje: gotas rojas suben desde la victima y el atacante brilla al recibirlas.</summary>
  private static void Sangrado(Unidad atacante, Vector3 pecho, float k)
  {
    VfxKit.Destello(pecho, Sangre, 0.15f, 0.55f * k, 0.3f, 0.28f);
    VfxKit.Rafaga(pecho, Sangre, SangreOscura, Mathf.RoundToInt(6 * k), new VfxKit.Particulas { radio = 0.08f, velMin = 0.3f, velMax = 0.9f, tamMin = 0.02f, tamMax = 0.042f, vidaMin = 0.35f, vidaMax = 0.6f, gravedad = 1.3f, alphaPico = 0.8f });

    if (atacante != null)
    {
      Vector3 boca = VfxKit.Pecho(atacante, 0.5f);
      Trazo(pecho, boca, Sangre, 0.04f, 0.4f, 0.4f, 0.1f);
      VfxKit.Destello(boca, Sangre, 0.15f, 0.55f, 0.4f, 0.26f, 0.3f);
      VfxKit.Rafaga(boca, Sangre, SangreOscura, 4, new VfxKit.Particulas { radio = 0.35f, velMin = -0.8f, velMax = -0.4f, tamMin = 0.018f, tamMax = 0.036f, vidaMin = 0.3f, vidaMax = 0.5f, alphaPico = 0.7f }, 0.15f);
    }
  }
  // ------------------------------------------------------------------ habilidades sin tirada de ataque

  private static readonly Color Chirrido_ = new Color(0.9f, 0.88f, 0.62f);
  private static readonly Color Tierra = new Color(0.55f, 0.42f, 0.3f);
  private static readonly Color Plumas = new Color(0.88f, 0.94f, 1f);
  private static readonly Color RojoOminoso = new Color(0.9f, 0.18f, 0.2f);

  /// <summary>Carga del chirrido: ondas que se contraen hacia la boca durante la preparacion.</summary>
  public static void ChirridoCarga(Unidad emisor)
  {
    if (emisor == null) { return; }

    Vector3 boca = VfxKit.PuntoSalida(emisor);
    VfxKit.AnilloVertical(boca, Chirrido_, 0.9f, 0.15f, 0.5f, 0.22f);
    bool grande=emisor.GetComponent<IAChirridoMayor>()!=null;
    float fin=grande?2f:1.3f;
    VfxKit.AnilloVertical(boca,Chirrido_,grande?1.25f:.78f,.1f,.44f,.42f,fin-.44f);
    VfxKit.Destello(boca,Hueso,.05f,grande?.46f:.29f,.13f,.29f,fin-.11f);
    VfxKit.AnilloVertical(boca, Chirrido_, 0.9f, 0.15f, 0.5f, 0.16f, 0.22f);
  }

  /// <summary>Ondas de origen opcionales y un halo de recepcion, incluso si la salvacion tiene exito.</summary>
  public static void Chirrido(Unidad emisor, Unidad objetivo, bool emitirBoca = true)
  {
    if (objetivo == null) { return; }

    if (emitirBoca)
    {
      Vector3 boca = emisor != null ? VfxKit.PuntoSalida(emisor) : VfxKit.Pecho(objetivo, 0.5f);
      for (int i = 0; i < 3; i++)
      {
        VfxKit.AnilloVertical(boca, Chirrido_, 0.2f, 0.9f + 0.2f * i, 0.45f, 0.24f - 0.05f * i, i * 0.1f);
      }
    }

    Vector3 cabeza = VfxKit.Pecho(objetivo, 0.9f);
    VfxKit.AnilloVertical(cabeza, Chirrido_, 0.15f, 0.7f, 0.4f, 0.26f, 0.25f);
    VfxKit.Rafaga(cabeza, Chirrido_, Hueso, 4, new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, radio = 0.18f, velMin = 0.05f, velMax = 0.2f,
      tamMin = 0.016f, tamMax = 0.032f, vidaMin = 0.6f, vidaMax = 0.9f, alphaPico = 0.6f, ascenso = 0.1f
    }, 0.25f);
  }

  /// <summary>Casilla contaminada: charco oscuro violeta-verdoso que burbujea.</summary>
  public static void Corrupcion(Casilla casilla, float retraso)
  {
    if (casilla == null) { return; }

    Vector3 suelo = casilla.transform.position;
    VfxKit.AnilloSuelo(suelo, CorruptoOscuro, 0.2f, 1.0f, 0.7f, 0.3f, retraso);
      VfxKit.AnilloSuelo(suelo,AcidoVerde,.65f,.1f,.3f,.34f,retraso+.21f);
    VfxKit.AnilloSuelo(suelo, Corrupto, 0.15f, 0.7f, 0.6f, 0.16f, retraso + 0.1f);
    VfxKit.Humo(suelo + new Vector3(0f, VfxKit.Cas * 0.15f, 0f), CorruptoOscuro, 4, 0.2f, 0.25f, 0.45f, 0.3f, 0.1f, retraso);
    VfxKit.Rafaga(suelo, Corrupto, CorruptoOscuro, 4, new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, horizontal = true, radio = 0.25f, velMin = 0.02f, velMax = 0.08f,
      tamMin = 0.02f, tamMax = 0.04f, vidaMin = 0.6f, vidaMax = 1.0f, alphaPico = 0.7f, ascenso = 0.4f
    }, retraso);
  }

  /// <summary>Casilla vigilada por la Mirada: un aro rojo ominoso se abre en el suelo.</summary>
  public static void MiradaMasacre(Casilla casilla)
  {
    if (casilla == null) { return; }

    Vector3 suelo = casilla.transform.position;
    VfxKit.AnilloSuelo(suelo, RojoOminoso, 1.1f, 0.5f, 0.5f, 0.28f);
      VfxKit.Destello(suelo,Hueso,.05f,.38f,.16f,.21f,.35f);
    VfxKit.AnilloSuelo(suelo, SangreOscura, 0.2f, 0.9f, 0.7f, 0.3f, 0.15f);
    VfxKit.Rafaga(suelo, RojoOminoso, SangreOscura, 3, new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, horizontal = true, radio = 0.2f, velMin = 0.02f, velMax = 0.08f,
      tamMin = 0.016f, tamMax = 0.032f, vidaMin = 0.6f, vidaMax = 1.0f, alphaPico = 0.7f, ascenso = 0.4f
    });
  }

  /// <summary>Trampa armada con restos: polvo y astillas, sin brillo magico.</summary>
  public static void TrampaImprovisada(Casilla casilla, float retraso)
  {
    if (casilla == null) { return; }

    Vector3 suelo = casilla.transform.position;
    VfxKit.AnilloSuelo(suelo, Tierra, 0.15f, 0.75f, 0.4f, 0.2f, retraso);
    VfxKit.Rafaga(suelo + new Vector3(0f, VfxKit.Cas * 0.1f, 0f), Madera, Tierra, 5, new VfxKit.Particulas
    {
      radio = 0.15f, velMin = 0.3f, velMax = 0.9f, tamMin = 0.02f, tamMax = 0.045f,
      vidaMin = 0.35f, vidaMax = 0.6f, gravedad = 1.6f, alphaPico = 0.8f
    }, retraso);
    VfxKit.Humo(suelo + new Vector3(0f, VfxKit.Cas * 0.1f, 0f), Tierra, 3, 0.15f, 0.18f, 0.32f, 0.25f, 0.1f, retraso);
  }

  /// <summary>Marca de Primer Golpe: aro de acero en la casilla con un destello de filo.</summary>
  public static void PrimerGolpeMarca(Casilla casilla)
  {
    if (casilla == null) { return; }

    Vector3 suelo = casilla.transform.position;
    VfxKit.AnilloSuelo(suelo, Acero, 1.0f, 0.55f, 0.45f, 0.26f);
    VfxKit.AnilloSuelo(suelo,CorruptoOscuro,.72f,.26f,.34f,.42f,.09f);
    VfxKit.Destello(suelo + new Vector3(0f, VfxKit.Cas * 0.25f, 0f), Hueso, 0.1f, 0.5f, 0.3f, 0.2f, 0.15f);
  }

  /// <summary>Enterrarse: la tierra salta y brasas se apagan al hundirse la unidad.</summary>
  public static void Enterrar(Unidad unidad)
  {
    if (unidad == null) { return; }

    Vector3 pies = VfxKit.Pies(unidad);
    VfxKit.AnilloSuelo(pies, Tierra, 0.2f, 1.1f, 0.6f, 0.26f);
    GulekGulVfx.PolvoYEscombros(pies, 0.7f, 0.7f);
    VfxKit.Rafaga(pies + new Vector3(0f, VfxKit.Cas * 0.1f, 0f), Brasa, Tierra, 6, new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, horizontal = true, radio = 0.2f, velMin = 0.05f, velMax = 0.2f,
      tamMin = 0.02f, tamMax = 0.045f, vidaMin = 0.5f, vidaMax = 0.9f, alphaPico = 0.8f, ascenso = 0.6f
    });
  }

  /// <summary>Alzar vuelo: plumas y polvo que salen despedidos hacia abajo y a los lados.</summary>
  public static void Vuelo(Unidad unidad)
  {
    if (unidad == null) { return; }

    Vector3 pies = VfxKit.Pies(unidad);
    VfxKit.AnilloSuelo(pies, Plumas, 0.2f, 1.2f, 0.6f, 0.2f);
    GulekGulVfx.PolvoYEscombros(pies, 0.4f, 0.8f);
    VfxKit.Rafaga(VfxKit.Pecho(unidad, 0.6f), Plumas, Hueso, 7, new VfxKit.Particulas
    {
      radio = 0.3f, velMin = 0.2f, velMax = 0.7f, tamMin = 0.025f, tamMax = 0.05f,
      vidaMin = 0.7f, vidaMax = 1.2f, gravedad = 0.15f, alphaPico = 0.8f
    });
  }
}

