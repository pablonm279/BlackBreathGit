using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using static BitacoraTextos;
using static LibroUI;
using Object=UnityEngine.Object;

internal static class LibroCamino
{
    internal static void Santuario(GameObject panel){
        if(!panel || panel.TryGetComponent<LibroDocumento>(out _))return;
        var r=panel.transform;
        if(panel.TryGetComponent<Image>(out var fondo))LibroDocumento.Vestir(fondo,"Ruta",2);
        else LibroDocumento.Base(r,"Ruta");
        LibroDocumento.Vincular(r,"Ruta");
        var nota=r.Find("FondoTexto");
        if(nota)LibroDocumento.Vestir(nota.GetComponent<Image>(),"Archivo",5);
        foreach(var t in panel.GetComponentsInChildren<TextMeshProUGUI>(true)){
            if(t.name=="TituloEvento"||t.name=="txtHazOfrenda")t.color=Oro;
            else if(t.color.grayscale<.5f)t.color=Marfil;
        }
        foreach(var nombre in new[]{"btnOfrendaBueyes","btnOfrendaOro","btnSalir"}){
            var control=r.Find(nombre);
            if(control && control.TryGetComponent<Button>(out var b) && b.image)
                LibroDocumento.Vestir(b.image,nombre=="btnSalir"?"Archivo":"Solapa",10);
        }
    }
}
