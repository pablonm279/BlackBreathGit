Shader "GDD/Campania/PasoVientoHeladoLago"
{
    Properties
    {
        _Inicio ("Orilla cercana", Float) = 70
        _Fin ("Orilla lejana", Float) = 92
        _Luz ("Luz", Float) = 1
        _Tinte ("Hora", Color) = (1,1,1,1)
        _Hielo ("Foto de hielo quebrado", 2D) = "gray" {}
        _UsarHielo ("Hielo con foto", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Blend Off
        ZWrite On Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            float _Inicio, _Fin, _Luz, _UsarHielo;
            sampler2D _Hielo;
            fixed4 _Tinte;
            struct appdata { float4 vertex:POSITION; };
            struct v2f { float4 pos:SV_POSITION; float3 world:TEXCOORD0; UNITY_FOG_COORDS(1) };
            v2f vert(appdata v) { v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.world=mul(unity_ObjectToWorld,v.vertex).xyz; UNITY_TRANSFER_FOG(o,o.pos); return o; }
            float hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
            float ruido(float2 p) {float2 a=floor(p),f=frac(p);f=f*f*(3-2*f); return lerp(lerp(hash(a),hash(a+float2(1,0)),f.x),lerp(hash(a+float2(0,1)),hash(a+1),f.x),f.y);}
            fixed4 frag(v2f i):SV_Target
            {
                float t=saturate((i.world.z-_Inicio)/max(1,_Fin-_Inicio));
                float manchas=ruido(i.world.xz*.27);
                float vetas=ruido(i.world.xz*float2(.35,2.1));
                fixed3 hielo=lerp(fixed3(.39,.49,.58),fixed3(.56,.65,.73),manchas*.65+vetas*.15);
                if(_UsarHielo>.5)
                {
                    // "Ice 003" de ambientCG (CC0), reteñido de azul. Dos escalas para disimular la repeticion.
                    half3 placas=tex2D(_Hielo,i.world.xz*.085).rgb;
                    half3 chicas=tex2D(_Hielo,i.world.zx*.031+.37).rgb;
                    half luma=dot(placas,half3(.24,.68,.08))*.72+dot(chicas,half3(.24,.68,.08))*.28;
                    #ifndef UNITY_COLORSPACE_GAMMA
                    luma=LinearToGammaSpaceExact(luma);
                    #endif
                    half veta=saturate((luma-.22)*2.1);
                    hielo=lerp(fixed3(.27,.38,.50),fixed3(.74,.83,.90),veta);
                    // Nieve barrida en lenguas sobre el hielo.
                    half barrida=smoothstep(.56,.80,ruido(i.world.xz*float2(.09,.42)+7.3)*.7+manchas*.3);
                    hielo=lerp(hielo,fixed3(.62,.70,.78),barrida*.85);
                }
                fixed3 bruma=fixed3(.48,.55,.63);
                fixed3 c=lerp(hielo,bruma,smoothstep(.1,.8,t));
                fixed4 color=fixed4(c*_Tinte.rgb*_Luz*.72,1);
                UNITY_APPLY_FOG(i.fogCoord,color);
                return color;
            }
            ENDCG
        }
    }
}
