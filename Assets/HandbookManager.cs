using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class HandbookManager : MonoBehaviour
{
    private const int SolapaInicial = 1;

    // Guarda el texto español original de cada TextMeshProUGUI del handbook la primera vez que
    // se traduce, para poder re-traducir siempre desde el original real (nunca desde un texto
    // que ya podría estar en chino) sin depender del barrido global de traducción, que corre una
    // sola vez al iniciar/cambiar idioma y puede no haber alcanzado a este contenido.
    private static readonly Dictionary<TextMeshProUGUI, string> textosOriginalesHandbook = new Dictionary<TextMeshProUGUI, string>();

    public GameObject solapaZonas;
    public GameObject solapaMapa;
    public GameObject solapaCiviles;
    public GameObject solapaRecursos;
    public GameObject solapaAlientoNegro;
    public GameObject solapaPersonajes;
    public GameObject solapaExploracion;

    public GameObject solapaEstados;



    public GameObject elOtroHandbook;

    public bool esdeBatalla;

    void OnEnable()
    {
        AbrirSolapa(SolapaInicial);
    }

    public void AbrirSolapa(int ID)
    {
        int nIdioma = TRADU.i != null ? TRADU.i.nIdioma : 1;
        CerrartodasSolapas();

        GameObject target = ObtenerSolapa(ID);

        if (target == null) return;

        GameObject hijoActivado = ActivarContenidoPorIdioma(target, nIdioma);

        if (hijoActivado != null)
        {
            foreach (TextMeshProUGUI texto in hijoActivado.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                string actual = ManualCaravana.Reemplazo(this, texto);
                if (actual != null) texto.text = actual;
                else if (nIdioma == TRADU.IdiomaChinoSimplificado) texto.text = LeerTexto(texto, nIdioma);
            }
        }

        if (target.transform.childCount > 0)
        {
            var tm = target.transform.GetChild(0).GetComponent<TextMeshProUGUI>();
            if (tm != null) tm.color = Color.white;
        }
    }

    void CerrartodasSolapas()
    {
        GameObject[] solapas = {
            solapaZonas, solapaMapa, solapaCiviles, solapaRecursos,
            solapaAlientoNegro, solapaPersonajes, solapaEstados, solapaExploracion
        };
        for (int i = 0; i < solapas.Length; i++)
        {
            var s = solapas[i];
            if (s == null) continue;
            if (s.transform.childCount > 0)
            {
                var tm = s.transform.GetChild(0).GetComponent<TextMeshProUGUI>();
                if (tm != null) tm.color = esdeBatalla ? Color.red : Color.cyan; // restore inactive/original color
            }
        }
        foreach (var s in solapas)
        {
            if (s == null) continue;
            for (int i = 1; i < s.transform.childCount; i++)
            {
                s.transform.GetChild(i).gameObject.SetActive(false);
            }
        }
    }


    public void AbrirElOtroHandbook()
    {
        if (elOtroHandbook != null)
        {
            elOtroHandbook.SetActive(true);
            this.gameObject.SetActive(false);

            HandbookManager otro = elOtroHandbook.GetComponent<HandbookManager>();
            if (otro != null)
            {
                otro.AbrirSolapa(SolapaInicial);
            }
        }
    }
    
    public void cerrarHandbook()
    {
        transform.parent.gameObject.SetActive(false);
    }

    public GameObject ObtenerContenido(int id, int idioma)
    {
        return ObtenerContenidoPorIdioma(ObtenerSolapa(id), idioma);
    }

    public string LeerTexto(TextMeshProUGUI texto, int idioma)
    {
        string actualizado = ManualCaravana.Reemplazo(this, texto);
        if (actualizado != null) return actualizado;
        if (idioma != TRADU.IdiomaChinoSimplificado || TRADU.i == null)
            return ResistenciasManualTexto.Aclarar(HeridasManualTexto.ReemplazarSeccionVieja(texto.text));

        if (!textosOriginalesHandbook.TryGetValue(texto, out string original))
        {
            original = texto.text;
            textosOriginalesHandbook[texto] = original;
        }
        return string.IsNullOrEmpty(original) ? original : ResistenciasManualTexto.Aclarar(HeridasManualTexto.ReemplazarSeccionVieja(TRADU.i.Traducir(original)));
    }

    private GameObject ObtenerSolapa(int id)
    {
        switch (id)
        {
            case 1: return solapaZonas;
            case 2: return solapaMapa;
            case 3: return solapaCiviles;
            case 4: return solapaRecursos;
            case 5: return solapaAlientoNegro;
            case 6: return solapaPersonajes;
            case 7: return solapaEstados;
            case 8: return solapaExploracion;
            default: return null;
        }
    }

    private static GameObject ActivarContenidoPorIdioma(GameObject solapa, int idioma)
    {
        GameObject contenido = ObtenerContenidoPorIdioma(solapa, idioma);
        if (contenido != null)
            contenido.SetActive(true);
        return contenido;
    }

    private static GameObject ObtenerContenidoPorIdioma(GameObject solapa, int idioma)
    {
        if (solapa == null || solapa.transform.childCount <= 1)
            return null;

        int hijo = 1;
        if (idioma == TRADU.IdiomaIngles && solapa.transform.childCount > 2)
            hijo = 2;
        else if (idioma == TRADU.IdiomaPortugues && solapa.transform.childCount > 3)
            hijo = 3;
        return solapa.transform.GetChild(hijo).gameObject;
    }
}
