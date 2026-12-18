using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Reacción aditiva sobre el cuadro que ya resolvió cada clase. No sustituye
// la pose, no mueve la raíz y no reinicia el reloj de una habilidad o de daño.
internal sealed class GestoSalvacion
{
    const float Reflejos = .35f, Mental = .53f, Fortaleza = .45f;
    readonly bool segunda;
    float reflejos, mental, fortaleza;

    internal GestoSalvacion(bool segunda) => this.segunda = segunda;

    internal bool Activa => reflejos > 0 || mental > 0 || fortaleza > 0;

    internal void Iniciar(int tipo)
    {
        // Varias fuentes pueden pedir la misma tirada en el mismo impacto.
        switch (tipo)
        {
            case Unidad.TipoSalvacionReflejos: if (reflejos <= 0) reflejos = Reflejos; break;
            case Unidad.TipoSalvacionMental: if (mental <= 0) mental = Mental; break;
            case Unidad.TipoSalvacionFortaleza: if (fortaleza <= 0) fortaleza = Fortaleza; break;
        }
    }

    internal void Paso(float dt)
    {
        reflejos = Mathf.Max(0, reflejos - dt);
        mental = Mathf.Max(0, mental - dt);
        fortaleza = Mathf.Max(0, fortaleza - dt);
    }

    static float S(float a, float b, float t) => Mathf.SmoothStep(0, 1, (t-a)/(b-a));

    // Mismas curvas de cabeza para la salvación y la duda. Fase continua al
    // cambiar de ritmo, sin tocar velocidad de Animator ni disparar otra tirada.
    internal static float TiempoMentalParaDuda(float segundos)
    {
        float t = Mathf.Max(0f, segundos);
        return .80f * (.70f * Mathf.Min(2f, t) + Mathf.Max(0f, t - 2f));
    }

    static void CurvasMentales(float m, out float giro, out float menton)
    {
        giro = S(.04f,.21f,m) - 1.90f*S(.21f,.47f,m) + 1.40f*S(.47f,.71f,m) - .50f*S(.71f,1,m);
        menton = S(0,.17f,m)*(1-S(.66f,1,m));
    }

    internal void AplicarMentalDuda(VertexHelper vh, float segundos, float pesoGesto)
    {
        int n = vh.currentVertCount;
        if (n < 4) return;
        float tiempoGesto = TiempoMentalParaDuda(segundos);
        // Dejar el cuerpo neutro tras dos pasadas, sin acortar la espera de la IA.
        if (tiempoGesto >= Mental * 2f) return;
        float m = Mathf.Repeat(tiempoGesto, Mental) / Mental;
        CurvasMentales(m, out float giroDuda, out float mentonDuda);

        // Los enemigos no comparten anclajes de rostro (algunos ni siquiera
        // son humanoides). Adaptar el gesto a la parte alta de su malla real,
        // manteniendo el encuadre, el suelo y las poses originales.
        if (n == 4 || n == 6) Articular(vh, 1, 14);
        n = vh.currentVertCount;
        float minY = float.PositiveInfinity, maxY = float.NegativeInfinity;
        float minX = float.PositiveInfinity, maxX = float.NegativeInfinity;
        UIVertex v = default;
        for (int i=0; i<n; i++)
        {
            vh.PopulateUIVertex(ref v,i);
            minY = Mathf.Min(minY,v.position.y);
            maxY = Mathf.Max(maxY,v.position.y);
            minX = Mathf.Min(minX,v.position.x);
            maxX = Mathf.Max(maxX,v.position.x);
        }
        float alto = maxY - minY, ancho = maxX - minX;
        if (alto < .001f || ancho < .001f) return;
        for (int i=0; i<n; i++)
        {
            vh.PopulateUIVertex(ref v,i);
            float y = (v.position.y-minY)/alto;
            if (y <= .46f) continue;
            float x = Mathf.Clamp01((v.position.x-minX)/ancho) - .5f;
            float peso = S(.46f,.84f,y) * pesoGesto;
            v.position.x += Mathf.Min(alto, ancho*1.35f) * peso * (.035f*giroDuda - .005f*mentonDuda);
            v.position.y += alto * peso * (.025f*giroDuda*x - .018f*mentonDuda);
            vh.SetUIVertex(v,i);
        }
    }

    // Anclajes del ojo de perfil en el encuadre de cada prefab, en unidades
    // de 1/400 del alto del Image desde el centro inferior, antes del espejo.
    static Vector2 Mirada(Unidad u, bool segunda, bool atento, bool guardia)
    {
        if (u is ClaseDuelista)
        {
            if (guardia) return segunda ? new Vector2(-1,323) : new Vector2(-6,313);
            return new Vector2((segunda ? 19 : 15) - (atento ? 14 : 0), segunda ? (atento ? 336 : 338) : 328);
        }
        if (u is ClaseCaballero)
        {
            if (guardia) return segunda ? new Vector2(-14,298) : new Vector2(-10,301);
            if (atento) return segunda ? new Vector2(-2,356) : new Vector2(0,357);
            return segunda ? new Vector2(17,357) : new Vector2(18,365);
        }
        if (u is ClaseExplorador)
        {
            if (u.ObtenerEstaEscondido()>0) return segunda ? new Vector2(-88,287) : new Vector2(-111,279);
            return segunda ? (atento ? new Vector2(-16,354) : new Vector2(-13,365))
                           : (atento ? new Vector2(-40,358) : new Vector2(-37,370));
        }
        if (u is ClaseAcechador)
        {
            if (u.ObtenerEstaEscondido()>0) return segunda ? new Vector2(-90,249) : new Vector2(-93,241);
            return segunda ? (atento ? new Vector2(-6,378) : new Vector2(12,388)) : new Vector2(atento ? -9 : 7,atento ? 377 : 386);
        }
        if (u is ClaseAlabardero)
            return new Vector2((segunda ? -24 : -13) - (atento ? 11 : 0), (segunda ? 325 : 321) - (atento ? 10 : 0));
        if (u is ClaseCanalizador) return segunda ? new Vector2(-83,361) : new Vector2(-62,atento ? 360 : 366);
        return new Vector2(-17 - (atento ? 13 : 0), (segunda ? 350 : 341) - (atento ? 7 : 0));
    }

    Vector2 ojo;
    float desvio, tension, soltar, giro, menton, cierre;
    bool sombrero, asta, caballero;

    internal void Aplicar(VertexHelper vh, int capas, Rect rect, Vector3 offset,
        UnidadPoseController pc, PerfilAnimacionIlustrada perfil, Unidad u, bool rostroEstable)
    {
        if (rect.width <= 0 || rect.height <= 0) return;
        bool atento = pc.ObtenerPoseReposoActual() == perfil.origenTurnoActivo;
        bool guardia = pc.poseIdle && pc.poseIdle == pc.poseTurnoActivo && pc.poseIdle != perfil.origenIdle;
        ojo = Mirada(u, segunda, atento, guardia);
        sombrero = u is ClaseDuelista || (u is ClaseAlabardero && !segunda);
        caballero = u is ClaseCaballero;
        asta = u is ClasePurificadora || u is ClaseAlabardero || u is ClaseExplorador;

        float r = 1 - reflejos/Reflejos, f = 1 - fortaleza/Fortaleza, m = 1 - mental/Mental;
        desvio = S(0,.26f,r) - 1.1f*S(.29f,.76f,r) + .1f*S(.76f,1,r);
        tension = S(0,.27f,f) * (1-S(.53f,.96f,f));
        soltar = S(.5f,.77f,f) * (1-S(.77f,1,f));
        // Dos cambios de sentido, el segundo más corto. El mentón baja antes del giro.
        CurvasMentales(m, out giro, out menton);
        cierre = S(0,.12f,m)*(1-S(.74f,.94f,m));

        var tr = pc.targetImage.rectTransform.lossyScale;
        float sy = rect.height/400;
        float sx = sy*Mathf.Abs(tr.y)/Mathf.Max(.00001f,Mathf.Abs(tr.x));
        Vector3 centro = new Vector3(rect.center.x,rect.yMin) + offset;
        // Las planchas de la Duelista y la Purificadora y el idle del Caballero
        // llegan como rectángulos. Los otros rigs ya tienen articulaciones.
        if (vh.currentVertCount == 4*capas || vh.currentVertCount == 6*capas)
            Articular(vh, capas);
        // SecuenciaCaballero.DibujarCapa usa 48 divisiones y añade al final
        // los cuatro vértices independientes de la hoja en las poses articuladas.
        const int cuerpoCaballero = 49*49;
        int total = vh.currentVertCount;
        int porCapa = total/capas;
        UIVertex v = default;
        for (int i=0; i<total; i++)
        {
            vh.PopulateUIVertex(ref v,i);
            Vector3 p = v.position-centro;
            Vector2 d = Desplazar(new Vector2(p.x/sx,p.y/sy));
            // Piezas rígidas de los atlas, incluidos los dos tramos de cuerda.
            if (u is ClaseExplorador)
            {
                float x = v.uv0.x*1536;
                if ((x>683 && x<854) || (x>=1245 && x<=1337)) continue;
                if (x<683) d *= S(490,340,(1-v.uv0.y)*1024);
            }
            if (u is ClaseAlabardero && v.uv0.x*1774 >= 1484 && v.uv0.y > .57f) continue;
            if (caballero && porCapa == cuerpoCaballero+4 && i%porCapa >= cuerpoCaballero) continue;
            v.position += new Vector3(d.x*sx,d.y*sy);
            vh.SetUIVertex(v,i);
        }
        bool oculto = (u is ClaseDuelista && !segunda) || (u is ClaseAcechador && !segunda)
            || (segunda && (u is ClasePurificadora || u is ClaseCanalizador));
        if (cierre > 0 && rostroEstable && !oculto)
        {
            Vector2 p = ojo + Desplazar(ojo);
            Parpado(vh, centro + new Vector3(p.x*sx,p.y*sy), sx, sy, capas);
        }
    }

    Vector2 Desplazar(Vector2 p)
    {
        Vector2 q = p-ojo;
        // El peso de la cabeza termina en el cuello. Aislar la punta del
        // bastón, el arco y el brazo levantado de la guardia.
        float lado = Mathf.Abs(q.x-10);
        float cabeza = S(-52,-15,q.y) * (1-S(27,58,lado));
        if (sombrero && q.x > 0) cabeza = Mathf.Max(cabeza,S(-9,22,q.y));
        float alcance = S(asta ? -74 : -112, asta ? -25 : -38, q.x);
        if (caballero) alcance = S(-54,-10,q.x);
        float torso = S(-166,-48,q.y) * alcance;
        float brazo = S(-196,-93,q.y)*(1-S(-75,-27,q.y))*alcance;
        float hombro = torso*(1-cabeza);
        float x = desvio*(19*torso + 5*cabeza);
        float y = -desvio*(5*torso + .065f*Mathf.Clamp(q.x,-54,54)*hombro);
        // El pecho se abre, los codos se separan, la barbilla se encaja
        // entre los hombros y éstos se relajan un instante más tarde.
        x += tension * (brazo*3 + 3.5f*hombro) * Mathf.Clamp((q.x-17)/51,-1,1);
        y += tension*(7*hombro - 5*cabeza - 3*brazo) - 2*soltar*torso;
        // La cara recorre más arco que la nuca. El pelo sigue el cambio de dirección.
        float frente = 1-S(1,34,q.x);
        x += cabeza*((5 + 5*frente + .048f*q.y)*giro - 1.5f*menton);
        y += cabeza*(.065f*giro*(q.x-9) - menton*(3 + 3*frente));
        return new Vector2(x,y);
    }

    UIVertex[] esquinas;
    void Articular(VertexHelper vh, int capas, int divisiones = 32)
    {
        int n = vh.currentVertCount;
        if (esquinas == null || esquinas.Length<n) esquinas = new UIVertex[n];
        for (int i=0; i<n; i++) vh.PopulateUIVertex(ref esquinas[i],i);
        int paso = n/capas;
        int filas=divisiones, columnas=divisiones;
        if (capas*(filas+1)*(columnas+1) >= 65000) return;
        vh.Clear();
        for (int k=0; k<n; k+=paso)
        {
            var v = esquinas[k];
            var opuesto = esquinas[k+2];
            if (opuesto.uv0.x == v.uv0.x) opuesto = esquinas[k+3];
            Vector3 inicio = v.position;
            Vector4 uv = v.uv0;
            int primero = vh.currentVertCount;
            for (int j=0; j<=filas; j++)
            for (int i=0; i<=columnas; i++)
            {
                float a = i/(float)columnas, b = j/(float)filas;
                v.position = new Vector3(Mathf.Lerp(inicio.x,opuesto.position.x,a),
                    Mathf.Lerp(inicio.y,opuesto.position.y,b),inicio.z);
                v.uv0 = new Vector4(Mathf.Lerp(uv.x,opuesto.uv0.x,a),Mathf.Lerp(uv.y,opuesto.uv0.y,b),uv.z,uv.w);
                vh.AddVert(v);
                if (j==0 || i==0) continue;
                int l = primero + j*(columnas+1)+i;
                vh.AddTriangle(l-columnas-2,l-1,l);
                vh.AddTriangle(l,l-columnas-1,l-columnas-2);
            }
        }
    }

    // El párpado toma el tono de piel de debajo del ojo en la propia
    // textura. La línea de tinta se dibuja sólo sobre la capa visible.
    static readonly List<UIVertex> triangulos = new List<UIVertex>();
    void Parpado(VertexHelper vh, Vector2 centro, float sx, float sy, int capas)
    {
        triangulos.Clear();
        vh.GetUIVertexStream(triangulos);
        int limite = triangulos.Count - triangulos.Count/capas;
        for (int i=triangulos.Count-3; i>=limite; i-=3)
        {
            UIVertex v = triangulos[i], b = triangulos[i+1], c = triangulos[i+2];
            Vector2 ab = b.position-v.position, ac = c.position-v.position;
            Vector2 p = centro-new Vector2(-1f*sx,5.3f*sy)-(Vector2)v.position;
            float det = ab.x*ac.y-ab.y*ac.x;
            if (Mathf.Abs(det)<1e-10f) continue;
            float s = (p.x*ac.y-p.y*ac.x)/det, t = (ab.x*p.y-ab.y*p.x)/det;
            if (s<0 || t<0 || s+t>1) continue;
            v.uv0 += (b.uv0-v.uv0)*s+(c.uv0-v.uv0)*t;
            Color piel = v.color;
            piel *= new Color(.77f,.70f,.66f,.86f*cierre);
            for (int k=0; k<2; k++)
            {
                v.color = k==0 ? piel : new Color(.08f,.06f,.06f,piel.a);
                int inicio = vh.currentVertCount;
                for (int j=-2; j<=2; j++)
                {
                    float curva = j*j*.25f;
                    float y = curva - 1.05f;
                    v.position = centro + new Vector2(j*2.15f*sx,y*sy);
                    vh.AddVert(v);
                    v.position.y += (k==0 ? 3.25f : -1.45f)*(1-.85f*curva)*sy;
                    vh.AddVert(v);
                    if (j==-2) continue;
                    int l = inicio+2*(j+2);
                    vh.AddTriangle(l-2,l-1,l);
                    vh.AddTriangle(l,l-1,l+1);
                }
            }
            break;
        }
    }
}
