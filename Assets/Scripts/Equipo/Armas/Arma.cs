using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class Arma : Item
{

    public Habilidad habilidadAtaque;

    public Habilidad habilidadExtra1;
    public Habilidad habilidadExtra2;


    public int requisitoFue;
    public int requisitoAgi;
    public int requisitoPoder;
    
    [Header("Debuff por impacto")]
    public List<DebuffImpactoArmaData> debuffsImpactoArma = new List<DebuffImpactoArmaData>();

    [Header("Armas procedurales")]
    [HideInInspector] public ArmaProceduralData procedural; // null = arma hecha a mano (sin modificadores generados)

    [Header("Modificadores de equipo (manual)")]
    [Tooltip("Modificadores cargados a mano en el prefab (p. ej. Danio contra tag). Elegir modificador, nivel (T1-T4) y tag desde la lista.")]
    public List<ModArmaInstancia> modificadoresEquipo = new List<ModArmaInstancia>();


    //Buffs
    public int buffFuerza;
    public int buffAgi;
    public int buffPoder;
    public int buffIniciativa;
    public int buffApMax;
    public int buffValMax;
    public int buffhpMax;
    public int buffArmadura;
    public int buffDefensa;
    public int buffTSReflejo;
    public int buffTSFortaleza;
    public int buffTSMental;
    public int buffResFuego;
    public int buffResRayo;
    public int buffResHielo;
    public int buffResArcano;
    public int buffResAcido;
    public int buffResNecro;
    public int buffResDivino;




    public void AgregarStatsArmaaDescripcion()
    {
        itemDescripcion += "\n\n";
        if (TRADU.i.nIdioma == 1)
        {
            // Fuerza
            if (buffFuerza != 0)
                itemDescripcion += $"\nFuerza: {(buffFuerza > 0 ? "+" : "")}{buffFuerza}";
            // Agilidad
            if (buffAgi != 0)
                itemDescripcion += $"\nAgilidad: {(buffAgi > 0 ? "+" : "")}{buffAgi}";
            // Poder
            if (buffPoder != 0)
                itemDescripcion += $"\nPoder: {(buffPoder > 0 ? "+" : "")}{buffPoder}";
            // Iniciativa
            if (buffIniciativa != 0)
                itemDescripcion += $"\nIniciativa: {(buffIniciativa > 0 ? "+" : "")}{buffIniciativa}";
            // AP Máx
            if (buffApMax != 0)
                itemDescripcion += $"\nAP Máx: {(buffApMax > 0 ? "+" : "")}{buffApMax}";
            // Valor Máx
            if (buffValMax != 0)
                itemDescripcion += $"\nValentía Máx: {(buffValMax > 0 ? "+" : "")}{buffValMax}";
            // HP Máx
            if (buffhpMax != 0)
                itemDescripcion += $"\nHP Máx: {(buffhpMax > 0 ? "+" : "")}{buffhpMax}";
            // Armadura
            if (buffArmadura != 0)
                itemDescripcion += $"\nArmadura: {(buffArmadura > 0 ? "+" : "")}{buffArmadura}";
            // Defensa
            if (buffDefensa != 0)
                itemDescripcion += $"\nDefensa: {(buffDefensa > 0 ? "+" : "")}{buffDefensa}";
            // TS Reflejo
            if (buffTSReflejo != 0)
                itemDescripcion += $"\nTS Reflejo: {(buffTSReflejo > 0 ? "+" : "")}{buffTSReflejo}";
            // TS Fortaleza
            if (buffTSFortaleza != 0)
                itemDescripcion += $"\nTS Fortaleza: {(buffTSFortaleza > 0 ? "+" : "")}{buffTSFortaleza}";
            // TS Mental
            if (buffTSMental != 0)
                itemDescripcion += $"\nTS Mental: {(buffTSMental > 0 ? "+" : "")}{buffTSMental}";
            // Resistencias
            if (buffResFuego != 0)
                itemDescripcion += $"\nRes. Fuego: {(buffResFuego > 0 ? "+" : "")}{buffResFuego * Unidad.PorcentajePorPuntoResistenciaElementalInt}%";
            if (buffResRayo != 0)
                itemDescripcion += $"\nRes. Rayo: {(buffResRayo > 0 ? "+" : "")}{buffResRayo * Unidad.PorcentajePorPuntoResistenciaElementalInt}%";
            if (buffResHielo != 0)
                itemDescripcion += $"\nRes. Hielo: {(buffResHielo > 0 ? "+" : "")}{buffResHielo * Unidad.PorcentajePorPuntoResistenciaElementalInt}%";
            if (buffResArcano != 0)
                itemDescripcion += $"\nRes. Arcano: {(buffResArcano > 0 ? "+" : "")}{buffResArcano * Unidad.PorcentajePorPuntoResistenciaElementalInt}%";
            if (buffResAcido != 0)
                itemDescripcion += $"\nRes. Ácido: {(buffResAcido > 0 ? "+" : "")}{buffResAcido * Unidad.PorcentajePorPuntoResistenciaElementalInt}%";
            if (buffResNecro != 0)
                itemDescripcion += $"\nRes. necrótico: {(buffResNecro > 0 ? "+" : "")}{buffResNecro * Unidad.PorcentajePorPuntoResistenciaElementalInt}%";
            if (buffResDivino != 0)
                itemDescripcion += $"\nRes. Divino: {(buffResDivino > 0 ? "+" : "")}{buffResDivino * Unidad.PorcentajePorPuntoResistenciaElementalInt}%";
        }
        if (TRADU.i.nIdioma == 2)
        {
            // Strength
            if (buffFuerza != 0)
                itemDescripcion += $"\nStrength: {(buffFuerza > 0 ? "+" : "")}{buffFuerza}";
            // Agility
            if (buffAgi != 0)
                itemDescripcion += $"\nAgility: {(buffAgi > 0 ? "+" : "")}{buffAgi}";
            // Power
            if (buffPoder != 0)
                itemDescripcion += $"\nPower: {(buffPoder > 0 ? "+" : "")}{buffPoder}";
            // Initiative
            if (buffIniciativa != 0)
                itemDescripcion += $"\nInitiative: {(buffIniciativa > 0 ? "+" : "")}{buffIniciativa}";
            // Max AP
            if (buffApMax != 0)
                itemDescripcion += $"\nMax AP: {(buffApMax > 0 ? "+" : "")}{buffApMax}";
            // Max Valor
            if (buffValMax != 0)
                itemDescripcion += $"\nMax Valour: {(buffValMax > 0 ? "+" : "")}{buffValMax}";
            // Max HP
            if (buffhpMax != 0)
                itemDescripcion += $"\nMax HP: {(buffhpMax > 0 ? "+" : "")}{buffhpMax}";
            // Armor
            if (buffArmadura != 0)
                itemDescripcion += $"\nArmor: {(buffArmadura > 0 ? "+" : "")}{buffArmadura}";
            // Defense
            if (buffDefensa != 0)
                itemDescripcion += $"\nDefense: {(buffDefensa > 0 ? "+" : "")}{buffDefensa}";
            // Reflex Save
            if (buffTSReflejo != 0)
                itemDescripcion += $"\nReflex Save: {(buffTSReflejo > 0 ? "+" : "")}{buffTSReflejo}";
            // Fortitude Save
            if (buffTSFortaleza != 0)
                itemDescripcion += $"\nFortitude Save: {(buffTSFortaleza > 0 ? "+" : "")}{buffTSFortaleza}";
            // Will Save
            if (buffTSMental != 0)
                itemDescripcion += $"\nMental Save: {(buffTSMental > 0 ? "+" : "")}{buffTSMental}";
            // Resistances
            if (buffResFuego != 0)
                itemDescripcion += $"\nFire Res.: {(buffResFuego > 0 ? "+" : "")}{buffResFuego * Unidad.PorcentajePorPuntoResistenciaElementalInt}%";
            if (buffResRayo != 0)
                itemDescripcion += $"\nLightning Res.: {(buffResRayo > 0 ? "+" : "")}{buffResRayo * Unidad.PorcentajePorPuntoResistenciaElementalInt}%";
            if (buffResHielo != 0)
                itemDescripcion += $"\nIce Res.: {(buffResHielo > 0 ? "+" : "")}{buffResHielo * Unidad.PorcentajePorPuntoResistenciaElementalInt}%";
            if (buffResArcano != 0)
                itemDescripcion += $"\nArcane Res.: {(buffResArcano > 0 ? "+" : "")}{buffResArcano * Unidad.PorcentajePorPuntoResistenciaElementalInt}%";
            if (buffResAcido != 0)
                itemDescripcion += $"\nAcid Res.: {(buffResAcido > 0 ? "+" : "")}{buffResAcido * Unidad.PorcentajePorPuntoResistenciaElementalInt}%";
            if (buffResNecro != 0)
                itemDescripcion += $"\nNecrotic Res.: {(buffResNecro > 0 ? "+" : "")}{buffResNecro * Unidad.PorcentajePorPuntoResistenciaElementalInt}%";
            if (buffResDivino != 0)
                itemDescripcion += $"\nDivine Res.: {(buffResDivino > 0 ? "+" : "")}{buffResDivino * Unidad.PorcentajePorPuntoResistenciaElementalInt}%";
        }
        if (TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado)
        {
            // Fuerza
            if (buffFuerza != 0)
                itemDescripcion += $"\n力量：{(buffFuerza > 0 ? "+" : "")}{buffFuerza}";
            // Agilidad
            if (buffAgi != 0)
                itemDescripcion += $"\n敏捷：{(buffAgi > 0 ? "+" : "")}{buffAgi}";
            // Poder
            if (buffPoder != 0)
                itemDescripcion += $"\n威力：{(buffPoder > 0 ? "+" : "")}{buffPoder}";
            // Iniciativa
            if (buffIniciativa != 0)
                itemDescripcion += $"\n先攻：{(buffIniciativa > 0 ? "+" : "")}{buffIniciativa}";
            // AP Máx
            if (buffApMax != 0)
                itemDescripcion += $"\n最大行动点：{(buffApMax > 0 ? "+" : "")}{buffApMax}";
            // Valor Máx
            if (buffValMax != 0)
                itemDescripcion += $"\n最大勇气：{(buffValMax > 0 ? "+" : "")}{buffValMax}";
            // HP Máx
            if (buffhpMax != 0)
                itemDescripcion += $"\n最大HP：{(buffhpMax > 0 ? "+" : "")}{buffhpMax}";
            // Armadura
            if (buffArmadura != 0)
                itemDescripcion += $"\n护甲：{(buffArmadura > 0 ? "+" : "")}{buffArmadura}";
            // Defensa
            if (buffDefensa != 0)
                itemDescripcion += $"\n防御：{(buffDefensa > 0 ? "+" : "")}{buffDefensa}";
            // TS Reflejo
            if (buffTSReflejo != 0)
                itemDescripcion += $"\n反射豁免：{(buffTSReflejo > 0 ? "+" : "")}{buffTSReflejo}";
            // TS Fortaleza
            if (buffTSFortaleza != 0)
                itemDescripcion += $"\n坚韧豁免：{(buffTSFortaleza > 0 ? "+" : "")}{buffTSFortaleza}";
            // TS Mental
            if (buffTSMental != 0)
                itemDescripcion += $"\n心智豁免：{(buffTSMental > 0 ? "+" : "")}{buffTSMental}";
            // Resistencias
            if (buffResFuego != 0)
                itemDescripcion += $"\n火焰抗性：{(buffResFuego > 0 ? "+" : "")}{buffResFuego * Unidad.PorcentajePorPuntoResistenciaElementalInt}%";
            if (buffResRayo != 0)
                itemDescripcion += $"\n闪电抗性：{(buffResRayo > 0 ? "+" : "")}{buffResRayo * Unidad.PorcentajePorPuntoResistenciaElementalInt}%";
            if (buffResHielo != 0)
                itemDescripcion += $"\n冰霜抗性：{(buffResHielo > 0 ? "+" : "")}{buffResHielo * Unidad.PorcentajePorPuntoResistenciaElementalInt}%";
            if (buffResArcano != 0)
                itemDescripcion += $"\n奥术抗性：{(buffResArcano > 0 ? "+" : "")}{buffResArcano * Unidad.PorcentajePorPuntoResistenciaElementalInt}%";
            if (buffResAcido != 0)
                itemDescripcion += $"\n酸性抗性：{(buffResAcido > 0 ? "+" : "")}{buffResAcido * Unidad.PorcentajePorPuntoResistenciaElementalInt}%";
            if (buffResNecro != 0)
                itemDescripcion += $"\n死灵抗性：{(buffResNecro > 0 ? "+" : "")}{buffResNecro * Unidad.PorcentajePorPuntoResistenciaElementalInt}%";
            if (buffResDivino != 0)
                itemDescripcion += $"\n神圣抗性：{(buffResDivino > 0 ? "+" : "")}{buffResDivino * Unidad.PorcentajePorPuntoResistenciaElementalInt}%";
        }


    }

}




