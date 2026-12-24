Shader "GDD/Campania/PasoVientoHeladoTerrenoExtension"
{
    // Igual que el suelo mate del Paso, pero empujado hacia atras en profundidad (a lo largo del rayo de la camara):
    // donde la malla principal esta casi a la misma altura siempre gana, sin lineas de interseccion entre ambas mallas.
    Properties
    {
        [HideInInspector] _PasoContacto ("Contacto", 2D) = "black" {}
        [HideInInspector] _PasoAreaContacto ("Area", Vector) = (0,0,0,0)
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Float) = 1
        _Glossiness ("Smoothness", Range(0,1)) = 0.08
        _Metallic ("Metallic", Range(0,1)) = 0
        _EmpujeProfundidad ("Empuje en profundidad (m)", Float) = 1.0
        _ApoyoAldea ("Centro y radios del suelo de aldea", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert addshadow nofog finalcolor:AplicarNiebla
        #pragma multi_compile_fog
        #pragma target 3.0
        #include "PasoVientoHeladoCielo.cginc"

        sampler2D _PasoContacto;
        float4 _PasoAreaContacto;
        sampler2D _MainTex;
        sampler2D _BumpMap;
        fixed4 _Color;
        half _BumpScale;
        half _Glossiness;
        half _Metallic;
        float _EmpujeProfundidad;
        float4 _ApoyoAldea;
        float4 _PasoCornisaFrontal;
        sampler2D _PasoCordillera;
        float4 _PasoPrecipitacion, _PasoVientoGlobal;
        sampler2D _PasoTundra, _PasoPlaca;
        sampler2D _PasoNieve, _PasoPizarra, _PasoGranoNieve;
        float _PasoUsarGrano;
        float _PasoBrumaInicio, _PasoBrumaFin, _PasoScrollCielo, _PasoLuzCielo;
        fixed4 _PasoTinteCielo;

        struct Input
        {
            float2 uv_MainTex;
            float2 uv_BumpMap;
            float3 worldPos;
            float3 worldNormal;
            float3 terrenoPos;
            float4 screenPos;
            INTERNAL_DATA
        };

        float hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7))) * 43758.5453); }
        float ruido(float2 p)
        {
            float2 a=floor(p), f=frac(p); f=f*f*(3-2*f);
            return lerp(lerp(hash(a),hash(a+float2(1,0)),f.x),lerp(hash(a+float2(0,1)),hash(a+1),f.x),f.y);
        }

        fixed3 MuestraPizarra(float2 uv)
        {
            // La imagen tiene nieve en el borde superior: repetir solo su interior,
            // con reflejo continuo y una deformacion leve, evita las franjas horizontales.
            uv.y+=(ruido(uv*float2(.7,.45)+19)-.5)*.22;
            uv=1-abs(frac(uv*.5)*2-1);
            uv=float2(.025,.10)+uv*float2(.95,.68);
            return tex2D(_PasoPizarra,uv).rgb;
        }

        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input,o);
            float3 mundo = mul(unity_ObjectToWorld, v.vertex).xyz;
            // El empuje solo resuelve profundidad; ambas mallas comparten coordenadas de textura.
            o.terrenoPos = mundo;
            #ifndef UNITY_PASS_SHADOWCASTER
            float3 direccion = normalize(mundo - _WorldSpaceCameraPos);
            float empuje = _EmpujeProfundidad;
            if (_ApoyoAldea.z > 0 && _ApoyoAldea.w > 0)
                empuje *= smoothstep(.7,1.1,length((mundo.xz-_ApoyoAldea.xy)/_ApoyoAldea.zw));
            mundo += direccion * empuje;
            v.vertex = mul(unity_WorldToObject, float4(mundo, 1.0));
            #endif
        }

        float BrumaFueraAldea(float3 p)
        {
            if (_ApoyoAldea.z <= 0 || _ApoyoAldea.w <= 0) return 1;
            return smoothstep(.7,1.1,length((p.xz-_ApoyoAldea.xy)/_ApoyoAldea.zw));
        }

        void surf(Input i, inout SurfaceOutputStandard o)
        {
            float3 superficie = i.terrenoPos;
            float2 p = superficie.xz;
            float macro = ruido(p * .13) * .65 + ruido(p * .31 + 17) * .35;
            float fino = ruido(float2(p.x * .8 + p.y * .25,p.y * 2.4));

            float2 nieveUV = p*.065;
            float3 normalMundo = WorldNormalVector(i,float3(0,0,1));
            // La normal interpolada evita cambios por triángulo y por distancia de cámara.
            float3 pesos = pow(abs(normalMundo),4);
            pesos /= max(.001,pesos.x+pesos.y+pesos.z);
            fixed3 nieve = tex2D(_PasoNieve,superficie.zy*.065).rgb * pesos.x
                + tex2D(_PasoNieve,nieveUV).rgb * pesos.y
                + tex2D(_PasoNieve,superficie.xy*.065).rgb * pesos.z;
            nieve = (nieve-.5)*.82+.49;
            nieve *= .90 + macro * .14;
            // Las pendientes escarpadas descubren pizarra, las planas conservan nieve limpia.
            // Cobertura continua en las caras: el ruido tambien varia con la altura,
            // evitando las islas cuadradas que producia la proyeccion horizontal.
            float variacionRoca=ruido(superficie.xy*.29+ruido(superficie.zy*.17)*1.7)*.55
                +ruido(superficie.zy*.23+13.7)*.45;
            float roca=(1-smoothstep(.50,.90,abs(normalMundo.y)))
                *lerp(.76,.96,smoothstep(.20,.80,variacionRoca));
            fixed3 pizarra = MuestraPizarra(superficie.zy*float2(.04,.16)) * pesos.x
                + MuestraPizarra(p*float2(.04,.16)) * pesos.y
                + MuestraPizarra(superficie.xy*float2(.04,.16)) * pesos.z;
            pizarra=(pizarra-.35)*.72+.35;
            fixed3 albedo = lerp(nieve, pizarra,roca*.88);
            // Islas estables de tundra, con borde roto y restos de nieve; no consumen RNG de campaña.
            float2 q=float2(p.x*.81-p.y*.59,p.x*.59+p.y*.81);
            float2 deformacion=float2(ruido(q*.19+17.3),ruido(q*.23-29.1))-.5;
            float manchas=ruido(q*.115+deformacion*1.8+13.7)*.65+ruido(q*.27+deformacion*.7-21.3)*.35;
            float tundra=smoothstep(.52,.76,manchas)*smoothstep(.58,.94,abs(normalMundo.y));
            fixed3 tierra=lerp(fixed3(.27,.30,.32),fixed3(.34,.36,.36),ruido(q*.85));
            tierra*=.96+ruido(q*5.7)*.08;
            // Suelo barrido y lenguas de nieve orientadas por el viento dominante.
            float2 surco=float2(p.x*.23,p.y*1.62+p.x*.28)+deformacion*2.8;
            half cresta=ruido(surco);
            half roto=saturate(.5+(nieve.r-.48)*2.5+(fino-.5)*.36);
            half llanoPaso=smoothstep(.70,.96,abs(normalMundo.y));
            half costra=smoothstep(.55,.74,manchas*.75+cresta*.12+roto*.13)*llanoPaso;
            half nieveNueva=_PasoPrecipitacion.y*.18+_PasoPrecipitacion.w*.17;
            half3 ocre=lerp(pizarra*.69,half3(.225,.141,.081),smoothstep(.18,.91,roto)*.7);
            albedo=lerp(albedo,tierra,tundra*.57);
            albedo=lerp(albedo,ocre,costra*(.89-nieveNueva));
            albedo*=1+(cresta-.5)*.21*llanoPaso;
            // Alternar dos recortes deformados. La segunda muestra cubre las uniones de la primera.
            float2 uvRoca=p*float2(.061,.055)+deformacion*.098;
            float2 borde=abs(frac(uvRoca)-.5);
            half cruce=smoothstep(.34,.495,max(borde.x,borde.y));
            half3 pintura=tex2D(_PasoTundra,uvRoca).rgb;
            float2 uvIsla=float2(uvRoca.x*.63+uvRoca.y*.25,uvRoca.y*.72-uvRoca.x*.25)+.42;
            float2 corteIsla=abs(frac(uvIsla)-.5);
            half dentro=1-smoothstep(.38,.495,max(corteIsla.x,corteIsla.y));
            half3 isla=tex2D(_PasoTundra,uvIsla).rgb;
            half cambio=smoothstep(.37,.69,macro*.67+cresta*.33);
            pintura=lerp(pintura,lerp(nieve,isla,dentro),max(cruce,cambio*dentro));
            half mineral=1-smoothstep(.07,.41,dot(pintura,half3(.24,.69,.07)));
            half abrigo=smoothstep(.31,.76,manchas*.57+macro*.43);
            half exposicion=lerp(.60,.97,abrigo)*(1-.55*nieveNueva);
            pintura*=lerp(half3(1.14,1.08,1.01),half3(.90,.80,.74),mineral);
            half ladera=1-smoothstep(.67,.97,abs(normalMundo.y));
            half erosion=smoothstep(.27,.62,variacionRoca*.6+mineral*.4);
            albedo=lerp(albedo,pintura,exposicion*(1-roca*.88));
            albedo=lerp(albedo,pizarra*half3(.69,.71,.76),ladera*erosion*.73);
            // Afloramientos de hielo sólo en las hondonadas suaves, sin cambiar el relieve.
            half charco=smoothstep(.74,.83,(1-manchas)*.69+macro*.21+roto*.10)
                *smoothstep(.91,.995,abs(normalMundo.y))*(1-nieveNueva);
            half3 placa=half3(.12,.12,.12);
            if (_PasoUsarGrano>.5) placa=tex2D(_PasoPlaca,p*.123).rgb;
            half vetaHielo=saturate(dot(placa,half3(.3,.6,.1))*2.1);
            half3 azul=lerp(half3(.028,.075,.112),half3(.42,.63,.74),vetaHielo);
            albedo=lerp(albedo,azul,charco*.94);
            albedo*=1-_PasoPrecipitacion.x*half3(.28,.21,.13);
            // Claros de sol entre nubes, de escala mayor que los adornos.
            half nube=ruido(p*float2(.074,.096)+float2(_Time.y*.022,17));
            half sol=smoothstep(.29,.72,nube)*saturate(1-_PasoClimaVisual.x)*saturate(_PasoLuzCielo*1.6);
            // Bancos bajos de niebla en movimiento, antes de la máscara de visión.
            half banco=smoothstep(.36,.79,nube*.75+macro*.25)*_PasoPrecipitacion.z;
            albedo=lerp(albedo,half3(.51,.58,.67),banco*.36);
            albedo*=lerp(half3(.79,.85,.94),half3(1.20,1.12,1.02),sol);
            // Ráfagas a ras del suelo, sin una capa de partículas sobre los nodos.
            float2 deriva=surco*.61-_PasoVientoGlobal.xy*_PasoVientoGlobal.w*.53;
            half barrido=smoothstep(.57,.88,ruido(deriva)+.16*(cresta-.5))*llanoPaso;
            albedo=lerp(albedo,nieve*1.18,barrido*(.045+.19*_PasoPrecipitacion.y+.38*_PasoPrecipitacion.w));
            // Nieve mordida por el viento: ruptura ancha y después escarcha en pequeñas hendiduras.
            // Las huellas quedan más adentro; no se modifica la malla ni su material de camino.
            float distanciaCornisa=(superficie.z-_PasoCornisaFrontal.x)*_PasoCornisaFrontal.y;
            float desvanece=1-smoothstep(1.1,4.3,abs(distanciaCornisa));
            float talud=1-smoothstep(.46,.89,abs(normalMundo.y));
            float transicion=smoothstep(-1.30,.48,distanciaCornisa+(variacionRoca-.5)*1.58+(macro-.5)*1.31);
            float frontal=transicion*abs(_PasoCornisaFrontal.y)*talud;
            half cubierta=smoothstep(.36,.82,abs(normalMundo.y)+(manchas-.5)*.51+(variacionRoca-.5)*.37);
            half mezclaBorde=abs(_PasoCornisaFrontal.y)*desvanece*transicion*(.84-cubierta*.67);
            albedo=lerp(albedo,lerp(pizarra*half3(.68,.75,.85),nieve*half3(.82,.88,.94),cubierta),mezclaBorde);
            float2 cara=superficie.xy;
            float2 relieveFrontal=0;
            // Todo este detalle se multiplica por "frontal": lejos de la cornisa vale cero y no hace falta calcularlo.
            [branch] if (frontal>0)
            {
            float2 desvio=float2(ruido(cara*.19+17),ruido(cara*.23-31))-.5;
            float regiones=ruido(cara*float2(.11,.18)+desvio*1.9)*.70
                +ruido(cara*.37+23)*.30;
            float tierraRoca=smoothstep(.48,.70,regiones)*frontal;
            albedo=lerp(albedo,albedo*fixed3(.72,.75,.79),tierraRoca*.45);
            float detalleRegional=smoothstep(.56,.78,ruido(cara*.14+desvio*1.8+37));
            // Fisuras finas, curvadas y discontinuas; variacion anclada a la roca, sin RNG.
            float veta=(cara.x+ruido(float2(cara.y*.45,cara.x*.07))*1.6)*.55;
            float corte=1-smoothstep(.012,.045,abs(frac(veta)-.5));
            corte*=smoothstep(.53,.76,ruido(float2(floor(veta)*1.91,cara.y*.17+31)));
            albedo*=1-corte*frontal*(.18+detalleRegional*.15);
            albedo*=1+(ruido(cara*3.1+desvio)-.5)*frontal*(.06+detalleRegional*.07);
            albedo*=1+(ruido(cara*1.3+desvio*2)-.5)*frontal*detalleRegional*.14;
            relieveFrontal=float2(ruido(cara*2.2)-.5,ruido(cara*3.7+13)-.5)*frontal*.08;
            }
            half apoyo=tex2D(_PasoContacto,(p-_PasoAreaContacto.xy)*_PasoAreaContacto.zw).r;
            albedo*=1-apoyo*half3(.65,.58,.49);
            o.Albedo = albedo * _Color.rgb;
            // Relieve fino contenido: evita las bandas azules del normal anterior.
            float altura = tex2D(_PasoNieve,nieveUV).r;
            float dx = tex2D(_PasoNieve,nieveUV+float2(.002,0)).r-altura;
            float dy = tex2D(_PasoNieve,nieveUV+float2(0,.002)).r-altura;
            o.Normal = normalize(float3(-float2(dx,dy)*2.8,1));
            o.Normal=normalize(o.Normal+float3(relieveFrontal,0));
            if (_PasoUsarGrano > .5)
            {
                // Grano fino del relieve de "Snow 02" (Poly Haven, CC0); las dunas pintadas quedan como estaban.
                half3 grano = UnpackNormal(tex2D(_PasoGranoNieve, p * .23));
                float llano = (1-roca) * (1-tundra*.5) * smoothstep(.55,.85,abs(normalMundo.y));
                o.Normal = normalize(o.Normal + float3(grano.xy * .45 * llano, 0));
                // Parte del relieve va pintado en el color para que tambien se lea con luz pareja.
                o.Albedo *= 1 + clamp(dot(grano.xy, half2(-.55,.84)), -.6, .6) * .17 * llano;
            }
            o.Metallic = _Metallic;
            o.Smoothness = lerp(_Glossiness,.39,charco)+.09*_PasoPrecipitacion.x;
            float bruma = smoothstep(_PasoBrumaInicio, max(_PasoBrumaInicio+.01,_PasoBrumaFin),i.worldPos.z) * BrumaFueraAldea(i.worldPos);
            float3 vista = mul(UNITY_MATRIX_V,float4(i.worldPos,1)).xyz;
            float2 pantalla = .5 + .5 * vista.xy * float2(abs(UNITY_MATRIX_P._m00),abs(UNITY_MATRIX_P._m11)) / max(.001,-vista.z);
            fixed3 cielo = PasoCieloVelado(_PasoCordillera,PasoUVCielo(pantalla,_PasoScrollCielo),_PasoLuzCielo,_PasoTinteCielo.rgb);
            o.Albedo *= 1-bruma;
            o.Emission = cielo * bruma;
            o.Emission+=half3(.08,.115,.15)*banco*(1-bruma)*_PasoLuzCielo;
            // Reflejo difuso de la aurora sobre nieve: bandas amplias, lentas y sin bordes duros.
            float faseAurora=dot(p,float2(.10,.18))+sin(p.x*.07+_Time.y*.035)*1.7+_Time.y*.07;
            float bandaAurora=smoothstep(.22,.90,.5+.5*sin(faseAurora));
            float tonoAurora=.5+.5*sin(p.x*.065-p.y*.09+_Time.y*.045);
            float3 reflejoAurora=lerp(float3(.10,.65,.36),float3(.08,.43,.72),tonoAurora);
            float luzAurora=lerp(.046,.022,smoothstep(.25,.85,_PasoLuzCielo));
            o.Emission+=reflejoAurora*bandaAurora*luzAurora*saturate(_PasoClimaVisual.w)
                *(1-roca)*(1-tundra*.6)*(1-bruma)*(1+charco*3.4);
            o.Alpha = 1;
        }
        void AplicarNiebla(Input i, SurfaceOutputStandard o, inout fixed4 color)
        {
            #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
            UNITY_CALC_FOG_FACTOR(UnityWorldToClipPos(i.worldPos).z);
            float fuerza=(1-saturate(unityFogFactor))*BrumaFueraAldea(i.worldPos);
            #ifdef UNITY_PASS_FORWARDADD
                color.rgb=lerp(color.rgb,fixed3(0,0,0),fuerza);
            #else
                color.rgb=lerp(color.rgb,unity_FogColor.rgb,fuerza);
            #endif
            #endif
        }
        ENDCG
    }
    Fallback "Diffuse"
}
