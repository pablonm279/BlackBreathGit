using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using System.Reflection;
using System.Linq;

internal static class AuditorInterfaz
{
    // Los listeners dinámicos no aparecen en GetPersistentEventCount.
    // PENDIENTE si Unity cambia la representación interna de UnityEvent.
    static int Vinculos(UnityEventBase evento,RespuestaSonoraUI respuesta)
    {
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
        int n=0;
        var preparar=typeof(UnityEventBase).GetMethod("PrepareInvoke",flags);
        if(preparar==null)return -1;
        foreach(var llamada in (System.Collections.IEnumerable)preparar.Invoke(evento,null))
        {
            FieldInfo campo=null;
            for(var tipo=llamada.GetType();tipo!=null && campo==null;tipo=tipo.BaseType)
                campo=tipo.GetFields(flags).FirstOrDefault(f=>typeof(Delegate).IsAssignableFrom(f.FieldType));
            if(campo==null)return -1;
            if(campo.GetValue(llamada) is Delegate delegado)
                n+=delegado.GetInvocationList().Count(d=>ReferenceEquals(d.Target,respuesta));
        }
        return n;
    }
    static int OtrasVoces(UnityEventBase e)
    {
        int n=0;
        for(int i=0;i<e.GetPersistentEventCount();i++)
            if(e.GetPersistentListenerState(i)!=UnityEventCallState.Off && e.GetPersistentTarget(i) is AudioSource &&
               e.GetPersistentMethodName(i).StartsWith("Play")) n++;
        return n;
    }

    static string ComprobarAudio(Selectable s)
    {
        if(!s.TryGetComponent<RespuestaSonoraUI>(out var r) || !r.isActiveAndEnabled)return ",,,0,0";
        string hover=SonidoInterfaz.Probar(()=>r.OnPointerEnter(null));
        string foco=SonidoInterfaz.Probar(()=>r.OnSelect(null));
        string accion=SonidoInterfaz.Probar(r.Activar);
        UnityEventBase evento=s is Button b?b.onClick:s is Toggle t?t.onValueChanged:null;
        int enlaces=evento!=null?Vinculos(evento,r):1;
        int otros=evento!=null?OtrasVoces(evento):0;
        if(s.TryGetComponent<EventTrigger>(out var e))
            foreach(var entrada in e.triggers)
                if(entrada.eventID==EventTriggerType.PointerEnter || entrada.eventID==EventTriggerType.PointerClick ||
                   entrada.eventID==EventTriggerType.Select || entrada.eventID==EventTriggerType.Submit)
                    otros+=OtrasVoces(entrada.callback);
        return $"{hover},{foco},{accion},{enlaces},{otros}";
    }
    [MenuItem("Tools/Auditor de interfaz/Registrar pantalla en Play")]
    static void Registrar()
    {
        if (!Application.isPlaying || EditorApplication.isPaused || SonidoInterfaz.EnCombate)
        {
            Debug.LogWarning("Registrar en Play, con la pantalla abierta y sin pausar el editor.");
            return;
        }
        Canvas.ForceUpdateCanvases();
        string id = SceneManager.GetActiveScene().name + "_" + Screen.width + "x" + Screen.height
            + "_ui" + AccessibilitySettings.EscalaInterfaz + "_texto" + Mathf.RoundToInt(AccessibilitySettings.TextScale*100)
            + "_idioma" + (TRADU.i ? TRADU.i.nIdioma : 0) + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
        string dir = Path.GetFullPath("AuditoriaInterfaz/Capturas");
        Directory.CreateDirectory(dir);
        string ruta = Path.Combine(dir, id);
        Capturar(ruta);
    }

    internal static void Capturar(string ruta)
    {
        Canvas.ForceUpdateCanvases();
        var contexto=new Contexto();
        var sonidos=new StringBuilder("ruta,tipo,hover,foco,accion,vinculos,otrosAudios\n");
        foreach(string id in new[]{"Roce","Pulso","Cierre"})
        {
            var clip=SonidoInterfaz.Clip(id);
            sonidos.AppendLine($"{id},Clip,{(clip?clip.loadState.ToString():"Ausente")},,{(clip?clip.name:"")},,");
        }
        if(Path.GetFileName(ruta).StartsWith("opciones-escala-"))
            contexto.interfaz=int.Parse(Path.GetFileName(ruta).Split('-')[2]);
        File.WriteAllText(ruta+".json", JsonUtility.ToJson(contexto,true));
        var csv = new StringBuilder("ruta,tipo,x,y,ancho,alto,alturaTintaPx,revision,lineas,caracteres\n");
        var botones = new List<(Selectable control, Rect caja)>();
        var esquinas = new Vector3[4];
        int casos = 0;
        string Citar(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";
        string Nombre(Transform t)
        {
            string nombre = t.name;
            while (t.parent) { t=t.parent; nombre=t.name+"/"+nombre; }
            return nombre;
        }
        foreach (var rt in UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None))
        {
            var texto = rt.GetComponent<TextMeshProUGUI>();
            var control = rt.GetComponent<Selectable>();
            var particulas = rt.GetComponent<ParticleSystem>();
            // Medir la tarjeta visible, no el velo que intercepta los clics del fondo.
            bool dialogo=rt.name=="DialogoVilla" || rt.parent && rt.parent.name.StartsWith("Confirmar",StringComparison.Ordinal) &&
                (rt.name=="Panel" || (rt.name=="Tinta" && rt.Find("Acción 0")) ||
                 (rt.name=="Fondo" && rt.Find("Mensaje/Acción 0")));
            bool externo=!control && rt.GetComponent<IPointerClickHandler>()!=null && !rt.GetComponentInParent<Selectable>();
            if (!texto && !control && !particulas && !dialogo && !externo) continue;
            var canvas = rt.GetComponentInParent<Canvas>();
            if (!canvas || !canvas.isActiveAndEnabled || canvas.rootCanvas.renderMode==RenderMode.WorldSpace) continue;
            bool oculto = false;
            foreach (var grupo in rt.GetComponentsInParent<CanvasGroup>())
            {
                if (grupo.alpha < .01f) { oculto=true; break; }
                if (grupo.ignoreParentGroups) break;
            }
            if (oculto || (texto && (!texto.isActiveAndEnabled || texto.alpha<.01f || texto.canvasRenderer.cull || texto.textInfo.characterCount==0))) continue;
            var raiz = canvas.rootCanvas;
            var cam = raiz.renderMode==RenderMode.ScreenSpaceOverlay ? null : raiz.worldCamera;
            Vector2 Pixel(Vector3 p) => RectTransformUtility.WorldToScreenPoint(cam,p);
            rt.GetWorldCorners(esquinas);
            Vector2 min=Pixel(esquinas[0]), max=min;
            foreach (var p in esquinas) { min=Vector2.Min(min,Pixel(p)); max=Vector2.Max(max,Pixel(p)); }
            Rect caja = Rect.MinMaxRect(min.x,min.y,max.x,max.y);
            if(caja.Overlaps(new Rect(0,0,Screen.width,Screen.height)) && caja.width>0 && caja.height>0)
            {
                if(control && control.isActiveAndEnabled && control.IsInteractable())
                    sonidos.AppendLine($"{Citar(Nombre(rt))},{control.GetType().Name},{ComprobarAudio(control)}");
                else if(externo && rt.GetComponents<IPointerClickHandler>().Any(h=>h is Behaviour b && b.isActiveAndEnabled &&
                    (!(h is EventTrigger et) || et.triggers.Any(e=>e.eventID==EventTriggerType.PointerClick))))
                    sonidos.AppendLine($"{Citar(Nombre(rt))},Personalizado,,,,-1,0");
            }
            if(!texto && !control && !particulas && !dialogo)continue;
            var notas = new List<string>();
            bool fondoSelector=rt.name=="Cerrar" && rt.parent && rt.parent.name=="Selector" &&
                caja.Contains(Vector2.zero) && caja.Contains(new Vector2(Screen.width-1,Screen.height-1));
            if (!fondoSelector && !rt.GetComponentInParent<ScrollRect>() &&
                (!Screen.safeArea.Contains(min+Vector2.one) || !Screen.safeArea.Contains(max-Vector2.one)))
                notas.Add("revisar margen o ancla");
            float tinta=0;
            if (texto)
            {
                if (texto.isTextTruncated || texto.isTextOverflowing) notas.Add("recomponer texto");
                for (int i=0;i<texto.textInfo.characterCount;i++)
                {
                    var c=texto.textInfo.characterInfo[i];
                    if (!c.isVisible || c.elementType!=TMP_TextElementType.Character) continue;
                    tinta=Mathf.Max(tinta,Vector2.Distance(Pixel(rt.TransformPoint(c.topLeft)),Pixel(rt.TransformPoint(c.bottomLeft))));
                }
                if (tinta>0 && tinta<18*Mathf.Min(Screen.width/1920f,Screen.height/1080f)) notas.Add("medir glifos en PNG");
            }
            if (control && control.IsInteractable())
            {
                foreach (var otro in botones)
                {
                    if (otro.control.transform.parent!=rt.parent || !otro.caja.Overlaps(caja)) continue;
                    var cruce=Vector2.Min(otro.caja.max,max)-Vector2.Max(otro.caja.min,min);
                    if (cruce.x>2 && cruce.y>2) notas.Add("verificar clic con "+otro.control.name);
                }
                botones.Add((control,caja));
            }
            if (notas.Count>0) casos++;
            string tipo=dialogo?"Dialogo":texto?"TMP":control?control.GetType().Name:"Partículas";
            int lineas=texto?texto.textInfo.lineCount:0;
            int caracteres=texto?texto.textInfo.characterCount:0;
            csv.AppendLine(FormattableString.Invariant($"{Citar(Nombre(rt))},{tipo},{min.x:F1},{min.y:F1},{caja.width:F1},{caja.height:F1},{tinta:F1},{Citar(string.Join(" / ",notas))},{lineas},{caracteres}"));
        }
        File.WriteAllText(ruta+".csv",csv.ToString(),new UTF8Encoding(true));
        File.WriteAllText(ruta+".sonidos",sonidos.ToString(),new UTF8Encoding(true));
        ScreenCapture.CaptureScreenshot(ruta+".png");
        Debug.Log($"Auditor de interfaz · PENDIENTE · {casos} indicios. Revisar captura y movimiento. {ruta}.csv");
    }

    [Serializable]
    sealed class Contexto
    {
        public string escena=SceneManager.GetActiveScene().name;
        public float baseInterfaz=AccessibilitySettings.BaseInterfaz;
        public int ancho=Screen.width, alto=Screen.height, interfaz=AccessibilitySettings.EscalaInterfaz;
        public int texto=Mathf.RoundToInt(AccessibilitySettings.TextScale*100), idioma=TRADU.i?TRADU.i.nIdioma:0;
        public bool destellosReducidos=AccessibilitySettings.ReduceFlashes;
        public int calidad=QualitySettings.GetQualityLevel();
        public int frame=Time.frameCount;
    }
}
