#ifndef PASO_VIENTO_HELADO_CIELO
#define PASO_VIENTO_HELADO_CIELO
float4 _PasoClimaVisual;
float4x4 _PasoRotacionCielo;
float4 _PasoProyeccionCielo;
float2 PasoUVCielo(float2 pantalla, float scroll)
{
    // Misma proyección para el fondo y la bruma que lo une al relieve.
    float2 apertura = max(_PasoProyeccionCielo.xy, .001);
    float3 rayo = mul((float3x3)_PasoRotacionCielo, float3((pantalla - .5) * apertura, 1));
    float2 vista = .5 + rayo.xy / (max(rayo.z, .001) * apertura * max(_PasoProyeccionCielo.z, .001));
    return float2(.05 + vista.x * .90 + scroll, saturate((vista.y - .48) / .52));
}
float PasoHashCielo(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
float PasoRuidoCielo(float2 p)
{
    float2 a=floor(p),f=frac(p);f=f*f*(3-2*f);
    return lerp(lerp(PasoHashCielo(a),PasoHashCielo(a+float2(1,0)),f.x),lerp(PasoHashCielo(a+float2(0,1)),PasoHashCielo(a+1),f.x),f.y);
}
fixed3 PasoCieloVelado(sampler2D imagen,float2 uv,float luz,fixed3 tinte)
{
    fixed3 c=tex2D(imagen,uv).rgb;
    // Nubes asimetricas interrumpen las cumbres repetidas sin deformar ni mover la cordillera.
    float nube=PasoRuidoCielo(uv*float2(5.1,8.7)+float2(17.3-_Time.y*.0015,43.1));
    float velo=smoothstep(.27,.73,nube)*.24+(1-smoothstep(.11,.77,uv.y))*.31;
    velo+=_PasoClimaVisual.x*.13+_PasoClimaVisual.y*.10*(1-smoothstep(.1,.65,uv.y));
    // Dos estratos: nubes rasantes y un claro alto en el extremo derecho.
    float bajo=PasoRuidoCielo(uv*float2(8,23)+float2(_Time.y*.024,3));
    float garganta=1-smoothstep(.035,.24,abs(uv.y-.47+(nube-.5)*.24));
    velo+=garganta*(bajo-.54)*(.45+.37*_PasoClimaVisual.y);
    float claro=smoothstep(.52,.96,uv.x)*smoothstep(.44,.96,uv.y)*(1-saturate(_PasoClimaVisual.x));
    c*=1+claro*float3(.24,.19,.11);
    c=lerp(c,c*c*1.32,.18);
    fixed3 bruma=fixed3(.31,.39,.49);
    float gris=dot(c,float3(.299,.587,.114));
    c=lerp(c,gris*fixed3(.91,.98,1.08),.22);
    c*=lerp(1,.83,saturate(_PasoClimaVisual.x));
    half tormenta=saturate((_PasoClimaVisual.x-.86)*1.36);
    velo+=tormenta*(.18+.28*bajo);
    half nieve=saturate(_PasoClimaVisual.z);
    if (nieve>.05)
    {
        half viento=PasoRuidoCielo(uv*float2(6,48)+float2(_Time.y*.20,uv.x*6));
        velo+=nieve*smoothstep(.36,.81,viento)*garganta*(.19+.32*tormenta);
    }
    // La sombra atraviesa los valles. La nieve alta retiene luz en la cresta.
    half cuenca=1-smoothstep(.23,.68,uv.y+.12*(bajo-.5));
    half3 lejano=max(0,c*1.34-.098);
    lejano*=lerp(half3(1.02,1.02,1),half3(.58,.69,.80),cuenca);
    bruma*=lerp(half3(.98,1,1),half3(.69,.78,.86),cuenca);
    half nubeBaja=PasoRuidoCielo(uv*float2(13,33)+float2(_Time.y*.032+7,uv.x*4));
    velo+=smoothstep(.28,.77,nubeBaja+.24*(bajo-.5))*cuenca*.29;
    fixed3 cielo=lerp(lejano,bruma,saturate(velo))*tinte*luz*.88;
    // Luz rasante por detrás de las cimas. Se apaga al cerrarse el cielo.
    float diagonal=uv.x-.43*uv.y;
    half franjas=PasoRuidoCielo(float2(diagonal*32+_Time.y*.025,6));
    half abertura=smoothstep(.08,.78,uv.y)*exp2(-16*pow(abs(diagonal-.47),2));
    half salida=saturate(luz*1.5-.22)*(1-saturate(_PasoClimaVisual.x*1.26));
    cielo+=half3(1,.81,.54)*abertura*salida*(.082+.25*franjas*franjas);
    if (_PasoClimaVisual.w>.001)
    {
        float fase=uv.x*14+_Time.y*.084;
        float altura=uv.y-.755-.065*sin(fase)-.024*sin(2.4*fase);
        half cinta=exp2(-abs(altura)*lerp(72,15,smoothstep(-.01,.02,altura)));
        half pliegues=.52+.48*PasoRuidoCielo(float2(uv.x*104+altura*1.7,_Time.y*.047));
        half3 jade=lerp(half3(.054,.56,.35),half3(.28,.13,.48),smoothstep(.015,.17,altura));
        half curva=altura+.092+.061*sin(fase*.63+_Time.y*.092);
        half secundaria=exp2(-abs(curva)*37)*smoothstep(.31,.75,nube);
        cielo+=(jade*cinta+half3(.13,.28,.46)*secundaria)*pliegues*_PasoClimaVisual.w*(1-smoothstep(.16,.69,luz))*.57;
    }
    return cielo;
}
#endif
