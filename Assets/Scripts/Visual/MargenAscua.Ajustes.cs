using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class MargenAscua
{
    readonly Dictionary<string,int> actual=new(),inicio=new();
    readonly Dictionary<(HotkeyAction accion,int indice),KeyCode> teclas=new();
    readonly Dictionary<string,string[]> listas=new();
    static readonly string[][] Ajustes={
        new[]{"dif","viaje","bat","ene","dialogos","tele"},
        new[]{"modo","res","sync","fps","preset","brillo","post","aa","sombras","texturas","particulas","bloom","ao","dof"},
        new[]{"master","music","fx","fondo"},new[]{"vibra","cursor"},
        new[]{"letra","interfaz","contraste","filtro","temblor","flash","vaiven","borde","tips"},
        new[]{"idioma"},Array.Empty<string>()};
    static readonly Dictionary<string,(int min,int max)> Rangos=new(){
        ["master"]=(0,100),["music"]=(0,100),["fx"]=(0,100),["brillo"]=(0,100),
        ["interfaz"]=(AccessibilitySettings.InterfazMin,AccessibilitySettings.InterfazMax),
        ["contraste"]=(50,150),["letra"]=(80,115),["cursor"]=(50,200)};
    int perfil=-1;
    internal int Valor(string id)=>actual[id];
    internal bool Cambio(string id)=>actual[id]!=inicio[id];
    bool Si(string id)=>Valor(id)!=0;
    static int N(bool v)=>v?1:0;
    static int Porcentaje(float valor)=>Mathf.RoundToInt(valor*100);
    bool Pendientes()
    {
        foreach(var p in actual)if(Cambio(p.Key))return true;
        foreach(var p in teclas)if(Hotkeys.GetKey(p.Key.accion,p.Key.indice)!=p.Value)return true;
        return perfil>=0 && (GraphicsQuality.HasOverrides || GraphicsQuality.Level!=perfil);
    }
    void Leer()
    {
        TerminarPruebas();
        perfil=-1;
        actual["dif"]=Mathf.Clamp(PlayerPrefs.GetInt("dificultad_index",2),0,4);
        actual["viaje"]=GameSpeedSettings.CaravanLevel;
        actual["bat"]=GameSpeedSettings.CombatSpeedIndex;
        actual["ene"]=N(GameSpeedSettings.CombatOnlyEnemies);
        actual["interfaz"]=AccessibilitySettings.EscalaInterfaz;
        actual["letra"]=Porcentaje(AccessibilitySettings.TextScale);
        actual["dialogos"]=N(BanterBattleUI.BantersHabilitados);
        actual["tele"]=N(RuntimeAnalytics.IsTelemetryEnabled);
        actual["modo"]=ui.ModoPantallaIndice;
        actual["res"]=ui.resolucionDropdown?ui.resolucionDropdown.value:0;
        actual["sync"]=N(ui.SincronizacionMargen);actual["fps"]=ui.IndiceFPSMargen;
        actual["brillo"]=Porcentaje(ui.BrilloMargen);
        actual["preset"]=GraphicsQuality.HasOverrides?5:GraphicsQuality.Level;
        var g=GraphicsQuality.Current;
        actual["post"]=N(g.postProcessing);actual["aa"]=(int)g.aa;
        actual["sombras"]=(int)GraphicsQuality.GetShadows();actual["texturas"]=(int)GraphicsQuality.GetTextures();
        actual["particulas"]=(int)GraphicsQuality.GetParticles();actual["bloom"]=N(g.bloom);
        actual["ao"]=N(g.aoCampaign||g.aoBattle);actual["dof"]=N(g.dof);
        actual["master"]=Porcentaje(AjustesAudio.ObtenerVolumenMaestro());
        actual["fx"]=Porcentaje(AjustesAudio.ObtenerVolumenSfx());
        actual["music"]=Porcentaje(AjustesAudio.ObtenerVolumenMusica());
        actual["fondo"]=PlayerPrefs.GetInt("Background_Sound",OpcionesCargarPlayerPrefsUI.SonidoSegundoPlanoPorDefecto);
        actual["vibra"]=N(EntradaMando.Vibracion);actual["cursor"]=Porcentaje(EntradaMando.VelocidadCursor);
        actual["contraste"]=Porcentaje(AccessibilitySettings.Contrast);
        actual["filtro"]=(int)AccessibilitySettings.ColorBlind;
        actual["temblor"]=N(AccessibilitySettings.ReduceShake);actual["flash"]=N(AccessibilitySettings.ReduceFlashes);
        actual["vaiven"]=N(AccessibilitySettings.ReduceCameraSway);actual["borde"]=N(AccessibilitySettings.EdgeScrolling);
        actual["tips"]=N(TutorialTooltipProgress.MostrarAyudas);
        actual["idioma"]=idioma-1;
        foreach(var a in Hotkeys.Actions)for(int j=0;j<2;j++)teclas[(a,j)]=Hotkeys.GetKey(a,j);
        foreach(var p in actual)inicio[p.Key]=p.Value;
    }
    void Listas()
    {
        listas["dif"]=new[]{T("Muy fácil|Very easy|Muito fácil|非常简单"),T("Fácil|Easy|Fácil|简单"),T("Normal|Normal|Normal|普通"),T("Difícil|Hard|Difícil|困难"),T("Muy difícil|Very hard|Muito difícil|非常困难")};
        listas["viaje"]=listas["bat"]=new[]{T("Normal|Normal|Normal|正常"),T("Rápida|Fast|Rápida|快速"),T("Muy rápida|Very fast|Muito rápida|极快")};
        listas["modo"]=new[]{T("Ventana|Windowed|Janela|窗口"),T("Pantalla completa|Fullscreen|Tela cheia|全屏"),T("Sin bordes|Borderless|Sem bordas|无边框")};
        listas["fps"]=new[]{"30 FPS","60 FPS","120 FPS","144 FPS","240 FPS",T("Sin límite|Unlimited|Sem limite|无限制")};
        if(ui.resolucionDropdown)listas["res"]=ui.resolucionDropdown.options.ConvertAll(o=>o.text).ToArray();
        var niveles=new string[6];
        for(int i=0;i<5;i++)niveles[i]=GraphicsQuality.LevelName(i,idioma);
        niveles[5]=T("Personalizada|Custom|Personalizada|自定义");
        listas["preset"]=niveles;
        listas["aa"]=new[]{T("Desactivado|Off|Desativado|关闭"),"FXAA","SMAA"};
        listas["sombras"]=new[]{T("Desactivadas|Off|Desativadas|关闭"),T("Bajas|Low|Baixas|低"),T("Medias|Medium|Médias|中"),T("Altas|High|Altas|高")};
        listas["texturas"]=new[]{listas["sombras"][1],listas["sombras"][2],listas["sombras"][3]};
        listas["particulas"]=new[]{niveles[0],niveles[1],niveles[2]};
        listas["filtro"]=new[]{listas["aa"][0],T("Protanopía|Protanopia|Protanopia|红色盲"),T("Deuteranopía|Deuteranopia|Deuteranopia|绿色盲"),T("Tritanopía|Tritanopia|Tritanopia|蓝色盲")};
    }
    void Elegir(string id,int x)
    {
        actual[id]=x;
        if(id=="filtro")Previsualizar(id);
        if(id=="preset")
        {
            perfil=x;
            var p=GraphicsQuality.PerfilMargen(x);
            actual["aa"]=p.aa;actual["sombras"]=p.sombras;actual["texturas"]=p.texturas;
            actual["particulas"]=p.particulas;actual["bloom"]=N(p.bloom);actual["ao"]=N(p.ao);actual["dof"]=0;
        }
        Sincronizar();
    }
    bool Distinto(string id)
    {
        if(perfil<0)return Cambio(id);
        var p=GraphicsQuality.PerfilMargen(perfil);
        return Valor(id)!=(id switch{
            "aa"=>p.aa,"sombras"=>p.sombras,"texturas"=>p.texturas,"particulas"=>p.particulas,
            "bloom"=>N(p.bloom),"ao"=>N(p.ao),_=>0});
    }
    float siguienteMuestra;
    bool pruebaColor,pruebaMaster,pruebaMusica,pruebaFx,pruebaEscala,pruebaCursor;
    void Previsualizar(string id)
    {
        switch(id)
        {
            case "letra":PrevisualizarTexto();break;
            case "interfaz":
                pruebaEscala=true;
                EscalaInterfazCanvas.Actualizar(Valor(id));
                break;
            case "cursor":
                pruebaCursor=true;
                EntradaMando.PruebaVelocidadCursor=Valor(id)/100f;
                break;
            case "brillo":case "contraste":case "filtro":
                pruebaColor=true;
                VisualPolishRuntime.PrevisualizarColor(
                    Cambio("brillo")?Valor("brillo")/100f:null,
                    Cambio("contraste")?Valor("contraste")/100f:null,
                    Cambio("filtro")?(AccessibilitySettings.ColorBlindMode)Valor("filtro"):null);
                break;
            case "master":case "music":case "fx":
                pruebaMaster|=id=="master";
                pruebaMusica|=id=="music";
                pruebaFx|=id=="fx";
                if(id=="master")AudioListener.volume=Cambio(id)?Valor(id)/100f:AjustesAudio.ObtenerVolumenMaestro();
                if(id=="music")ui.AplicarVolumenMusica(Cambio(id)?Valor(id)/100f:AjustesAudio.ObtenerVolumenMusica());
                if(id=="fx")ui.PrevisualizarSfx(Cambio(id)?Valor(id)/100f:null);
                if(id!="music" && Time.unscaledTime>=siguienteMuestra)
                {
                    Sonar("Pulso");
                    siguienteMuestra=Time.unscaledTime+.25f;
                }
                break;
        }
    }
    // Al aplicar, las preferencias ya contienen los valores nuevos. Al descartar, los originales.
    void TerminarPruebas()
    {
        if(pruebaMaster)AudioListener.volume=AjustesAudio.ObtenerVolumenMaestro();
        if(pruebaMusica)ui.AplicarVolumenMusica(AjustesAudio.ObtenerVolumenMusica());
        if(pruebaFx)ui.PrevisualizarSfx(null);
        if(pruebaColor)VisualPolishRuntime.PrevisualizarColor(null,null,null);
        if(pruebaEscala)EscalaInterfazCanvas.Actualizar();
        if(pruebaCursor)EntradaMando.PruebaVelocidadCursor=null;
        pruebaColor=pruebaMaster=pruebaMusica=pruebaFx=pruebaEscala=pruebaCursor=false;
    }
    void Aplicar()
    {
        if(Cambio("viaje"))GameSpeedSettings.CaravanLevel=Valor("viaje");
        if(Cambio("bat"))GameSpeedSettings.SetCombatSpeedIndex(Valor("bat"));
        if(Cambio("ene"))GameSpeedSettings.CombatOnlyEnemies=Si("ene");
        if(Cambio("dialogos"))BanterBattleUI.EstablecerBantersHabilitados(Si("dialogos"));
        if(Cambio("tele"))RuntimeAnalytics.SetTelemetryEnabled(Si("tele"));
        if(Cambio("tips"))TutorialTooltipProgress.SetMostrarAyudas(Si("tips"));
        if(Cambio("vibra"))EntradaMando.Vibracion=Si("vibra");
        if(Cambio("cursor"))EntradaMando.VelocidadCursor=Valor("cursor")/100f;
        if(Cambio("interfaz"))AccessibilitySettings.EscalaInterfaz=Valor("interfaz");
        if(Cambio("letra"))AccessibilitySettings.TextScale=Valor("letra")/100f;
        if(Cambio("contraste"))AccessibilitySettings.Contrast=Valor("contraste")/100f;
        if(Cambio("filtro"))AccessibilitySettings.ColorBlind=(AccessibilitySettings.ColorBlindMode)Valor("filtro");
        if(Cambio("temblor"))AccessibilitySettings.ReduceShake=Si("temblor");
        if(Cambio("flash"))AccessibilitySettings.ReduceFlashes=Si("flash");
        if(Cambio("vaiven"))AccessibilitySettings.ReduceCameraSway=Si("vaiven");
        if(Cambio("borde"))AccessibilitySettings.EdgeScrolling=Si("borde");
        if(perfil>=0)GraphicsQuality.SetLevel(perfil,true);
        if(Cambio("post"))GraphicsQuality.PostProcessingEnabled=Si("post");
        if(Distinto("aa"))GraphicsQuality.SetAntiAliasing((GraphicsQuality.AntiAliasing)Valor("aa"));
        if(Distinto("sombras"))GraphicsQuality.SetShadows((GraphicsQuality.ShadowOption)Valor("sombras"));
        if(Distinto("texturas"))GraphicsQuality.SetTextures((GraphicsQuality.TextureOption)Valor("texturas"));
        if(Distinto("particulas"))GraphicsQuality.SetParticles((GraphicsQuality.ParticleOption)Valor("particulas"));
        if(Distinto("bloom"))GraphicsQuality.SetBloom(Si("bloom"));
        if(Distinto("ao"))GraphicsQuality.SetAmbientOcclusion(Si("ao"));
        if(Distinto("dof"))GraphicsQuality.SetDepthOfField(Si("dof"));
        foreach(var p in teclas)
            if(Hotkeys.GetKey(p.Key.accion,p.Key.indice)!=p.Value)Hotkeys.TryAssign(p.Key.accion,p.Key.indice,p.Value,out _);
        ui.ConfirmarMargen(this);
        VisualPolishRuntime.ApplyPostProcessingPrefsNow();
        idioma=Valor("idioma")+1;
        Leer();renovar=true;
    }
    void Restaurar()
    {
        Dialogo(T("Restablecer sección|Reset section|Redefinir seção|重置本页"),
            T("¿Volver a los valores iniciales de esta sección?|Restore defaults for this section?|Restaurar os padrões desta seção?|恢复本页的默认值？"),
            (Cancelar,null),(T("Restablecer|Reset|Redefinir|重置"),()=>{
                foreach(string id in Ajustes[seccion])
                {
                    actual[id]=id switch{
                        "dif"=>2,"letra"=>Porcentaje(EscaladoFuentesGlobal.EscalaPorDefectoPlataforma),
                        "interfaz"=>AccessibilitySettings.InterfazPorDefecto,
                        "cursor" or "contraste"=>100,"brillo"=>65,
                        "master"=>Porcentaje(AjustesAudio.VolumenMaestroPorDefecto),
                        "music"=>Porcentaje(AjustesAudio.VolumenMusicaPorDefecto),
                        "fx"=>Porcentaje(AjustesAudio.VolumenSfxPorDefecto),
                        "fondo"=>OpcionesCargarPlayerPrefsUI.SonidoSegundoPlanoPorDefecto,
                        "dialogos" or "vibra" or "sync" or "fps" or "post" or "borde" or "tips"=>1,
                        "res" or "modo" or "tele" or "idioma"=>inicio[id],_=>0};
                }
                if(seccion==1)Elegir("preset",PlataformaRuntime.EsSteamDeck?1:2);
                if(seccion==3)foreach(var a in Hotkeys.Actions)for(int j=0;j<2;j++)teclas[(a,j)]=Hotkeys.GetDefaultKey(a,j);
                foreach(string id in Ajustes[seccion])Previsualizar(id);
                DibujarSeccion();
            }));
    }
}
