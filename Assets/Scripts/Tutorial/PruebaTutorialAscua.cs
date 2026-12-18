#if UNITY_EDITOR
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;

public static class PruebaTutorialAscua
{
    // Render aislado. No cambia la escena activa, partidas ni preferencias.
    public static string Ejecutar()
    {
        var log = new System.Text.StringBuilder();
        if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer || EditorApplication.isCompiling || EditorApplication.isUpdating) { return "busy"; }
        var fuentes = TMPro.TMP_Settings.fallbackFontAssets;
        var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
        var rt = new RenderTexture(1920, 1080, 24); var prev = RenderTexture.active;
        var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        try
        {
            ChineseFontFallback.EnsureRegistered();
            var go = UnityEditor.EditorUtility.CreateGameObjectWithHideFlags("TestAscua", HideFlags.HideAndDontSave, typeof(Camera));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            var cam = go.GetComponent<Camera>(); cam.scene = scene; cam.orthographic = true; cam.orthographicSize = 540; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.2f, .24f, .28f); cam.targetTexture = rt;
            var ui = UnityEditor.EditorUtility.CreateGameObjectWithHideFlags("Preview", HideFlags.HideAndDontSave, typeof(RectTransform), typeof(Canvas));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(ui, scene);
            var canvas = ui.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 50;
            var panel = new GameObject("PanelTutorial", typeof(RectTransform)).GetComponent<RectTransform>(); panel.SetParent(ui.transform, false);
            var view = TutorialAscua.Instalar(panel);
            var fondo = new GameObject("Referencia", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            fondo.transform.SetParent(ui.transform, false); fondo.transform.SetAsFirstSibling(); fondo.rectTransform.sizeDelta = new Vector2(1920, 1080);
            var guia = new GameObject("Flecha", typeof(RectTransform)).GetComponent<RectTransform>();
            guia.SetParent(ui.transform, false);
            var foco = new GameObject("Foco", typeof(RectTransform)).GetComponent<RectTransform>(); foco.SetParent(ui.transform, false);
            string carpeta = "AuditoriaInterfaz/Capturas/ascua-contraste/";
            System.IO.Directory.CreateDirectory(carpeta);
            int casos = 0;
            var rutaDatos = Resources.Load<TutorialDefinition>("Tutoriales/TutorialVerticalSlice");
            var activos = rutaDatos.steps.Where(s => s.activo).ToArray();
            int eventos = 0, acciones = 0;
            foreach (var paso in activos)
            {
                if (paso.advanceMode == TutorialAdvanceMode.Event && paso.advanceConditions.Count == 0 && paso.id != "Exploracion2")
                    log.AppendLine("Sin evento " + paso.id);
                foreach (var condicion in paso.advanceConditions)
                {
                    var evento = new TutorialEventPayload(condicion.eventId);
                    foreach (var dato in condicion.requiredValues) evento.Add(dato.key, dato.value);
                    if (!condicion.Matches(evento) || condicion.Matches(new TutorialEventPayload("invalido")))
                        log.AppendLine("Error de condición " + paso.id);
                    eventos++;
                }
            }
            log.AppendLine($"Ruta {activos.Length}, condiciones {eventos}");
            foreach (string idioma in new[] { "es", "en", "pt", "zh" })
                foreach (var row in Resources.Load<TextAsset>("Tutoriales/Ascua/" + idioma).text.Trim().Split((char)10))
                {
                    var f = row.Trim().Split('|'); if (f.Length < 3) continue;
                    var ficha = new TutorialAscua.Ficha(f);
                    System.Action boton = () => acciones++;
                    bool ayuda = f[0].Contains("_");
                    bool inicio = ficha.id == "Intro";
                    var pasoActual = activos.FirstOrDefault(s => s.id == ficha.id);
                    bool manual = pasoActual != null ? pasoActual.showNextButton || ficha.id is "MenuPersonaje2" or "Alforjas2" or "SequitosExit" : ficha.orden == "";
                    var voz = idioma == "en" && ficha.voz.Length > 0 && pasoActual?.narratorAudioIngles != null;
                    var subtitulo = voz ? Resources.Load<TutorialLocalizationTable>("Tutoriales/TutorialVerticalSlice_Textos").texts.First(x => x.key == pasoActual.narratorKey).en.Trim() : null;
                    view.idiomaEnsayo = idioma;
                    string opcion = ayuda ? view.Rotulo("Silenciar ayudas","Mute tips","Silenciar dicas","关闭提示") :
                        inicio ? view.Rotulo("Salir del tutorial","Leave tutorial","Sair do tutorial","退出教程") : null;
                    view.Mostrar(ficha, manual ? boton : null, opcion, ayuda || inicio ? boton : null, subtitulo, voz ? boton : null, voz ? boton : null, false, false, pasoActual?.canGoBack == true ? boton : null);
                    var control = panel.Find("AscuaContinuar");
                    if (control.gameObject.activeSelf != manual) log.AppendLine("Control equivocado " + ficha.id);
                    int antes = acciones;
                    if (manual) control.GetComponent<Button>().onClick.Invoke();
                    if (acciones - antes != (manual ? 1 : 0)) log.AppendLine("Error al continuar " + ficha.id);
                    if (ficha.voz.Length > 0)
                    {
                        var plegar = panel.Find("Relato").GetComponent<Button>();
                        float alto = panel.rect.height;
                        plegar.onClick.Invoke();
                        if (panel.rect.height >= alto) log.AppendLine("No se plegó " + ficha.id);
                        plegar.onClick.Invoke();
                    }
                    panel.localScale = Vector3.one; panel.anchoredPosition = new Vector2(552, 0);
                    Canvas.ForceUpdateCanvases();
                    casos++;
                    if (panel.rect.height > 800) log.AppendLine(f[0] + " " + panel.rect.height);
                    foreach (var tmp in panel.GetComponentsInChildren<TMPro.TextMeshProUGUI>()) { tmp.ForceMeshUpdate(); if (tmp.isTextOverflowing) log.AppendLine("overflow " + f[0] + " " + tmp.name); }
                    if ((idioma == "en" && f[0] == "Intro") || idioma == "es" && new[] { "Intro", "mov1", "Paso2", "combate_esforzar", "Exploracion2" }.Contains(f[0]))
                    {
                        bool pa = f[0] == "Paso2"; bool nodo = f[0] == "mov1" || f[0] == "Exploracion2";
                        var captura = new Texture2D(2, 2);
                        string ruta = (pa || ayuda) ? "BronceHUD/antes.png" : "integral-20261216-063809-801115/mapa.png";
                        if (System.IO.File.Exists("AuditoriaInterfaz/Capturas/" + ruta))
                            captura.LoadImage(System.IO.File.ReadAllBytes("AuditoriaInterfaz/Capturas/" + ruta));
                        fondo.texture = captura;
                        foco.gameObject.SetActive(pa || nodo); guia.gameObject.SetActive(pa || nodo);
                        SenalAscua.Vestir(foco, nodo ? "Rumbo" : "Borde");
                        SenalAscua.Vestir(guia, "Guia");
                        foco.sizeDelta = pa ? new Vector2(217, 52) : new Vector2(180, 180);
                        foco.anchoredPosition = pa ? new Vector2(-15, -415) : new Vector2(-211, 160);
                        guia.sizeDelta = new Vector2(126, 56);
                        guia.anchoredPosition = pa ? new Vector2(166, -415) : new Vector2(-57, 220);
                        guia.localRotation = Quaternion.Euler(0, 0, pa ? 180 : 202);
                        panel.anchoredPosition = pa || ayuda ? new Vector2(599, 255) : new Vector2(552, 0);
                        Canvas.ForceUpdateCanvases();
                        cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply(); System.IO.File.WriteAllBytes(carpeta + idioma + "-" + f[0] + ".png", tex.EncodeToPNG()); Object.DestroyImmediate(captura);
                    }
                }
            log.AppendLine($"Fichas {casos}, botones pulsados {acciones}");
        }
        finally { TMPro.TMP_Settings.fallbackFontAssets = fuentes; RenderTexture.active = prev; UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); }
        return log.ToString();
    }
}
#endif
