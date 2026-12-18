using System;
using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

// Representacion del plantel persistente, no una fuente alternativa de datos.
// Si no hay milicia no se construyen mallas, materiales ni objetos.
internal sealed class EscoltaMiliciaMapa : IDisposable
{
    readonly Transform convoy;
    readonly Func<float,V> puntoRuta;
    readonly List<ModeloMilicianoMapa> vista=new();
    readonly Dictionary<TipoMiliciano,Mesh> mallas=new();
    readonly List<SueloPrevio> sueloPrevio=new();
    Material material;
    Transform grupo;
    V anclajeAnterior;
    bool anclada;

    struct SueloPrevio
    {
        internal bool valido;
        internal V posicion, suelo, pose;
        internal bool posada;
        internal Quaternion giro;
    }

    internal EscoltaMiliciaMapa(Transform convoy,Func<float,V> puntoRuta)
    {
        this.convoy=convoy;
        this.puntoRuta=puntoRuta;
    }

    void Sincronizar(IReadOnlyList<Miliciano> plantilla)
    {
        bool igual=plantilla.Count==vista.Count;
        if(igual)
        {
            for(int i=0;i<plantilla.Count;i++)
                if(plantilla[i]==null || plantilla[i].Id!=vista[i].Id || plantilla[i].Tipo!=vista[i].Tipo)
                {igual=false;break;}
        }
        if(igual)return;
        var anteriores=new Dictionary<string,ModeloMilicianoMapa>(vista.Count,StringComparer.Ordinal);
        foreach(var persona in vista) anteriores.Add(persona.Id,persona);
        vista.Clear();
        sueloPrevio.Clear();
        foreach(var miliciano in plantilla){
            if(miliciano==null || string.IsNullOrEmpty(miliciano.Id))continue;
            if(miliciano.Tipo!=TipoMiliciano.Lancero && miliciano.Tipo!=TipoMiliciano.Ballestero)continue;
            if(anteriores.TryGetValue(miliciano.Id,out var modelo)){
                anteriores.Remove(miliciano.Id);
                if(modelo.Tipo==miliciano.Tipo) { vista.Add(modelo);sueloPrevio.Add(default);continue; }
                modelo.Dispose();
            }
            if(!grupo){
                grupo=new GameObject("Escolta de la caravana (mapa)").transform;
                grupo.gameObject.layer=convoy.gameObject.layer;
                material=new Material(Resources.Load<Shader>("Caravana/Adornos"));
                material.SetFloat("_Desgaste",.79f);
            }
            if(!mallas.TryGetValue(miliciano.Tipo,out var malla)){
                malla=ModeloMilicianoMapa.CrearMalla(miliciano.Tipo);
                mallas.Add(miliciano.Tipo,malla);
            }
            vista.Add(new ModeloMilicianoMapa(grupo,miliciano.Id,miliciano.Tipo,malla,material));
            sueloPrevio.Add(default);
        }
        foreach(var modelo in anteriores.Values) modelo.Dispose();
    }

    // Distribucion fija por el orden del plantel. Solo cambia con altas/bajas
    // o al variar la longitud del convoy; nunca por cursor/camara/seleccion.
    internal static Vector2 Puesto(int indice,float largo)
    {
        int zona=indice%3, orden=indice/3, par=orden/2;
        float centro=zona==0?-.24f:zona==1?largo*.43f:largo+.19f;
        float separacion=.255f*par;
        // Alternar lados en el mismo tramo antes de agregar una nueva fila.
        // Las filas de frente/cola crecen solo en la direccion libre.
        float ajuste=zona==0?-separacion:zona==2?separacion:
            Mathf.Min(largo*.13f,separacion)*(par%2==1?1:-1);
        float lado=(zona+orden)%2==0?-1:1;
        return new Vector2(centro+ajuste,lado*(zona==1?.65f:.51f));
    }

    internal void Actualizar(IReadOnlyList<Miliciano> plantilla,MapDecorator terreno,float largo,float escala,
        bool viaje,float visible,V adelante)
    {
        if(plantilla==null){Ocultar();return;}
        Sincronizar(plantilla);
        if(visible<.001f){Ocultar();return;}
        V delta=convoy.position-anclajeAnterior;
        float avance=V.ProjectOnPlane(delta,V.up).magnitude;
        bool salto=!anclada || delta.sqrMagnitude>2.25f;
        anclajeAnterior=convoy.position;
        anclada=true;
        for(int i=0;i<vista.Count;i++)
        {
            Vector2 puesto=Puesto(i,largo);
            V a=puntoRuta(puesto.x-.086f), b=puntoRuta(puesto.x+.086f);
            V giro=V.ProjectOnPlane(a-b,V.up);
            giro=giro.sqrMagnitude>1e-7f?giro.normalized:adelante;
            V lateral=V.Cross(V.up,giro);
            V objetivo=puntoRuta(puesto.x)+lateral*puesto.y;
            var previo=sueloPrevio[i];
            if(!previo.valido || (previo.posicion-objetivo).sqrMagnitude> .000144f)
            {
                previo.valido=true;
                previo.posicion=objetivo;
                previo.suelo=terreno && terreno.TrySampleSurface(objetivo,out var piso,out _,.014f)?piso:objetivo;
            }
            objetivo.y=previo.suelo.y;
            Quaternion orientacion=Quaternion.LookRotation(giro);
            if(previo.posada && !salto)
            {
                // El borde de una loma o la union de dos muestras del rastro
                // puede cambiar el objetivo de golpe. Recuperar terreno y
                // rumbo en varias pisadas, sin dar saltos con cada muestra.
                float dt=Time.deltaTime;
                objetivo=SuavizarPose(previo.pose,objetivo,avance,dt);
                orientacion=Quaternion.Slerp(previo.giro,orientacion,1-Mathf.Exp(-12*dt));
            }
            previo.posada=true;
            previo.pose=objetivo;
            previo.giro=orientacion;
            sueloPrevio[i]=previo;
            vista[i].Posar(objetivo,orientacion,escala,Time.deltaTime,Time.time,visible,viaje);
        }
    }

    internal static V SuavizarPose(V origen,V destino,float avance,float dt)
    {
        float suave=1-Mathf.Exp(-16*dt);
        V paso=V.ProjectOnPlane(destino-origen,V.up)*suave;
        paso=V.ClampMagnitude(paso,Mathf.Max(dt*.145f,avance*2.3f));
        paso.y=Mathf.Clamp((destino.y-origen.y)*suave,-.026f-avance*.70f,.026f+avance*.70f);
        return origen+paso;
    }

    internal void Ocultar()
    {
        anclada=false;
        for(int i=0;i<vista.Count;i++){
            var figura=vista[i];
            figura.Posar(V.zero,Quaternion.identity,1,0,0,0,false);
            sueloPrevio[i]=default;
        }
    }

    public void Dispose()
    {
        foreach(var persona in vista)persona.Dispose();
        foreach(var malla in mallas.Values)UnityEngine.Object.Destroy(malla);
        if(material)UnityEngine.Object.Destroy(material);
        if(grupo)UnityEngine.Object.Destroy(grupo.gameObject);
    }
}
