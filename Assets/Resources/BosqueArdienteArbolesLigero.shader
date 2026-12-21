// Version para calidades Baja y Media de "Sprites carbonizados". Usa Lambert para que los arboles
// entren en el pase diferido de la camara de campaña: se dibujan agrupados aunque haya muchas luces
// de fuego cerca. El nombre debe terminar en "Sprites carbonizados" (FondoBosqueArdiente lo usa).
Shader "Campania/Bosque Ardiente/Ligero/Sprites carbonizados"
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
        // noforwardadd: sin redibujar cada árbol por cada luz puntual.
        #pragma surface surf Lambert vertex:Mecer alphatest:_Cutoff addshadow noforwardadd
        #pragma target 3.0
        sampler2D _MainTex;
        half _NocheAldeaBosque;
        half2 _PieCorteza;
        // Compresion del sol segun la hora; la fija AmbienteBosqueArdiente (en diferido no se puede por luz).
        half _CompresionSolArbol;
        // Tinte de las luces del borde trasero (y, z, alcance, fuerza); lo fija FondoBosqueArdiente.
        float4 _ResplandorBordeArbol;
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

        void surf(Input i, inout SurfaceOutput o)
        {
            half4 sprite = tex2D(_MainTex, i.uv_MainTex);
            half tono = dot(sprite.rgb, half3(.23,.69,.08));
            // Recuperar los cortes claros del dibujo sin levantar las hendiduras negras.
            half veta = smoothstep(.022, .26, tono);
            half3 rebote = lerp(half3(.091,.078,.063), half3(.105,.155,.218), _NocheAldeaBosque);
            half3 corteza = lerp(sprite.rgb, tono.xxx, .45) * half3(.133,.12,.114) * (1 + .36 * veta);
            o.Albedo = corteza * _CompresionSolArbol;
            half distancia = smoothstep(23, 48, distance(i.worldPos, _WorldSpaceCameraPos));
            // Repone la luz ambiente que se pierde al comprimir el albedo.
            o.Emission = corteza * (lerp(.074, .108, distancia) + rebote * (.38 + .62 * veta)
                + UNITY_LIGHTMODEL_AMBIENT.rgb * max(0, .76 - _CompresionSolArbol));
            float2 alBorde = (i.worldPos.yz - _ResplandorBordeArbol.xy) / max(.01, _ResplandorBordeArbol.z);
            half cercania = saturate(1 - dot(alBorde, alBorde));
            o.Emission += corteza * half3(1, .1, .01) * (_ResplandorBordeArbol.w * cercania * cercania);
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
