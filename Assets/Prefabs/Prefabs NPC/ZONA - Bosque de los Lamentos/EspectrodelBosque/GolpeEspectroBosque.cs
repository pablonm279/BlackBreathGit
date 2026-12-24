using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System;
using System.Linq;
using Unity.VisualScripting;
using System.Threading.Tasks;

public class GolpeEspectroBosque : IAHabilidad
{

    internal const int BonusAtaqueBase = 1;
    internal const float FactorDanioBase = 0.85f;

    [SerializeField] public int pPrioridad;
    [SerializeField] private int bonusAtaque;
    [SerializeField] private int XdDanio;
    [SerializeField] private int daniodX;
    [SerializeField] private int tipoDanio; //1: Perforante - 2: Cortante - 3: Contundente - 4: Fuego - 5: Hielo - 6: Rayo - 7: Ácido - 8: Arcano - 9: Necro
   
  void Awake()
   {
      if (GetComponent<EspectroPlanoMaterialVisual>() == null)
      {
        gameObject.AddComponent<EspectroPlanoMaterialVisual>();
      }

      nombre = "Golpe de Espectro";
      Usuario = this.gameObject;
      scEstaUnidad = Usuario.GetComponent<Unidad>();
      hAncho = 1;
      esMelee = true;
      hAlcance = 1;
      hCooldownMax = 0;
      esHostil = true;
      prioridad = 1;
      costoAP = 3;
      afectaObstaculos = true;
      


      hActualCooldown = hCooldownMax;

      bonusAtaque = BonusAtaqueBase;
      XdDanio = 3;
      daniodX = 6; //3d6+4
      tipoDanio = 9; //Necro


   
    
   }

    void Start()
    {
      prioridad = pPrioridad;
    }


   public async override Task ActivarHabilidad()
   {
    gameObject.GetComponent<Unidad>().CambiarAPActual(-costoAP);
      hActualCooldown = hCooldownMax;

      AplicarPerdidaEtereo();
      object Objetivo = EstablecerObjetivoPrioritario(); //Esto es cuando el objetivo es uno solo,
    await GolpearAlLlegarAsync(Objetivo, "Golpe");
     
   }
    
    public override void EjecutarEfectosHabilidad(object obj)
    {
     if(obj is Unidad)
     {
          Unidad objetivo = (Unidad)obj;
          float defensaObjetivo = objetivo.ObtenerdefensaActual();

          int resultadoTirada = TiradaAtaque(defensaObjetivo, scEstaUnidad.mod_CarFuerza, bonusAtaque, scEstaUnidad.mod_CriticoRangoDado, objetivo) ;
          EnemigoVfx.Golpe(EnemigoVfx.Estilo.Espectral, scEstaUnidad, objetivo, resultadoTirada);
          
       

          if(resultadoTirada == -1)
          {//PIFIA 
        //    print("Pifia");
            objetivo.FalloAtaqueRecibido(scEstaUnidad, esMelee);
         
       scEstaUnidad.EstablecerAPActualA(0);
            
          }
          else if (resultadoTirada == 0)
          {//FALLO
           // print("Fallo");

            objetivo.FalloAtaqueRecibido(scEstaUnidad, esMelee);

          }
          else if (resultadoTirada == 1)
          {//ROCE
         //   print("Roce");
            float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX)+4;
             danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);

            danio -= danio/2; //Reduce 50% por roce
            objetivo.RecibirDanio(danio * FactorDanioBase, tipoDanio, false,  scEstaUnidad);
           
          }
          else if (resultadoTirada == 2)
          {//GOLPE
         //   print("Golpe");

            float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX);
            danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);

            objetivo.RecibirDanio((danio + 4) * FactorDanioBase, tipoDanio, false,  scEstaUnidad);

          }
          else if (resultadoTirada == 3)
          {//CRITICO
          //  print("Crítico");
            float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX);
            danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);

          
            
            objetivo.RecibirDanio((danio + 8) * FactorDanioBase, tipoDanio, true, scEstaUnidad);
          
          }
          
            objetivo.AplicarDebuffPorAtaquesreiterados(1);
     }
     else if(obj is Obstaculo)
     {
          Obstaculo objetivo = (Obstaculo)obj;
          
          float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX);
           danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);
          objetivo.RecibirDanio(danio * FactorDanioBase, tipoDanio, false, scEstaUnidad);
     }

    }


void AplicarPerdidaEtereo()
{
 
      Unidad unidadEspectro = gameObject.GetComponent<Unidad>();
      if (unidadEspectro == null)
      {
        return;
      }
        /////////////////////////////////////////////
        //BUFF ---- Así se aplica un buff/debuff
        unidadEspectro.RemoverBuffNombre("En plano material");
        Buff buff = unidadEspectro.gameObject.AddComponent<Buff>();
        buff.buffNombre = "En plano material";
        buff.buffDescr = "El Espectro acaba de atacar, haciéndolo vulnerable en el plano material.";
        buff.boolfDebufftBuff = false;
        buff.suprimeTextoFlotante = true;
        buff.DuracionBuffRondas = 2;
        buff.cantArmadura -= 100;
        buff.AplicarBuff(unidadEspectro, scEstaUnidad);

}
public GameObject VFXEstadoPrefab;

public override object EstablecerObjetivoPrioritario() 
{
    // Obtener la unidad dueña
    Unidad unidadDueña = gameObject.GetComponent<Unidad>();
    if (unidadDueña == null) return null;

    // Filtrar las unidades
    var unidades = objPosibles.OfType<Unidad>().ToList();
    // Filtrar los obstáculos
    var obstaculos = objPosibles.OfType<Obstaculo>().ToList();

    // Ordenar las unidades primero por posX y luego por la diferencia en posY
    var unidadesOrdenadas = unidades
        .OrderByDescending(unidad => unidad.CasillaPosicion.posX)
        .ThenBy(unidad => Mathf.Abs(unidad.CasillaPosicion.posY - unidadDueña.CasillaPosicion.posY))
        .ToList();

    // Si hay unidades disponibles, devolver la primera
    if (unidadesOrdenadas.Any())
    {
        return unidadesOrdenadas.FirstOrDefault();
    }

    // Si no hay unidades, devolver el obstáculo
    var obstaculo = obstaculos.FirstOrDefault();
    return obstaculo;
}



}

[DisallowMultipleComponent]
public class EspectroPlanoMaterialVisual : MonoBehaviour
{
    [SerializeField] private string nombreBuffPlanoMaterial = "En plano material";
    [SerializeField][Range(0f, 1f)] private float alphaEtereo = 0.22f;
    [SerializeField][Range(0f, 1f)] private float alphaPlanoMaterial = 1f;
    [SerializeField] private Color colorFlashEntradaPlanoMaterial = new Color(0.72f, 1f, 0.93f, 1f);
    [SerializeField] private float duracionFlash = 0.08f;
    [SerializeField] private float duracionTransicion = 0.18f;
    [SerializeField][Range(0.2f, 1f)] private float escalaVfxTransicionPlano = 0.55f;
    [SerializeField][Min(0.1f)] private float duracionVfxTransicionPlano = 0.9f;

    private Unidad unidad;
    private Image imagenUnidad;
    private UnidadPoseController poseController;
    private IAUnidadEspectroBosque configSprites;
    private bool estadoInicializado;
    internal bool EnPlanoMaterial => unidad != null && unidad.TieneBuffNombre(nombreBuffPlanoMaterial);
    private bool estabaEnPlanoMaterial;
    private Coroutine rutinaTransicion;
    private GameObject vfxTransicionPlano;
    private TintePlanoEspectro tintePlano;
    private RawImage bruma;
    private RawImage jiron;
    private float intensidadBruma;
    private float faseBruma;

    void Awake()
    {
        faseBruma = Mathf.Repeat(GetInstanceID() * .137f, 1f);
        VincularReferencias();
    }

    void OnEnable()
    {
        estadoInicializado = false;
        AplicarEstadoActual(true);
    }

    void OnDisable()
    {
        if (bruma != null) bruma.enabled = false;
        if (jiron != null) jiron.enabled = false;
        rutinaTransicion = null;
        StopAllCoroutines();
    }

    void Update()
    {
        AplicarEstadoActual(false);
    }

    void LateUpdate()
    {
        if (!estadoInicializado) return;
        bool visible = imagenUnidad.isActiveAndEnabled && unidad.HP_actual > 0f
            && !unidad.EstaOcultoVisualmenteParaJugador();
        float destino = visible && !estabaEnPlanoMaterial ? 1f : 0f;
        intensidadBruma = visible ? Mathf.MoveTowards(intensidadBruma, destino, Time.deltaTime * 6f) : 0f;
        if (intensidadBruma <= 0f)
        {
            if (bruma != null) bruma.enabled = false;
            if (jiron != null) jiron.enabled = false;
            return;
        }

        if (bruma == null)
        {
            var humo = Resources.Load<Texture2D>("BosqueArdienteFlipbookHumo");
            bruma = CrearJiron("Bruma del plano etéreo", humo);
            jiron = CrearJiron("Jirón ascendente", humo);
        }
        if (bruma.texture == null) return;

        var cuerpo = imagenUnidad.rectTransform;
        Vector3 baseLocal = cuerpo.InverseTransformPoint(VfxKit.Pecho(unidad, 0f));
        float alto = cuerpo.InverseTransformPoint(VfxKit.Pecho(unidad, 1f)).y - baseLocal.y;
        float ancho = alto * Mathf.Abs(cuerpo.lossyScale.y) / Mathf.Max(.0001f, Mathf.Abs(cuerpo.lossyScale.x));
        if (!AccessibilitySettings.ReduceCameraSway)
            faseBruma = Mathf.Repeat(faseBruma + Time.deltaTime * .21f, 1f);
        DibujarJiron(bruma, baseLocal, ancho, alto, faseBruma, -1f);
        DibujarJiron(jiron, baseLocal, ancho, alto, Mathf.Repeat(faseBruma + .5f, 1f), 1f);
    }

    private RawImage CrearJiron(string nombre, Texture humo)
    {
        var nube = new GameObject(nombre, typeof(RectTransform), typeof(RawImage));
        nube.layer = imagenUnidad.gameObject.layer;
        nube.transform.SetParent(imagenUnidad.transform, false);
        nube.transform.SetAsFirstSibling();
        var imagen = nube.GetComponent<RawImage>();
        imagen.raycastTarget = false;
        imagen.maskable = false; // La máscara del cuerpo cortaría el humo al salir de la silueta.
        imagen.texture = humo;
        imagen.enabled = humo != null;
        return imagen;
    }

    private void DibujarJiron(RawImage nube, Vector3 apoyo, float ancho, float alto, float edad, float lado)
    {
        float presencia = Mathf.Sin(edad * Mathf.PI);
        nube.enabled = true;
        var rect = nube.rectTransform;
        rect.localPosition = apoyo + new Vector3(lado * ancho * (.08f + .24f * edad),
            alto * (.10f + .34f * edad), 0f);
        rect.sizeDelta = new Vector2(ancho * (.49f + .28f * edad), alto * (.23f + .27f * edad));
        rect.localRotation = Quaternion.Euler(0f, 0f, lado * (18f + 17f * edad));
        int cuadro = Mathf.FloorToInt(edad * 64f);
        nube.uvRect = new Rect((cuadro % 8) / 8f, (7 - cuadro / 8) / 8f, .125f, .125f);
        nube.color = new Color(.60f, .93f, .87f, .88f * presencia * intensidadBruma);
    }

    private void VincularReferencias()
    {
        if (unidad == null)
        {
            unidad = GetComponent<Unidad>();
        }

        if (poseController == null)
        {
            poseController = GetComponent<UnidadPoseController>();
        }

        if (configSprites == null)
        {
            configSprites = GetComponent<IAUnidadEspectroBosque>();
        }

        if (imagenUnidad == null && unidad != null)
        {
            imagenUnidad = unidad.uImage;
            if (imagenUnidad != null)
            {
                if (!imagenUnidad.TryGetComponent(out tintePlano))
                    tintePlano = imagenUnidad.gameObject.AddComponent<TintePlanoEspectro>();
            }
        }
    }

    private void AplicarEstadoActual(bool instantaneo)
    {
        VincularReferencias();
        if (unidad == null || imagenUnidad == null)
        {
            return;
        }

        if (estadoInicializado && unidad.HP_actual <= 0f)
        {
            if (rutinaTransicion != null)
            {
                StopCoroutine(rutinaTransicion);
                rutinaTransicion = null;
            }
            return; // La malla de muerte conserva el plano visible y se disipa por sí sola.
        }
        bool enPlanoMaterial = EnPlanoMaterial;
        if (!estadoInicializado)
        {
            estadoInicializado = true;
            estabaEnPlanoMaterial = enPlanoMaterial;
            intensidadBruma = enPlanoMaterial ? 0f : 1f;
            AplicarSpritesSegunPlano(enPlanoMaterial);
            AplicarAlphaInstantaneo(AlphaObjetivo(enPlanoMaterial));
            return;
        }

        if (estabaEnPlanoMaterial == enPlanoMaterial)
        {
            return;
        }

        bool entrarPlanoMaterial = enPlanoMaterial && !estabaEnPlanoMaterial;
        AplicarSpritesSegunPlano(enPlanoMaterial);
        estabaEnPlanoMaterial = enPlanoMaterial;
        IniciarTransicion(instantaneo, AlphaObjetivo(enPlanoMaterial), entrarPlanoMaterial);
    }

    private void ReproducirVfxTransicionPlano()
    {
        if (!gameObject.activeInHierarchy)
        {
            return;
        }

        if (vfxTransicionPlano != null)
        {
            Destroy(vfxTransicionPlano);
        }

        vfxTransicionPlano = new GameObject("VFX_TransicionPlanoEspectro");
        vfxTransicionPlano.transform.SetParent(transform, false);
        vfxTransicionPlano.transform.localScale = Vector3.one * escalaVfxTransicionPlano;
        ParticleSystem particles = vfxTransicionPlano.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = particles.main;
        main.duration = duracionVfxTransicionPlano;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.55f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.09f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.34f, 0.95f, 1f, 0.95f),
            new Color(0.12f, 0.72f, 0.86f, 0.9f));
        main.maxParticles = 48;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.stopAction = ParticleSystemStopAction.Destroy;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 30) });

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.42f;
        shape.radiusThickness = 0.15f;

        ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.orbitalY = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);

        ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
        fade.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(new Color(0.4f, 0.95f, 1f), 0f), new GradientColorKey(new Color(0.08f, 0.68f, 0.82f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0f, 1f) });
        fade.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystemRenderer renderer = vfxTransicionPlano.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        Shader shader = ShaderCache.Find("Particles/Standard Unlit") ?? ShaderCache.Find("Sprites/Default");
        if (shader != null)
        {
            renderer.material = new Material(shader) { color = Color.white };
        }

        particles.Play();
    }

    private float AlphaObjetivo(bool enPlanoMaterial)
    {
        return enPlanoMaterial ? alphaPlanoMaterial : alphaEtereo;
    }

    private void AplicarSpritesSegunPlano(bool enPlanoMaterial)
    {
        if (poseController == null || configSprites == null)
        {
            return;
        }

        if (enPlanoMaterial)
        {
            poseController.ConfigurarPoses(
                configSprites.IDLEimagenPlanofisico,
                configSprites.MOVimagenPlanofisico,
                poseController.poseAtacar,
                configSprites.HABimagenPlanofisico);
            return;
        }

        poseController.ConfigurarPoses(
            configSprites.IDLEimagenEtereo,
            configSprites.MOVimagenEtereo,
            poseController.poseAtacar,
            configSprites.HABimagenEtereo);
    }

    private void IniciarTransicion(bool instantaneo, float alphaObjetivo, bool flashEntradaPlanoMaterial)
    {
        if (rutinaTransicion != null)
        {
            StopCoroutine(rutinaTransicion);
            rutinaTransicion = null;
        }

        if (instantaneo || !gameObject.activeInHierarchy)
        {
            AplicarAlphaInstantaneo(alphaObjetivo);
            return;
        }

        rutinaTransicion = StartCoroutine(AnimarCambio(alphaObjetivo, flashEntradaPlanoMaterial));
    }

    private IEnumerator AnimarCambio(float alphaObjetivo, bool flashEntradaPlanoMaterial)
    {
        float alphaInicial = tintePlano.Tinte.a;
        float alphaFlash = alphaObjetivo;
        Color colorInicial = tintePlano.Tinte;
        Color colorFlash = flashEntradaPlanoMaterial && !AccessibilitySettings.ReduceFlashes
            ? Color.Lerp(Color.white, colorFlashEntradaPlanoMaterial, .24f) : Color.white;

        if (duracionFlash > 0f)
        {
            float t = 0f;
            while (t < duracionFlash)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / duracionFlash);
                AplicarColorInstantaneo(Color.Lerp(colorInicial, colorFlash, k), Mathf.Lerp(alphaInicial, alphaFlash, k));
                yield return null;
            }
        }

        if (duracionTransicion > 0f)
        {
            float t = 0f;
            while (t < duracionTransicion)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / duracionTransicion);
                AplicarColorInstantaneo(Color.Lerp(colorFlash, Color.white, k), Mathf.Lerp(alphaFlash, alphaObjetivo, k));
                yield return null;
            }
        }

        AplicarAlphaInstantaneo(alphaObjetivo);
        rutinaTransicion = null;
    }

    private void AplicarColorInstantaneo(Color colorObjetivo, float alpha)
    {
        if (imagenUnidad == null)
        {
            return;
        }

        Color color = colorObjetivo;
        color.a = Mathf.Clamp01(alpha);
        tintePlano.Establecer(color);
    }

    private void AplicarAlphaInstantaneo(float alpha)
    {
        AplicarColorInstantaneo(Color.white, alpha);
    }
}

// El Animator escribe Image.color al entrar y salir de sus estados. El plano
// multiplica los vértices por separado, también durante daño, esquiva y muerte.
[DisallowMultipleComponent]
public sealed class TintePlanoEspectro : BaseMeshEffect
{
    internal Color Tinte { get; private set; } = Color.white;

    internal void Establecer(Color nuevo)
    {
        if (Tinte == nuevo) return;
        Tinte = nuevo;
        graphic.SetVerticesDirty();
    }

    public override void ModifyMesh(VertexHelper malla)
    {
        if (!IsActive() || Tinte == Color.white) return;
        UIVertex vertice = default;
        for (int i = 0; i < malla.currentVertCount; i++)
        {
            malla.PopulateUIVertex(ref vertice, i);
            vertice.color = (Color)vertice.color * Tinte;
            malla.SetUIVertex(vertice, i);
        }
    }
}

  
 
  
