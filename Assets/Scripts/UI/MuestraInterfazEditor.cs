#if UNITY_EDITOR
using System;
using System.IO;
using System.Threading;
using UnityEngine;

// Observa únicamente la salida del AudioListener del juego en el recorrido temporal.
// El hilo de audio nunca espera, escribe archivos ni modifica el búfer de Unity.
[DisallowMultipleComponent]
public sealed class MuestraInterfazEditor : MonoBehaviour
{
    short[] datos;
    int frecuencia;
    int usados;
    public int Posicion => Volatile.Read(ref usados);
    public void Preparar()
    {
        frecuencia=AudioSettings.outputSampleRate;
        if(frecuencia>0 && frecuencia<=192000)
            Volatile.Write(ref datos,new short[frecuencia*240]);
    }
    void OnAudioFilterRead(float[] buffer,int canales)
    {
        var destino=Volatile.Read(ref datos);
        if(destino==null || canales<1)return;
        int k=usados;
        for(int i=0;i+canales<=buffer.Length && k<destino.Length;i+=canales)
        {
            float v=0;
            for(int j=0;j<canales;j++)v+=buffer[i+j];
            destino[k++]=(short)(32767*Math.Max(-1f,Math.Min(1f,v/canales)));
        }
        Volatile.Write(ref usados,k);
    }
    public void Guardar(string archivo)
    {
        var audio=Interlocked.Exchange(ref datos,null);
        int n=Posicion;
        if(audio==null || n==0)return;
        using var f=new BinaryWriter(File.Create(archivo));
        f.Write(0x46464952); f.Write(36+n*2); f.Write(0x45564157); f.Write(0x20746d66);
        f.Write(16); f.Write((short)1); f.Write((short)1); f.Write(frecuencia); f.Write(frecuencia*2);
        f.Write((short)2); f.Write((short)16); f.Write(0x61746164); f.Write(n*2);
        byte[] bytes=new byte[n*2];
        Buffer.BlockCopy(audio,0,bytes,0,bytes.Length);
        f.Write(bytes);
    }
}
#endif
