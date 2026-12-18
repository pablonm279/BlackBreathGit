using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;
using Piezas = temblequecaravana.Piezas;
using Object = UnityEngine.Object;

// Medidas en las mismas unidades locales del modelo de la caravana.
public sealed class ModelosCampamento : IDisposable
{
    const int Palo = 0x65442e, Cuerda = 0x96744e, Cuero = 0x392923, Bronce = 0xa18b65;
    readonly Transform raiz;
    readonly Func<V,V> suelo;
    readonly List<Mesh> mallas = new();
    readonly List<Material> materiales = new();
    readonly List<(Transform hueso, Quaternion baseLocal, float fase, bool cola)> gestos = new();
    Transform llamas;
    readonly List<Transform> chispas = new();
    Material madera, pelaje;
    Light luz;
    public Transform Centro => raiz;

    public ModelosCampamento(V posicion, Quaternion giro, float escala, Func<V,V> superficie)
    {
        suelo = superficie;
        raiz = new GameObject("Campamento de la caravana").transform;
        raiz.SetPositionAndRotation(posicion, giro);
        raiz.localScale = V.one * escala;
    }

    Material Acabado(float desgaste)
    {
        var mat = new Material(Resources.Load<Shader>("Caravana/Adornos"));
        mat.SetFloat("_Desgaste", desgaste);
        mat.SetVector("_Altura", raiz.worldToLocalMatrix.GetRow(1));
        materiales.Add(mat);
        return mat;
    }

    Transform Grupo(string nombre, V sitio, float angulo = 0)
    {
        var t = new GameObject(nombre).transform;
        t.SetParent(raiz, false);
        t.position = suelo(raiz.TransformPoint(sitio));
        t.localRotation = Quaternion.Euler(0, angulo, 0);
        return t;
    }

    Transform Pieza(Transform padre, string nombre, Mesh m, Material mat)
    {
        var obj = new GameObject(nombre, typeof(MeshFilter), typeof(MeshRenderer));
        obj.transform.SetParent(padre, false);
        obj.GetComponent<MeshFilter>().sharedMesh = m;
        obj.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return obj.transform;
    }

    Mesh Guardar(Piezas p)
    {
        var m = p.Malla();
        mallas.Add(m);
        return m;
    }

    public void Montar(float civiles, temblequecaravana[] carros)
    {
        madera = Acabado(1);
        pelaje = Acabado(.84f);
        pelaje.SetFloat("_Piel", 1);
        int cantidad = civiles > 140 ? 7 : civiles > 95 ? 6 : civiles > 60 ? 5 : 4;
        int[] lonas = { 0xb39a76, 0x763d36, 0x676850, 0x968770, 0x525962, 0xc4b395, 0x825d46 };
        // Dejar libre el acceso a la hoguera y el costado de la caballada.
        V[] sitios = { new(-6,0,9), new(2,0,10), new(9,0,6), new(10,0,-2),
                       new(6,0,-9), new(-5,0,-9), new(1,0,-11) };
        for (int i = 0; i < cantidad; i++) Tienda(sitios[i], i, lonas[i]);
        int n = 0;
        foreach (var carro in carros)
        {
            if (!carro || !carro.gameObject.activeInHierarchy) continue;
            if (carro.Paño) Estandarte(carro);
            n++;
        }
        int j = 0;
        foreach (var carro in carros)
            if (carro && carro.gameObject.activeInHierarchy) Caballo(carro, j++, n);
        Piquete(n);
        Fogata();
        Animar(0, 0);
    }

    void Tienda(V punto, int i, int tono)
    {
        float giro = Mathf.Atan2(-punto.x,-punto.z)*Mathf.Rad2Deg;
        var t = Grupo("Carpa " + (i+1), punto, giro + (i%2==0 ? 7 : -9));
        var p = new Piezas();
        float h = i == 1 ? 5.85f : 4.55f + .29f*(i%3);
        float ancho = i >= 4 ? 2.35f : 2.86f;
        float fondo = i >= 4 ? 2.25f : 2.8f;
        int ribete = i == 0 || i == 5 ? 0x73443a : 0x46362b;
        V Techo(int lado, float u, float v)
        {
            float flecha = Mathf.Sin(Mathf.PI*v);
            return new V(lado*(ancho*u - .18f*Mathf.Sin(Mathf.PI*u)),
                Mathf.Lerp(h, .72f, u) - .32f*flecha - .24f*Mathf.Sin(Mathf.PI*u), Mathf.Lerp(-fondo,fondo,v));
        }
        for (int s = -1; s <= 1; s += 2)
        {
            for (int k = 0; k < 5; k++)
            {
                float a = k/5f, b = (k+1)/5f;
                for (int j = 0; j < 3; j++)
                {
                    float u = j/3f, v = (j+1)/3f;
                    p.Quad(Techo(s,u,a),Techo(s,u,b),Techo(s,v,b),Techo(s,v,a), tono);
                    if (k == 0 || k == 4)
                    {
                        float z = k == 0 ? a : b;
                        p.Palo(Techo(s,u,z), Techo(s,v,z),.065f,ribete);
                    }
                }
                V izq = Techo(s,1,a), der = Techo(s,1,b);
                p.Quad(izq,der,new(der.x,-.42f,der.z),new(izq.x,-.42f,izq.z),tono);
                p.Palo(izq,der,.07f,ribete);
                if (s == 1) p.Palo(Techo(s,0,a),Techo(s,0,b),.075f,Cuero);
            }
            V cima = new(0,h,fondo), borde = new(s*ancho,.72f,fondo);
            V interior = new(s*1.02f,0,fondo+.05f);
            V pliegue = new(s*1.55f,1.24f,fondo+.28f);
            V baseLateral = new(s*ancho,-.4f,fondo);
            p.Tri(cima,borde,pliegue,tono);
            p.Tri(pliegue,borde,baseLateral,tono);
            p.Tri(pliegue,baseLateral,interior,tono);
            p.Tri(cima,pliegue,interior,ribete);
            p.Palo(cima,pliegue,.06f,Cuerda);
            p.Palo(new(s*1.32f,1.15f,fondo+.29f),new(s*1.8f,1.26f,fondo+.24f),.08f,Cuero);
            p.Tri(cima,interior,new(0,-.15f,fondo-.18f),0x180f0b);
            p.Tri(new(0,h,-fondo),new(s*ancho,-.35f,-fondo),new(0,-.35f,-fondo),tono);
            foreach (float z in new[]{-fondo,fondo})
            {
                V estaca = new(s*(ancho+.75f),0,z+.18f*Mathf.Sign(z));
                p.Palo(estaca-V.up*.3f,estaca+V.up*.55f,.081f,Palo);
                p.Palo(Techo(s,.7f,z<0?0:1),estaca+V.up*.31f,.032f,Cuerda);
            }
            if (i%2==0)
            {
                V parche = V.up*.07f;
                p.Quad(Techo(s,.37f,.43f)+parche,Techo(s,.36f,.65f)+parche,
                    Techo(s,.59f,.67f)+parche,Techo(s,.6f,.45f)+parche,ribete);
            }
        }
        p.Palo(new(0,h,-fondo-.24f),new(0,h,fondo+.28f),.095f,Palo);
        p.Palo(new(0,h-.13f,fondo),new(0,h+.31f,fondo),.08f,Cuero);
        if (i%2==1)
        {
            V caja = new(-1.95f,.53f,fondo+.88f);
            p.Caja(caja,new(1.38f,1.13f,1.16f),Palo);
            foreach (float x in new[]{-.48f,.48f})
                p.Caja(caja+V.right*x,new(.13f,1.2f,1.22f),Cuero);
        }
        Pieza(t,"Lona, vientos y estacas",Guardar(p),Acabado(i%3==1 ? .26f : i%3==0 ? 1 : .65f));
    }

    void Estandarte(temblequecaravana carro)
    {
        var t = Grupo("Estandarte", new(-2.6f,0,1.7f),90);
        var p = new Piezas();
        p.Palo(V.down*.3f,V.up*7.3f,.105f,Palo);
        p.Tubo(V.up*7.23f,V.up*7.68f,.2f,0,Bronce);
        for (int i=0;i<3;i++) p.Palo(V.up*(.42f+i*.23f),V.up*(.55f+i*.23f),.16f,Cuerda);
        Pieza(t,"Asta",Guardar(p),madera);
        // Compartir la malla animada que ya ondea en el carro delantero.
        var paño = Pieza(t,"Paño",carro.Paño,madera);
        paño.localPosition = new(1.43f,-2.05f,3.86f);
        var textura = carro.TexturaPaño;
        if (textura)
        {
            var bloque = new MaterialPropertyBlock();
            temblequecaravana.AplicarTexturaPaño(bloque, textura);
            var renderer = paño.GetComponent<Renderer>();
            var estampado = temblequecaravana.CrearMaterialPañoPersonalizado();
            if (estampado)
            {
                materiales.Add(estampado);
                renderer.sharedMaterial = estampado;
            }
            renderer.SetPropertyBlock(bloque);
        }
    }

    void Piquete(int n)
    {
        var t = Grupo("Palenque",new(-7.9f,0,0));
        var p = new Piezas();
        float largo = Mathf.Max(3,n*1.12f);
        foreach(float z in new[]{-largo,0,largo})
            p.Palo(new(0,-.45f,z),new(0,2.25f,z),.14f,Palo);
        p.Palo(new(0,1.87f,-largo-.3f),new(0,1.87f,largo+.3f),.11f,Cuero);
        Pieza(t,"Travesaño",Guardar(p),madera);
    }

    void Caballo(temblequecaravana carro, int i, int n)
    {
        Transform origen = carro.transform;
        var modelo = origen.Find("horse_model").GetComponent<SkinnedMeshRenderer>();
        var t = Grupo("Caballo " + (i+1), new(-11.25f-.25f*(i%2),0,(i-(n-1)*.5f)*Mathf.Min(3,14f/n)), 84+11*(i%2));
        // Copiar sólo los huesos usados por el caballo, sin clonar el Animator ni el carro.
        var copia = new Dictionary<Transform,Transform> { [origen] = t };
        Transform Copiar(Transform fuente)
        {
            if (!fuente) return null;
            if (copia.TryGetValue(fuente,out var existente)) return existente;
            var hijo = new GameObject(fuente.name).transform;
            hijo.SetParent(Copiar(fuente.parent),false);
            hijo.localPosition=fuente.localPosition;
            hijo.localRotation=fuente.localRotation;
            hijo.localScale=fuente.localScale;
            copia[fuente]=hijo;
            bool cola = fuente.name=="Horse_Rig_Tail_01";
            if (cola || fuente.name=="Horse_Rig_Neck_01SHJnt")
                gestos.Add((hijo,hijo.localRotation,i*2.31f,cola));
            return hijo;
        }
        var piel = Copiar(modelo.transform).gameObject.AddComponent<SkinnedMeshRenderer>();
        piel.sharedMesh = modelo.sharedMesh;
        piel.bones = Array.ConvertAll(modelo.bones, Copiar);
        piel.rootBone = Copiar(modelo.rootBone);
        piel.localBounds = modelo.localBounds;
        piel.sharedMaterial = pelaje;
        var mp = new MaterialPropertyBlock();
        modelo.GetPropertyBlock(mp);
        piel.SetPropertyBlock(mp);
        foreach (var extra in origen.GetComponentsInChildren<MeshFilter>())
        {
            if (extra.name!="Crin" && extra.name!="Gualdrapa") continue;
            var h = Copiar(extra.transform);
            h.gameObject.AddComponent<MeshFilter>().sharedMesh = extra.sharedMesh;
            h.gameObject.AddComponent<MeshRenderer>().sharedMaterial = madera;
        }
    }

    static V Radio(float angulo) => new(Mathf.Cos(angulo),0,Mathf.Sin(angulo));

    void Fogata()
    {
        Transform t = Grupo("Fogata", V.zero);
        var p = new Piezas();
        p.Tubo(V.down*.14f,V.up*.14f,2.18f,1.9f,0x241b17,15);
        p.Tubo(V.up*.14f,V.up*.19f,1.39f,1.29f,0xb53b0d,13,true);
        for (int i=0; i<16; i++)
        {
            V c = Radio(i*Mathf.PI/8)*1.92f;
            p.Tubo(c-V.up*.24f,c+V.up*(.35f+.14f*Mathf.Cos(i*2)),.53f,.34f,
                i%3==0 ? 0x736456 : 0x514941,6);
        }
        for (int i=0; i<7; i++)
        {
            V e = Radio(i*2.42f);
            p.Palo(e*1.42f+V.up*.27f,-e*.65f+V.up*(.8f+i*.07f),.21f,0x3b2216);
            p.Palo(e*1.44f+V.up*.26f,e*1.5f+V.up*.23f,.17f,0x95542b);
        }
        for (int i=0; i<3; i++)
        {
            V c = new(3.8f,.23f+i*.15f,-1+i*.43f);
            p.Palo(c-V.right*.95f,c+V.right*.95f,.23f,Palo);
        }
        Pieza(t,"Brasero de piedra y leña",Guardar(p),madera);
        luz = new GameObject("Lumbre").AddComponent<Light>();
        luz.transform.SetParent(t,false);
        luz.transform.localPosition = V.up*2.6f;
        luz.range = raiz.lossyScale.x*14;
        luz.color = new Color(1,.46f,.16f);
        luz.shadows = LightShadows.None;
        luz.enabled = false;
        // Usar el emisor común del bosque con su humo, sin los focos ni las llamas aleatorias del mapa.
        var bosque = Resources.Load<GameObject>("ObjetosMapa/Llama1GO");
        var fuego = bosque ? bosque.transform.Find("Llama_BosqueArdiente/Fuego") : null;
        if (fuego)
        {
            llamas = new GameObject("Fuego de campamento").transform;
            llamas.SetParent(t,false);
            llamas.localPosition = new V(0,.38f,-.18f);
            for (int i=-1; i<=1; i++)
            {
                var llama = Object.Instantiate(fuego,llamas,false);
                llama.localPosition = new V(i*.72f,0,i==0 ? 0 : -.36f);
                llama.localScale = V.one * (i==0 ? 5.6f : 3.6f);
                // Una sola columna de humo para el brasero.
                if (i!=0) llama.Find("Humo")?.gameObject.SetActive(false);
                foreach (var foco in llama.GetComponentsInChildren<Light>(true)) foco.enabled = false;
                foreach (var ps in llama.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var main = ps.main;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                    main.useUnscaledTime = true;
                }
            }
        }
        else Debug.LogWarning("No se encontró el fuego del Bosque Ardiente para el campamento.");
        var ascua = new Piezas();
        ascua.Tubo(V.zero,V.up*.15f,.061f,.012f,0xffb83c,4,true);
        Mesh chispa = Guardar(ascua);
        for(int i=0; i<21; i++)
        {
            var brasa = Pieza(t,"Ascua",chispa,madera);
            brasa.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            chispas.Add(brasa);
        }
    }

    public void Animar(float t, float visibilidad)
    {
        foreach (var mat in materiales) mat.SetFloat("_Visibilidad",visibilidad);
        luz.enabled = visibilidad > .01f;
        luz.intensity = visibilidad*(3.15f+.47f*Mathf.Sin(9*t)+.29f*Mathf.Sin(17*t));
        if (llamas) llamas.localScale = V.one * visibilidad;
        for(int i=0;i<chispas.Count;i++)
        {
            float u = Mathf.Repeat(t*(.39f+i*.011f)+i*.614f,1);
            chispas[i].localPosition = Radio(i*2.47f+u*4)*(.45f+u*.68f)+new V(u*u*2,1+u*5,0);
            chispas[i].localScale = V.one*Mathf.Sin(u*Mathf.PI);
        }
        foreach (var g in gestos)
        {
            float a = Mathf.Sin(t*.93f+g.fase), b = Mathf.Sin(t*1.43f+g.fase);
            g.hueso.localRotation = g.baseLocal;
            if (g.cola) g.hueso.Rotate(raiz.right, 12*b, Space.World);
            else
            {
                g.hueso.Rotate(raiz.forward, -9-10*a, Space.World);
                g.hueso.Rotate(raiz.up, 6*b, Space.World);
            }
        }
    }

    public void Dispose()
    {
        if (raiz)
        {
            raiz.gameObject.SetActive(false);
            Object.Destroy(raiz.gameObject);
        }
        foreach (var m in mallas) Object.Destroy(m);
        foreach (var mat in materiales) Object.Destroy(mat);
    }
}
