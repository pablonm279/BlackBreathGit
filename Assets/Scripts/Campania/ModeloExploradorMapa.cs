using System;
using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;
using Piezas = temblequecaravana.Piezas;
using Object = UnityEngine.Object;

// Unidades locales del modelo de la caravana. El frente del caminante es +Z.
internal sealed class ModeloExploradorMapa : IDisposable
{
    readonly int id, paño;
    const int cuero=0x594033, hierro=0x968974, bota=0x372c27, piel=0xe1b799, lana=0xaa9375;
    readonly List<Mesh> mallas = new();
    readonly Transform raiz, cadera, torso, cabeza, capa, carga;
    readonly Transform[] muslo=new Transform[2], pierna=new Transform[2], brazo=new Transform[2], antebrazo=new Transform[2];
    readonly Material material;
    readonly Transform vara, fuego;
    readonly Material materialLlama;
    readonly Light luz;
    readonly Transform[] motas=new Transform[5];
    readonly float talla;
    readonly Transform[] pie=new Transform[2];
    const float segmento=.94f, suela=.16f;
    float paso, intensidad, ritmo;
    bool primeraPose = true;
    static V Y(float y) => V.up*y;

    Transform Grupo(Transform padre,string nombre,V lugar)
    {
        var t=new GameObject(nombre).transform;
        t.SetParent(padre,false);
        t.localPosition=lugar;
        return t;
    }

    Transform Parte(Transform padre,string nombre,V lugar,Action<Piezas> dibujar)
    {
        var t=Grupo(padre,nombre,lugar);
        var p=new Piezas();
        dibujar(p);
        var m=p.Malla();
        mallas.Add(m);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
        return t;
    }

    public ModeloExploradorMapa(Transform grupo,int indice,float escala,int clima)
    {
        id=indice;
        paño=new[]{0x536055,0x934d37,0x797158,0x604537,0x596372}[id];
        talla=.91f*escala*new[]{1.06f,.99f,.94f,1.08f,.91f}[id];
        raiz=Grupo(grupo,new[]{"Guía","Farolero","Porteador","Peletero","Vigía"}[id],V.zero);
        raiz.localScale=V.one*talla;
        material=new Material(Resources.Load<Shader>("Caravana/Adornos"));
        material.SetFloat("_Desgaste",.84f);
        cadera=Grupo(raiz,"Cadera",Y(2f));
        torso=Parte(cadera,"Jubón",V.zero,p=>{
            // Secciones ovales: costados planos y pecho mas ancho que profundo.
            // El bajo del jubon tiene caidas distintas para que se lea como tela.
            float pecho=id==3?.60f:.52f;
            PerfilesFiguraMapa.Abrigo(p,paño,pecho,-.34f);
            PerfilesFiguraMapa.Ovalo(p,.18f,.29f,.411f,.304f,.408f,.30f,cuero);
            p.Caja(new(0,.235f,.323f),new(.155f,.124f,.046f),hierro);
            p.Caja(new(-.40f,.122f,.20f),new(.27f,.32f,.21f),0x734830);
            p.Palo(new(-.37f,1.19f,.306f),new(-.14f,.72f,.417f),.054f,cuero);
            p.Palo(new(-.14f,.72f,.417f),new(.31f,.26f,.283f),.054f,cuero);
            p.Palo(new(.15f,.86f,.362f),new(.15f,1.073f,.349f),.051f,0x43312a);
            int cuello=id==0?0x763b32:lana;
            PerfilesFiguraMapa.Ovalo(p,1.13f,1.355f,.385f,.291f,.265f,.196f,cuello);
            p.Caja(new(-.246f,1.22f,.26f),new(.106f,.105f,.043f),hierro);
            if(id==3) for(int k=0;k<9;k++){
                V r=Quaternion.Euler(0,k*40,0)*V.forward;
                r.z*=.62f;
                p.Tubo(Y(1.34f)+r*.34f,Y(.95f+.08f*Mathf.Sin(k*4))+r*.67f,.176f,.024f,k%3==0?0xa89377:0x816e5c,5);
            }
            if(id==3){
                // Bota de viaje colgada del cinturón, al otro lado de la bolsa.
                V fondo=new(.54f,-.30f,-.14f), panza=new(.58f,-.10f,-.14f);
                p.Tubo(fondo,panza,.10f,.22f,0x956941);
                p.Tubo(panza,new(.53f,.19f,-.10f),.22f,.076f,0x956941);
                p.Palo(new(.53f,.19f,-.10f),new(.43f,.28f,-.05f),.047f,cuero);
            }
        });
        torso.localScale=V.one*.88f;
        cabeza=Parte(torso,"Cabeza",Y(1.38f),p=>{
            int pelo=id==3?0x928678:0x403329;
            PerfilesFiguraMapa.Cabeza(p,piel,pelo);
            if(id==0||id==4){
                // Capucha ceñida: se ve el tramo de cara bajo el borde y el cuello.
                var a=new V(-.309f,.35f,.22f);
                var b=new V(.309f,.35f,.22f);
                V corona=new(0,.664f,-.13f), nuca=new(0,.35f,-.285f);
                for(int lado=-1;lado<=1;lado+=2){
                    V frente=lado<0?a:b;
                    V atras=new(lado*.285f,.35f,-.202f), bajo=new(lado*.216f,-.104f,.08f);
                    p.Tri(frente,atras,corona,paño);
                    p.Tri(atras,nuca,corona,paño-0x101010);
                    p.Quad(frente,bajo,new(lado*.178f,-.124f,-.229f),atras,paño);
                    p.Palo(frente,bajo,.034f,cuero);
                }
                p.Tri(a,corona,b,paño);
                p.Palo(a,b,.038f,paño-0x141414);
            }else{
                int gorro=id==1?0x784132:id==2?0x504331:0x777065;
                PerfilesFiguraMapa.Ovalo(p,.455f,.616f,.283f,.26f,.224f,.194f,gorro);
                PerfilesFiguraMapa.Ovalo(p,.425f,.465f,id==2?.347f:.304f,.286f,.283f,.26f,id==3?lana:gorro);
            }
        });
        cabeza.localScale=new(.83f,.88f,.82f);
        capa=Parte(torso,"Manto remendado",new(0,1.24f,-.35f),p=>{
            float largo=id==0?2.12f:id==4?1.1f:1.54f;
            V Pliegue(int k,float u) => new((k-4)*(.129f+.055f*u)-.06f*u,(-largo+.12f*Mathf.Sin(k*5+id))*u,
                -.32f*u-(.044f+.07f*u)*(k%2)+.013f*(k-4)*(k-4));
            for(int k=0;k<8;k++){
                int tono=k%2==0?paño:paño-0x090909;
                p.Quad(Pliegue(k,0),Pliegue(k+1,0),Pliegue(k+1,.95f),Pliegue(k,.95f),tono);
                p.Quad(Pliegue(k,.95f),Pliegue(k+1,.95f),Pliegue(k+1,1),Pliegue(k,1),tono-0x101010);
            }
            if(id==0||id==4){
                V A(int k,float u)=>Pliegue(k,u)-V.forward*.025f;
                p.Quad(A(2,.61f),A(3,.59f),A(3,.83f),A(2,.81f),cuero);
            }
        });
        if(id==2||id==4) Parte(torso,"Equipaje",new(0,.67f,-.72f),p=>{
            if(id==4){
                p.Caja(new(.32f,-.31f,0),new(.64f,.6f,.4f),cuero);
                // Un estuche de mapas asoma en diagonal por encima de la alforja.
                V baseEstuche=new(-.58f,-.36f,-.11f), boca=new(.46f,.79f,-.16f);
                p.Tubo(baseEstuche,boca,.16f,.17f,0x916844);
                p.Tubo(V.Lerp(baseEstuche,boca,.84f),boca,.185f,.185f,hierro);
                return;
            }
            p.Caja(V.zero,new(1.11f,1.3f,.7f),0x774e32);
            p.Caja(new(0,.39f,-.36f),new(1.14f,.46f,.085f),cuero);
            p.Caja(new(0,.1f,-.42f),new(.19f,.19f,.06f),hierro);
            p.Palo(new(-.78f,.9f,0),new(.78f,.9f,0),.31f,0xb3a484);
            // Extremos de la manta enrollada, visibles de perfil.
            foreach(float lado in new[]{-1f,1f})
                p.Tubo(new(lado*.78f,.9f,0),new(lado*.82f,.9f,0),.19f,.16f,0x786747);
            foreach(float x in new[]{-.38f,.38f}){
                p.Palo(new(x,-.68f,-.37f),new(x,.9f,-.37f),.073f,bota);
                p.Palo(new(x-.06f,.9f,0),new(x+.06f,.9f,0),.33f,cuero);
            }
        });
        carga=Parte(torso,"Provisiones",new(-.33f,.68f,-1.02f),p=>{
            p.Tubo(Y(-.5f),Y(.17f),.42f,.56f,0xc2a475);
            p.Tubo(Y(.17f),Y(.74f),.56f,.12f,0xc2a475);
            p.Tubo(Y(.11f),Y(.21f),.57f,.56f,cuero);
            p.Palo(new(-.32f,.16f,-.42f),new(-.32f,1.42f,.67f),.055f,cuero);
            p.Tubo(Y(.73f),Y(1.02f),.12f,.33f,lana);
        });
        carga.gameObject.SetActive(false);
        for(int k=0;k<2;k++){
            float lado=k==0?-1:1;
            muslo[k]=Parte(cadera,"Muslo",V.right*(lado*.2f),p=>{
                PerfilesFiguraMapa.Ovalo(p,-.515f,.057f,.148f,.154f,.173f,.196f,0x51463b);
                PerfilesFiguraMapa.Ovalo(p,-segmento,-.515f,.117f,.128f,.148f,.154f,0x483d34);
            });
            pierna[k]=Parte(muslo[k],"Caña",Y(-segmento),p=>{
                PerfilesFiguraMapa.Ovalo(p,-.26f,.077f,.146f,.15f,.12f,.13f,0x483d34);
                PerfilesFiguraMapa.Ovalo(p,-segmento,-.24f,.106f,.112f,.147f,.158f,bota);
                PerfilesFiguraMapa.Ovalo(p,-.32f,-.24f,.155f,.16f,.151f,.158f,cuero);
                p.Caja(new(.106f*lado,-.72f,.068f),new(.047f,.069f,.062f),hierro);
            });
            pie[k]=Parte(pierna[k],"Botín",Y(-segmento),p=>{
                p.Tubo(Y(-.11f),Y(.098f),.127f,.107f,bota);
                p.Tubo(new(0,-.03f,-.032f),new(0,-.081f,.325f),.141f,.095f,bota,8);
                p.Caja(new(0,-.134f,.12f),new(.239f,.052f,.49f),0x261e19);
            });
            brazo[k]=Parte(torso,"Manga",new(lado*(id==3?.56f:.51f),1.052f,0),p=>{
                PerfilesFiguraMapa.Ovalo(p,-.174f,.149f,.159f,.153f,.123f,.144f,paño);
                PerfilesFiguraMapa.Ovalo(p,-.70f,-.174f,.116f,.119f,.159f,.153f,paño);
            });
            antebrazo[k]=Parte(brazo[k],"Guante",Y(-.67f),p=>{
                PerfilesFiguraMapa.Ovalo(p,-.556f,.068f,.091f,.085f,.124f,.135f,cuero);
                PerfilesFiguraMapa.Ovalo(p,-.579f,-.467f,.106f,.097f,.112f,.109f,bota);
                p.Tubo(Y(-.529f),new(.018f*lado,-.754f,.026f),.10f,.08f,id==4?piel:bota,7);
                p.Tubo(new(.067f*lado,-.58f,.042f),new(.078f*lado,-.704f,.075f),.042f,.025f,id==4?piel:bota,5);
            });
        }
        if(id<=1){
            vara=Parte(antebrazo[1],id==0?"Bastón":"Antorcha",Y(-.67f),p=>{
                p.Palo(Y(id==0?-2.45f:-.36f),Y(.98f),.075f,0x926747);
                p.Tubo(Y(.78f),Y(1.24f),.12f,id==0?.11f:.22f,id==0?lana:bota);
                if(id==0){
                    p.Palo(Y(1.2f),new(.04f,1.53f,.12f),.1f,cuero);
                    // Cinta de camino anudada bajo la empuñadura del guía.
                    p.Quad(new(-.09f,.95f,0),new(.09f,.98f,0),new(.24f,.62f,-.13f),new(.11f,.48f,-.17f),0xa65a3e);
                }else{
                    p.Tubo(Y(.86f),Y(.97f),.16f,.18f,hierro);
                    p.Tubo(Y(1.05f),Y(1.26f),.19f,.22f,0x866045);
                }
            });
            if(id==1){
                var shader=Resources.Load<Shader>("BosqueArdienteFuegoMapa");
                if(shader && shader.isSupported){
                    materialLlama=new Material(shader);
                    var atlas=Resources.Load<Texture2D>("BosqueArdienteFlipbookLlama");
                    if(atlas){
                        materialLlama.SetTexture("_Flipbook",atlas);
                        materialLlama.SetFloat("_UsarFlipbook",1);
                    }
                    // Una sola llama en la mecha. El pivote queda sobre la zona encendida del atlas.
                    fuego=Grupo(vara,"Llama",Y(1.25f));
                    var m=new Mesh {name="Llama de mano"};
                    m.vertices=new V[]{new(-.52f,-.21f,0),new(.52f,-.21f,0),new(.52f,1.27f,0),new(-.52f,1.27f,0)};
                    m.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
                    m.colors=new[]{Color.black,Color.black,Color.black,Color.black};
                    m.triangles=new[]{0,2,1,0,3,2};
                    mallas.Add(m);
                    fuego.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
                    var dibujo=fuego.gameObject.AddComponent<MeshRenderer>();
                    dibujo.sharedMaterial=materialLlama;
                    dibujo.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    dibujo.receiveShadows=false;
                    fuego.gameObject.SetActive(false);
                }
                luz=Grupo(vara,"Resplandor",Y(1.55f)).gameObject.AddComponent<Light>();
                luz.color=new Color(1,.52f,.21f);
                luz.range=8*talla;
                luz.intensity=0;
            }
        }
        int polvo=clima==4||clima==10?0xc9d1cf:clima==3?0x584738:0x98816a;
        for(int i=0;i<motas.Length;i++) motas[i]=Parte(raiz,"Huella",V.zero,p=>p.Tubo(V.zero,Y(.13f),.085f,.03f,polvo,4));
    }

    public void Posar(V sitio,Quaternion giro,float t,float dt,float marcha,float buscar,float mirar,
        float opacidad,bool noche,bool huida,bool premio,Quaternion vista)
    {
        float desplazamiento=primeraPose?0:V.ProjectOnPlane(sitio-raiz.position,V.up).magnitude;
        primeraPose=false;
        raiz.SetPositionAndRotation(sitio,giro);
        material.SetFloat("_Visibilidad",opacidad);
        material.SetVector("_Altura",raiz.worldToLocalMatrix.GetRow(1));
        carga.gameObject.SetActive(premio && id!=1 && id!=2);
        float correr=huida?marcha:0;
        // La fase depende de la distancia real de la figura, no de un minimo
        // de pasos en el lugar durante el arranque o el frenado.
        float velocidad=desplazamiento/(talla*Mathf.Max(.001f,dt));
        ritmo=PerfilesFiguraMapa.Cadencia(ritmo,velocidad,dt,correr);
        paso+=Mathf.PI*2*dt*ritmo;
        float fase=paso+id*2.31f;
        float agachar=(id==2||id==4)?buscar:0;
        float balanceo=Mathf.Cos(fase)*marcha;
        float apoyo=Mathf.Sin(fase)*marcha;
        float respiracion=Mathf.Sin(t*2.6f+id);
        float alturaCadera=2.009f-.56f*agachar-.043f*correr
            -(.057f+.054f*correr)*(1+Mathf.Cos(2*fase+.3f))*marcha;
        cadera.localPosition=new(-.046f*apoyo,alturaCadera,0);
        torso.localPosition=Y(.010f*respiracion);
        torso.localRotation=Quaternion.Euler(1.5f+3.25f*marcha+14*correr+23*agachar+.8f*respiracion,
            4.6f*balanceo+mirar*35,-2.1f*apoyo);
        cabeza.localRotation=Quaternion.Euler(-1.5f-7*correr+agachar*12+1.4f*Mathf.Sin(t*3.5f+id),
            75*mirar+buscar*41*Mathf.Sin(t*4+id*2)+4*Mathf.Sin(t*2+id)-4.6f*balanceo,-5*mirar+1.3f*apoyo);
        capa.localRotation=Quaternion.Euler(3+4*marcha-9*correr-18*agachar+4*Mathf.Sin(fase-.4f)*marcha,
            3*apoyo,2.6f*balanceo);
        for(int k=0;k<2;k++){
            float f=fase+k*Mathf.PI;
            PerfilesFiguraMapa.Pierna(f,marcha,correr,alturaCadera,segmento,suela,
                out float musloX,out float rodillaX,out float pieX,out float avance);
            muslo[k].localRotation=Quaternion.Euler(musloX,0,0);
            pierna[k].localRotation=Quaternion.Euler(rodillaX,0,0);
            pie[k].localRotation=Quaternion.Euler(pieX,0,0);
            bool sostiene=k==1 && vara;
            float alto=id==0&&k==0?buscar:0;
            brazo[k].localRotation=Quaternion.Euler(sostiene? (id==1?-61:-36)+avance*6:
                (avance+.12f*Mathf.Sin(f)*marcha)*(16+13*correr)-alto*101,0,
                (k==0?-1:1)*(4.8f+alto*34));
            antebrazo[k].localRotation=Quaternion.Euler(sostiene?(id==1?-60:-56):
                -14-22*correr-alto*49-4*apoyo*(k==0?1:-1),0,0);
        }
        if(vara){
            vara.rotation=giro*Quaternion.Euler(id==0?balanceo*15:12+3*balanceo,0,-7);
            if(id==0){
                float altura=raiz.InverseTransformPoint(vara.position).y;
                vara.localScale=new V(1,(altura-.24f*Mathf.Max(0,apoyo))/(2.45f*Mathf.Cos(15*balanceo*Mathf.Deg2Rad)*.99255f*torso.localScale.y),1);
            }
        }
        if(luz){
            intensidad=Mathf.MoveTowards(intensidad,noche?1:0,dt*3);
            float brillo=intensidad*opacidad;
            if(fuego){
                if(fuego.gameObject.activeSelf!=(brillo>.01f)) fuego.gameObject.SetActive(brillo>.01f);
                if(fuego.gameObject.activeSelf){
                    float lateral=V.Dot(giro*V.forward,vista*V.right);
                    float oscilacion=Mathf.Sin(7.1f*t)+.45f*Mathf.Sin(11.3f*t+.8f);
                    fuego.rotation=vista*Quaternion.AngleAxis(lateral*(9*marcha+6*correr)+3*oscilacion,V.forward);
                    fuego.localScale=new V(1,1+.055f*oscilacion,1)*Mathf.Sqrt(brillo);
                    materialLlama.SetFloat("_Reloj",t);
                    materialLlama.SetFloat("_BrilloLlama",brillo);
                }
            }
            luz.intensity=brillo*(2.25f+.25f*Mathf.Sin(17*t)+.16f*Mathf.Sin(t*27));
            luz.enabled=brillo>.01f;
        }
        for(int k=0;k<motas.Length;k++){
            float u=Mathf.Repeat(paso/Mathf.PI+k*.19f,1);
            motas[k].localPosition=new((k%2==0?.27f:-.27f)+.19f*Mathf.Sin(7*k)*u,
                .05f+.33f*Mathf.Sin(Mathf.PI*u),-.34f-u*1.4f);
            motas[k].localScale=V.one*((1-u)*marcha);
        }
    }

    public void Dispose()
    {
        foreach(var m in mallas) Object.Destroy(m);
        if(materialLlama) Object.Destroy(materialLlama);
        if(material) Object.Destroy(material);
    }
}
