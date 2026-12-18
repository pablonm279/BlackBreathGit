// Una sola máscara para todas las capas de una pieza opaca. El tramado conserva
// la escritura de profundidad sin acumular opacidad en las caras posteriores.
float4 _PasoCarros[7];
float _PasoCantidad;
float _OcultoBruma;
float _DestinoDirecto;
// Sólo controla la luz adicional, independientemente de la escala del pulso.
float BrilloDestino() { return .8 * _DestinoDirecto; }
float PulsoDestino(float tiempo)
{
    return .5-.5*cos(tiempo*2.094395);
}

// La máscara sólo abarca la pieza identificadora de cada nodo.
void AnimarDestino(inout float4 posicion,inout float4 color,float4 marca,float tiempo)
{
    float pulso=PulsoDestino(tiempo);
    posicion.xyz+=marca.xyz*(.022*pulso*_DestinoDirecto);
    color.a=marca.w*BrilloDestino()*(.62+.38*pulso);
}

float3 RealzarDestino(float3 c,float3 n,float3 vista,float intensidad,float3 tono)
{
    float filo=1-saturate(abs(dot(n,vista)));
    return c+intensidad*(c*.32+tono*(.067+.26*filo*filo));
}
float _NieveNodo;
float _PasoLuzDiurna;

float GranoHelado(float2 p)
{
    float3 q=frac(p.xyx*float3(.1031,.103,.0973));
    q+=dot(q,q.yzx+33.33);
    return frac((q.x+q.y)*q.z);
}

// Solo la cara expuesta recibe nieve, incluso en las lonas de dos caras.
float3 NieveDelPaso(float3 c,float3 mundo,float cantidad)
{
    UNITY_BRANCH if (_NieveNodo<.5) return c;
    float3 cara=cross(ddy(mundo),ddx(mundo));
    cara*=rsqrt(max(dot(cara,cara),1e-20));
    if(dot(cara,_WorldSpaceCameraPos.xyz-mundo)<0) cara=-cara;
    float2 p=mundo.xz+float2(.31,.52)*mundo.y;
    float grano=GranoHelado(floor(p*224));
    float2 q=p*15;
    float2 f=smoothstep(0,1,frac(q));
    q=floor(q);
    float capa=lerp(lerp(GranoHelado(q),GranoHelado(q+float2(1,0)),f.x),
                    lerp(GranoHelado(q+float2(0,1)),GranoHelado(q+1),f.x),f.y);
    float altura=cara.y+.39*(capa-.5)+.13*(grano-.5)-.08*cara.x;
    float cobertura=smoothstep(.32,.74,altura)*cantidad;
    float sol=saturate(dot(cara,normalize(float3(-.47,.87,-.34))));
    float3 nieve=lerp(float3(.205,.289,.39),float3(.77,.85,.92),sol)*(.88+.1*grano+.1*capa);
    nieve*=lerp(float3(.088,.134,.23),1,saturate(_PasoLuzDiurna));
    return lerp(c,nieve,cobertura);
}
void DespejarPaso(float3 mundo, float2 pixel)
{
    UNITY_BRANCH if (_PasoCantidad < .5 && _OcultoBruma <= 0) return;
    float3 vista = mul(UNITY_MATRIX_V,float4(mundo,1)).xyz;
    float intensidad = 0;
    [loop] for(int j=0;j<(int)_PasoCantidad;j++)
    {
        float4 carro = _PasoCarros[j];
        float3 c = mul(UNITY_MATRIX_V,float4(carro.xyz,1)).xyz;
        float2 proyeccion = vista.xy - c.xy * lerp(vista.z/min(-.01,c.z),1,unity_OrthoParams.w);
        float frente = smoothstep(-.08,.09,vista.z-c.z);
        float tapa = frente*(1-smoothstep(.19,.44,length(proyeccion*float2(.74,1))));
        float cerca = (1-smoothstep(.16,.33,length(mundo.xz-carro.xz))) *
                      (1-smoothstep(.2,.42,abs(mundo.y-carro.y)));
        intensidad = max(intensidad,carro.w*max(tapa,cerca));
    }
    float umbral = frac(52.982 * frac(dot(floor(pixel),float2(.06711056,.00583715))));
    clip(umbral - max(_OcultoBruma,.8*intensidad));
}
