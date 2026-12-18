using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using Pose = UnidadPoseController.TipoPoseActual;

// Cuadros renderizados en Blender. El pivote de ambos vestuarios es (305,14)
// en un lienzo de 500 x 360. Los recortes del atlas conservan ese origen.
internal sealed class SecuenciaDuelista
{
    internal const float Escala = .92f;
    internal sealed class Cuadro
    {
        internal Sprite sprite;
        internal Vector2 origen, punta;
    }

    private readonly Dictionary<string,List<Cuadro>> clips = new Dictionary<string,List<Cuadro>>();
    private readonly UnidadPoseController controlador;
    private readonly PerfilAnimacionIlustrada perfil;
    private readonly float escalaCuerpo, apoyoVertical;
    private readonly ClaseDuelista unidad;
    private string accion;
    private float reloj, duracion, contacto, avance = -1f;
    private bool esperar, guardia;
    private double fase, faseTurno;
    private bool turnoActivo;
    private bool habilidadPropia;
    private readonly Cuadro dash;
    private Cuadro actual;
    internal bool RostroEstable => accion == null && (!turnoActivo || faseTurno >= .5);
    internal bool Muriendo => accion == "Caida";
    internal bool Mostrando => actual != null;

    internal static SecuenciaDuelista Crear(UnidadPoseController c, PerfilAnimacionIlustrada p, ClaseDuelista u)
    {
        if (u == null || p == null || !p.Coincide(c)) return null;
        string carpeta = p.name == "DuelistaApariencia1" ? "1" : p.name == "DuelistaApariencia2" ? "2" : null;
        if (carpeta == null) return null;
        var sec = new SecuenciaDuelista(c,p,u);
        if (sec.Cargar("DuelistaV7/" + carpeta + "/")) return sec;
        sec.Liberar();
        return null;
    }

    private SecuenciaDuelista(UnidadPoseController c, PerfilAnimacionIlustrada p, ClaseDuelista u)
    {
        controlador = c;
        perfil = p;
        bool alternativa = p.name == "DuelistaApariencia2";
        escalaCuerpo = Escala * (alternativa ? 1.036f : 1f);
        apoyoVertical = p.apoyo.y + (alternativa ? .036f : .023f);
        unidad = u;
        // Lienzo de 1536 x 1024. La cadera se centra en x=305 y el apoyo en y=14.
        dash = new Cuadro { origen = new Vector2(177f, 9.25f), punta = new Vector2(466f, 46f) };
    }

    private bool Cargar(string ruta)
    {
        dash.sprite = Resources.Load<Sprite>(ruta + "Impulso");
        if (dash.sprite == null) return false;
        var indice = Resources.Load<TextAsset>(ruta + "clips");
        if (indice == null) return false;
        var paginas = new Dictionary<int, Texture2D>();
        foreach (string linea in indice.text.Split('\n'))
        {
            if (string.IsNullOrWhiteSpace(linea)) continue;
            var campos = linea.Trim().Split(',');
            if (campos.Length != 10) return false;
            int[] v = new int[9];
            for (int i=0;i<9;i++) if (!int.TryParse(campos[i+1],out v[i])) return false;
            if (!paginas.TryGetValue(v[0],out var tex))
            {
                tex = Resources.Load<Texture2D>(ruta+"p"+v[0]);
                if (tex == null) return false;
                paginas.Add(v[0], tex);
            }
            float escala = tex.width / 2048f;
            Sprite sp = Sprite.Create(tex,new Rect(v[1]*escala,v[2]*escala,v[3]*escala,v[4]*escala),
                Vector2.one*.5f,100f*escala,0,SpriteMeshType.FullRect);
            if (sp == null) return false;
            sp.name = campos[0];
            if (!clips.TryGetValue(campos[0],out var lista)) clips.Add(campos[0], lista = new List<Cuadro>());
            lista.Add(new Cuadro { sprite=sp, origen=new Vector2(v[5],v[6]), punta=new Vector2(v[7],v[8]) });
        }
        return clips.Count == 16 && clips.TryGetValue("Idle", out var idle) && idle.Count == 336
            && clips.TryGetValue("Turno", out var turno) && turno.Count == 120
            && clips.TryGetValue("Guardia", out var guardiaClip) && guardiaClip.Count == 136
            && clips.TryGetValue("Estocada", out var basico) && basico.Count == 72;
    }

    internal void Liberar()
    {
        foreach (var lista in clips.Values)
            foreach (var frame in lista)
            {
                if (Application.isPlaying) Object.Destroy(frame.sprite);
                else Object.DestroyImmediate(frame.sprite);
            }
        clips.Clear();
    }

    internal static UnidadAnimacionIlustrada Motor(Unidad u)
    {
        if (!(u is ClaseDuelista) || !u.TryGetComponent(out UnidadPoseController pc) || pc.targetImage == null) return null;
        return pc.targetImage.GetComponent<UnidadAnimacionIlustrada>();
    }

    internal void Reiniciar()
    {
        accion = null;
        avance = -1;
        esperar = guardia = false;
        turnoActivo = false;
        faseTurno = fase = reloj = 0;
        actual = null;
    }

    internal void Lanzar(string nombre, float segundos, bool sincronizar=false)
    {
        bool provocacion = nombre == "Presencia" || nombre == "Desafio";
        if (Muriendo || (!provocacion && !clips.ContainsKey(nombre))) return;
        if (accion == "Tambaleo" && nombre == "Danio") return;
        if ((avance >= 0 || esperar) && (nombre == "Danio" || nombre == "Esquiva")) return;
        if (provocacion || nombre == "EnGarde" || nombre == "Aire" || nombre == "Riposte") habilidadPropia = true;
        // Atacar establece una pose previa. El nombre definitivo llega al sincronizar.
        if (!provocacion && (sincronizar || nombre != "Estocada")) AudioDuelista.Accion(nombre);
        accion = nombre;
        reloj = 0;
        avance = -1;
        duracion = Mathf.Max(.05f, segundos);
        esperar = sincronizar;
        contacto = nombre == "Respuesta" || nombre == "Desafio" ? duracion*.5f : MeleeTimingUtility.CalcularPreImpactoMs(controlador)*.001f;
    }

    internal void Impactar()
    {
        if (!esperar) return;
        esperar = false;
        contacto = reloj;
        duracion = contacto + (accion=="Carga" ? .58f : .34f);
    }

    internal void Recorrido(string nombre, float progreso)
    {
        if (Muriendo) return;
        if (accion != nombre) Lanzar(nombre,1f);
        avance = Mathf.Clamp01(progreso);
    }

    internal void Cambiar(Pose pose, Sprite sprite)
    {
        if (Muriendo) return;
        if (pose == Pose.Habilidad && (sprite == perfil.pasadaEstocada || sprite == controlador.poseMover)) return;
        if (pose == Pose.Habilidad) habilidadPropia = false;

        // El controlador puede volver a Idle antes de registrar el buff.
        // La entrada entrega su último cuadro directamente a Guardia.
        if (pose == Pose.Idle && (accion == "EnGarde" || (accion=="Desafio" && esperar))) return;
        if (pose == Pose.Idle && avance < 0 && !esperar && reloj < duracion && accion != null) return;
        accion = null;
        avance = -1;
        esperar = false;
        if (pose == Pose.Mover) AudioDuelista.Accion("Dash");
        if (pose == Pose.Atacar) Lanzar("Estocada",controlador.duracionPoseAtacar);
    }

    internal void Paso(float dt)
    {
        reloj += accion=="Desafio" && esperar && Time.timeScale>0 ? dt/Time.timeScale : dt;
        float paso = dt * UnidadAmbientMotionFx.ObtenerFactorRespiracion(unidad);
        fase += paso;
        if (turnoActivo) faseTurno += paso;
    }

    private Sprite Elegir(string nombre, float t)
    {
        var lista = clips[nombre];
        actual = lista[Mathf.RoundToInt(Mathf.Clamp01(t)*(lista.Count-1))];
        return actual.sprite;
    }

    // El primer cuadro del siguiente ciclo no se almacena dos veces.
    // La entrada de Turno termina en el cuadro 24 y se reproduce una sola vez.
    private Sprite Ciclo(string nombre, double segundos, float fps, int entrada = 0)
    {
        var lista = clips[nombre];
        int indice = (int)(segundos * fps + .0001);
        if (indice >= lista.Count) indice = entrada + (indice-entrada) % (lista.Count-entrada);
        actual = lista[indice];
        return actual.sprite;
    }

    internal Sprite Evaluar(Pose pose, Sprite origen, float tiempo)
    {
        actual = null;
        bool enGuardia = controlador.poseIdle != null && controlador.poseIdle == controlador.poseTurnoActivo
            && controlador.poseIdle != perfil.origenIdle;
        if (guardia != enGuardia) { guardia = enGuardia; fase = 0; }
        Sprite reposo = pose == Pose.Idle ? origen : controlador.ObtenerPoseReposoActual();
        bool activo = !enGuardia && reposo == perfil.origenTurnoActivo;
        if (turnoActivo != activo)
        {
            turnoActivo = activo;
            faseTurno = pose == Pose.Idle && accion == null ? 0f : .5f;
        }
        if (accion != null)
        {
            if (accion == "EnGarde" && reloj >= duracion)
            {
                if (!enGuardia) return Elegir("EnGarde", 1f);
                accion = null;
                fase = 0;
                return Ciclo("Guardia", 0, 40f);
            }
            if (avance >= 0) return Elegir(accion,avance);
            if (reloj < duracion || esperar || Muriendo)
            {
                float t = reloj/duracion;
                if (accion=="Presencia")
                {
                    // Saludo vertical, dos invitaciones cortas con la punta y retirada.
                    float h = t<.27f ? Mathf.SmoothStep(0,.40f,t/.27f)
                        : t<.68f ? .40f+.17f*Mathf.Pow(Mathf.Sin((t-.27f)*2f*Mathf.PI/.41f),2f)
                        : Mathf.SmoothStep(.40f,0,(t-.68f)/.32f);
                    return Elegir("EnGarde",h);
                }
                if (accion=="Desafio")
                {
                    // Retirar el torso, pasar el peso al pie delantero y salir del cruce.
                    float u = Mathf.Clamp01(reloj/Mathf.Max(.01f,contacto));
                    if (u<.55f) return Elegir("Esquiva",u/.55f);
                    float avanceCorto = u<1 || esperar ? Mathf.Lerp(.10f,.41f,(u-.55f)/.45f) :
                        Mathf.Lerp(.41f,1,(reloj-contacto)/Mathf.Max(.01f,duracion-contacto));
                    return Elegir("AFondo",avanceCorto);
                }
                if (accion=="AFondo" || accion=="Punta" || accion=="Estocada" || accion=="Carga" || accion=="Respuesta")
                {
                    float centro = accion=="Estocada" ? .36f : accion=="Carga" ? .46f : accion=="Respuesta" ? .45f : .41f;
                    t = esperar || reloj < contacto
                        ? Mathf.Lerp(0,centro, reloj/Mathf.Max(.01f,contacto))
                        : Mathf.Lerp(centro,1,(reloj-contacto)/Mathf.Max(.01f,duracion-contacto));
                }
                // La preparación retiene el codo. La extensión acelera hasta el contacto
                // y la punta queda suspendida antes de recoger el brazo.
                if(accion=="Estocada")
                {
                    if(t<.36f) t*=.54f+.46f*t/.36f;
                    else if(t<.67f) t=.36f+(t-.36f)*(.51f+.49f*(t-.36f)/.31f);
                }
                return Elegir(accion,t);
            }
            accion = null;
        }
        // La pose de impulso dura lo que dure el recorrido, incluso entre casillas.
        if (pose == Pose.Mover)
        {
            actual = dash;
            return dash.sprite;
        }
        if (pose == Pose.Habilidad && origen != controlador.poseHabilidad) return null;
        if (pose == Pose.Habilidad && !habilidadPropia) return null;
        if (enGuardia) return Ciclo("Guardia",fase,40f);
        if (activo) return Ciclo("Turno",faseTurno,48f,24);
        return reposo == perfil.origenIdle ? Ciclo("Idle",fase,48f) : null;
    }

    private Vector2 Posicion(Rect rect,Vector2 p)
    {
        Vector2 centro = rect.min + Vector2.Scale(rect.size,new Vector2(perfil.apoyo.x+perfil.desplazamientoHorizontal,apoyoVertical));
        Vector2 delta = (p-new Vector2(305,14)) * escalaCuerpo;
        delta.x *= .90f;
        return centro + Vector2.Scale(delta, new Vector2(rect.width*perfil.escalaHorizontal*.75f,rect.height)) / 287f;
    }

    internal Vector2 Punta(Rect rect,bool contacto)
    {
        return Posicion(rect,contacto ? clips["Estocada"][26].punta : actual.punta);
    }

    // Los cuadros de Danio y Esquiva casi no se mueven: se suma un retroceso
    // corto hacia atrás (+x en el lienzo) con apoyo fijo en los pies (305,14).
    private Vector2 Retroceso(Vector2 p)
    {
        if (actual == dash || (accion != "Danio" && accion != "Esquiva") || duracion <= 0f) return p;
        float t = Mathf.Clamp01(reloj/duracion);
        float k = t < .22f ? Mathf.SmoothStep(0f,1f,t/.22f) : 1f - Mathf.SmoothStep(0f,1f,(t-.22f)/.78f);
        float alto = Mathf.Max(0f, p.y-14f);
        if (accion == "Danio")
            p.x += k*(6f + alto*.075f);
        else
        {
            p.x += k*(22f + alto*.05f);
            p.y = 14f + alto*(1f - .035f*k);
        }
        return p;
    }

    internal void Ajustar(VertexHelper vh, Rect rect, Vector3 desplazamiento)
    {
        // Usar la misma escala corporal y el mismo apoyo que los cuadros del atlas.
        // La capa extendida ocupa más ancho sin estirar la ilustración.
        Vector2 tam = actual == dash ? new Vector2(336f,224f)
            : actual.sprite.rect.size * (2048f/actual.sprite.texture.width);
        var borde = UnityEngine.Sprites.DataUtility.GetOuterUV(actual.sprite);
        UIVertex v = default;
        for(int i=0;i<vh.currentVertCount;i++)
        {
            vh.PopulateUIVertex(ref v,i);
            // Shadow y Outline desplazan copias de los vertices, pero conservan las UV.
            Vector2 uv = new Vector2((v.uv0.x-borde.x)/(borde.z-borde.x),
                (v.uv0.y-borde.y)/(borde.w-borde.y));
            Vector3 delta = v.position - (Vector3)(rect.min + Vector2.Scale(rect.size,uv));
            v.position = (Vector3)Posicion(rect,Retroceso(actual.origen+Vector2.Scale(tam,uv))) + desplazamiento + delta;
            vh.SetUIVertex(v,i);
        }
    }
}
