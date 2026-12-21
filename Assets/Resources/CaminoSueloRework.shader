Shader "GDD/Campania/CaminoSueloRework"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _MainTex ("Albedo", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Range(0, 1)) = 0.22
        _EmissionMap ("Emission", 2D) = "white" {}
        _EmissionColor ("Emission Color", Color) = (0, 0, 0, 0)
        _BiomeTint ("Biome Tint", Color) = (0.46, 0.35, 0.23, 1)
        _EdgeFeather ("Edge Feather", Range(0.08, 0.5)) = 0.28
        _EdgeBreakup ("Edge Breakup", Range(0, 0.5)) = 0.22
        _RutStrength ("Rut Strength", Range(0, 0.65)) = 0.16
        _MacroVariation ("Macro Variation", Range(0, 0.3)) = 0.12
        _Glossiness ("Smoothness", Range(0, 1)) = 0.035
        _Metallic ("Metallic", Range(0, 1)) = 0
        _SnowAmount ("Snow shoulders", Range(0, 1)) = 0
        _RoadStructure ("Road structure (berms, ruts, hard edge)", Range(0, 1)) = 0
        _PasoRusticRoad ("Huella rustica del Paso", Float) = 0
        _SettlementRoad ("Piedra de asentamiento", Float) = 0
        _BosqueCeniza ("Sendero de ceniza clara del Bosque Ardiente", Float) = 0
        _GravaRelieve ("Relieve de la grava del Bosque Ardiente", 2D) = "bump" {}
        _UsarGrava ("Sendero con foto de grava", Float) = 0
        _Piedra ("Adoquín de asentamiento", 2D) = "gray" {}
        _PiedraRelieve ("Relieve del adoquín", 2D) = "bump" {}
        _UsarPiedra ("Asentamiento con foto de adoquín", Float) = 0
        _SenderoNieve ("Nieve sobre grava del Paso", 2D) = "gray" {}
        _SenderoNieveRelieve ("Relieve de la nieve sobre grava", 2D) = "bump" {}
        _UsarSenderoNieve ("Sendero del Paso con foto", Float) = 0

        [HideInInspector] _CaminoRecorrido ("Camino recorrido", Float) = 0
        [HideInInspector] _Mode ("Mode", Float) = 2
        [HideInInspector] _SrcBlend ("SrcBlend", Float) = 5
        [HideInInspector] _DstBlend ("DstBlend", Float) = 10
        [HideInInspector] _ZWrite ("ZWrite", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent-20"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }
        LOD 250
        Cull Off
        ZWrite Off

        CGPROGRAM
        #pragma surface surf Standard alpha:fade keepalpha noshadow noforwardadd finalcolor:AcabadoCamino
        #pragma target 3.0

        sampler2D _MainTex;
        sampler2D _BumpMap;
        sampler2D _EmissionMap;
        sampler2D _PasoNieve;
        sampler2D _GravaRelieve;
        half _UsarGrava;
        sampler2D _Piedra, _PiedraRelieve;
        half _UsarPiedra;
        sampler2D _SenderoNieve, _SenderoNieveRelieve;
        half _UsarSenderoNieve;
        fixed4 _Color;
        fixed4 _EmissionColor;
        fixed4 _BiomeTint;
        half _BumpScale;
        half _Glossiness;
        half _Metallic;
        half _EdgeFeather;
        half _EdgeBreakup;
        half _RutStrength;
        half _MacroVariation;
        half _CaminoRecorrido;
        float4 _PasoPrecipitacion;
        half _SnowAmount;
        half _RoadStructure;
        half _PasoRusticRoad, _SettlementRoad, _BosqueCeniza;
        half _NocheAldeaBosque;
        half4 _ClimaSenderoBosque;

        // Valores globales actualizados por NieblaGuerraCaravana.
        float4 _CaminoVisionPantalla;
        float _CaminoVisionSuavizado;
        float _CaminoVisionActiva;
        float _CaminoVisionDebug;

        struct Input
        {
            float2 uv_MainTex;
            float2 uv_BumpMap;
            float2 uv_EmissionMap;
            float3 worldPos;
            float4 screenPos;
            float4 color : COLOR;
        };

        float HashSuave(float2 posicion)
        {
            float2 celda = floor(posicion);
            float2 fraccion = frac(posicion);
            fraccion = fraccion * fraccion * (3.0 - 2.0 * fraccion);

            float a = frac(sin(dot(celda, float2(127.1, 311.7))) * 43758.5453);
            float b = frac(sin(dot(celda + float2(1, 0), float2(127.1, 311.7))) * 43758.5453);
            float c = frac(sin(dot(celda + float2(0, 1), float2(127.1, 311.7))) * 43758.5453);
            float d = frac(sin(dot(celda + float2(1, 1), float2(127.1, 311.7))) * 43758.5453);
            return lerp(lerp(a, b, fraccion.x), lerp(c, d, fraccion.x), fraccion.y);
        }

        float HashPiedra(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
        fixed3 PiedraIrregular(float2 uv, fixed3 nieve, float escarcha)
        {
            float2 celda=floor(uv),f=frac(uv),identidad=0;
            float primera=100,segunda=100;
            [unroll] for(int y=-1;y<=1;y++)
            [unroll] for(int x=-1;x<=1;x++)
            {
                float2 vecino=float2(x,y),id=celda+vecino;
                float2 centro=.20+.60*float2(HashPiedra(id),HashPiedra(id+19.7));
                float2 delta=vecino+centro-f;float d=dot(delta,delta);
                if(d<primera){segunda=primera;primera=d;identidad=id;}else segunda=min(segunda,d);
            }
            float junta=max(1-smoothstep(.018,.075,segunda-primera),smoothstep(.16,.34,primera)*.90);
            float variacion=HashPiedra(identidad+31.1);
            fixed3 piedra=lerp(fixed3(.23,.26,.28),fixed3(.43,.45,.41),variacion);
            piedra*=.86+HashSuave(uv*17.3)*.23;
            piedra*=lerp(.84,1.03,saturate((segunda-primera)*3));
            piedra=lerp(piedra,fixed3(.13,.15,.16),junta*.78);
            return lerp(piedra,nieve,escarcha);
        }

        // Piedras semienterradas. Faceta superior iluminada y tierra de contacto en la base.
        half3 CascajoBosque(half3 suelo, float2 p, half orilla, half grano)
        {
            float2 celda=floor(p);
            float3 semilla=frac(celda.xyx*float3(.1031,.1030,.0973));
            semilla+=dot(semilla,semilla.yzx+33.33);
            float3 azar=frac((semilla.xxy+semilla.yzz)*semilla.zyx);
            float2 q=frac(p)-.5+(azar.xy-.5)*.46;
            q.x+=q.y*(azar.x-.5)*.84;
            q.y*=.82+azar.y*.49;
            float radio=.044+.168*azar.z;
            float d=max(abs(q.x)*.87+abs(q.y)*.53,max(abs(q.y),abs(q.x)-.016));
            float filtro=clamp(max(fwidth(p.x),fwidth(p.y))*.54,.024,.33);
            half presencia=orilla*smoothstep(.18,.53,azar.z)*(1-smoothstep(.14,.32,filtro));
            half piedra=1-smoothstep(radio-filtro,radio+filtro,d);
            half sombra=1-smoothstep(radio,radio+.11+filtro,d);
            half luz=smoothstep(-.07,.085,q.y-q.x*.55);
            half3 roca=lerp(half3(.044,.033,.027),half3(.21,.177,.141),luz)*(.64+grano*.65);
            return lerp(suelo*(1-.73*sombra*presencia),roca,piedra*presencia);
        }

        void surf(Input entrada, inout SurfaceOutputStandard salida)
        {
            fixed4 textura = tex2D(_MainTex, entrada.uv_MainTex);
            float ruidoMacro = HashSuave(entrada.worldPos.xz * 0.72);
            float ruidoBorde = HashSuave(entrada.worldPos.xz * 3.1 + entrada.color.b * 7.3);

            // color.r vale 0 en los bordes y 1 en el centro de la calzada.
            float mascaraBorde = smoothstep(
                0.015,
                max(0.03, _EdgeFeather),
                entrada.color.r + (ruidoBorde - 0.52) * _EdgeBreakup);

            // Dos rodadas integradas en el material, sin mallas transparentes apiladas.
            float coordenadaAncho = entrada.color.g;
            float rodadaIzquierda = 1.0 - smoothstep(0.035, 0.105, abs(coordenadaAncho - 0.31));
            float rodadaDerecha = 1.0 - smoothstep(0.035, 0.105, abs(coordenadaAncho - 0.69));
            float rodadas = saturate(rodadaIzquierda + rodadaDerecha);
            float desgasteRecorrido = lerp(0.72, 1.0, saturate(_CaminoRecorrido));
            float oscurecimientoRodadas = 1.0 - rodadas * _RutStrength * desgasteRecorrido;

            fixed3 colorBase = textura.rgb * _Color.rgb;
            fixed3 colorBioma = colorBase * _BiomeTint.rgb * 1.62;
            colorBase = lerp(colorBase, colorBioma, 0.24);
            colorBase *= lerp(1.0 - _MacroVariation, 1.0 + _MacroVariation, ruidoMacro);
            colorBase *= oscurecimientoRodadas;

            // Un centro levemente compactado rompe la lectura de cinta uniforme.
            float centro = 1.0 - smoothstep(0.02, 0.34, abs(coordenadaAncho - 0.5));
            colorBase *= lerp(1.0, 0.94, centro * (0.35 + 0.35 * saturate(_CaminoRecorrido)));

            // Nieve acumulada en los hombros y hielo compacto entre las rodadas.
            float hombros = smoothstep(0.16, 0.43, abs(coordenadaAncho - 0.5));
            float granoNieve = HashSuave(entrada.worldPos.xz * 14.0);
            fixed3 nieve = lerp(fixed3(0.49, 0.57, 0.64), fixed3(0.66, 0.73, 0.79), hombros);
            nieve *= lerp(0.94, 1.04, granoNieve) * _Color.rgb;
            nieve *= 1.0 - rodadas * _RutStrength * desgasteRecorrido;
            colorBase = lerp(colorBase, nieve, _SnowAmount);

            // Calzada armada: perfil constante (berma clara, labio oscuro, centro compactado, rodadas).
            float estructura = saturate(_RoadStructure);
            float distBorde = abs(coordenadaAncho - 0.5) * 2.0;
            float distRuidosa = distBorde + (ruidoBorde - 0.5) * 0.07;
            float cuerpoCalzada = 1.0 - smoothstep(0.80, 0.97, distRuidosa);
            float berma = smoothstep(0.52, 0.72, distRuidosa) * (1.0 - smoothstep(0.84, 0.96, distRuidosa));
            float labio = smoothstep(0.86, 0.97, distRuidosa);
            float cresta = 1.0 - smoothstep(0.0, 0.16, distBorde);
            float lumaTextura = dot(textura.rgb, float3(0.299, 0.587, 0.114));
            fixed3 calzada = fixed3(0.37, 0.43, 0.50);
            calzada = lerp(calzada, fixed3(0.60, 0.66, 0.73), berma);
            calzada = lerp(calzada, fixed3(0.20, 0.26, 0.33), labio * 0.70);
            calzada *= 1.0 - rodadas * saturate(_RutStrength * 1.6) * desgasteRecorrido;
            calzada *= lerp(1.0, 1.07, cresta);
            calzada *= lerp(0.9, 1.1, saturate(lumaTextura * 1.6)) * lerp(0.95, 1.05, granoNieve) * _Color.rgb;
            colorBase = lerp(colorBase, calzada, estructura);

            float formaRustica=1;
            if(_PasoRusticRoad>.5)
            {
                float grano=HashSuave(entrada.worldPos.xz*5.3);
                float irregular=HashSuave(entrada.worldPos.xz*1.7);
                fixed3 nievePisada=tex2D(_PasoNieve,entrada.worldPos.xz*.065).rgb*lerp(.78,.88,grano);
                fixed3 tierra=lerp(fixed3(.28,.23,.19),fixed3(.39,.34,.28),ruidoMacro);
                float desgaste=(.76+rodadas*.24)*lerp(.86,1,irregular);
                colorBase=lerp(nievePisada,tierra,desgaste);
                colorBase*=lerp(.93,1.02,grano);
                float nieveCentro=smoothstep(.38,.74,irregular)*(.10+hombros*.20);
                colorBase=lerp(colorBase,nievePisada,nieveCentro);
                if(_BosqueCeniza>.5)
                {
                    // Tierra compactada y ceniza en los bordes. Todas las variantes usan el mismo grano de mundo.
                    half3 granoTierra = tex2D(_MainTex, entrada.worldPos.xz * .42).rgb;
                    half veta = dot(granoTierra, half3(.24,.68,.08));
                    half estrato = smoothstep(.19,.68,irregular*.47 + ruidoMacro*.24 + saturate(veta*2.8)*.29);
                    half3 arcilla = lerp(half3(.22,.150,.098), half3(.40,.286,.194), estrato);
                    half3 ceniza = half3(.28,.229,.173);
                    half bordeCeniza = hombros * lerp(.25,.72,grano);
                    colorBase = lerp(arcilla, ceniza, bordeCeniza);
                    if (_UsarGrava > .5)
                    {
                        // Foto de grava compactada: aporta piedritas, parte de su color y un relieve pintado
                        // (el camino casi no recibe luz de la escena, así que la normal se sombrea acá).
                        float4 uvGrava = float4(entrada.worldPos.xz * .27, 0, -.25);
                        half3 foto = tex2Dbias(_MainTex, uvGrava).rgb;
                        half luzFoto = dot(foto, half3(.24,.68,.08));
                        half3 fotoApagada = lerp(foto, luzFoto.xxx, .42) * 1.85;
                        half piedras = clamp(1.0 + (luzFoto / .135 - 1.0) * 1.2, .45, 2.1);
                        colorBase = lerp(colorBase, fotoApagada, .55) * lerp(1.0, piedras, .6) * .84;
                        half3 relieve = UnpackNormal(tex2Dbias(_GravaRelieve, uvGrava));
                        colorBase *= clamp(1.0 + dot(relieve.xy, half2(-.55,.84)) * .85, .55, 1.5);
                    }
                    else colorBase *= lerp(.66,1.26,smoothstep(.012,.18,veta));
                    colorBase *= lerp(.90,1.10,grano);

                    if (_SettlementRoad<.5)
                    {
                        float2 p=entrada.worldPos.xz;
                        float avance=entrada.uv_MainTex.x;
                        float polvo=HashSuave(p*10.6+17.2);
                        float deriva=(HashSuave(float2(avance*1.46,3.74))-.5)*.043;
                        float rueda=abs(coordenadaAncho-.5+deriva)-.156;
                        rueda+=(irregular-.5)*.028+(polvo-.5)*.016;
                        float filtro=clamp(fwidth(coordenadaAncho)*.52,.003,.048);
                        float surco=.019+.017*grano;
                        half huella=1-smoothstep(.004,surco+filtro,abs(rueda));
                        half labioRueda=1-smoothstep(.003,.016+filtro,abs(rueda-surco*.94));
                        half desgaste=lerp(.55,1,smoothstep(.23,.70,grano*.42+irregular*.58));
                        desgaste*=lerp(.73,1,saturate(_CaminoRecorrido));
                        half orilla=smoothstep(.34,.77,distBorde+.22*(polvo-.5)+.14*(irregular-.5));
                        half cenizaFria=smoothstep(.29,.77,irregular*.52+polvo*.28+grano*.2);
                        colorBase*=half3(.49,.33,.239)*lerp(.79,1.18,ruidoMacro);
                        colorBase*=lerp(1, .46, orilla);
                        colorBase=lerp(colorBase,half3(.11,.097,.088)*(.55+.78*polvo),cenizaFria*orilla*.65);
                        colorBase*=1+desgaste*(.54*labioRueda-.84*huella);
                        colorBase*=1-.24*desgaste*(1-smoothstep(.014,.064+filtro,abs(rueda)));
                        colorBase=CascajoBosque(colorBase,p*float2(4.43,4.87)+.27*grano,orilla,polvo);
                    }
                    else
                    {
                        half marcasRueda=rodadas*lerp(.61,1.0,irregular)*_RutStrength*desgasteRecorrido;
                        colorBase*=(1.0-marcasRueda)*lerp(1.0,1.08,cresta*grano)*.37;
                    }
                }
                else if(_UsarSenderoNieve>.5 && _SettlementRoad<.5)
                {
                    // Foto de nieve pisada sobre grava: la huella descubre el barro y los hombros quedan blancos.
                    float4 uvSendero=float4(entrada.worldPos.xz*.30,0,-.5);
                    half3 foto=tex2Dbias(_SenderoNieve,uvSendero).rgb;
                    half luz=dot(foto,half3(.24,.68,.08));
                    half cubierta=smoothstep(.10,.46,luz+hombros*.24-rodadas*.23-centro*.07+(irregular-.5)*.16);
                    half3 barro=lerp(half3(.128,.108,.095),half3(.268,.234,.204),saturate(luz*4.2))*lerp(.88,1.12,ruidoMacro);
                    half3 blanca=nievePisada*lerp(.90,1.14,saturate((luz-.2)*2.0));
                    colorBase=lerp(barro,blanca,cubierta);
                    half3 relieve=UnpackNormal(tex2Dbias(_SenderoNieveRelieve,uvSendero));
                    colorBase*=clamp(1.0+dot(relieve.xy,half2(-.55,.84))*.65,.62,1.38);
                    // Surcos gastados, lomo helado y un reborde irregular que acumula nieve.
                    float lateral=distBorde+(grano-.5)*.095+(irregular-.5)*.11;
                    half huella=1-smoothstep(.055,.195,abs(lateral-.402));
                    half berma=smoothstep(.53,.89,lateral+(ruidoMacro-.5)*.21);
                    half pasada=saturate(_CaminoRecorrido);
                    half polvo=saturate(_PasoPrecipitacion.y*.12+_PasoPrecipitacion.w*.14);
                    half3 pista=lerp(barro*half3(.78,.61,.49),blanca,.050+polvo*.73);
                    colorBase=lerp(colorBase,pista,.76);
                    colorBase=lerp(colorBase,blanca,saturate(berma*.91+centro*.13+polvo*.5));
                    colorBase=lerp(colorBase,barro*half3(.35,.30,.28),huella*(.74+.21*pasada)*lerp(.73,1,grano));
                    colorBase*=1.0-rodadas*_RutStrength*desgasteRecorrido*.34;
                    colorBase*=1-_PasoPrecipitacion.x*.18;
                    half bancos=smoothstep(.59,.76,lateral+(irregular-.5)*.22)*(1-smoothstep(.80,.94,lateral));
                    colorBase=lerp(colorBase,blanca*1.48,bancos*(.52+.35*grano));
                }
                float junta=0;
                bool adoquin=_SettlementRoad>.5 && _UsarPiedra>.5;
                if(adoquin)
                {
                    // Foto de adoquín alineada con la ruta, con piedras grandes para que se lean desde el mapa.
                    float4 uvPiedra=float4(entrada.uv_MainTex.x*.72,(coordenadaAncho-.5)*.59+.5,0,-.5);
                    half3 foto=tex2Dbias(_Piedra,uvPiedra).rgb;
                    half luz=dot(foto,half3(.24,.68,.08));
                    junta=1-smoothstep(.07,.19,luz);
                    half3 relieve=UnpackNormal(tex2Dbias(_PiedraRelieve,uvPiedra));
                    half sombra=clamp(1.0+dot(relieve.xy,half2(-.45,.72))*.8,.55,1.45);
                    if(_BosqueCeniza>.5)
                    {
                        // Piedra tiznada, con ceniza acumulada en los hombros.
                        half3 piedra=lerp(foto,luz.xxx,.35)*half3(1.04,.93,.82)*sombra*lerp(1.0,.48,junta);
                        half ceniza=saturate(hombros*.30+smoothstep(.56,.80,irregular)*.28);
                        colorBase=lerp(piedra*.50,half3(.105,.084,.064)*lerp(.85,1.15,grano),ceniza);
                    }
                    else
                    {
                        // Piedra fría con nieve metida en las juntas y en los bordes.
                        half3 piedra=lerp(foto,luz*half3(.92,1.0,1.10),.55)*sombra*lerp(1.0,.55,junta);
                        half escarcha=saturate(hombros*.45+junta*smoothstep(.42,.72,irregular)*.75
                            +smoothstep(.58,.80,irregular)*.18);
                        colorBase=lerp(piedra*1.12,nievePisada,escarcha*.85);
                    }
                }
                else if(_SettlementRoad>.5 && _BosqueCeniza<.5)
                {
                    float escarcha=saturate(hombros*.28+smoothstep(.48,.75,irregular)*.16);
                    colorBase=PiedraIrregular(float2(entrada.uv_MainTex.x*4.2,coordenadaAncho*5.1),nievePisada,escarcha);
                }
                colorBase*=_Color.rgb;
                float bordeOrganico=distBorde+(irregular-.5)*(adoquin ? .18 : .30);
                if (_BosqueCeniza > .5 && !adoquin) bordeOrganico += (ruidoBorde-.5)*.23;
                // En el adoquín el borde se corta siguiendo las juntas, no como tierra desflecada.
                if (adoquin) bordeOrganico += junta*.14;
                formaRustica=(1-smoothstep(adoquin ? .72 : _BosqueCeniza>.5 ? .65 : .57,.98,bordeOrganico))*mascaraBorde;
                if(_SettlementRoad<.5) formaRustica*=lerp(.86,1,saturate(rodadas*.75+centro*.45))*lerp(.94,1,grano);
                if (_BosqueCeniza>.5 && _SettlementRoad<.5)
                {
                    float rotura=(HashSuave(entrada.worldPos.xz*9.2)-.5)*.23+(grano-.5)*.17;
                    float limite=distBorde+(irregular-.5)*.18+rotura;
                    formaRustica=(1-smoothstep(.61,.95,limite))*(1-smoothstep(.82,1,distBorde));
                    formaRustica*=lerp(.91,.99,grano);
                }
                else if (_BosqueCeniza > .5 && !adoquin) formaRustica *= lerp(.62,.94,saturate(centro + rodadas*.23)) * lerp(.85,1,grano);
            }

            float2 uvPantalla = entrada.screenPos.xy / max(entrada.screenPos.w, 0.0001);
            float2 radios = max(_CaminoVisionPantalla.zw, float2(0.0001, 0.0001));
            float distanciaVision = length((uvPantalla - _CaminoVisionPantalla.xy) / radios);
            float suavizadoVision = clamp(_CaminoVisionSuavizado, 0.001, 0.45);
            // En el bosque la niebla de cámara ya oscurece el interior del borde.
            float inicioFadeVision = _BosqueCeniza > .5 ? 1.0 : 1.0 - suavizadoVision;
            float dentroVision = 1.0 - smoothstep(
                inicioFadeVision,
                1.0 + suavizadoVision,
                distanciaVision);

            float visible = max(dentroVision, saturate(_CaminoRecorrido));
            visible = lerp(visible, 1.0, saturate(_CaminoVisionDebug));
            visible = lerp(1.0, visible, saturate(_CaminoVisionActiva));
            clip(visible - 0.001);

            fixed3 normal = UnpackNormal(tex2D(_BumpMap, entrada.uv_BumpMap));
            normal.xy *= min(_BumpScale, 0.32);

            salida.Albedo = colorBase;
            salida.Normal = normalize(normal);
            salida.Metallic = min(_Metallic, 0.02);
            salida.Smoothness = _PasoRusticRoad>.5 ? 0 : min(_Glossiness, 0.055);
            salida.Occlusion = lerp(1.0, 0.82, rodadas * 0.28);
            salida.Emission = tex2D(_EmissionMap, entrada.uv_EmissionMap).rgb
                * _EmissionColor.rgb
                * lerp(0.72, 1.0, mascaraBorde);
            if (_BosqueCeniza > .5) salida.Emission = colorBase * .035;
            // En modo estructurado la forma la define el perfil (no el alpha desflecado de la textura).
            float alfaForma = lerp(textura.a * mascaraBorde, cuerpoCalzada * 0.94, estructura);
            if(_PasoRusticRoad>.5) alfaForma=formaRustica;
            salida.Alpha = alfaForma * _Color.a * visible * entrada.color.a;
        }
        void AcabadoCamino(Input entrada, SurfaceOutputStandard superficie, inout fixed4 color)
        {
            // Conserva el grano del albedo cuando el terreno está en sombra.
            if (_BosqueCeniza > .5)
            {
                half3 rebote = lerp(half3(.88,.855,.82), half3(.56,.636,.76), _NocheAldeaBosque);
                rebote += _ClimaSenderoBosque.x * half3(.09,.01,-.05)
                    + _ClimaSenderoBosque.y * half3(-.12,-.06,.01)
                    + _ClimaSenderoBosque.z * half3(-.02,.03,.05)
                    + _ClimaSenderoBosque.w * half3(-.08,.04,.07);
                color.rgb = max(color.rgb * .66, superficie.Albedo * rebote);
            }
        }
        ENDCG
    }

    Fallback Off
}
