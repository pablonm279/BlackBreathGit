using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Contextual cards intentionally never control game time or take keyboard focus.
internal sealed class ContextualTips : MonoBehaviour
{
  sealed class Pending
  {
    internal string id;
    internal int scene, mode;
    internal float created;
    internal Transform target;
    internal Func<bool> valid;
  }
  static ContextualTips instance;
  static readonly Color Blue = new Color32(163,190,208,255);
  static readonly Color Paper = new Color32(236,232,222,255);
  readonly List<Pending> queue = new List<Pending>();
  Pending current;
  RectTransform card, root;
  Marker marker;
  CanvasScaler scaler;
  TextMeshProUGUI title, body, dontShow;
  float next, interaction;
  int width, height;
  Vector3 lastCam;
  Quaternion lastRotation;
  float lastZoom;

  internal static bool Request(string id, Transform target = null, Func<bool> valid = null)
  {
    if (id == "combate_pifia" || id == "combate_hostil_sin_objetivos" ||
        id == "campania_personaje_descansando") return false;
    if (!TutorialTooltipProgress.MostrarAyudas || TutorialTooltipProgress.FueVisto(id) ||
        TutorialDirector.HayTutorialActivoOPendiente() || !TutorialAscua.Leer(id, out _)) return false;
    if (!instance)
    {
      var go = new GameObject("Contextual tips", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
      instance = go.AddComponent<ContextualTips>();
      instance.Build();
    }
    if (instance.current?.id == id || instance.queue.Exists(p => p.id == id)) return false;
    var item = new Pending { id=id, target=target, valid=valid, scene=SceneManager.GetActiveScene().handle,
      mode=Mode, created=Time.unscaledTime };
    var before=instance.queue.FindIndex(p=>Priority(p.id)>Priority(id));
    if (before<0) instance.queue.Add(item); else instance.queue.Insert(before,item);
    return true;
  }

  internal static void Clear()
  {
    if (!instance) return;
    instance.queue.Clear();
    instance.Hide();
  }

  static int Mode => CampaignManager.Instance?.scAdministradorEscenas?.escenaActual ?? -1;
  static int Priority(string id)
  {
    return id switch {
      "campania_personaje_zonaExpuesta" => 0,
      "campania_emboscada_normal" or "campania_personaje_corrupto" => 1,
      "campania_personaje_herido" or "campania_personaje_tiendas" or "combate_esforzar" or "combate_escape" => 2,
      _ => 3
    };
  }
  static bool Active(GameObject go) => go && go.activeInHierarchy;
  static string L(string es,string en,string pt,string zh) => BitacoraTextos.T(es,en,pt,zh);

  bool Blocked()
  {
    if (TutorialDirector.HayTutorialActivoOPendiente() || AvisoMuerteUI.Abierto) return true;
    var cm=CampaignManager.Instance;
    if (cm != null && (cm.PausarAvisosMapa || Active(cm.MenuOpciones) || Active(cm.goBotonViajando) ||
        (cm.scTutorialManager != null && cm.scTutorialManager.tutorialActivo) ||
        Active(cm.scAdministradorEscenas?.MenuOpciones))) return true;
    var cam=Camera.main;
    if (cam)
    {
      float zoom=cam.orthographic? cam.orthographicSize : cam.fieldOfView;
      if ((cam.transform.position-lastCam).sqrMagnitude>0.0001f ||
          Quaternion.Angle(lastRotation,cam.transform.rotation)>0.05f ||
          Mathf.Abs(lastZoom-zoom)>0.01f)
        interaction=Time.unscaledTime+0.25f;
      lastCam=cam.transform.position;lastRotation=cam.transform.rotation;lastZoom=zoom;
    }
    if (Time.unscaledTime < interaction) return true;
    if (Mode==1)
    {
      var battle=BattleManager.Instance;
      if (Time.timeScale<=0f || battle==null || battle.bOcupado || battle.PausaCombateActiva ||
          battle.unidadActiva==null || battle.unidadActiva.EsEnemigoParaJugador()) return true;
    }
    return false;
  }

  bool Valid(Pending p) => p.scene==SceneManager.GetActiveScene().handle && p.mode==Mode &&
      (p.valid==null || p.valid());

  void LateUpdate()
  {
    if (!TutorialTooltipProgress.MostrarAyudas) { if (current!=null || queue.Count>0) Clear(); return; }
    bool blocked=Blocked();
    if (current!=null && (blocked || !Valid(current)))
    {
      if (Valid(current) && !TutorialDirector.HayTutorialActivoOPendiente()) queue.Insert(0,current);
      Hide();
    }
    if (blocked) return;
    if (current==null && Time.unscaledTime>=next)
    {
      while (queue.Count>0)
      {
        var p=queue[0];queue.RemoveAt(0);
        if (!Valid(p) || (p.valid==null && Time.unscaledTime-p.created>18f) || TutorialTooltipProgress.FueVisto(p.id)) continue;
        current=p; Render();
        break;
      }
    }
    if (current!=null)
    {
      if (width!=Screen.width || height!=Screen.height) Render();
      Point();
    }
  }

  void Hide()
  {
    current=null;
    card.gameObject.SetActive(false);
    marker.gameObject.SetActive(false);
    next=Time.unscaledTime+1.2f;
  }

  void Confirm(bool disable)
  {
    if (current!=null) TutorialTooltipProgress.MarcarVisto(current.id);
    if (disable) { TutorialTooltipProgress.SetMostrarAyudas(false); queue.Clear(); }
    Hide();
  }

  void Build()
  {
    var cv=GetComponent<Canvas>();
    cv.renderMode=RenderMode.ScreenSpaceOverlay;
    cv.sortingOrder=150;
    scaler=GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
    scaler.referenceResolution=new Vector2(1366,768);scaler.matchWidthOrHeight=.5f;
    root=(RectTransform)transform;
    var g=new GameObject("Visible target guide",typeof(RectTransform),typeof(CanvasRenderer),typeof(Marker));
    var mr=(RectTransform)g.transform;mr.SetParent(root,false);
    mr.anchorMin=Vector2.zero;mr.anchorMax=Vector2.one;mr.offsetMin=mr.offsetMax=Vector2.zero;
    marker=g.GetComponent<Marker>(); marker.raycastTarget=false;marker.color=Blue;g.SetActive(false);
    card=Box(root,"Contextual tip",new Color32(24,29,33,255),true);
    card.anchorMin=card.anchorMax=new Vector2(1f,1f);card.pivot=Vector2.one;
    var outline=card.gameObject.AddComponent<Outline>();outline.effectColor=new Color32(99,123,141,255);
    outline.effectDistance=new Vector2(1f,1f);
    title=Label(card,"Title",25f,Blue);
    body=Label(card,"Body",19f,Paper);
    dontShow=ActionButton("Don't show tips again",false,()=>Confirm(true));
    ActionButton("OK",true,()=>Confirm(false));
    card.gameObject.SetActive(false);
  }

  TextMeshProUGUI ActionButton(string label,bool primary,Action run)
  {
    var rect=Box(card,label,primary?Blue:new Color32(44,54,62,255),true);
    var b=rect.gameObject.AddComponent<Button>(); b.targetGraphic=rect.GetComponent<Image>();
    b.onClick.AddListener(()=>run());
    var t=Label(rect,"Label",15f,primary?new Color32(21,30,38,255):Paper);
    t.text=label; t.alignment=TextAlignmentOptions.Center;t.fontStyle=FontStyles.Bold;
    t.rectTransform.anchorMin=Vector2.zero;t.rectTransform.anchorMax=Vector2.one;
    t.rectTransform.offsetMin=t.rectTransform.offsetMax=t.rectTransform.sizeDelta=Vector2.zero;
    return t;
  }

  static RectTransform Box(Transform parent,string name,Color color,bool hits)
  {
    var g=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
    g.transform.SetParent(parent,false);
    var i=g.GetComponent<Image>();i.color=color;i.raycastTarget=hits;
    var r=i.rectTransform;r.anchorMin=r.anchorMax=new Vector2(0f,1f);r.pivot=new Vector2(0f,1f);return r;
  }

  static TextMeshProUGUI Label(Transform parent,string name,float size,Color color)
  {
    var g=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(TextMeshProUGUI));
    g.transform.SetParent(parent,false);
    var t=g.GetComponent<TextMeshProUGUI>(); t.fontSize=size;t.color=color;t.raycastTarget=false;
    t.textWrappingMode=TextWrappingModes.Normal;
    t.rectTransform.anchorMin=t.rectTransform.anchorMax=new Vector2(0f,1f);
    t.rectTransform.pivot=new Vector2(0f,1f);
    return t;
  }
  static void Rect(RectTransform r,float x,float y,float w,float h)
  {
    r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);
  }

  void Render()
  {
    if (!TutorialAscua.Leer(current.id,out var ficha)) { Hide(); return; }
    width=Screen.width;height=Screen.height;
    float w=Mathf.Clamp(root.rect.width*.32f,330f,480f);
    float fontScale=EscaladoFuentesGlobal.EscalaTextoActual;
    title.fontSize=25f*fontScale;
    body.fontSize=19f*fontScale;
    dontShow.fontSize=15f*fontScale;
    title.text=ficha.titulo;title.fontStyle=FontStyles.Bold;
    body.text=ficha.cuerpo;
    dontShow.text=L("No mostrar más consejos","Don’t show tips again","Não mostrar mais dicas","不再显示提示");
    float tw=w-42f;
    float th=Mathf.Max(36f,title.GetPreferredValues(title.text,tw,500f).y);
    float bh=Mathf.Max(50f,body.GetPreferredValues(body.text,tw,500f).y);
    Rect(title.rectTransform,21,13,tw,th);
    Rect(body.rectTransform,21,th+21,tw,bh+3);
    Rect((RectTransform)dontShow.transform.parent,21,th+bh+35,224,38);
    Rect((RectTransform)card.Find("OK"),w-89,th+bh+35,68,38);
    card.sizeDelta=new Vector2(w,th+bh+90);
    card.anchoredPosition=new Vector2(-Mathf.Max(20f,root.rect.width*.055f),-Mathf.Max(66f,root.rect.height*.13f));
    card.gameObject.SetActive(true);
  }

  void Point()
  {
    var t=current.target;
    var cam=Camera.main;
    if (!t || !t.gameObject.activeInHierarchy || !cam) {marker.gameObject.SetActive(false);return;}
    Vector3 p=cam.WorldToScreenPoint(t.position);
    if (t is RectTransform ui)
    {
      var canvas=ui.GetComponentInParent<Canvas>();
      if (!canvas || !canvas.isActiveAndEnabled) {marker.gameObject.SetActive(false);return;}
      var pixel=RectTransformUtility.WorldToScreenPoint(canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,ui.TransformPoint(ui.rect.center));
      p=new Vector3(pixel.x,pixel.y,1f);
    }
    if (p.z<=0 || p.x<25 || p.y<25 || p.x>Screen.width-25 || p.y>Screen.height-25 ||
        RectTransformUtility.RectangleContainsScreenPoint(card,p))
    { marker.gameObject.SetActive(false);return; }
    var mr=marker.rectTransform;
    if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(mr,p,null,out var center))
    { marker.gameObject.SetActive(false);return; }
    Vector2 edge=mr.InverseTransformPoint(card.TransformPoint(card.rect.center));
    Vector2 aim=edge-center;
    marker.gameObject.SetActive(true);
    marker.Set(center,aim.sqrMagnitude>1f?aim.normalized:Vector2.right);
  }

  sealed class Marker : Graphic
  {
    Vector2 c, toward;
    internal void Set(Vector2 pos,Vector2 aim)
    {
      if ((c-pos).sqrMagnitude<.05f && (toward-aim).sqrMagnitude<.001f) return;
      c=pos;toward=aim;SetVerticesDirty();
    }
    protected override void OnPopulateMesh(VertexHelper v)
    {
      v.Clear();
      Vector2 start=c+Vector2.right*26f;
      for(int i=1;i<=40;i++) {
        float a=i*Mathf.PI*2f/40f;
        Vector2 end=c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*26f;
        Line(v,start,end);start=end;
      }
      var tangent=new Vector2(-toward.y,toward.x);
      Vector2 tip=c+toward*30f;
      Line(v,tip+toward*21f,tip);
      Line(v,tip,tip+toward*8f+tangent*4f);
      Line(v,tip,tip+toward*8f-tangent*4f);
    }
    void Line(VertexHelper v,Vector2 a,Vector2 b)
    {
      Vector2 d=(b-a).normalized;Vector2 n=new Vector2(-d.y,d.x);
      int k=v.currentVertCount;
      v.AddVert(a+n,color,Vector2.zero);v.AddVert(b+n,color,Vector2.zero);
      v.AddVert(b-n,color,Vector2.zero);v.AddVert(a-n,color,Vector2.zero);
      v.AddTriangle(k,k+1,k+2);v.AddTriangle(k,k+2,k+3);
    }
  }
}

