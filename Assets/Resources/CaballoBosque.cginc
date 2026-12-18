// Misma articulación de cuello y cola en el mercado y en el campamento.
void AnimarCaballo(inout float4 posicion,inout float3 normal,float4 mov,float t)
{
    float lado=sign(mov.w);
    if(abs(mov.w)>.5)
    {
        float tiempo=t*(1+.14*lado)+2.8*lado;
        if(abs(mov.w)<1.5)
        {
            float agachar=pow(saturate(.5+.5*sin(1.42*tiempo)),3);
            float angulo=.038*sin(tiempo*2.71)-.39*agachar;
            float2 eje=float2(-.62932*lado,-.77715);
            float2 local=float2(dot(eje,mov.xz),mov.y);
            float2 delta=local*(cos(angulo)-1)+float2(-local.y,local.x)*sin(angulo);
            posicion.xz+=eje*delta.x;
            posicion.y+=delta.y;
            float2 normalLocal=float2(dot(eje,normal.xz),normal.y);
            float2 giro=normalLocal*(cos(angulo)-1)+float2(-normalLocal.y,normalLocal.x)*sin(angulo);
            normal.xz+=eje*giro.x;
            normal.y+=giro.y;
        }
        else
        {
            float peso=saturate(-mov.y*1.74);
            float mosca=sin(6.1*tiempo-1.6*peso)*pow(saturate(.5+.5*cos(1.72*tiempo)),4);
            float cola=peso*(.07*sin(tiempo*2.9-peso)+.23*mosca);
            posicion.xz+=float2(.777,-.629*lado)*cola;
            posicion.y+=cola*cola*.74;
        }
    }
}
