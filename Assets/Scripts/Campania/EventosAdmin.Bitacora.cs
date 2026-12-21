using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public partial class EventosAdmin
{
    // Puerto de la bitácora: este inventario usa los IDs del catálogo, no los
    // botones activos (una rama puede desaparecer por oro, clima o voluntarios).
    static bool TieneDecisionDeBitacora(int id) => id is
        3 or 4 or 5 or 6 or 7 or 8 or 9 or 10 or 11 or 12 or 13 or 14 or 15 or 16 or 17 or 18 or 19 or 20 or 21 or 23
        or 80 or 81 or 82 or 83 or 84 or 85 or 87 or 91 or 92 or 94 or 96 or 97 or 98 or 99 or 100
        or 102 or 103 or 105 or 112 or 116 or 117 or 121 or 123 or 125 or 126
        or 203 or 204 or 205 or 206 or 208 or 209 or 211 or 212 or 213 or 214 or 215 or 216 or 217 or 218 or 219 or 221 or 222 or 223
        or 282 or 284 or 292 or 295 or 296 or 297 or 299
        or 303 or 305 or 312 or 316 or 324 or 327 or 328 or 330;

    EleccionBitacora eleccionEjecutando, eleccionPendiente;
    bool eleccionBitacoraRegistrada;

    sealed class EleccionBitacora
    {
        public int evento, opcion;
        public CampaignManager campania;
        public string titulo, accion, prueba;
        public bool aplicada, aplazada, consumida;
        public SituacionBitacora antes;
    }

    void ReiniciarDecisionBitacora()
    {
        eleccionEjecutando = eleccionPendiente = null;
        eleccionBitacoraRegistrada = false;
    }

    void EjecutarDecisionConBitacora(int opcion, string etiqueta, Action resolver)
    {
        if (!TieneDecisionDeBitacora(eventoActual) || !CampaignManager.Instance)
        {
            resolver();
            return;
        }
        if (eleccionEjecutando != null || eleccionPendiente != null || eleccionBitacoraRegistrada)
            return;

        var nota = new EleccionBitacora
        {
            evento = eventoActual, opcion = opcion, campania = CampaignManager.Instance,
            titulo = txtTitulo ? txtTitulo.text : "", accion = etiqueta,
            antes = new SituacionBitacora(CampaignManager.Instance)
        };
        eleccionEjecutando = nota;
        try
        {
            nota.campania.SinLineasDeBitacoraDeEvento(resolver);
            if (!nota.aplicada || nota.aplazada)
                return;
            if (despuesDelEvento != null)
                eleccionPendiente = nota;
            else
                EscribirDecisionResuelta(nota);
        }
        finally
        {
            eleccionEjecutando = null;
        }
    }

    // textoFlotante: lo ocurrido, sin la tirada; la bitácora conserva el detalle.
    void EscribirTiradaDeEvento(string texto, string detalleReal, string textoFlotante)
    {
        if (eleccionEjecutando == null)
        {
            CampaignManager.Instance.EscribirLog(texto, true, textoFlotante: textoFlotante);
            return;
        }
        // La tirada ya se anunciaba al jugador. Sólo se difiere su texto de
        // Journey hasta que el resultado real y todos los deltas estén listos.
        eleccionEjecutando.prueba = detalleReal;
        CampaignManager.Instance.EscribirLogSinBitacora(textoFlotante ?? texto, true);
    }

    void EscribirDetalleDeEvento(string texto, bool mostrarSiempre = false)
    {
        if (eleccionEjecutando == null)
            CampaignManager.Instance.EscribirLog(texto, mostrarSiempre);
        else
            CampaignManager.Instance.EscribirLogSinBitacora(texto, mostrarSiempre);
    }

    string FormarDecisionResuelta(EleccionBitacora nota, bool esperaBatalla = false)
    {
        var cambios = nota.antes.Diferencias(nota.campania);
        if (!string.IsNullOrEmpty(nota.prueba))
            cambios.Insert(0, nota.prueba);
        if (cambios.Count == 0 && !esperaBatalla)
            cambios.Add(nota.evento == 312 && nota.opcion == 0
                ? L("Nadie se incorporó", "No one joined", "Ninguém se juntou", "无人加入")
                : L("Sin otros efectos", "No further effects", "Sem outros efeitos", "无其他影响"));
        var prefijo = nota.titulo + ": " + nota.accion;
        return cambios.Count == 0 ? prefijo : prefijo + " · " + string.Join(" · ", cambios);
    }

    void EscribirDecisionResuelta(EleccionBitacora nota)
    {
        if (nota == null || nota.consumida || !nota.campania || !nota.campania.logDeCampania)
            return;
        nota.consumida = true;
        if (nota.evento == eventoActual)
            eleccionBitacoraRegistrada = true;
        nota.campania.EscribirLogEnBitacoraSinTextoFlotante(FormarDecisionResuelta(nota));
    }

    void ContinuarDecisionConBitacora(EleccionBitacora nota, Action continuar)
    {
        if (nota == null || continuar == null)
        {
            continuar?.Invoke();
            return;
        }
        nota.aplazada = true;
        // Si la opción A de Cenizas dejó un callback, ya seleccionó la
        // espera animada del tutorial; no volver a consultar el paso al cerrar.
        if (nota.evento == IdsEventoCampania.CenizasEnElCamino && nota.opcion == 0)
        {
            nota.campania.EsperarCenizasDelTutorial(() => EscribirDecisionResuelta(nota));
            return;
        }

        bool batalla = (nota.evento == 4 && nota.opcion == 1)
            || (nota.opcion == 0 && (nota.evento is 87 or 92 or 117 or 206));
        if (batalla)
        {
            continuar.Invoke();
            var menu = nota.campania.scMenuBatallas;
            if (menu && menu.isActiveAndEnabled)
                nota.campania.logDeCampania?.RegistrarDecisionEnEsperaDeBatalla(FormarDecisionResuelta(nota, true),
                    menu.EventoBatallaID, menu.esEmboscadaEnemiga);
            return;
        }

        continuar.Invoke();
        EscribirDecisionResuelta(nota);
    }

    struct EstadoHeroeBitacora
    {
        public int nivel;
        public float experiencia, vida, enfermedad, bendicion, moral, horasHerida;
        public GravedadHeridaCampania gravedad;
        public string nombre, tipoMoral;
        public bool herido, muerto, fatigado;
        public EstadoHeroeBitacora(Personaje p)
        {
            nombre = p.sNombre; nivel = Mathf.RoundToInt(p.fNivelActual); experiencia = p.fExperienciaActual;
            vida = p.fVidaActual; enfermedad = p.ObtenerHorasRestantesEnfermo(); bendicion = p.ObtenerHorasRestantesBendecido();
            moral = p.ObtenerHorasRestantesMoral(); tipoMoral = p.ObtenerEstadoMoralCampania().ToString();
            herido = p.Camp_Herido; muerto = p.Camp_Muerto; fatigado = p.Camp_Fatigado;
            gravedad = p.GravedadHerida; horasHerida = p.HorasRestantesHerida;
        }
    }

    internal sealed class SituacionBitacora
    {
        readonly double[] valores;
        readonly int[] estados;
        readonly Dictionary<Personaje, EstadoHeroeBitacora> heroes = new();
        readonly HashSet<Nodo> visibles = new();
        readonly HashSet<CaminoConexion> atajos = new();

        static double[] Valores(CampaignManager c) => new double[]
        {
            c.GetOroActuales(), c.GetMaterialesActuales(), c.GetSuministrosActuales(), c.GetCivilesActual(),
            c.GetBueyesActual(), c.GetEsperanzaActual(), c.GetFatigaActual(), c.GetValorAlientoNegro(), c.ObtenerHorasTotales()
        };

        public SituacionBitacora(CampaignManager c)
        {
            valores = Valores(c);
            estados = Estados(c);
            var ps = c.scMenuPersonajes?.listaPersonajes;
            if (ps != null)
                foreach (var p in ps)
                    if (p) heroes[p] = new EstadoHeroeBitacora(p);
            var nodos = c.scMapaManager?.scContenedordeNodos?.listTodosNodos;
            if (nodos != null)
                foreach (var n in nodos)
                {
                    if (!n) continue;
                    if (n.revelado) visibles.Add(n);
                    foreach (var x in n.ConexionesSalientes)
                        if (x != null && (x.EsAtajoSubterraneo || x.EsAtajoSuperficie)) atajos.Add(x);
                }
        }

        public List<string> Diferencias(CampaignManager c)
        {
            var salida = new List<string>();
            string Numero(double n) => n.ToString("0.##", CultureInfo.CurrentCulture);
            void Delta(double n, string texto)
            {
                if (Math.Abs(n) >= .005)
                    salida.Add((n > 0 ? "+" : "") + Numero(n) + " " + texto);
            }
            string[] nombres = {
                L("Oro", "Gold", "Ouro", "金币"), L("Materiales", "Materials", "Materiais", "材料"),
                L("Suministros", "Supplies", "Suprimentos", "补给"), L("Civiles", "Civilians", "Civis", "平民"),
                L("Bueyes", "Oxen", "Bois", "牛"), L("Esperanza", "Hope", "Esperança", "希望"),
                L("Fatiga", "Fatigue", "Fadiga", "疲劳"), L("h de Aliento Negro", "h of Black Breath", "h de Sopro Negro", "小时黑息"),
                L("h transcurridas", "h elapsed", "h decorridas", "小时已过")
            };
            var despues = Valores(c);
            for (int i = 0; i < despues.Length; i++) Delta(despues[i] - valores[i], nombres[i]);
            var tipos = (TipoEstadoCaravana[])Enum.GetValues(typeof(TipoEstadoCaravana));
            var stos = Estados(c);
            for (int i = 0; i < stos.Length; i++)
                Delta(stos[i] - estados[i], ManagerListaEstadosCaravana.NombreTraducido(tipos[i]));

            var nueva = new SituacionBitacora(c);
            foreach (var par in nueva.heroes)
            {
                var p = par.Value;
                if (!heroes.TryGetValue(par.Key, out var viejo))
                {
                    salida.Add(p.nombre + ": " + L("se une", "joined", "entrou no grupo", "加入"));
                    continue;
                }
                string ficha = p.nombre + ": ";
                if (!viejo.muerto && p.muerto) { salida.Add(ficha + L("murió", "died", "morreu", "死亡")); continue; }
                if (p.herido != viejo.herido || p.gravedad != viejo.gravedad || !Mathf.Approximately(p.horasHerida, viejo.horasHerida))
                {
                    string herida = p.gravedad switch
                    {
                        GravedadHeridaCampania.Leve => L("herida leve", "minor injury", "ferimento leve", "轻伤"),
                        GravedadHeridaCampania.Grave => L("herida grave", "severe injury", "ferimento grave", "重伤"),
                        GravedadHeridaCampania.Moribundo => L("moribundo", "dying", "moribundo", "濒死"),
                        _ => p.herido ? L("herido", "injured", "ferido", "受伤")
                            : L("recuperado de la herida", "injury healed", "ferimento curado", "伤势痊愈")
                    };
                    salida.Add(ficha + herida + (p.horasHerida > 0 ? ": " + Numero(p.horasHerida) + " h" : ""));
                }
                if (p.fatigado != viejo.fatigado)
                    salida.Add(ficha + (p.fatigado
                        ? L("fatigado", "fatigued", "fatigado", "疲劳")
                        : L("sin fatiga", "no longer fatigued", "sem fadiga", "不再疲劳")));
                double xp = p.experiencia - viejo.experiencia;
                for (int nivel = viejo.nivel; nivel < p.nivel; nivel++)
                    xp += Personaje.ObtenerExperienciaNecesariaParaProximoNivel(nivel);
                Delta(xp, L("Experiencia", "XP", "Experiência", "经验") + " (" + p.nombre + ")");
                if (p.nivel > viejo.nivel) Delta(p.nivel - viejo.nivel, L("nivel", "level", "nível", "级") + " (" + p.nombre + ")");
                Delta(p.vida - viejo.vida, L("Vida", "Health", "Vida", "生命") + " (" + p.nombre + ")");
                if (!Mathf.Approximately(p.enfermedad, viejo.enfermedad))
                    salida.Add(ficha + (p.enfermedad > 0 ? L("enfermedad", "illness", "doença", "疾病") + ": " + Numero(p.enfermedad) + " h" : L("recuperado", "recovered", "recuperado", "痊愈")));
                if (!Mathf.Approximately(p.bendicion, viejo.bendicion))
                    salida.Add(ficha + L("bendición", "blessing", "bênção", "祝福") + ": " + Numero(p.bendicion) + " h");
                if (!Mathf.Approximately(p.moral, viejo.moral) || p.tipoMoral != viejo.tipoMoral)
                {
                    var etiqueta = p.tipoMoral == "Alta" ? L("Moral alta", "High morale", "Moral alta", "高昂士气")
                        : p.tipoMoral == "Baja" ? L("Moral baja", "Low morale", "Moral baixa", "低落士气")
                        : L("Moral", "Morale", "Moral", "士气");
                    salida.Add(ficha + etiqueta + ": " + Numero(p.moral) + " h");
                }
            }

            nueva.visibles.ExceptWith(visibles);
            nueva.atajos.ExceptWith(atajos);
            Delta(nueva.visibles.Count, L("nodos revelados", "nodes revealed", "nós revelados", "个已揭示节点"));
            Delta(nueva.atajos.Count, L("atajos", "shortcuts", "atalhos", "条捷径"));
            return salida;
        }
    }
}
