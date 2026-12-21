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
  TipFrame frame;
  float shownAt;
  RectTransform marker, highlight, pointer;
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
    if (TutorialDirector.HayTutorialActivoOPendiente() || AvisoMuerteUI.Abierto ||
        OpcionesCargarPlayerPrefsUI.HayAbierta) return true;
    var cm=CampaignManager.Instance;
    if (cm != null && (cm.PausarAvisosMapa || Active(cm.MenuOpciones) || Active(cm.goBotonViajando) ||
        (Mode!=1 && (cm.DebeBloquearPaneoCamaraCampania() || cm.VistaExploradoresActiva ||
          cm.LoreCampaniaActivo || (cm.TryGetComponent<CampamentoDescanso>(out var descanso) && descanso.Reproduciendo))) ||
        Active(cm.scAdministradorEscenas?.HandbookCampania) || cm.scAdministradorEscenas?.OcultarTutorialDuranteEntradaBatalla==true ||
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
          battle.EntradaBatallaBloqueadaPorUI || battle.EsperaPorLecturaLogActiva ||
          battle.unidadActiva==null || battle.unidadActiva.EsEnemigoParaJugador()) return true;
    }
    return false;
  }

  bool Valid(Pending p) => p.scene==SceneManager.GetActiveScene().handle && p.mode==Mode &&
      (p.valid==null || p.valid());

  void LateUpdate()
  {
    if (current==null && queue.Count==0) return;
    if (!TutorialTooltipProgress.MostrarAyudas) { Clear(); return; }
    bool blocked=Blocked();
    if (current!=null && (blocked || !Valid(current)))
    {
      if (blocked && !TutorialDirector.HayTutorialActivoOPendiente()) queue.Insert(0,current);
      Hide();
    }
    if (blocked) return;
    if (current==null && Time.unscaledTime>=next)
    {
      for (int i=0;i<queue.Count;)
      {
        var p=queue[i];
        // El mapa se desactiva durante el combate. Revalidar sus avisos al volver.
        if (Mode==1 && p.mode==0 && p.valid!=null && p.scene==SceneManager.GetActiveScene().handle)
        {
          i++;
          continue;
        }
        queue.RemoveAt(i);
        if (!Valid(p) || (p.valid==null && Time.unscaledTime-p.created>18f) || TutorialTooltipProgress.FueVisto(p.id)) continue;
        current=p; shownAt=Time.unscaledTime; Render();
        break;
      }
    }
    if (current!=null)
    {
      if (width!=Screen.width || height!=Screen.height) Render();
      frame.Pulse(Time.unscaledTime-shownAt);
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

  // The generated bitmap contains three nine-slice regions, with no baked labels.
  static bool artLoaded;
  static Sprite paperArt, secondaryButtonArt, primaryButtonArt;

  static void LoadCardArt()
  {
    if (artLoaded) return;
    artLoaded=true;
    var atlas=Resources.Load<Texture2D>("Ascua/ConsejosArte");
    if (!atlas || atlas.width!=1536 || atlas.height!=1024) return;
    paperArt=Sprite.Create(atlas,new Rect(37,301,1462,673),new Vector2(.5f,.5f),
      100f,0,SpriteMeshType.FullRect,new Vector4(86f,80f,86f,80f),false);
    secondaryButtonArt=Sprite.Create(atlas,new Rect(37,59,721,191),new Vector2(.5f,.5f),
      100f,0,SpriteMeshType.FullRect,new Vector4(34f,29f,34f,29f),false);
    primaryButtonArt=Sprite.Create(atlas,new Rect(777,59,723,191),new Vector2(.5f,.5f),
      100f,0,SpriteMeshType.FullRect,new Vector4(34f,29f,34f,29f),false);
  }

  static void PaintCardPart(Image part,Sprite art,float scale)
  {
    part.sprite=art;
    part.type=Image.Type.Sliced;
    part.pixelsPerUnitMultiplier=scale;
    part.color=Color.white;
  }

  void Build()
  {
    var cv=GetComponent<Canvas>();
    cv.renderMode=RenderMode.ScreenSpaceOverlay;
    cv.sortingOrder=150;
    scaler=GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
    scaler.referenceResolution=new Vector2(1366,768);scaler.matchWidthOrHeight=.5f;
    root=(RectTransform)transform;
    marker=(RectTransform)new GameObject("Visible target guide",typeof(RectTransform)).transform;
    marker.SetParent(root,false);
    highlight=GuidePart("Borde");
    pointer=GuidePart("Guia");
    marker.gameObject.SetActive(false);
    card=Box(root,"Contextual tip",new Color32(24,29,33,255),true);
    card.anchorMin=card.anchorMax=new Vector2(1f,1f);card.pivot=Vector2.one;
    card.localScale=Vector3.one*.75f;
    LoadCardArt();
    if (paperArt) PaintCardPart(card.GetComponent<Image>(),paperArt,5.3f);
    frame=new GameObject("Blue rim",typeof(RectTransform),typeof(CanvasRenderer),typeof(TipFrame)).GetComponent<TipFrame>();
    frame.raycastTarget=false;
    var rim=frame.rectTransform;
    rim.SetParent(card,false);
    rim.anchorMin=Vector2.zero;rim.anchorMax=Vector2.one;
    rim.offsetMin=rim.offsetMax=Vector2.zero;
    title=Label(card,"Title",25f,new Color32(148,209,249,255));
    body=Label(card,"Body",19f,Paper);
    dontShow=ActionButton("Don't show tips again",false,()=>Confirm(true));
    var ok=ActionButton("OK",true,()=>Confirm(false));
    AtajoBotonMando.Volver(ok.transform.parent).ZonaDelCursor=card;
    card.gameObject.SetActive(false);
  }

  TextMeshProUGUI ActionButton(string label,bool primary,Action run)
  {
    var rect=Box(card,label,primary?Blue:new Color32(44,54,62,255),true);
    var b=rect.gameObject.AddComponent<Button>(); b.targetGraphic=rect.GetComponent<Image>();
    var art=primary?primaryButtonArt:secondaryButtonArt;
    if (art)
    {
      PaintCardPart((Image)b.targetGraphic,art,3.9f);
      var colors=b.colors;
      colors.normalColor=new Color32(222,216,206,255);
      colors.highlightedColor=Color.white;
      colors.selectedColor=Color.white;
      colors.pressedColor=new Color32(184,177,165,255);
      b.colors=colors;
    }
    RespuestaSonoraUI.Vincular(b,primary?"Cierre":"Pulso");
    b.onClick.AddListener(()=>run());
    var t=Label(rect,"Label",15f,!art&&primary?new Color32(21,30,38,255):Paper);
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
    EscaladoFuentesGlobal.RegistrarTamanoBase(t);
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
    title.text=ficha.titulo;title.fontStyle=FontStyles.Bold;
    body.text=ficha.cuerpo;
    dontShow.text=L("No mostrar más consejos","Don’t show tips again","Não mostrar mais dicas","不再显示提示");
    float buttonWidth=Mathf.Max(224f,Mathf.Ceil(dontShow.GetPreferredValues(dontShow.text).x)+24f);
    w=Mathf.Max(w,21f+buttonWidth+12f+68f+21f);
    float tw=w-42f;
    float th=Mathf.Max(36f,title.GetPreferredValues(title.text,tw,500f).y);
    float bh=Mathf.Max(50f,body.GetPreferredValues(body.text,tw,500f).y);
    Rect(title.rectTransform,21,13,tw,th);
    Rect(body.rectTransform,21,th+21,tw,bh+3);
    Rect((RectTransform)dontShow.transform.parent,21,th+bh+35,buttonWidth,38);
    Rect((RectTransform)card.Find("OK"),w-89,th+bh+35,68,38);
    card.sizeDelta=new Vector2(w,th+bh+90);
    card.anchoredPosition=new Vector2(-Mathf.Max(20f,root.rect.width*.055f),-Mathf.Max(66f,root.rect.height*.13f));
    card.gameObject.SetActive(true);
  }

  RectTransform GuidePart(string shape)
  {
    var part=(RectTransform)new GameObject(shape,typeof(RectTransform)).transform;
    part.SetParent(marker,false);
    SenalAscua.Vestir(part,shape,azul:true);
    return part;
  }

  static Rect ScreenArea(RectTransform ui)
  {
    var canvas=ui.GetComponentInParent<Canvas>()?.rootCanvas;
    if (!canvas || !canvas.isActiveAndEnabled) return default;
    var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
    return TutorialPresenter.ProyectarZonaBrillo(ui,ui.rect,camera);
  }

  void Point()
  {
    var target=current.target;
    if (!target || !target.gameObject.activeInHierarchy) { marker.gameObject.SetActive(false); return; }

    float k=SenalAscua.Escala;
    bool world=target is not RectTransform;
    Rect area;
    if (target is RectTransform ui)
    {
      area=ScreenArea(ui);
      // Leave room for the four engraved corners even at the edges of the HUD.
      float pad=14f*k;
      area=UnityEngine.Rect.MinMaxRect(Mathf.Max(pad,area.xMin),Mathf.Max(pad,area.yMin),
        Mathf.Min(Screen.width-pad,area.xMax),Mathf.Min(Screen.height-pad,area.yMax));
    }
    else
    {
      var cam=Camera.main;
      if (!cam) { marker.gameObject.SetActive(false); return; }
      var visual=target.GetComponentInParent<NodoVisualRework>();
      Vector3 centro;
      if (current.id==Nodo.TooltipAtajoSubterraneoId)
      {
        if (!visual || visual.CentroEntradaGuia is not Vector3 entrada)
        { marker.gameObject.SetActive(false); return; }
        centro=entrada;
      }
      else centro=visual ? visual.CentroCirculoGuia : target.position;
      var p=cam.WorldToScreenPoint(centro);
      if (p.z<=0 || p.x<0 || p.y<0 || p.x>Screen.width || p.y>Screen.height)
      { marker.gameObject.SetActive(false); return; }
      var size=Vector2.one*(106f*k*SenalAscua.EscalaMarcaNodo);
      area=new Rect((Vector2)p-size*.5f,size);
    }

    var panel=TutorialPresenter.ProyectarZonaBrillo(card,card.rect,null);
    var clearance=Vector2.one*(world ? 5f : 15f)*k;
    var bounds=new Rect(area.min-clearance,area.size+2f*clearance);
    if (area.width<=0 || area.height<=0 || bounds.Overlaps(panel))
    { marker.gameObject.SetActive(false); return; }

    marker.gameObject.SetActive(true);
    bool Fits(Rect r) => r.xMin>=0 && r.yMin>=0 && r.xMax<=Screen.width && r.yMax<=Screen.height;
    bool showFrame=!world || Fits(bounds);
    highlight.gameObject.SetActive(showFrame);
    if (showFrame) SenalAscua.Marco(highlight,area,world);

    // El botón queda encuadrado. La flecha señala el esfuerzo sin cruzar los PA.
    if (current.id=="combate_esforzar")
    {
      var effort=BattleManager.Instance?.UIGOEsforzar;
      if (!Active(effort) || effort.transform is not RectTransform label)
      { pointer.gameObject.SetActive(false); return; }
      area=ScreenArea(label);
      if (area.width<=0 || area.height<=0 || area.Overlaps(panel))
      { pointer.gameObject.SetActive(false); return; }
    }

    // As in Recursos1, point vertically at the near side of the control.
    Vector2 dir=area.center.y<Screen.height*.5f ? Vector2.up : Vector2.down;
    if (world) dir=new Vector2(area.center.x<Screen.width*.64f ? 1f : -1f,.4f).normalized;
    float scale=k*(world ? SenalAscua.EscalaMarcaNodo : 1f);
    for (int i=0;i<4;i++,dir=Vector2.Perpendicular(dir))
    {
      float distance=world ? 62f*scale : Mathf.Abs(Vector2.Dot(area.size,dir))*.5f+13f*k;
      Vector2 tip=area.center+dir*distance;
      Vector2 end=tip+dir*(90f*scale);
      Vector2 half=Vector2.Perpendicular(dir)*(18f*scale);
      half=new Vector2(Mathf.Abs(half.x),Mathf.Abs(half.y));
      var footprint=UnityEngine.Rect.MinMaxRect(Mathf.Min(tip.x,end.x)-half.x,Mathf.Min(tip.y,end.y)-half.y,
        Mathf.Max(tip.x,end.x)+half.x,Mathf.Max(tip.y,end.y)+half.y);
      if (!Fits(footprint) || footprint.Overlaps(panel)) continue;
      pointer.gameObject.SetActive(true);
      SenalAscua.Flecha(pointer,tip,Mathf.Atan2(-dir.y,-dir.x)*Mathf.Rad2Deg,world);
      return;
    }
    pointer.gameObject.SetActive(false);
  }

  // Only the rim changes opacity. The paper, lettering and controls stay still.
  sealed class TipFrame : Graphic
  {
    internal void Pulse(float elapsed)
    {
      bool steady=AccessibilitySettings.ReduceFlashes || AccessibilitySettings.ReduceCameraSway;
      canvasRenderer.SetAlpha(steady ? .8f : .8f+.16f*Mathf.Cos(elapsed*(2f*Mathf.PI/3f)));
    }

    protected override void OnPopulateMesh(VertexHelper v)
    {
      v.Clear();
      var r=rectTransform.rect;
      void Ring(float inset,Color32 tint)
      {
        int start=v.currentVertCount;
        float x=r.xMin+inset, y=r.yMin+inset, right=r.xMax-inset, top=r.yMax-inset;
        v.AddVert(new Vector2(x,y),tint,Vector2.zero);
        v.AddVert(new Vector2(x,top),tint,Vector2.zero);
        v.AddVert(new Vector2(right,top),tint,Vector2.zero);
        v.AddVert(new Vector2(right,y),tint,Vector2.zero);
        if (start==0) return;
        for (int i=0;i<4;i++)
        {
          int a=start+i, b=start+(i+1)%4;
          v.AddTriangle(a-4,b-4,b);
          v.AddTriangle(a-4,b,a);
        }
      }
      Ring(-5f,new Color32(44,136,222,0));
      Ring(0f,new Color32(59,155,231,105));
      Ring(.4f,new Color32(113,197,255,235));
      Ring(1.8f,new Color32(88,173,239,220));
      Ring(2f,new Color32(42,130,211,84));
      Ring(13f,new Color32(42,130,211,0));
    }
  }
}

