Shader "Campania/Bosque Ardiente/Sprites carbonizados"
{
    Properties
    {
        _MainTex ("Corteza y silueta", 2D) = "white" {}
        [HideInInspector] _VegetacionViva ("Vegetación de salida", Float) = 0
        _Cutoff ("Recorte de alfa", Range(0,1)) = .44
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        LOD 150
        CGPROGRAM
        // noforwardadd: las luces puntuales del fuego no redibujan cada árbol (miles de draw calls); llegan solo como luz por vértice.
        #pragma surface surf Corteza vertex:Mecer alphatest:_Cutoff addshadow fullforwardshadows noforwardadd
        #pragma target 3.0
        sampler2D _MainTex;
        half _NocheAldeaBosque;
        half2 _PieCorteza;
        half _VegetacionViva;
        struct Input { float2 uv_MainTex; float3 worldPos; float vivo; float flor; };

        void Mecer(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input,o);
            o.vivo = _VegetacionViva*v.texcoord1.x;
            o.flor = _VegetacionViva*v.texcoord1.z;
            float3 pos = mul(unity_ObjectToWorld,v.vertex).xyz;
            float onda = sin(.84*pos.x+.54*pos.z+_Time.y*1.46);
            v.vertex.x += _VegetacionViva*v.texcoord1.y*(onda+.31*sin(_Time.y*3.1+pos.z*3));
        }

        half4 LightingCorteza(SurfaceOutput superficie, UnityGI gi)
        {
            half3 luz = gi.light.color;
            #if defined(USING_DIRECTIONAL_LIGHT) || defined(DIRECTIONAL) || defined(DIRECTIONAL_COOKIE)
                half pico = max(luz.r, max(luz.g, luz.b));
                luz *= .91 / (1 + .19 * max(0, pico - 1));
            #endif
            half incidencia = dot(superficie.Normal, gi.light.dir);
            #if defined(POINT) || defined(POINT_COOKIE)
                // Los sprites reciben la luz del fuego por ambos lados.
                incidencia = lerp(.32, .87, abs(incidencia));
                luz *= 4.0;
            #endif
            half3 difusa = luz * saturate(incidencia);
            #ifdef UNITY_LIGHT_FUNCTION_APPLY_INDIRECT
                difusa += gi.indirect.diffuse * .76;
            #endif
            return half4(superficie.Albedo * difusa, superficie.Alpha);
        }

        void LightingCorteza_GI(SurfaceOutput superficie, UnityGIInput data, inout UnityGI gi)
        {
            LightingLambert_GI(superficie, data, gi);
        }

        void surf(Input i, inout SurfaceOutput o)
        {
            half4 sprite = tex2D(_MainTex, i.uv_MainTex);
            half tono = dot(sprite.rgb, half3(.23,.69,.08));
            // Recuperar los cortes claros del dibujo sin levantar las hendiduras negras.
            half veta = smoothstep(.022, .26, tono);
            half3 rebote = lerp(half3(.091,.078,.063), half3(.105,.155,.218), _NocheAldeaBosque);
            // Siluetas casi negras: contrastan con el suelo y los senderos de ceniza clara.
            o.Albedo = lerp(sprite.rgb, tono.xxx, .45) * half3(.133,.12,.114) * (1 + .36 * veta);
            // Una luz difusa tenue separa las siluetas del fondo sin aclarar el suelo.
            half distancia = smoothstep(23, 48, distance(i.worldPos, _WorldSpaceCameraPos));
            o.Emission = o.Albedo * (lerp(.074, .108, distancia) + rebote * (.38 + .62 * veta));
            // Sólo las láminas individuales tienen el pie recortado al borde de su región del atlas.
            half altura = (i.uv_MainTex.y - _PieCorteza.x) * _PieCorteza.y;
            half pie = smoothstep(.014,.21,altura + .044*veta);
            half sombra = _PieCorteza.y > 0 ? lerp(.36,1,pie) : 1;
            o.Albedo *= sombra;
            o.Emission *= sombra;
            // Limitar los reflejos del follaje incluso bajo las luces rasantes del bosque.
            half3 hojas = lerp(half3(.018,.028,.012),half3(.086,.106,.043),smoothstep(.012,.24,tono));
            hojas *= lerp(half3(1,1,1),half3(.37,.46,.64),_NocheAldeaBosque);
            // Recortar los pétalos del atlas de hierba sin aclarar el pasto que los rodea.
            hojas = lerp(hojas,lerp(half3(.49,.41,.23),half3(.041,.047,.048),_NocheAldeaBosque)*(.48+.52*tono),i.flor);
            o.Albedo = lerp(o.Albedo,hojas,i.vivo);
            o.Emission += i.vivo*hojas*lerp(half3(.42,.40,.31),half3(.033,.066,.097),_NocheAldeaBosque);
            o.Alpha = sprite.a * lerp(1,smoothstep(.105,.25,tono),i.flor);
        }
        ENDCG
    }
    FallBack Off
}
