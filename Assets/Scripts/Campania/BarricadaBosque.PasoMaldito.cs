using UnityEngine;

// Variante del escenario de combate reservada a la zona expuesta del bosque.
internal sealed partial class BarricadaBosque
{
    MeshRenderer efectos;
    MaterialPropertyBlock bloqueMiradas;
    static readonly int IdAlerta = Shader.PropertyToID("_Alerta");
    bool sobreAviso, ojosAbiertos;
    float alertaHasta;

    void ActualizarMiradas(bool hover)
    {
        if (hover && !sobreAviso) alertaHasta = Time.unscaledTime + 1.15f;
        sobreAviso = hover;
        bool alerta = Time.unscaledTime < alertaHasta;
        if (alerta == ojosAbiertos) return;
        ojosAbiertos = alerta;
        bloqueMiradas ??= new MaterialPropertyBlock();
        bloqueMiradas.SetFloat(IdAlerta, alerta ? 1f : 0f);
        efectos.SetPropertyBlock(bloqueMiradas);
    }

    sealed partial class Modelo
    {
        static readonly Color corteza = Tono(59,49,45), raiz = Tono(43,38,36),
            hueso = Tono(157,141,112), oxido = Tono(149,71,36);

        // Sección irregular que gira y se estrecha a lo largo de la rama.
        void Rama(Vector3 a, Vector3 b, float ancho, float fin, Color color, int lados = 6)
        {
            var eje = (b-a).normalized;
            var x = Vector3.Cross(eje,Vector3.forward).normalized;
            if (x.sqrMagnitude < .01f) x = Vector3.right;
            var y = Vector3.Cross(eje,x);
            float fase = R(0,6.28f);
            Vector3 Borde(int j, float giro)
            {
                float angulo = (j % lados) * Mathf.PI*2/lados + fase;
                float r = 1 + .14f*Mathf.Sin(3*angulo+fase);
                return (x*Mathf.Cos(angulo+giro) + y*Mathf.Sin(angulo+giro))*r;
            }
            for (int j=0;j<lados;j++)
            {
                int k = puntos.Count;
                Color tono = color * R(.65f,1.27f);
                var p = b+Borde(j,.22f)*fin;
                var q = b+Borde(j+1,.22f)*fin;
                Punto(a+Borde(j,0)*ancho,tono*.62f);
                Punto(a+Borde(j+1,0)*ancho,tono*.62f,1);
                Punto(q,tono,1,1);
                Punto(p,tono,0,1);
                Tri(k,k+1,k+2); Tri(k,k+2,k+3);
                Punto(b,tono*.74f,.5f,1);
                Tri(k+3,k+2,k+4);
            }
        }

        void Horquilla(Vector3 baseRama, Vector3 codo, Vector3 extremo, float grosor)
        {
            Rama(baseRama,codo,grosor,grosor*.63f,corteza);
            Rama(codo,extremo,grosor*.67f,.009f,carbon,5);
            var largo = extremo-codo;
            Rama(codo,codo+new Vector3(-largo.y,largo.x,.13f)*.75f,grosor*.36f,.006f,raiz,4);
        }

        void ArbolTorcido(int lado)
        {
            var pie = Pie(1.36f*lado,.69f);
            Vector3 P(float x,float altura,float z) => pie + new Vector3((x-1.46f)*lado,altura,z);
            var nudo = P(lado<0?1.64f:1.36f,.65f,-.035f);
            var horqueta = P(1.36f,lado<0?1.41f:1.24f,.075f);
            var brazo = P(1.04f,lado<0?1.84f:1.71f,.04f);
            var codo = P(lado<0?.53f:.68f,lado<0?1.98f:2.14f,-.09f);
            var extremo = P(lado<0?.15f:.06f,lado<0?2.34f:2.04f,-.11f);
            Rama(pie-Vector3.up*.16f,nudo,.326f,.222f,raiz,9);
            Rama(nudo,horqueta,.24f,.192f,corteza,8);
            Rama(horqueta,brazo,.206f,.147f,corteza,8);
            Rama(brazo,codo,.15f,.084f,corteza,7);
            Rama(codo,extremo,.087f,.022f,corteza);
            Horquilla(horqueta,P(1.82f,1.54f,.21f),P(2.19f,1.92f,.07f),.126f);
            Horquilla(brazo,P(1.13f,2.22f,.17f),P(.95f,2.6f,.24f),.086f);
            Horquilla(codo,P(.59f,2.35f,.01f),P(.37f,2.54f,.16f),.052f);
            Horquilla(nudo,P(1.92f,1.03f,-.04f),P(2.29f,1.11f,-.25f),.09f);
            Horquilla(horqueta,P(.98f,1.35f,.34f),P(.67f,1.63f,.51f),.072f);
            Rama(nudo,P(1.26f,.97f,-.23f),.075f,.028f,carbon);
            Rama(brazo,P(.78f,1.72f,-.41f),.059f,.016f,corteza);
            Horquilla(Vector3.Lerp(codo,extremo,.64f),P(.16f,2.4f,.09f),P(.28f,2.63f,.04f),.036f);
            Horquilla(P(1.82f,1.54f,.21f),P(1.84f,1.92f,.22f),P(1.62f,2.14f,.12f),.049f);
            Horquilla(P(1.92f,1.03f,-.04f),P(2.14f,1.32f,-.18f),P(2.36f,1.39f,-.21f),.035f);
            for(int j=0;j<6;j++)
            {
                float angulo = j*Mathf.PI/3+.22f;
                float dx = Mathf.Cos(angulo)*R(.43f,.83f);
                float dz = Mathf.Sin(angulo)*R(.53f,.87f);
                var rodilla = Pie(pie.x+dx*.56f,pie.z+dz*.48f)+Vector3.up*.08f;
                var punta = Pie(pie.x+dx,pie.z+dz);
                Rama(Vector3.Lerp(pie,nudo,.52f),rodilla,.164f,.092f,raiz);
                Rama(rodilla,punta,.096f,.017f,corteza,5);
                manchas.Add(new Vector4(rodilla.x,rodilla.z,.39f,.32f));
            }
            manchas.Add(new Vector4(pie.x,pie.z,.77f,.64f));

            // Los colgantes quedan a los costados del paño.
            var colgante = Vector3.Lerp(horqueta,brazo,lado<0?.61f:.90f) - Vector3.forward*.09f;
            Craneo(colgante,lado<0?.44f:.58f,lado*13);
            Jiron(Vector3.Lerp(brazo,codo,lado<0?.18f:.71f),lado<0?.58f:.41f,lado);
            Jiron(P(1.82f,1.54f,.21f),lado<0?.35f:.49f,-lado);
        }

        void Jiron(Vector3 inicio,float alto,int lado)
        {
            for(int j=0;j<=7;j++)
            {
                float v=j/7f;
                var p = inicio + new Vector3(lado*(.07f*v+.04f*Mathf.Sin(v*5)),.044f-v*alto,-.086f-v*.083f);
                float r = .067f*R(.72f,1.14f)*(1-v*.62f);
                var c = oxido*(1-.64f*v);
                int k=puntos.Count;
                Punto(p-Vector3.right*r,c,0,v,4);
                Punto(p+Vector3.right*r+Vector3.up*(j==7?.095f:0),c*.8f,1,v,4);
                if(j==0)continue;
                Tri(k-2,k-1,k); Tri(k,k-1,k+1);
            }
        }

        void Craneo(Vector3 ancla,float largo,float angulo)
        {
            var centro = ancla + new Vector3(.021f,-largo,-.12f);
            Tramo(ancla,centro,.013f,.011f,cuerda,4);
            var giro = Quaternion.Euler(21,angulo*1.76f,angulo*.8f);
            Vector3 P(float x,float y,float z) => centro+giro*new Vector3(x,y,z);
            Tramo(P(0,-.066f,0),P(0,.058f,0),.077f,.106f,hueso,9);
            Tramo(P(0,.057f,0),P(0,.106f,0),.106f,.06f,hueso,9);
            Tramo(P(0,-.111f,-.046f),P(0,-.046f,-.045f),.038f,.064f,hueso*.87f,7);
            var sombra = Tono(26,20,17);
            for(int s=-1;s<=1;s+=2)
            {
                Tramo(P(s*.043f,.001f,-.054f),P(s*.043f,-.009f,-.096f),.032f,.026f,sombra,5);
                Tramo(P(s*.01f,.009f,-.096f),P(s*.072f,.027f,-.075f),.011f,.016f,hueso,5);
                Tramo(P(s*.068f,-.044f,-.04f),P(s*.064f,-.042f,-.075f),.024f,.019f,hueso,6);
            }
            Tramo(P(0,-.045f,-.087f),P(0,-.045f,-.112f),.013f,.016f,sombra,3);
        }

        Vector2 ramasIzquierda, ramasDerecha;
        void ConstruirPasoMaldito()
        {
            ArbolTorcido(-1); ArbolTorcido(1);
            Estandarte(Vector3.zero,Vector3.zero,Tono(107,26,27),aviso:true);
            manchas.Add(new Vector4(0,.48f,.52f,.31f));
            for(int j=0;j<22;j++)
            {
                float x = (j%2==0?-1:1)*R(.87f,1.78f);
                float z = j%3==0 ? R(-.99f,-.61f) : R(.44f,1.15f);
                if (distribucion.EnCamino(x,z)) continue;
                var p = Pie(x,z);
                float r=R(.067f,.216f);
                Tramo(p-Vector3.up*.045f,p+new Vector3(.042f,r*R(.4f,1.18f),0),r,.54f*r,
                    Color.Lerp(carbon,hierro,R(.1f,.53f)),5,piedra:true);
                manchas.Add(new Vector4(x,z,r*1.85f,r*1.5f));
            }
            // Dos matas bajas de ramas quemadas a los lados del sendero.
            for(int s=-1;s<=1;s+=2)
            {
                var d=distribucion.Ajustar(new Vector2(1.12f*s,-.79f),.39f);
                if(s<0) ramasIzquierda=d; else ramasDerecha=d;
                var p = Pie(1.12f*s+d.x,-.79f+d.y);
                for(int j=0;j<8;j++)
                {
                    var q = p+new Vector3(R(-.43f,.43f),R(.21f,.45f),R(-.12f,.16f));
                    Horquilla(p,q,q+new Vector3(R(-.24f,.24f),R(.086f,.27f),.05f),R(.032f,.066f));
                }
                manchas.Add(new Vector4(p.x,p.z,.7f,.45f));
            }
        }

        void AgregarBrumaYMiradas()
        {
            // Los valores UV.z distinguen el suelo (0), la bruma (1) y cada pareja de ojos (2+).
            void Velo(Vector3 centro, float ancho, float alto, float tipo)
            {
                int k = puntos.Count;
                var dx=Vector3.right*ancho*.5f;
                var dy=new Vector3(0,.80f,.60f)*alto*.5f;
                Punto(centro-dx-dy,Color.white,0,0,tipo);
                Punto(centro+dx-dy,Color.white,1,0,tipo);
                Punto(centro+dx+dy,Color.white,1,1,tipo);
                Punto(centro-dx+dy,Color.white,0,1,tipo);
                Tri(k,k+1,k+2); Tri(k,k+2,k+3);
            }
            Velo(Pie(0,.96f)+Vector3.up*.38f,4.49f,1.2f,1);
            Velo(Pie(0,-.72f)+Vector3.up*.29f,4.17f,.86f,1);
            Velo(Pie(-1.08f+ramasIzquierda.x,-1f+ramasIzquierda.y)+Vector3.up*.36f,.55f,.32f,2);
            Velo(Pie(1.15f+ramasDerecha.x,-.98f+ramasDerecha.y)+Vector3.up*.34f,.51f,.31f,3);
            Velo(Pie(-1.23f,.33f)+Vector3.up*.62f,.53f,.31f,4);
            Velo(Pie(1.48f,.33f)+Vector3.up*.77f,.52f,.34f,5);
        }
    }
}
