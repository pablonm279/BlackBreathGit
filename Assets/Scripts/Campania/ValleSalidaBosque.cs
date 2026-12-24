using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// XZ del último nodo, recorrido en metros y variación de la semilla de relieve.
internal static class ValleSalidaBosque
{
    internal static Vector4 Localizar(AtributosZona zona, MapDecorator suelo)
    {
        var mapa = CampaignManager.Instance != null ? CampaignManager.Instance.scMapaManager : null;
        if (!mapa || mapa.scContenedordeNodos == null || !suelo || !zona.TexturaTerreno) return default;
        var jefe = mapa.scContenedordeNodos.listTodosNodos?.Find(n => n && n.EsNodoFinalZona() && n.gameObject.activeSelf);
        if (!jefe) return default;
        var p = jefe.transform.position;
        float borde = zona.TexturaTerreno.bounds.max.x;
        if (zona.TexturaTerrenoExtension) borde = Mathf.Max(borde,zona.TexturaTerrenoExtension.bounds.max.x);
        float largo = Mathf.Min(26f,borde-p.x-1.2f);
        if (largo < 5f) return default;
        var anterior = jefe.transform.Find("LineaOutroCampania");
        if (anterior) anterior.gameObject.SetActive(false);
        return new Vector4(p.x,p.z,largo,(suelo.GetReliefSeed() & 1023)*.017f);
    }

    internal static float Eje(Vector4 salida, float dx)
    {
        float t = Mathf.Clamp01(dx/salida.z);
        return salida.y + Mathf.SmoothStep(0,4.8f,t)
            - (1.75f+.30f*Mathf.Sin(salida.w))*Mathf.Sin(3*Mathf.PI*t)*Mathf.Sin(Mathf.PI*t);
    }

    internal static bool Despejar(Vector4 salida, Vector3 p)
    {
        float dx = p.x-salida.x;
        if (salida.z <= 0 || dx < .5f) return false;
        return dx > 3.5f + 1.35f*Mathf.Sin((p.z-salida.y)*.51f+salida.w)
            || Mathf.Abs(p.z-Eje(salida,dx)) < 1.28f;
    }

    internal static bool Retirar(AtributosZona zona, GameObject prefab, Vector3 p)
    {
        Vector4 salida = zona.SalidaBosque;
        if (!Despejar(salida,p)) return false;
        if (prefab == zona.BosqueAngustiante_Piedra1 || prefab == zona.BosqueAngustiante_Piedra2
            || prefab == zona.BosqueAngustiante_ArbolSano1)
            return Mathf.Abs(p.z-Eje(salida,p.x-salida.x)) < 1.6f;
        return prefab == zona.BosqueAngustiante_ArbolQuemado1 || prefab == zona.BosqueAngustiante_ArbolQuemado2
            || prefab == zona.BosqueAngustiante_ArbolQuemado3 || prefab == zona.BosqueAngustiante_Raices
            || prefab == zona.BosqueAngustiante_ManchaCeniza1 || prefab == zona.BosqueAngustiante_Llama
            || prefab == zona.BosqueAngustiante_LlamaEspectral;
    }
}

public sealed partial class AdornosBosqueArdiente
{
    Material gravaSalida;

    void CrearSendaSalida()
    {
        Vector4 salida = zona.SalidaBosque;
        if (salida.z <= 0) return;
        var shader = Resources.Load<Shader>("CaminoRegional");
        if (!shader || !shader.isSupported) return;
        int tramos = Mathf.CeilToInt(salida.z*8);
        var puntos = new List<Vector3>(tramos+1);
        for (int i=0; i<=tramos; i++)
        {
            float dx = salida.z*i/tramos;
            Vector3 p = new Vector3(salida.x+dx, terreno.center.y, ValleSalidaBosque.Eje(salida,dx));
            if (!decorador.TrySampleTerrainMesh(p,out var pie)) break;
            puntos.Add(raiz.transform.InverseTransformPoint(pie+Vector3.up*.055f));
        }
        if (puntos.Count < 2) return;
        var m = new Mesh { name="Camino de salida del bosque", hideFlags=HideFlags.DontSave };
        CaminoMesh.ConstruirFranja(puntos,m,.43f,2.4f,true,true,decorador,raiz.transform,.055f);
        var uv = m.uv;
        var colores = m.colors;
        var v = m.vertices;
        int seccion = v.Length/puntos.Count;
        for (int j=0; j<v.Length; j++)
        {
            // CaminoRegional lee la distancia transversal en [-1,1].
            uv[j].y = 2*uv[j].y-1;
            int i = j/seccion;
            float t = i/(puntos.Count-1f);
            v[j] = Vector3.Lerp(puntos[i],v[j],Mathf.Lerp(1,.58f,t*t));
            colores[j].a *= Mathf.SmoothStep(1,0,Mathf.InverseLerp(.72f,1,t));
        }
        m.vertices=v; m.colors=colores; m.uv=uv; m.RecalculateBounds();
        mallas.Add(m);
        gravaSalida = new Material(shader) { name="Grava de salida", hideFlags=HideFlags.DontSave };
        gravaSalida.SetTexture("_MainTex",Resources.Load<Texture2D>("BosqueArdienteSenderoGrava"));
        gravaSalida.SetTexture("_Costra",Resources.Load<Texture2D>("BosqueArdienteSueloQuemado"));
        gravaSalida.SetVector("_Tramo",new Vector4(1,3,0,0));
        gravaSalida.SetFloat("_Decorativo",1);
        var go = new GameObject(m.name) { layer=raiz.layer };
        go.transform.SetParent(raiz.transform,false);
        go.AddComponent<MeshFilter>().sharedMesh=m;
        var renderer=go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=gravaSalida;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
    }

    // Los ejemplares comparten lotes, materiales y sombras de contacto con el lindero.
    void PlantarSalida(Arboleda grupo, List<Vector3> vertices, List<Vector2> uv)
    {
        Vector4 salida = zona.SalidaBosque;
        if (salida.z <= 0) return;
        bool matas = grupo.baja;
        var azar = new System.Random(decorador.GetReliefSeed() ^ (matas ? 71261 : 67109));
        float Entre(float a,float b) => Mathf.Lerp(a,b,(float)azar.NextDouble());
        int inicioPrado = grupo.pies.Count;
        int cantidad = matas ? GraphicsQuality.PickInt(165,310,480) : 44;
        for (int i=0;i<cantidad;i++)
        {
            float dx = Entre(3.4f,salida.z+3);
            float z = Entre(terreno.min.z+.5f,terreno.max.z+1.8f);
            // Tres robles separados a ambos lados de la senda. Dejar los otros al fondo.
            bool cercano = !matas && i < 3;
            if (cercano)
            {
                dx = salida.z*(.25f+i*.15f)+Entre(-.55f,.55f);
                z = ValleSalidaBosque.Eje(salida,dx)+(i==1 ? -4.6f : 3.6f)+Entre(-.48f,.48f);
            }
            else if (!matas && Mathf.Abs(z-salida.y)<7) continue;
            if (matas && i%4==0)
                z = ValleSalidaBosque.Eje(salida,dx)+(i%8==0 ? 1 : -1)*Entre(.82f,2.2f);
            var centro = new Vector3(salida.x+dx,terreno.center.y,z);
            if (!cercano && Mathf.PerlinNoise(dx*.24f,z*.26f+salida.w)<(matas ? .35f : .53f)) continue;
            int cantidadLocal = cercano ? 1 : matas ? azar.Next(2,6) : azar.Next(1,4);
            for (int j=0;j<cantidadLocal;j++)
            {
                Vector3 p = centro+new Vector3(Entre(-1,1),0,Entre(-.7f,.7f));
                float margen = matas ? .86f : 2.4f;
                if (Mathf.Abs(p.z-ValleSalidaBosque.Eje(salida,p.x-salida.x)) < margen) continue;
                if (!decorador.TrySampleTerrainMesh(p,out var suelo)) continue;
                float h = cercano ? Entre(1.62f,2.12f) : matas ? Entre(.12f,.36f) : Entre(.8f,1.72f);
                int variante = cercano ? (i%2)*2 : azar.Next(4);
                var r = matas ? new Rect(.005f+.5f*(variante%2),.61f,.48f,.223f) : RoblesUV[variante];
                float ancho = h*r.width/r.height;
                var pie = raiz.transform.InverseTransformPoint(suelo)-Vector3.up*(h*.055f);
                var izq = pie-Vector3.right*ancho*.45f;
                var der = izq+Vector3.right*ancho;
                Vector3 punta = new Vector3(Entre(-.09f,.11f),1,matas ? .29f : 0)*h;
                vertices.Add(izq); vertices.Add(der); vertices.Add(der+punta); vertices.Add(izq+punta);
                bool espejo = azar.Next(2)==0;
                float a = espejo ? r.xMax : r.xMin, b = espejo ? r.xMin : r.xMax;
                uv.Add(new Vector2(a,r.yMin)); uv.Add(new Vector2(b,r.yMin));
                uv.Add(new Vector2(b,r.yMax)); uv.Add(new Vector2(a,r.yMax));
                grupo.pies.Add(suelo);
            }
        }

        if (!matas) return;
        // Las flores nacen de las propias matas. Reutilizar la margarita del atlas.
        grupo.inicioFlores = grupo.pies.Count;
        var petalos = new Rect(414f/1254,874f/1254,28f/1254,27f/1254);
        for (int i=inicioPrado; i<grupo.inicioFlores; i++)
        {
            var suelo = grupo.pies[i];
            if (suelo.x < salida.x+5 || Mathf.Abs(suelo.z-ValleSalidaBosque.Eje(salida,suelo.x-salida.x)) > 7) continue;
            var alto = vertices[i*4+3]-vertices[i*4];
            if (alto.y < .21f || azar.Next(6)!=0) continue;
            int cantidadFlores = azar.Next(2,5);
            for (int j=0; j<cantidadFlores; j++)
            {
                float tam = Entre(.066f,.112f);
                var pie = Vector3.Lerp(vertices[i*4],vertices[i*4+1],Entre(.15f,.85f))+alto*Entre(.45f,.82f);
                var lado = Vector3.right*tam*.5f;
                var punta = new Vector3(Entre(-.32f,.32f),.8f,.55f)*tam;
                vertices.Add(pie-lado); vertices.Add(pie+lado);
                vertices.Add(pie+lado+punta); vertices.Add(pie-lado+punta);
                uv.Add(petalos.min); uv.Add(new Vector2(petalos.xMax,petalos.yMin));
                uv.Add(petalos.max); uv.Add(new Vector2(petalos.xMin,petalos.yMax));
                grupo.pies.Add(suelo);
            }
        }
    }
}
