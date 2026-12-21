using UnityEngine;
using UnityEngine.EventSystems;

// Entrada que usa el EventSystem (StandaloneInputModule) en lugar de Input: hace que hover, clic, arrastre
// y rueda de toda la UI sigan al cursor virtual cuando se juega con mando. Con mouse es identica a BaseInput.
public sealed class EntradaPunteroBaseInput : BaseInput
{
  public override Vector2 mousePosition
  {
    get
    {
      Vector3 posicion = EntradaPuntero.Posicion;
      return new Vector2(posicion.x, posicion.y);
    }
  }

  public override bool mousePresent
  {
    get { return base.mousePresent || EntradaMando.ModoMandoActivo; }
  }

  public override Vector2 mouseScrollDelta
  {
    get { return EntradaPuntero.Scroll; }
  }

  public override bool GetMouseButtonDown(int button)
  {
    return EntradaPuntero.GetMouseButtonDown(button);
  }

  public override bool GetMouseButtonUp(int button)
  {
    return EntradaPuntero.GetMouseButtonUp(button);
  }

  public override bool GetMouseButton(int button)
  {
    return EntradaPuntero.GetMouseButton(button);
  }

  // En modo mando el tactil no compite con el cursor virtual.
  public override int touchCount
  {
    get { return EntradaMando.ModoMandoActivo ? 0 : base.touchCount; }
  }

  // Los ejes "Horizontal"/"Vertical" y los botones "Submit"/"Cancel" del Input Manager tambien leen el
  // joystick: con el mando en uso se anulan para que la seleccion de la UI no se mueva ni se active sola.
  public override float GetAxisRaw(string axisName)
  {
    return EntradaMando.SuprimirNavegacionUI ? 0f : base.GetAxisRaw(axisName);
  }

  public override bool GetButtonDown(string buttonName)
  {
    return !TecladoPantallaSteamDeck.OcupaEntrada && !EntradaMando.SuprimirNavegacionUI && base.GetButtonDown(buttonName);
  }
}
