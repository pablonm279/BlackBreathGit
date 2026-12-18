#if UNITY_EDITOR
using System.Collections.Generic;
using P=UnityEngine.PlayerPrefs;

// Solo el recorrido de integración usa valores efímeros.
public static class PreferenciasPruebaTutorial
{
    static Dictionary<string,int> memoria;
    public static void Iniciar() => memoria=new Dictionary<string,int>();
    public static void Cerrar() => memoria=null;
    public static int GetInt(string k,int d=0) => memoria==null ? P.GetInt(k,d) :
        memoria.TryGetValue(k,out int v) ? v : k=="nIdioma" || k=="dificultad_index" ? P.GetInt(k,d) : d;
    public static void SetInt(string k,int v){if(memoria==null)P.SetInt(k,v);else memoria[k]=v;}
    public static void DeleteKey(string k){if(memoria==null)P.DeleteKey(k);else memoria.Remove(k);}
    public static void Save(){if(memoria==null)P.Save();}
}
#endif
