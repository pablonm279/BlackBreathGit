using UnityEngine;
using UnityEngine.UI;
using Pose = UnidadPoseController.TipoPoseActual;
using Gesto = RigExplorador.Gesto;

internal sealed class SecuenciaExplorador
{
    internal readonly RigExplorador rig;
    internal readonly Sprite sprite;
    private readonly UnidadPoseController controlador;
    private readonly ClaseExplorador unidad;
    private UIVertex[] capas = new UIVertex[6];
    internal bool Muriendo => rig.accion==Gesto.Caida;

    private SecuenciaExplorador(UnidadPoseController c,Texture2D atlas,bool guia)
    {
        controlador=c;
        unidad=c.GetComponent<ClaseExplorador>();
        rig=new RigExplorador(guia);
        rig.fase=Mathf.Abs(c.GetInstanceID()%997)*.011f;
        sprite=Sprite.Create(atlas,new Rect(0,0,680,1024),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        sprite.name=guia?"Explorador_Montanes":"Explorador_Batidor";
    }

    internal static SecuenciaExplorador Crear(UnidadPoseController c,PerfilAnimacionIlustrada p)
    {
        if (!p || !p.Coincide(c)) return null;
        int id=p.name=="ExploradorApariencia1"?1:p.name=="ExploradorApariencia2"?2:0;
        if(id==0) return null;
        Texture2D atlas=Resources.Load<Texture2D>("ExploradorV1/"+id);
        return atlas && atlas.width==1536 && atlas.height==1024 ? new SecuenciaExplorador(c,atlas,id==2) : null;
    }

    internal void Liberar()
    {
        if (!sprite) return;
        if (Application.isPlaying) Object.Destroy(sprite);
        else Object.DestroyImmediate(sprite);
    }

    internal static SecuenciaExplorador De(Unidad unidad)
    {
        if (!(unidad is ClaseExplorador) || !unidad || !unidad.TryGetComponent(out UnidadPoseController pc) || !pc.targetImage) return null;
        var motor=pc.targetImage.GetComponent<UnidadAnimacionIlustrada>();
        return motor && motor.Disponible ? motor.explorador : null;
    }

    internal void Usar(Habilidad h)
    {
        if(h is TiroconArcoAcido) rig.Iniciar(Gesto.Acido,.45f);
        else if(h is TiroconArcoRalentizante) rig.Iniciar(Gesto.Ralentizante,.45f);
        else if(h is TiroconArcoPotente) rig.Iniciar(Gesto.TiroPesado,.45f);
        else if(h is TiroconArco) rig.Iniciar(Gesto.Tiro,.45f);
        else if(h is DisparoPotente) rig.Iniciar(Gesto.Potente,.48f);
        else if(h is CorteDaga) rig.Iniciar(Gesto.Daga);
        else if(h is Fogata) rig.Iniciar(Gesto.Fogata);
        else if(h is Acechar) rig.Iniciar(Gesto.Acechar);
        else if(h is MarcarPresa) rig.Iniciar(Gesto.Marca);
        else if(h is Vigilancia) rig.Iniciar(Gesto.Vigilancia);
        else if(h is ImprovisarFlechas) rig.Iniciar(Gesto.Fabricar);
    }

    // La reacción de Vigilancia no pasa por Usar. Ráfaga inicia un ciclo por proyectil.
    internal void Preparar(bool rafaga)
    {
        if(rafaga || rig.accion!=Gesto.Tiro || rig.liberada)
            rig.Iniciar(rafaga?Gesto.Rafaga:Gesto.Tiro,.2f);
    }

    internal void Paso(float dt,Pose pose,float respiracion)
    {
        rig.Paso(dt,respiracion,pose==Pose.Mover,
            controlador.poseTurnoActivo && controlador.ObtenerPoseReposoActual()==controlador.poseTurnoActivo,
            unidad && unidad.ObtenerEstaEscondido()>0);
    }

    internal void Ajustar(VertexHelper vh, Rect rect,Vector3 desplazamiento)
    {
        rig.vacio=unidad && unidad.ObtenerCantidadFlechas()<=0;
        rig.Dibujar();
        int n=vh.currentVertCount%6==0 ? vh.currentVertCount/6 : 1;
        if(capas.Length<n) capas=new UIVertex[n];
        for(int j=0;j<n;j++) vh.PopulateUIVertex(ref capas[j],6*j);
        vh.Clear();
        var escala=controlador.targetImage.rectTransform.localScale;
        float sy=rect.height*.90f*(rig.guia ? 1f/984f : 1.035f/978f);
        float sx=sy*Mathf.Abs(escala.y)/Mathf.Max(.001f,Mathf.Abs(escala.x));
        Vector3 pie=new Vector3(rect.xMin+rect.width*.53f,rect.yMin+rect.height*.074f)+desplazamiento;
        for(int j=0;j<n;j++)
        {
            UIVertex vert=capas[j];
            Vector3 origen=pie+(vert.position-capas[n-1].position);
            int primero=vh.currentVertCount;
            for(int i=0;i<rig.puntos;i++)
            {
                var v=rig.malla[i];
                vert.position=origen+new Vector3((v.p.X-(rig.guia?326:359))*sx,((rig.guia?1000:994)-v.p.Y)*sy);
                vert.uv0=new Vector2(v.uv.X/1536f,1-v.uv.Y/1024f);
                vh.AddVert(vert);
            }
            for(int i=0;i<rig.cuenta;i+=3)
                vh.AddTriangle(primero+rig.indices[i],primero+rig.indices[i+1],primero+rig.indices[i+2]);
        }
    }
}
