using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Pose = UnidadPoseController.TipoPoseActual;

// Secuencias RGBA de Blender, 640 x 400 a 48 fps. Sólo se carga el vestuario activo.
// El mismo origen (380,375) registra todos los recortes, incluso si el báculo sale del rectángulo.
internal sealed class SecuenciaPurificadora
{
    const float Fps = 48f;
    const int Pagina = 2048;
    const int Impulso = 6;
    // 1,25 s menos los 0,125 s de salida de la postura de turno, a 48 fps.
    const int ContactoHechizo = 54;
    // Evita repetir un cuadro al truncar tiempos acumulados como 11,99999 a 48 Hz.
    const float MargenCuadro = .0001f;
    struct Cuadro
    {
        internal Sprite pagina;
        internal int u, v, ancho, alto, x, y;
    }

    readonly Dictionary<string,List<Cuadro>> clips = new Dictionary<string,List<Cuadro>>();
    readonly Dictionary<int,Sprite> paginas = new Dictionary<int,Sprite>();
    readonly PerfilAnimacionIlustrada perfil;
    readonly Transform imagen;
    readonly UnidadPoseController controlador;
    readonly float melee;
    Cuadro actual;
    internal Sprite sprite => actual.pagina;
    string accion;
    int contacto;
    float entrada, tiempo, previo, avance, transicion, fase, faseTurno;
    bool esperar, moviendo, saliendo, mostrarImpacto;
    internal bool RostroEstable => accion == null && (transicion <= 0 || transicion >= 12);
    internal bool Muriendo => accion == "Caida";

    internal static UnidadAnimacionIlustrada Motor(Unidad u)
    {
        if (!(u is ClasePurificadora) || !u.TryGetComponent(out UnidadPoseController c) || c.targetImage == null) return null;
        return c.targetImage.GetComponent<UnidadAnimacionIlustrada>();
    }

    internal static SecuenciaPurificadora Crear(UnidadPoseController c, PerfilAnimacionIlustrada p)
    {
        if (p == null || !p.Coincide(c)) return null;
        string skin = p.name == "PurificadoraApariencia1" ? "1" : p.name == "PurificadoraApariencia2" ? "2" : null;
        if (skin == null) return null;
        var sec = new SecuenciaPurificadora(c,p);
        if (sec.Cargar("PurificadoraV2/"+skin+"/")) return sec;
        sec.Liberar();
        return null;
    }

    SecuenciaPurificadora(UnidadPoseController c,PerfilAnimacionIlustrada p)
    {
        perfil=p;
        controlador=c;
        imagen=c.targetImage.transform;
        melee=Mathf.Max(.01f,MeleeTimingUtility.CalcularPreImpactoMs(c)*.001f);
    }

    bool Cargar(string ruta)
    {
        var indice=Resources.Load<TextAsset>(ruta+"clips");
        if (indice==null) return false;
        int[] n=new int[7];
        foreach (string linea in indice.text.Split('\n'))
        {
            if (string.IsNullOrWhiteSpace(linea)) continue;
            var campos=linea.Trim().Split(',');
            if (campos.Length!=8) return false;
            for (int i=0;i<n.Length;i++)
                if (!int.TryParse(campos[i+1],out n[i]) || n[i]<0) return false;
            if (n[3]==0 || n[4]==0 || n[1]+n[3]>Pagina || n[2]+n[4]>Pagina ||
                n[5]+n[3]>640 || n[6]+n[4]>400) return false;
            if (!paginas.TryGetValue(n[0],out Sprite sp))
            {
                var tex=Resources.Load<Texture2D>(ruta+"p"+n[0]);
                if (tex==null) return false;
                float k=tex.width/(float)Pagina;
                // Las copias de UI sin ModifyMesh ven un idle entero, nunca la plancha de poses.
                sp=Sprite.Create(tex,new Rect(4*k,(Pagina-260)*k,202*k,256*k),Vector2.one*.5f,100*k,0,SpriteMeshType.FullRect);
                if (sp==null) return false;
                paginas.Add(n[0],sp);
            }
            if (!clips.TryGetValue(campos[0],out var lista)) clips.Add(campos[0],lista=new List<Cuadro>());
            lista.Add(new Cuadro {pagina=sp,u=n[1],v=n[2],ancho=n[3],alto=n[4],x=n[5],y=n[6]});
        }
        string[] nombres={"Idle","Listo","Turno","Dash","GolpeDoble","Danio","Esquiva","Caida",
                         "Enmendar","Salmo","Escudo","Pilares","Llama","Luz","Castigo","Purificacion"};
        int[] cantidades={336,13,120,17,72,20,24,48,98,107,95,102,58,96,94,103};
        for (int i=0;i<nombres.Length;i++)
            if (!clips.TryGetValue(nombres[i],out var serie) || serie.Count!=cantidades[i]) return false;
        Reiniciar();
        return true;
    }

    internal void Liberar()
    {
        CancelarCarga();
        foreach (var sp in paginas.Values)
        {
            if (Application.isPlaying) Object.Destroy(sp);
            else Object.DestroyImmediate(sp);
        }
        paginas.Clear();
        clips.Clear();
    }
    internal void Reiniciar()
    {
        CancelarCarga();
        accion=null;
        moviendo=saliendo=esperar=mostrarImpacto=false;
        entrada=transicion=fase=faseTurno=avance=tiempo=0;
        actual=clips["Idle"][0];
    }

    void Iniciar(string nombre,int punto=0,float demora=0,bool sincronizar=false)
    {
        CancelarCarga();
        if (Muriendo) return;
        moviendo=saliendo=mostrarImpacto=false;
        accion=nombre;
        contacto=punto;
        // Replegar la postura de turno sin consumir tiempo extra de combate.
        if (nombre=="Caida" || nombre=="Danio" || nombre=="Esquiva" || nombre=="Dash") entrada=0;
        else if (tiempo>0 || entrada==0) entrada=transicion;
        tiempo=avance=transicion=faseTurno=fase=0;
        previo=demora;
        esperar=sincronizar;
        actual=entrada>0 ? clips["Listo"][Mathf.RoundToInt(entrada)] : clips[nombre][0];
    }
    internal void Caer() => Iniciar("Caida");
    internal void Reaccion(bool evadir)
    {
        if (!esperar && !moviendo) Iniciar(evadir?"Esquiva":"Danio");
    }
    internal void Cambiar(Pose pose, Sprite origen)
    {
        if (Muriendo) return;
        if (pose==Pose.Mover)
        {
            if (moviendo) return;
            Iniciar("Dash");
            moviendo=true;
            return;
        }
        if (moviendo)
        {
            moviendo=false;
            saliendo=true;
            avance=16-(avance/Impulso)*10;
        }
        if (pose==Pose.Atacar && !esperar) Iniciar("GolpeDoble",27,melee);
        // La pose genérica conserva la duración anterior aunque Salmo tenga más cuadros.
        if (pose==Pose.Habilidad && accion==null) Iniciar("Salmo",ContactoHechizo,31/Fps);
    }
    // Centro de la abertura del báculo por cuadro (640 × 400, ambas apariencias).
    static readonly Dictionary<string,short[]> baculo = new Dictionary<string,short[]>
    {
        { "Enmendar", new short[] { 299,112, 299,112, 299,112, 298,112, 297,112, 297,112, 296,112, 295,111, 294,111, 293,111, 291,111, 290,111, 289,111, 287,111, 286,111, 285,111, 283,111, 282,111, 281,111, 280,111, 278,111, 277,111, 277,111, 276,111, 275,111, 275,111, 274,111, 274,111, 275,111, 275,111, 275,111, 276,111, 277,111, 278,111, 279,111, 280,111, 281,111, 282,111, 284,111, 285,111, 286,111, 288,111, 289,111, 291,111, 292,111, 293,111, 295,111, 296,111, 297,111, 298,111, 298,111, 299,111, 300,111, 300,111, 300,111 } },
        { "Salmo", new short[] { 299,112, 299,112, 299,112, 300,111, 301,111, 302,111, 303,110, 304,110, 305,109, 306,109, 308,108, 309,108, 311,107, 312,106, 314,106, 316,105, 317,105, 319,104, 320,104, 321,103, 322,103, 323,102, 324,102, 325,102, 325,101, 326,101, 326,101, 326,101, 325,100, 324,99, 323,98, 321,97, 318,95, 316,93, 313,91, 310,88, 307,86, 303,83, 300,80, 296,78, 293,75, 289,73, 285,70, 282,68, 278,66, 275,64, 272,62, 270,60, 267,59, 265,57, 263,56, 261,55, 260,54, 259,54, 259,54 } },
        { "Escudo", new short[] { 299,112, 299,112, 299,112, 300,112, 300,111, 301,111, 302,111, 303,111, 304,111, 305,110, 306,110, 307,110, 309,109, 310,109, 311,109, 313,108, 314,108, 315,108, 316,108, 317,107, 318,107, 319,107, 320,107, 320,107, 320,106, 321,106, 321,106, 320,106, 320,106, 319,106, 318,106, 317,105, 315,105, 313,105, 311,104, 309,104, 307,103, 305,102, 302,102, 300,101, 297,101, 295,100, 292,99, 290,99, 287,98, 285,98, 283,97, 281,97, 279,96, 278,96, 277,96, 275,96, 275,95, 274,95, 274,95 } },
        { "Llama", new short[] { 299,112, 300,111, 302,109, 305,107, 309,103, 313,100, 318,96, 322,93, 325,90, 327,89, 328,88, 325,87, 315,85, 301,82, 284,80, 265,78, 245,78, 227,79, 212,80, 200,82, 192,84, 189,84 } },
        { "Luz", new short[] { 299,112, 299,112, 299,112, 300,112, 301,111, 301,111, 302,111, 303,110, 305,110, 306,110, 307,109, 308,109, 310,108, 311,108, 313,107, 314,107, 316,106, 317,106, 318,106, 320,105, 321,105, 322,104, 323,104, 324,104, 324,104, 325,104, 325,104, 325,104, 325,103, 324,103, 323,102, 322,100, 320,98, 318,96, 315,94, 313,92, 310,89, 307,86, 304,84, 301,81, 297,78, 294,75, 291,73, 288,70, 285,68, 282,66, 279,63, 277,62, 274,60, 272,58, 271,57, 269,56, 268,55, 268,55, 267,55 } },
        { "Castigo", new short[] { 299,112, 299,112, 299,111, 300,109, 300,107, 300,105, 301,102, 302,99, 302,96, 303,93, 304,89, 304,86, 305,82, 306,79, 306,76, 307,72, 308,69, 308,67, 308,65, 309,63, 309,61, 310,60, 310,60, 309,60, 307,61, 305,62, 303,62, 300,63, 297,64, 293,66, 289,67, 285,69, 281,71, 277,73, 272,75, 267,78, 263,80, 258,83, 253,86, 248,89, 244,92, 239,96, 235,99, 231,102, 227,105, 224,108, 220,111, 218,114, 215,116, 213,119, 211,121, 209,122, 208,123, 208,123, 207,124 } },
        { "Purificacion", new short[] { 299,112, 299,112, 298,112, 297,112, 295,111, 293,111, 290,111, 287,111, 284,111, 281,111, 277,111, 274,111, 270,111, 266,111, 262,112, 259,112, 255,112, 252,113, 249,113, 246,114, 243,114, 240,114, 238,115, 237,115, 235,115, 235,116, 234,116, 235,115, 235,115, 236,113, 237,112, 238,109, 240,107, 242,104, 244,101, 246,98, 248,95, 251,91, 253,87, 256,84, 258,80, 261,76, 264,73, 266,69, 269,66, 271,63, 273,60, 275,57, 277,55, 279,52, 281,51, 282,49, 283,48, 283,47, 283,47 } },
        { "GolpeDoble", new short[] { 299,112, 300,111, 302,110, 304,108, 308,106, 313,103, 317,100, 322,97, 328,94, 332,92, 337,89, 341,87, 345,86, 347,86, 349,84, 350,78, 350,71, 348,66, 346,63, 342,62, 328,59, 302,59, 271,63, 238,76, 209,97, 187,119, 172,138, 167,145 } },
    };
    LiturgiaFx carga;

    Vector3 PuntaBaculo(int cuadro)
    {
        var puntos=baculo[accion];
        int j=2*Mathf.Clamp(cuadro,0,puntos.Length/2-1);
        var rect=((RectTransform)imagen).rect;
        var tr=imagen.lossyScale;
        float sy=rect.height*.851f*1.052f/293.4f;
        float sx=sy*Mathf.Abs(tr.y)/Mathf.Max(.00001f,Mathf.Abs(tr.x));
        return imagen.TransformPoint(new Vector3(
            rect.center.x+rect.width*perfil.desplazamientoHorizontal+(puntos[j]-380)*sx,
            rect.yMin+rect.height*(perfil.apoyo.y+.005f)+(375-puntos[j+1])*sy,0));
    }

    internal Vector3? OrigenLlama() => accion=="Llama" ? PuntaBaculo(contacto) : (Vector3?)null;

    void CancelarCarga()
    {
        if (carga) Object.Destroy(carga.gameObject);
        carga=null;
    }

    internal void Usar(Habilidad habilidad)
    {
        // El combate confirma el contacto. Los tiempos siguientes sólo ordenan la anticipación.
        switch (habilidad)
        {
            case GolpeBaston _: Iniciar("GolpeDoble",27,melee,true); break;
            case Enmendar _: Iniciar("Enmendar",ContactoHechizo,1.25f,true); break;
            case SalmoPurificador _: Iniciar("Salmo",ContactoHechizo,1.25f,true); break;
            case EscudodeFe _: Iniciar("Escudo",ContactoHechizo,1.25f,true); break;
            case PilaresDeLuz _: Iniciar("Pilares",ContactoHechizo,1.25f,true); break;
            case LlamaDivina _: Iniciar("Llama",21,.45f,true); break;
            case LuzCegadora _: Iniciar("Luz",ContactoHechizo,1.25f,true); break;
            case CastigaraLosMalvados _: Iniciar("Castigo",ContactoHechizo,1.25f,true); break;
            case Purificacion _: Iniciar("Purificacion",ContactoHechizo,1.25f,true); break;
            default: return;
        }
        if (esperar && baculo.ContainsKey(accion))
            carga=LiturgiaFx.Preparar(controlador.GetComponent<Unidad>(),habilidad,imagen);
    }

    internal void SoltarLlama()
    {
        if (accion=="Llama") Impactar();
    }
    internal void Impactar()
    {
        if (!esperar) return;
        esperar=false;
        mostrarImpacto=true;
        tiempo=previo;
        entrada=0;
        avance=contacto;
        actual=clips[accion][contacto];
        if (carga)
        {
            carga.Colocar(PuntaBaculo(contacto),1);
            carga.Soltar();
            carga=null;
        }
    }

    void Reposo(float dt,float velocidad)
    {
        bool activo=controlador.ObtenerPoseReposoActual()==perfil.origenTurnoActivo;
        if (activo && transicion>=12)
        {
            faseTurno=(faseTurno+dt*velocidad*Fps)%120;
            actual=clips["Turno"][(int)faseTurno];
        }
        else if (!activo && transicion<=0)
        {
            fase=(fase+dt*velocidad*Fps)%336;
            actual=clips["Idle"][(int)fase];
        }
        else
        {
            transicion=Mathf.MoveTowards(transicion,activo?12:0,dt*Fps);
            actual=clips["Listo"][Mathf.RoundToInt(transicion)];
            faseTurno=fase=0;
        }
    }
    internal void Paso(float dt,float velocidad)
    {
        if (accion==null) { Reposo(dt,velocidad); return; }
        var lista=clips[accion];
        if (moviendo) avance=Mathf.Min(Impulso,avance+dt*Fps);
        else if (saliendo) avance+=dt*Fps;
        else if (mostrarImpacto) mostrarImpacto=false;
        else
        {
            tiempo+=dt;
            if (esperar && tiempo>previo+2f) Impactar();
            float puente=entrada/(accion=="GolpeDoble"?170f:96f);
            if (tiempo<puente)
            {
                actual=clips["Listo"][Mathf.RoundToInt(entrada*(1-tiempo/puente))];
                return;
            }
            if (tiempo<previo && previo>puente)
                avance=Mathf.Min(contacto-1,contacto*(tiempo-puente)/(previo-puente)+MargenCuadro);
            else if (esperar) avance=contacto-1;
            else avance=contacto+(tiempo-previo)*Fps+MargenCuadro;
        }
        if (avance>=lista.Count && !Muriendo)
        {
            accion=null;
            entrada=0;
            saliendo=false;
            Reposo(0,velocidad);
            return;
        }
        actual=lista[Mathf.Clamp((int)avance,0,lista.Count-1)];
        if (esperar && carga) carga.Colocar(PuntaBaculo((int)avance),Mathf.Min(avance,contacto-1)/contacto);
    }

    internal void Ajustar(VertexHelper vh,Rect rect,Vector3 offset)
    {
        // Respeta la escala no uniforme del prefab, el reflejo y las copias de sombra/flash.
        var tr=imagen.lossyScale;
        float sy=rect.height*.851f*1.052f/293.4f;
        float sx=sy*Mathf.Abs(tr.y)/Mathf.Max(.00001f,Mathf.Abs(tr.x));
        var origen=new Vector3(rect.center.x+rect.width*perfil.desplazamientoHorizontal,
            rect.yMin+rect.height*(perfil.apoyo.y+.005f),0)+offset;
        UIVertex vert=default;
        var uv=sprite.rect;
        float tex=sprite.texture.width;
        for (int i=0;i<vh.currentVertCount;i++)
        {
            vh.PopulateUIVertex(ref vert,i);
            float u=(vert.uv0.x*tex-uv.xMin)/uv.width;
            float v=(vert.uv0.y*tex-uv.yMin)/uv.height;
            var esquina=new Vector3(rect.xMin+u*rect.width,rect.yMin+v*rect.height,0);
            var delta=vert.position-esquina;
            vert.position=origen+delta+new Vector3((actual.x+u*actual.ancho-380)*sx,
                (375-actual.y-(1-v)*actual.alto)*sy,0);
            vert.uv0=new Vector2((actual.u+u*actual.ancho)/Pagina,1-(actual.v+(1-v)*actual.alto)/Pagina);
            vh.SetUIVertex(vert,i);
        }
    }
}
