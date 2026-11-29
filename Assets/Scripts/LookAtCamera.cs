using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LookAtCamera : MonoBehaviour
{
    public bool invert;
    private Transform cameraTransform;

    private void Start() 
    {
        if  (Camera.main == null)
        {return; }
        if (Camera.main.transform.childCount > 0)
        {
            cameraTransform = Camera.main.transform.GetChild(0); // Asumimos que la cámara está en el primer hijo de Main Camera
        }
        else
        {
            cameraTransform =  Camera.main.transform;
        }
    }

  // 0 = solo yaw (vertical, comportamiento anterior). 1 = sprite paralelo al plano de la camara (sin inclinacion por perspectiva).
  [Range(0f, 1f)] public float inclinacionCamara = 0.67f;

  private Vector3 posicionBaseLocal;
  private Vector3 ultimaPosicionLocal;
  private bool tienePosicionBase;

  private bool puntosBuscados;
  private readonly Transform[] contenedoresPuntos = new Transform[2];
  private readonly Vector3[] contenedoresPosLocal = new Vector3[2];
  private readonly Quaternion[] contenedoresRotLocal = new Quaternion[2];

  private void BuscarContenedoresPuntos(Transform padre)
{
    puntosBuscados = true;
    Unidad unidad = GetComponentInParent<Unidad>();
    if (unidad == null) return;

    RegistrarContenedorPunto(padre, unidad.puntoSaliente);
    RegistrarContenedorPunto(padre, unidad.puntoEntrante);
}

  private void RegistrarContenedorPunto(Transform padre, Transform punto)
{
    if (punto == null) return;

    // Sube hasta el hijo directo del padre (el contenedor de los puntos), sin tocar al propio canvas.
    Transform nodo = punto;
    while (nodo != null && nodo.parent != padre) nodo = nodo.parent;
    if (nodo == null || nodo == transform) return;

    for (int i = 0; i < contenedoresPuntos.Length; i++)
    {
        if (contenedoresPuntos[i] == nodo) return;
        if (contenedoresPuntos[i] != null) continue;

        contenedoresPuntos[i] = nodo;
        contenedoresPosLocal[i] = nodo.localPosition;
        contenedoresRotLocal[i] = nodo.localRotation;
        return;
    }
}

  private void AplicarInclinacionAPuntos(Transform padre, Vector3 pivote, Quaternion giroInclinacion)
{
    if (!puntosBuscados) BuscarContenedoresPuntos(padre);

    for (int i = 0; i < contenedoresPuntos.Length; i++)
    {
        Transform contenedor = contenedoresPuntos[i];
        if (contenedor == null) continue;

        contenedor.SetPositionAndRotation(
            pivote + giroInclinacion * (padre.TransformPoint(contenedoresPosLocal[i]) - pivote),
            giroInclinacion * (padre.rotation * contenedoresRotLocal[i]));
    }
}

  private bool TryObtenerRotacionParalelaCamara(out Quaternion rotacion, out Quaternion giroInclinacion)
{
    rotacion = Quaternion.identity;
    giroInclinacion = Quaternion.identity;
    Camera camaraPrincipal = Camera.main;
    if (camaraPrincipal == null) return false;

    Vector3 adelanteCamara = camaraPrincipal.transform.forward;
    Vector3 haciaCamara = new Vector3(-adelanteCamara.x, 0f, -adelanteCamara.z);
    if (haciaCamara.sqrMagnitude < 0.0001f) return false;

    float cabeceoCamara = Mathf.Asin(Mathf.Clamp(-adelanteCamara.y, -1f, 1f)) * Mathf.Rad2Deg;
    Quaternion giroYaw = Quaternion.LookRotation(haciaCamara);
    Quaternion inclinacionLocal = Quaternion.Euler(-cabeceoCamara * inclinacionCamara, 0f, 0f);
    giroInclinacion = giroYaw * inclinacionLocal * Quaternion.Inverse(giroYaw);
    rotacion = giroYaw * inclinacionLocal;
    return true;
}

  // Mientras se elige objetivo de una habilidad la camara se mueve, pero las unidades mantienen la orientacion previa.
  private const float DuracionMezclaTrasSeleccion = 0.35f;
  private Quaternion rotacionCongelada;
  private Quaternion giroCongelado;
  private bool hayPoseCongelada;
  private float mezclaTrasSeleccion = 1f;

  private LookAtCamera billboardPadre;
  private bool billboardPadreBuscado;

  private void LateUpdate() // para que lo haga último en el frame
{
    if (!billboardPadreBuscado)
    {
        billboardPadreBuscado = true;
        billboardPadre = transform.parent != null ? transform.parent.GetComponentInParent<LookAtCamera>() : null;
    }

    if (inclinacionCamara > 0f && billboardPadre != null && billboardPadre.inclinacionCamara > 0f)
    {
        // Billboard anidado (p. ej. textos flotantes dentro del canvas de la unidad): hereda la orientacion del canvas.
        // Orientarlo por su cuenta lo desfasa del padre y, bajo la escala no uniforme del canvas, se ve cizallado.
        transform.rotation = billboardPadre.transform.rotation
          * (invert != billboardPadre.invert ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity);
        return;
    }

    if (inclinacionCamara > 0f && TryObtenerRotacionParalelaCamara(out Quaternion rotacionViva, out Quaternion giroVivo))
    {
        BattleManager manager = BattleManager.Instance;
        bool seleccionandoObjetivo = manager != null && manager.SeleccionandoObjetivo;
        Quaternion rotacionBase = rotacionViva;
        Quaternion giroInclinacion = giroVivo;

        if (seleccionandoObjetivo && hayPoseCongelada)
        {
            rotacionBase = rotacionCongelada;
            giroInclinacion = giroCongelado;
            mezclaTrasSeleccion = 0f;
        }
        else if (hayPoseCongelada && mezclaTrasSeleccion < 1f)
        {
            // Al terminar la seleccion vuelve suavemente a la orientacion real de la camara.
            mezclaTrasSeleccion = Mathf.Min(1f, mezclaTrasSeleccion + Time.unscaledDeltaTime / DuracionMezclaTrasSeleccion);
            float suave = Mathf.SmoothStep(0f, 1f, mezclaTrasSeleccion);
            rotacionBase = Quaternion.Slerp(rotacionCongelada, rotacionViva, suave);
            giroInclinacion = Quaternion.Slerp(giroCongelado, giroVivo, suave);
        }
        else
        {
            rotacionCongelada = rotacionViva;
            giroCongelado = giroVivo;
            hayPoseCongelada = true;
            mezclaTrasSeleccion = 1f;
        }

        transform.rotation = invert ? rotacionBase * Quaternion.Euler(0f, 180f, 0f) : rotacionBase;

        // La inclinacion gira alrededor de los pies (origen del padre) y no del centro del canvas,
        // para que el sprite no se corra respecto de su casilla y su sombra.
        Transform padre = transform.parent;
        if (padre != null)
        {
            if (!tienePosicionBase || (transform.localPosition - ultimaPosicionLocal).sqrMagnitude > 0.00000001f)
            {
                posicionBaseLocal = transform.localPosition;
                tienePosicionBase = true;
            }

            Vector3 pivote = padre.position;
            transform.position = pivote + giroInclinacion * (padre.TransformPoint(posicionBaseLocal) - pivote);
            ultimaPosicionLocal = transform.localPosition;

            // Los puntos de origen/impacto de habilidades (puntoSaliente/puntoEntrante) acompanan la misma inclinacion.
            AplicarInclinacionAPuntos(padre, pivote, giroInclinacion);
        }
        return;
    }

    if (invert)
    {
        Vector3 dirToCamera = (cameraTransform.position - transform.position).normalized;
        Vector3 lookDirection = new Vector3(-dirToCamera.x, 0, -dirToCamera.z); // Ignorar el eje Y
        transform.rotation = Quaternion.LookRotation(lookDirection);
    }
    else
    {
        Vector3 dirToCamera = (cameraTransform.position - transform.position).normalized;
        Vector3 lookDirection = new Vector3(dirToCamera.x, 0, dirToCamera.z); // Ignorar el eje Y
        transform.rotation = Quaternion.LookRotation(lookDirection);
    }
}

}


