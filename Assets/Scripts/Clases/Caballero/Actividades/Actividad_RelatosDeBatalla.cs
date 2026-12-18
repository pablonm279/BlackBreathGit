using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Actividad_RelatosDeBatalla : Actividad
{
    // Un tercio de lo que da Entrenar (45). Se resuelve en CampaignManager.ResolverCicloActividad.
    public const int ExperienciaPorCiclo = 15;

    void Awake()
    {
      IDActividad = 4; //

      desc = "Relatos de Batalla";

    }

    public override string ObtenerDescripcion(Personaje personaje = null)
    {
      BonificacionMilicia bono = MiliciaBalance.BonificacionRelatosDeBatalla;
      int idioma = TRADU.i != null ? TRADU.i.nIdioma : 1;
      string texto = idioma switch
      {
        TRADU.IdiomaIngles => $"<color=#0cca74><b>Battle Tales: </b></color><color=#d3d3d3><i>The character will share the tales of their exploits with those who wish to hear them.</color></i>\n\nEvery 24 active hours: +{ExperienciaPorCiclo} Experience to all characters and +4 Hope.\nWhile active, the Militia fights with +{bono.ataque} Attack and +{bono.defensa} Defense.",
        TRADU.IdiomaPortugues => $"<color=#0cca74><b>Relatos de Batalha: </b></color><color=#d3d3d3><i>O personagem compartilhará os relatos de seus feitos com quem quiser ouvi-los.</color></i>\n\nA cada 24 h ativas: +{ExperienciaPorCiclo} de Experiência para todos os personagens e +4 Esperança.\nEnquanto estiver ativa, a Milícia combate com +{bono.ataque} Ataque e +{bono.defensa} Defesa.",
        TRADU.IdiomaChinoSimplificado => $"<color=#0cca74><b>战场故事: </b></color><color=#d3d3d3><i>该角色会向愿意聆听的人讲述自己的英勇事迹。</color></i>\n\n每活跃 24 小时：所有角色 +{ExperienciaPorCiclo} 经验，希望 +4。\n此活动进行期间，民兵战斗时攻击 +{bono.ataque}、防御 +{bono.defensa}。",
        _ => $"<color=#0cca74><b>Relatos de Batalla: </b></color><color=#d3d3d3><i>El personaje compartirá los relatos de sus hazañas con quienes quieran oírlas.</color></i>\n\nCada 24 h activas: +{ExperienciaPorCiclo} Experiencia a todos los personajes y +4 Esperanza.\nMientras esté activa, la Milicia combate con +{bono.ataque} Ataque y +{bono.defensa} Defensa."
      };
      return AplicarColorDescripcionSuperior(texto);
    }
}
