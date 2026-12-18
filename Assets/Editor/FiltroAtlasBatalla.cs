using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Acabado previo a la compresión. Un nivel fijo por apariencia evita
// cambios de nitidez cuando la animación pasa de una página a otra.
internal sealed class FiltroAtlasBatalla : AssetPostprocessor
{
    public override uint GetVersion() => 1;

    const string Caballero = "Assets/Resources/CaballeroV1/";
    static readonly string[] Carpetas = {
        Caballero,
        "Assets/Resources/DuelistaV7/",
        "Assets/Resources/PurificadoraV2/",
        BaseNPC
    };

    internal static bool EsPagina(string ruta)
    {
        if (!ruta.EndsWith(".png", StringComparison.Ordinal)) return false;
        int inicio = ruta.LastIndexOf('/') + 1;
        if (inicio + 1 >= ruta.Length - 4) return false;
        for (int i = inicio + 1; i < ruta.Length - 4; i++)
            if (ruta[i] < '0' || ruta[i] > '9') return false;
        foreach (string carpeta in Carpetas)
        {
            if (!ruta.StartsWith(carpeta, StringComparison.Ordinal)) continue;
            char prefijo = ruta[inicio];
            return carpeta == Caballero ? prefijo == 'i' || prefijo == 'a' : prefijo == 'p';
        }
        return false;
    }

    // Las poses originales comparten carpeta con retratos, equipo y efectos.
    // Incluir solo los sprites de cuerpo referenciados por las unidades y sus variantes.
    const string Clases = "Assets/Scripts/Clases/";
    const string NPC = "Assets/Prefabs/Prefabs NPC/";
    const string Ilustradas = "Assets/Resources/AnimacionesIlustradas/";
    const string Alabardero = "Assets/Resources/Alabardero/";
    static readonly HashSet<string> PosesOriginales = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Acechador_atacando.png", "Acechador_habilidad.png", "Acechador_idle.png", "Acechador_idle2.png", "Acechador_moviendo.png",
        "Caballero_Ataca.png", "Caballero_habilidad.png", "Caballero_idle.png", "Caballero_idle2.png", "Caballero_mueve.png", "caballero_posedef.png",
        "Canalizador_ataque.png", "Canalizador_habilidad.png", "Canalizador_idle.png", "Canalizador_idle2.png", "Canalizador_mueve.png",
        "Duelista_ataque.png", "Duelista_habilidad.png", "Duelista_Idle.png", "Duelista_Idle2.png", "Duelista_mueve.png", "pose_engarde.png",
        "Explorador_ataca.png", "Explorador_ataque.png", "Explorador_idle.png", "Explorador_idle2.png", "Explorador_muee.png",
        "Purificadora_ataque.png", "Purificadora_habilidad.png", "Purificadora_Idle.png", "Purificadora_Idle2.png", "purificadora_mover.png",
        "Desertor1.png", "Desertor_ataque.png", "Desertor_movimiento.png", "Miliciano_idle.png",
        "arquerodash.png", "Desertor2.png", "desertorarqueroataque.png",
        "manifestacion atacando.png", "manifestacion.png", "MAnifestacionmovimiento.png",
        "Miliciano.png", "Miliciano_atento.png", "milicianoataque.png", "milicianomueve.png",
        "miliciano2 muee.png", "Miliciano2.png", "miliciano2ataca.png",
        "LAdron ataque.png", "ladron_habilidad.png", "ladron_moviendo.png", "Ladronidle.png", "Ladrón.png",
        "perro ataca 1.png", "Perro mueve.png", "PerroaadiestradoIdle.png",
        "Rufian con Ballesta.png", "rufian_ballesta ataque.png", "rufian_ballesta moviendo.png", "rufian_ballesteropegando.png",
        "rufian ataque mazo.png", "Rufian con Mazo.png", "Rufian con Mazoatento.png", "Rufianmazo_mueve.png",
        "rufian_espadachin_activo.png", "rufian_espadachin_ataque.png", "rufian_espadachin_habilidad.png", "rufian_espadachin_idle.png", "rufian_espadachin_movimiento.png",
        "Alimaña idle.png", "alimaña mueve.png", "alimaña_habilidad.png", "alimañaataca.png",
        "Devorador_activo.png", "Devorador_idle.png", "Devorador_mueve.png", "Devoradorataca.png",
        "guerrero_ataque.png", "guerrero_dash.png", "Guerrero_idl.png", "Guerrero_idle.png",
        "pustula_hab.png", "pustula_idle.png", "pustulamov.png",
        "vagranilo melee.png", "Vagranilo.png", "Vagranilo_habilidad.png", "Vagranilomueve.png",
        "Vagranilochirrido.png", "VagraniloMayor.png", "VagraniloMayor_activo.png", "Vagranilomayor_melee.png", "Vagranilomayormueve.png",
        "alabardero_ataque.png", "alabardero_dash.png", "AlabarderoVengadorKadryn.png", "AlabarderoVengadorKadrynActivo.png",
        "arquero_dash.png", "arqueroataque.png", "ArqueroVengadorKadryn.png",
        "predicador_hechizo.png", "Predicador_mueve.png", "PredicadorKadryn.png",
        "soldadoactivo.png", "soldadoataca.png", "soldadoidle.png", "Soldadomueve.png",
        "ArbolLamentos.png",
        "raizmaldita.png",
        "Arbol_Vengativo.png",
        "bruja bosque 2.png", "brujahabilidad 1.png", "brujamov 1.png",
        "driadaactiva.png", "driadaataca.png", "driadahabilidad.png", "driadaidle.png", "driadamueve.png",
        "Espectro del Bosque.png", "Espectro del BosqueEtereo.png", "espectro_hab_etereo.png", "espectro_mov_etereo.png", "espectro_pose_clean_1.png", "espectro_pose_clean_3.png",
        "fuegofatuoidle.png", "fuegofatuomueve.png",
        "loboalfaataca.png", "loboalfahab.png", "loboalfaidle.png", "Loboalfamueve.png",
        "loboesp_ataca.png", "loboesp_idle.png", "loboesp_mueve.png",
        "OsoEspectral_ataque_white-removebg-preview.png", "OsoEspectral_idle_white-removebg-preview.png", "OsoEspectral_movimiento_white-removebg-preview.png",
        "raiz_ataca.png", "raiz_enterrada-removebg-preview.png", "raiz_idlesinfondo.png",
        "treand_Activo.png", "treand_idle.png", "treant_ataca.png", "treant_dash.png",
        "Zarkil Acechador.png",
        "Zarkilalado.png",
        "ZarkilComandante.png",
        "ZarkilGuerrero.png",
        "Zarkil_4brazos.png",
        "Zarkillior.png",
        "grito_atento.png", "grito_habilidad.png", "grito_impacto.png", "grito_mover.png", "grito_reposo.png",
        "suspiro_atento.png", "suspiro_impacto.png", "suspiro_mover.png", "suspiro_reposo.png",
        "Bruja sin cuervo.png", "Bruja.png", "Bruja_kaletav_mov.png", "brujakaletav_hech.png",
        "canibal-kaletav_ataca.png", "canibal_kaletav_mov.png", "Canibalimagen.png",
        "efigie.png", "efigie_activa.png", "Efigie_ataca.png", "Efigie_mov.png",
        "Guerrero_kaletav_mov.png", "guerrerokaletav_ataca.png", "GuerreroTribal.png", "GuerreroTribalactivo.png",
        "Gulek-Gul.png", "Gulek_gul_idnle_alto.png", "Gulek_gul_mueve.png", "GulekGul_Golpe.png", "GulekGul_Pisoton.png", "GulekGul_RocaAgacha.png", "GulekGul_RocaLanza.png",
        "lancero_kaletav_arrojar.png", "lancero_kaletav_mov.png", "lancero_kaletav_preparar.png", "Lancero_kaletav_trampas.png", "lancerosalvaje.png", "lancerosalvajeactivo.png",
        "totem_ritual_atento.png", "totem_ritual_canalizar.png", "totem_ritual_reposo.png",
        "Dracodehielo.png", "Dracohielo_aliento.png", "dracohielo_ataca.png", "dracohielo_mov.png",
        "Faagdan.png", "Faagdanmov.png", "fagdaanataque.png",
        "ataquerompehielo.png", "Rompehielos.png", "rompehielosmov.png",
    };

    static readonly string[] OtrasCarpetas = {
        Clases, NPC, Ilustradas, Alabardero, "Assets/Resources/AcechadorV2/",
        "Assets/Resources/AlabarderoV1/", "Assets/Resources/CanalizadorV2/",
        "Assets/Resources/ExploradorV1/", "Assets/Resources/DuelistaV7/",
        "Assets/Resources/Imagenes/Chars/"
    };

    internal static bool EsPoseAdicional(string ruta)
    {
        if (!ruta.EndsWith(".png", StringComparison.Ordinal)) return false;
        if (ruta.StartsWith(Clases, StringComparison.Ordinal) || ruta.StartsWith(NPC, StringComparison.Ordinal))
            return PosesOriginales.Contains(System.IO.Path.GetFileName(ruta));
        if (ruta.StartsWith(Ilustradas, StringComparison.Ordinal)
            || ruta.StartsWith(Alabardero + "Poses/", StringComparison.Ordinal)) return true;
        if (ruta.StartsWith(Alabardero + "Apariencia2/", StringComparison.Ordinal))
            return !ruta.EndsWith("/retrato.png", StringComparison.OrdinalIgnoreCase);

        switch (ruta)
        {
            case "Assets/Resources/AcechadorV2/1.png":
            case "Assets/Resources/AcechadorV2/2.png":
            case "Assets/Resources/AlabarderoV1/Atlas.png":
            case "Assets/Resources/CanalizadorV2/1.png":
            case "Assets/Resources/CanalizadorV2/2.png":
            case "Assets/Resources/ExploradorV1/1.png":
            case "Assets/Resources/ExploradorV1/2.png":
            case "Assets/Resources/DuelistaV7/1/Impulso.png":
            case "Assets/Resources/DuelistaV7/2/Impulso.png":
            case "Assets/Resources/Imagenes/Chars/Goblin2.png":
                return true;
            default:
                return false;
        }
    }

    // Filtro bilateral en el interior del dibujo. Una línea de tinta, un brillo
    // o un borde transparente no deben teñir los píxeles de al lado.
    static Color32[] Limpiar(Color32[] fuente, int w, int umbral)
    {
        var salida = (Color32[])fuente.Clone();
        int[] vecinos = { -w-1, -w, -w+1, -1, 1, w-1, w, w+1 };
        for (int i = w + 1; i < fuente.Length - w - 1; i++)
        {
            var p = fuente[i];
            if (p.a < 245 || i % w == 0 || i % w == w-1) continue;
            int r = 0, g = 0, b = 0, total = 100;
            foreach (int delta in vecinos)
            {
                var q = fuente[i + delta];
                if (q.a < 245) continue;
                int dr = q.r - p.r, dg = q.g - p.g, db = q.b - p.b;
                int peso = umbral - Math.Max(Math.Abs(dr), Math.Max(Math.Abs(dg), Math.Abs(db)));
                if (peso <= 0) continue;
                r += dr * peso;
                g += dg * peso;
                b += db * peso;
                total += peso;
            }
            salida[i] = new Color32((byte)(p.r + r/total), (byte)(p.g + g/total),
                (byte)(p.b + b/total), p.a);
        }
        return salida;
    }

    // Cada perfil mantiene la misma curva en todas las páginas y poses.
    // Ajustar solo luz y color. El contraste local volvería a acentuar el grano.
    const string BaseNPC = "Assets/Resources/Enemigos48/";
    static (float luz, float frio) Perfil(string id)
    {
        switch (id)
        {
            case "BrujaQuemada": return (.62f,.04f);
            case "ArbolLamentos": return (.42f,.02f);
            case "ArbolMaldito": return (.32f,.02f);
            case "DriadaQuemada": return (.31f,.06f);
            case "EspectroBosque": return (.21f,.03f);
            case "RaizMaldita": return (.34f,.02f);
            case "RaizArdiendo": case "FuegoFatuo": return (.18f,0);
            case "LoboEspectral": return (.44f,.24f);
            case "LoboAlfaEspectral": case "OsoEspectral": return (.25f,.06f);
            case "ZarkilAlado": case "ZarkilAcechador": case "ZarkilGuerrero":
            case "ZarkilVociferador": case "Zarkilever": return (.49f,.10f);
            case "ZarkilComandante": return (.38f,.02f);
            case "BrujaKaleTav": case "LanceroKaleTav": return (.30f,0);
            case "GuerreroKaleTav": case "GulekGul": return (.18f,0);
            case "Ladron": case "RufianEspadachin": case "RufianConMazo":
            case "RufianConBallesta": case "PerroAdiestrado": return (.09f,.03f);
            default: return PerfilZona(id);
        }
    }

    // Ajustes de las familias restantes. El pigmento se evalúa antes de comprimir.
    static (float luz, float frio) PerfilZona(string id)
    {
        switch (id)
        {
            case "GoblinPrueba": return (.06f,.03f);
            case "AlimaniaCorrompida": return (.18f,.03f);
            case "PustulaCorrompida": return (.04f,.03f);
            case "GuerreroCorrompido": return (.03f,.04f);
            case "DevoradorCorrompido": return (.14f,.02f);
            case "CanibalKaleTav": return (.05f,0);
            case "EfigieAnimada": return (.28f,0);
            case "DracoHielo": return (.08f,.04f);
            case "SuspiroEscarcha": return (.04f,.03f);
            default: return (0,0);
        }
    }

    static string Unidad(string ruta)
    {
        if (!ruta.StartsWith(BaseNPC,StringComparison.Ordinal) || !ruta.EndsWith(".png",StringComparison.Ordinal)) return null;
        int fin=ruta.IndexOf('/',BaseNPC.Length);
        if (fin<0 || !ruta.Substring(fin).StartsWith("/A/p",StringComparison.Ordinal) || fin+4>=ruta.Length-4) return null;
        for (int i=fin+4;i<ruta.Length-4;i++) if (ruta[i]<'0'||ruta[i]>'9') return null;
        return ruta.Substring(BaseNPC.Length,fin-BaseNPC.Length);
    }

    static byte Canal(float v) => (byte)Math.Min(255,Math.Max(0,(int)(v+.5f)));
    static bool EsVagranilo(string id) => id == "Vagranilo" || id == "VagraniloMayor";

    static void CastanoVagranilo(Color32[] pixels)
    {
        for (int i = 0; i < pixels.Length; i++)
        {
            var c = pixels[i];
            if (c.a == 0) continue;
            // Preservar la tinta y las membranas rojizas. Reservar el cobre para las luces.
            float luz = Math.Max(0, c.g - 157);
            pixels[i] = new Color32(Canal(c.r * .58f + luz * .52f),
                Canal(c.g * .44f + luz * .32f), Canal(c.b * .40f + luz * .11f), c.a);
        }
    }

    static void MaderaTreant(Color32[] pixels)
    {
        for (int i = 0; i < pixels.Length; i++)
        {
            var c = pixels[i];
            if (c.a == 0 || c.r <= 32) continue;
            // Mantener la tinta y el ojo marfil. Las crestas ocres pasan a nogal.
            float madera = Math.Min(1f, (c.r - 32) / 105f)
                         * Math.Clamp((245 - c.g) / 25f, 0f, 1f);
            pixels[i] = new Color32(Canal(c.r * (1f - .26f * madera)),
                Canal(c.g * (1f - .31f * madera)), Canal(c.b * (1f - .35f * madera)), c.a);
        }
    }

    static void Refinar(Color32[] p, int w, string id, float luz, float frio)
    {
        bool enfermo=id!=null && id.Contains("Corrompid");
        bool verde=id=="GoblinPrueba";
        int alto=p.Length/w;
        for (int y=1;y<alto-1;y++)
        for (int i=y*w+1;i<(y+1)*w-1;i++)
        {
            var c=p[i];
            int v=(54*c.r+183*c.g+19*c.b+128)>>8;
            if (c.a<100 || v<8 || v>242) continue;
            // Conservar los negros de tinta, las brasas y el brillo de los ojos.
            float peso=Math.Min(1f,(v-8)/32f)*Math.Min(1f,(242-v)/90f)*(c.a/255f);
            float tono=peso*(luz*Math.Max(0,65-v*.39f));
            float azul=frio*peso*Math.Min(90,v);
            float r=c.r+tono-azul*.52f,g=c.g+tono+azul*.24f,b=c.b+tono+azul*.52f;
            if (enfermo || verde)
            {
                // Reservar los tonos ácidos para las zonas de corrupción.
                float veneno=enfermo ? Math.Min(1f,Math.Max(0f,(c.g-c.r+3)/30f)) : 0;
                float tinta=peso*(1-veneno);
                float sombra=Math.Min(1f,Math.Max(0f,(151-v)/95f))*tinta;
                float calidez=Math.Max(0,c.r-c.b)*tinta;
                r-=sombra*12+calidez*.08f;
                g-=sombra*11+calidez*(enfermo ? .10f : .045f);
                b+=calidez*.15f-sombra*3;
                if (verde && c.g>c.r*.76f) g+=tinta*7;
            }
            p[i]=new Color32(Canal(r),Canal(g),Canal(b),c.a);
        }
    }

    internal static bool EsAtlasCorrompido(string ruta)
    {
        string id = Unidad(ruta);
        return id == "GuerreroCorrompido" || id == "DevoradorCorrompido"
            || id == "PustulaCorrompida" || id == "AlimaniaCorrompida";
    }

    // Una respuesta fija evita que pequeñas variaciones entre poses cambien
    // de golpe el peso de la tinta. No tomar color del fondo ni alterar el alfa.
    static Color32[] Estabilizar(Color32[] fuente, int w)
    {
        var salida = (Color32[])fuente.Clone();
        int[] vecinos = { -w, -1, 1, w };
        for (int i = w+1; i < fuente.Length-w-1; i++)
        {
            var p = fuente[i];
            if (p.a == 0 || i%w == 0 || i%w == w-1) continue;
            int r = 0, g = 0, b = 0;
            foreach (int d in vecinos)
            {
                var q = fuente[i+d];
                r += (q.r-p.r)*q.a;
                g += (q.g-p.g)*q.a;
                b += (q.b-p.b)*q.a;
            }
            // 80 % del centro y hasta 5 % por vecino.
            salida[i] = new Color32((byte)(p.r+r/5100), (byte)(p.g+g/5100), (byte)(p.b+b/5100), p.a);
        }
        return salida;
    }

    void OnPostprocessTexture(Texture2D textura)
    {
        if (!EsPagina(assetPath) && !EsPoseAdicional(assetPath)) return;
        // Las acciones de cobre ya reciben su limpieza en TintaCaballero.
        if (assetPath.StartsWith(Caballero + "2/a", StringComparison.Ordinal)) return;
        var id = Unidad(assetPath);
        var fuente = textura.GetPixels32();
        var pixels = EsAtlasCorrompido(assetPath) ? Estabilizar(fuente, textura.width) : Limpiar(fuente, textura.width, 56);
        // El stencil de Escondido necesita el fondo completamente transparente.
        if (assetPath.StartsWith("Assets/Resources/ExploradorV1/", StringComparison.Ordinal))
            for (int i = 0; i < pixels.Length; i++)
                if (pixels[i].a <= 32) pixels[i].a = 0;

        var perfil = Perfil(id);
        if (id == "TreantEspectral")
            MaderaTreant(pixels);
        else if (EsVagranilo(id))
            CastanoVagranilo(pixels);
        else if (perfil.luz > 0 || perfil.frio > 0)
            Refinar(pixels, textura.width, id, perfil.luz, perfil.frio);
        textura.SetPixels32(pixels);
        textura.Apply(textura.mipmapCount > 1, false);
    }

    // Actualizar una sola vez las páginas ya importadas. Evitar invalidar
    // todas las texturas del proyecto al cambiar la versión del importador.
    [InitializeOnLoadMethod]
    static void ProgramarRevision()
    {
        if (!AssetDatabase.IsAssetImportWorkerProcess())
            EditorApplication.delayCall += ActualizarPaginas;
    }

    internal static void ActualizarPaginas()
    {
        const string paginas = "Library/BlackBreath.AtlasLimpios.1";
        const string poses = "Library/BlackBreath.PosesLimpias.1";
        const string sinRealce = "Library/BlackBreath.SinRealce.1";
        const string corrompidos = "Library/BlackBreath.Corrompidos.1";
        const string vagranilos = "Library/BlackBreath.Vagranilos.1";
        const string treant = "Library/BlackBreath.MaderaTreant.1";
        if (System.IO.File.Exists(treant) && System.IO.File.Exists(vagranilos) && System.IO.File.Exists(corrompidos) && System.IO.File.Exists(paginas) && System.IO.File.Exists(poses) && System.IO.File.Exists(sinRealce)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
            EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.delayCall += ActualizarPaginas;
            return;
        }
        // Las importaciones nuevas ya reciben el filtro corregido.
        bool atlasPrevios = System.IO.File.Exists(paginas);
        bool posesPrevias = System.IO.File.Exists(poses);
        ActualizarGrupo(paginas, Carpetas, EsPagina);
        ActualizarGrupo(poses, OtrasCarpetas, EsPoseAdicional);
        if (atlasPrevios)
            ActualizarGrupo(treant, new[] { BaseNPC + "TreantEspectral/A" }, EsPagina);
        else if (System.IO.File.Exists(paginas))
            System.IO.File.WriteAllText(treant, "0");
        if (atlasPrevios)
            ActualizarGrupo(vagranilos, new[] { BaseNPC + "Vagranilo/A", BaseNPC + "VagraniloMayor/A" }, EsPagina);
        else if (System.IO.File.Exists(paginas))
            System.IO.File.WriteAllText(vagranilos, "0");
        if (atlasPrevios)
            ActualizarGrupo(corrompidos, new[] { BaseNPC }, EsAtlasCorrompido);
        else if (System.IO.File.Exists(paginas))
            System.IO.File.WriteAllText(corrompidos, "0");
        if (System.IO.File.Exists(sinRealce)) return;

        var pendientes = new List<string>();
        if (atlasPrevios) pendientes.Add(BaseNPC);
        if (posesPrevias)
        {
            pendientes.Add("Assets/Resources/AlabarderoV1/");
            pendientes.Add("Assets/Resources/ExploradorV1/");
        }
        if (pendientes.Count > 0)
            ActualizarGrupo(sinRealce, pendientes.ToArray(), TeniaRealce);
        else if (System.IO.File.Exists(paginas) && System.IO.File.Exists(poses))
            System.IO.File.WriteAllText(sinRealce, "0");
    }

    static bool TeniaRealce(string ruta)
    {
        if (UsaFiltroTrilineal(ruta)) return true;
        var perfil = Perfil(Unidad(ruta));
        return perfil.luz > 0 || perfil.frio > 0;
    }

    internal static bool UsaFiltroTrilineal(string ruta)
    {
        return ruta == "Assets/Resources/AlabarderoV1/Atlas.png"
            || ruta == "Assets/Resources/ExploradorV1/1.png"
            || ruta == "Assets/Resources/ExploradorV1/2.png";
    }

    static void ActualizarGrupo(string marca, string[] carpetas, Func<string, bool> incluir)
    {
        if (System.IO.File.Exists(marca)) return;
        int total = 0;
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var carpeta in carpetas)
            {
                if (!System.IO.Directory.Exists(carpeta)) continue;
                foreach (var archivo in System.IO.Directory.GetFiles(carpeta, "*.png", System.IO.SearchOption.AllDirectories))
                {
                    string ruta = archivo.Replace(System.IO.Path.DirectorySeparatorChar, '/');
                    if (!incluir(ruta)) continue;
                    AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceUpdate);
                    total++;
                }
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }
        if (total > 0)
        {
            System.IO.File.WriteAllText(marca, total.ToString());
            Debug.Log("Black Breath · Páginas de animación actualizadas: " + total);
        }
    }
}
