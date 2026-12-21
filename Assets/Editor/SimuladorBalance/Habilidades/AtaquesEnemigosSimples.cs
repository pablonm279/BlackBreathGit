// Simulador de balance - El Aliento Negro
// Ataques enemigos "simples": tirada de ataque, daño por dados, roce = mitad, planos por resultado.
// Los números por defecto son los del script del juego al escribir el modelo; el export los pisa
// si el campo existe (XdDanio, daniodX, bonusAtaque, tipoDanio, constantes...).
// Generado a partir de los scripts del juego: si uno cambia, la cobertura lo marca "desactualizada".

namespace SimBalance
{
  using System;
  using System.Collections.Generic;
  using System.Linq;

  [ModeloDe("IAGolpeMazoRufian", Hash = "256f080ecb28")]
  public sealed class SimIAGolpeMazoRufian : AtaqueIA
  {
    public SimIAGolpeMazoRufian()
    {
      Atributo = Atr.Fuerza; Bonus = -2; Dados = 3; Caras = 8; TipoDanio = 3; PlanoPrevio = 0;
      FlatRoce = 1; FlatGolpe = 5; FlatCrit = 10; Factor = 0.90;
      CostoAP = 2; CooldownMax = 0; Prioridad = 0; Alcance = 1; Ancho = 1; EsMelee = true;
      Preferencia = Pref.Frente;
    }
  }

  [ModeloDe("IAEspadaLargaRufian", Hash = "8cbe6d4db4eb")]
  public sealed class SimIAEspadaLargaRufian : AtaqueIA
  {
    public SimIAEspadaLargaRufian()
    {
      Atributo = Atr.Fuerza; Bonus = 1; Dados = 2; Caras = 8; TipoDanio = 2; PlanoPrevio = 3;
      FlatRoce = 0; FlatGolpe = 0; FlatCrit = 3; Factor = 1;
      CostoAP = 3; CooldownMax = 0; Prioridad = 1; Alcance = 1; Ancho = 1; EsMelee = true;
      Preferencia = Pref.Frente; DebuffSiempre = false;
    }
  }

  [ModeloDe("IABallestaRufian", Hash = "9f4f72be1ab4")]
  public sealed class SimIABallestaRufian : AtaqueIA
  {
    public SimIABallestaRufian()
    {
      Atributo = Atr.Agilidad; Bonus = 0; Dados = 2; Caras = 8; TipoDanio = 2; PlanoPrevio = 0;
      FlatRoce = 1; FlatGolpe = 3; FlatCrit = 6; Factor = 1;
      CostoAP = 3; CooldownMax = 0; Prioridad = 0; Alcance = 4; Ancho = 1; EsMelee = false;
      Preferencia = Pref.Fondo;
    }
  }

  [ModeloDe("IALanzarRoca", Hash = "b1357e5a2f21")]
  public sealed class SimIALanzarRoca : AtaqueIA
  {
    public SimIALanzarRoca()
    {
      Atributo = Atr.Fuerza; Bonus = 2; Dados = 3; Caras = 10; TipoDanio = 3; PlanoPrevio = 0;
      FlatRoce = 2; FlatGolpe = 2; FlatCrit = 4; Factor = 1;
      CostoAP = 2; CooldownMax = 3; Prioridad = 11; Alcance = 3; Ancho = 1; EsMelee = false;
      Preferencia = Pref.MenorVida; DebuffSiempre = false; PifiaTerminaTurno = false;
    }
  }

  [ModeloDe("EspadaSilenciadorKadryn", Hash = "42f5468bd59b")]
  public sealed class SimEspadaSilenciadorKadryn : AtaqueIA
  {
    public SimEspadaSilenciadorKadryn()
    {
      Atributo = Atr.Ninguno; Bonus = 0; Dados = 2; Caras = 6; TipoDanio = 1; PlanoPrevio = 4;
      FlatRoce = 0; FlatGolpe = 0; FlatCrit = 0; Factor = 1;
      CostoAP = 2; CooldownMax = 0; Prioridad = 10; Alcance = 1; Ancho = 1; EsMelee = true;
      Preferencia = Pref.Frente; PlanoDesdeSombras = 2;
    }
  }

  [ModeloDe("IALanzamientoDagaRufian", Hash = "2c2a86f3ed83")]
  public sealed class SimIALanzamientoDagaRufian : AtaqueIA
  {
    public SimIALanzamientoDagaRufian()
    {
      Atributo = Atr.Agilidad; Bonus = -1; Dados = 1; Caras = 6; TipoDanio = 2; PlanoPrevio = 3;
      FlatRoce = 0; FlatGolpe = 0; FlatCrit = 2; Factor = 1;
      CostoAP = 3; CooldownMax = 3; Prioridad = 3; Alcance = 6; Ancho = 0; EsMelee = false;
      Preferencia = Pref.Base; DebuffSiempre = false; FilaCompleta = true;
    }
  }

  [ModeloDe("AtaqueArcoDesertor", Hash = "5f57800d9e0b")]
  public sealed class SimAtaqueArcoDesertor : AtaqueIA
  {
    public SimAtaqueArcoDesertor()
    {
      Atributo = Atr.Agilidad; Bonus = 0; Dados = 2; Caras = 10; TipoDanio = 2; PlanoPrevio = 0;
      FlatRoce = 0; FlatGolpe = 0; FlatCrit = 0; Factor = 1;
      CostoAP = 3; CooldownMax = 0; Prioridad = 0; Alcance = 5; Ancho = 1; EsMelee = false;
      Preferencia = Pref.Fondo;
    }
  }

  [ModeloDe("BallestaMiliciano", Hash = "3bd9eee92031")]
  public sealed class SimBallestaMiliciano : AtaqueIA
  {
    public SimBallestaMiliciano()
    {
      Atributo = Atr.Agilidad; Bonus = 0; Dados = 2; Caras = 8; TipoDanio = 2; PlanoPrevio = 0;
      FlatRoce = 0; FlatGolpe = 0; FlatCrit = 0; Factor = 1;
      CostoAP = 3; CooldownMax = 0; Prioridad = 0; Alcance = 5; Ancho = 2; EsMelee = false;
      Preferencia = Pref.Fondo;
    }
  }

  [ModeloDe("GarraZarkilAcechador", Hash = "c9f3ce47e882")]
  public sealed class SimGarraZarkilAcechador : AtaqueIA
  {
    public SimGarraZarkilAcechador()
    {
      Atributo = Atr.Fuerza; Bonus = 0; Dados = 2; Caras = 5; TipoDanio = 1; PlanoPrevio = 0;
      FlatRoce = 1; FlatGolpe = 2; FlatCrit = 4; Factor = 1;
      CostoAP = 2; CooldownMax = 1; Prioridad = 1; Alcance = 1; Ancho = 1; EsMelee = true;
      Preferencia = Pref.Frente;
    }

    public override void Configurar()
    {
      base.Configurar();
      // Vociferador (tiene IAZarkilGrito) puede repetir la garra: cooldown 0.
      if (Duenio.Datos.TieneHabilidad("IAZarkilGrito")) CooldownMax = 0;
    }
  }

  [ModeloDe("GarraZarkilGuerrero", Hash = "9f88d24c728e")]
  public sealed class SimGarraZarkilGuerrero : AtaqueIA
  {
    public SimGarraZarkilGuerrero()
    {
      Atributo = Atr.Fuerza; Bonus = 0; Dados = 2; Caras = 8; TipoDanio = 1; PlanoPrevio = 0;
      FlatRoce = 4; FlatGolpe = 6; FlatCrit = 6; Factor = 1;
      CostoAP = 2; CooldownMax = 1; Prioridad = 1; Alcance = 1; Ancho = 1; EsMelee = true;
      Preferencia = Pref.Frente;
    }
  }

  [ModeloDe("GolpeDesertor", Hash = "6db2aac1dda3")]
  public sealed class SimGolpeDesertor : AtaqueIA
  {
    public SimGolpeDesertor()
    {
      Atributo = Atr.Fuerza; Bonus = 0; Dados = 2; Caras = 8; TipoDanio = 2; PlanoPrevio = 0;
      FlatRoce = 0; FlatGolpe = 0; FlatCrit = 0; Factor = 1;
      CostoAP = 2; CooldownMax = 0; Prioridad = 1; Alcance = 2; Ancho = 1; EsMelee = true;
      Preferencia = Pref.Frente;
    }
  }

  [ModeloDe("GolpeManifestacion", Hash = "e5abb04f41e3")]
  public sealed class SimGolpeManifestacion : AtaqueIA
  {
    public SimGolpeManifestacion()
    {
      Atributo = Atr.Fuerza; Bonus = 0; Dados = 2; Caras = 8; TipoDanio = 8; PlanoPrevio = 0;
      FlatRoce = 0; FlatGolpe = 0; FlatCrit = 0; Factor = 1;
      CostoAP = 2; CooldownMax = 0; Prioridad = 1; Alcance = 1; Ancho = 1; EsMelee = true;
      Preferencia = Pref.Frente;
    }
  }

  [ModeloDe("GolpeMiliciano1", Hash = "c8ff093f1216")]
  public sealed class SimGolpeMiliciano1 : AtaqueIA
  {
    public SimGolpeMiliciano1()
    {
      Atributo = Atr.Fuerza; Bonus = 0; Dados = 2; Caras = 6; TipoDanio = 1; PlanoPrevio = 0;
      FlatRoce = 0; FlatGolpe = 0; FlatCrit = 0; Factor = 1;
      CostoAP = 2; CooldownMax = 0; Prioridad = 1; Alcance = 2; Ancho = 1; EsMelee = true;
      Preferencia = Pref.Frente;
    }
  }

  [ModeloDe("IAAtaqueLanzaTribal", Hash = "a01d8459887a")]
  public sealed class SimIAAtaqueLanzaTribal : AtaqueIA
  {
    public SimIAAtaqueLanzaTribal()
    {
      Atributo = Atr.Fuerza; Bonus = -1; Dados = 2; Caras = 6; TipoDanio = 2; PlanoPrevio = 0;
      FlatRoce = 4; FlatGolpe = 4; FlatCrit = 4; Factor = 1;
      CostoAP = 2; CooldownMax = 0; Prioridad = 0; Alcance = 3; Ancho = 1; EsMelee = true;
      Preferencia = Pref.Frente;
    }
  }

  [ModeloDe("IAGarraDevorador", Hash = "0c72de8b77d1")]
  public sealed class SimIAGarraDevorador : AtaqueIA
  {
    public SimIAGarraDevorador()
    {
      Atributo = Atr.Fuerza; Bonus = 0; Dados = 1; Caras = 11; TipoDanio = 1; PlanoPrevio = 0;
      FlatRoce = 1; FlatGolpe = 2; FlatCrit = 4; Factor = 1;
      CostoAP = 2; CooldownMax = 0; Prioridad = 1; Alcance = 1; Ancho = 1; EsMelee = true;
      Preferencia = Pref.Frente;
    }
  }

  [ModeloDe("IAGarraDracoHielo", Hash = "b26fa5d18ad8")]
  public sealed class SimIAGarraDracoHielo : AtaqueIA
  {
    public SimIAGarraDracoHielo()
    {
      Atributo = Atr.Fuerza; Bonus = 0; Dados = 2; Caras = 12; TipoDanio = 1; PlanoPrevio = 0;
      FlatRoce = 0; FlatGolpe = 0; FlatCrit = 0; Factor = 1;
      CostoAP = 2; CooldownMax = 0; Prioridad = 0; Alcance = 1; Ancho = 1; EsMelee = true;
      Preferencia = Pref.Frente;
    }
  }

  [ModeloDe("IAGarraFaagdan", Hash = "b86ce50afd1c")]
  public sealed class SimIAGarraFaagdan : AtaqueIA
  {
    public SimIAGarraFaagdan()
    {
      Atributo = Atr.Fuerza; Bonus = 0; Dados = 3; Caras = 6; TipoDanio = 1; PlanoPrevio = 0;
      FlatRoce = 0; FlatGolpe = 0; FlatCrit = 0; Factor = 1;
      CostoAP = 2; CooldownMax = 0; Prioridad = 0; Alcance = 1; Ancho = 1; EsMelee = true;
      Preferencia = Pref.Frente;
    }
  }

  [ModeloDe("IAGarraGuerreroCorrompido", Hash = "f6439e9d7260")]
  public sealed class SimIAGarraGuerreroCorrompido : AtaqueIA
  {
    public SimIAGarraGuerreroCorrompido()
    {
      Atributo = Atr.Fuerza; Bonus = 0; Dados = 2; Caras = 11; TipoDanio = 1; PlanoPrevio = 0;
      FlatRoce = 3; FlatGolpe = 5; FlatCrit = 10; Factor = 1;
      CostoAP = 3; CooldownMax = 0; Prioridad = 4; Alcance = 1; Ancho = 1; EsMelee = true;
      Preferencia = Pref.Frente; ZonaColumna = true;
    }
  }

  [ModeloDe("IAGolpeAlabarda", Hash = "3e4ee0cfe0e8")]
  public sealed class SimIAGolpeAlabarda : AtaqueIA
  {
    public SimIAGolpeAlabarda()
    {
      Atributo = Atr.Fuerza; Bonus = 0; Dados = 2; Caras = 8; TipoDanio = 2; PlanoPrevio = 0;
      FlatRoce = 1; FlatGolpe = 2; FlatCrit = 5; Factor = 1;
      CostoAP = 3; CooldownMax = 1; Prioridad = 5; Alcance = 1; Ancho = 1; EsMelee = true;
      Preferencia = Pref.Frente;
    }
  }

  [ModeloDe("IAGolpeBastonBruja", Hash = "949953431d84")]
  public sealed class SimIAGolpeBastonBruja : AtaqueIA
  {
    public SimIAGolpeBastonBruja()
    {
      Atributo = Atr.Fuerza; Bonus = 0; Dados = 2; Caras = 4; TipoDanio = 3; PlanoPrevio = 0;
      FlatRoce = 1; FlatGolpe = 5; FlatCrit = 10; Factor = 1;
      CostoAP = 2; CooldownMax = 0; Prioridad = 0; Alcance = 1; Ancho = 1; EsMelee = true;
      Preferencia = Pref.Frente;
    }
  }

  [ModeloDe("IAGolpeHachaTribal", Hash = "35e43623f925")]
  public sealed class SimIAGolpeHachaTribal : AtaqueIA
  {
    public SimIAGolpeHachaTribal()
    {
      Atributo = Atr.Fuerza; Bonus = -1; Dados = 4; Caras = 6; TipoDanio = 1; PlanoPrevio = 0;
      FlatRoce = 1; FlatGolpe = 5; FlatCrit = 10; Factor = 1;
      CostoAP = 3; CooldownMax = 0; Prioridad = 0; Alcance = 1; Ancho = 1; EsMelee = true;
      Preferencia = Pref.Frente;
    }
  }

  [ModeloDe("IAGolpeMazoKadryn", Hash = "7ace84c65361")]
  public sealed class SimIAGolpeMazoKadryn : AtaqueIA
  {
    public SimIAGolpeMazoKadryn()
    {
      Atributo = Atr.Fuerza; Bonus = -1; Dados = 2; Caras = 6; TipoDanio = 3; PlanoPrevio = 0;
      FlatRoce = 1; FlatGolpe = 3; FlatCrit = 5; Factor = 1;
      CostoAP = 2; CooldownMax = 0; Prioridad = 0; Alcance = 1; Ancho = 1; EsMelee = true;
      Preferencia = Pref.Frente;
    }
  }

  [ModeloDe("IALanzaTribalproy", Hash = "a7b205a33976")]
  public sealed class SimIALanzaTribalproy : AtaqueIA
  {
    public SimIALanzaTribalproy()
    {
      Atributo = Atr.Agilidad; Bonus = -1; Dados = 3; Caras = 6; TipoDanio = 2; PlanoPrevio = 0;
      FlatRoce = 1; FlatGolpe = 3; FlatCrit = 6; Factor = 1;
      CostoAP = 3; CooldownMax = 2; Prioridad = 5; Alcance = 3; Ancho = 1; EsMelee = false;
      Preferencia = Pref.Fondo;
    }
  }

  [ModeloDe("IAMartilloLigero", Hash = "71305ff2307f")]
  public sealed class SimIAMartilloLigero : AtaqueIA
  {
    public SimIAMartilloLigero()
    {
      Atributo = Atr.Fuerza; Bonus = 1; Dados = 2; Caras = 10; TipoDanio = 3; PlanoPrevio = 0;
      FlatRoce = 2; FlatGolpe = 2; FlatCrit = 4; Factor = 1;
      CostoAP = 2; CooldownMax = 0; Prioridad = 3; Alcance = 1; Ancho = 2; EsMelee = true;
      Preferencia = Pref.Frente;
    }
  }

  [ModeloDe("Manifestacion_Descargaarcana", Hash = "735785025247")]
  public sealed class SimManifestacion_Descargaarcana : AtaqueIA
  {
    public SimManifestacion_Descargaarcana()
    {
      Atributo = Atr.Poder; Bonus = 0; Dados = 2; Caras = 4; TipoDanio = 8; PlanoPrevio = 0;
      FlatRoce = 0; FlatGolpe = 0; FlatCrit = 0; Factor = 1;
      CostoAP = 2; CooldownMax = 3; Prioridad = 0; Alcance = 6; Ancho = 1; EsMelee = false;
      Preferencia = Pref.Fondo;
    }
  }

  [ModeloDe("RafagaEspinas", Hash = "6e5882e83786")]
  public sealed class SimRafagaEspinas : AtaqueIA
  {
    public SimRafagaEspinas()
    {
      Atributo = Atr.Agilidad; Bonus = 0; Dados = 4; Caras = 4; TipoDanio = 2; PlanoPrevio = 0;
      FlatRoce = 0; FlatGolpe = 0; FlatCrit = 0; Factor = 1;
      CostoAP = 3; CooldownMax = 0; Prioridad = 0; Alcance = 4; Ancho = 1; EsMelee = false;
      Preferencia = Pref.Fondo;
    }
  }

  [ModeloDe("IAAtaqueRaizArdiente", Hash = "299575f6d4a8")]
  public sealed class SimIAAtaqueRaizArdiente : AtaqueIA
  {
    public SimIAAtaqueRaizArdiente()
    {
      Atributo = Atr.Fuerza; Bonus = 0; Dados = 2; Caras = 8; TipoDanio = 2; PlanoPrevio = 0;
      FlatRoce = 0; FlatGolpe = 0; FlatCrit = 0; Factor = 1;
      CostoAP = 2; CooldownMax = 0; Prioridad = 5; Alcance = 3; Ancho = 1; EsMelee = false;
      Preferencia = Pref.Frente;
    }
  }
}
