using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;
using UnityEngine;
using TMPro;

public class btnItemInventario : MonoBehaviour
{
    
    public Item itemRepresentado;
    public bool mostrarComparacionAlPasarMouse = true;
    // El inventario nuevo se queda abierto al equipar; el comportamiento anterior (cerrar) es el de por defecto.
    public bool cerrarAlEquipar = true;
    public float escalaTooltipHabilidad = 0.8f;
    internal string detalleAdicionalTooltip;

    public Image imageMuestraItem;
    [SerializeField] private Color colorItemNormal = Color.white;
    [SerializeField] private Color colorItemOscurecido = new Color(0.55f, 0.55f, 0.55f, 1f);

    public MenuPersonajes scMenuPersonajes;

    
    void Start()
    {
        scMenuPersonajes = CampaignManager.Instance.scMenuPersonajes;
    }

    public void SetOscurecido(bool oscurecido)
    {
      if (imageMuestraItem == null)
      {
        return;
      }

      imageMuestraItem.color = oscurecido ? colorItemOscurecido : colorItemNormal;
    }

    private void FinalizarEquipado()
    {
        if (cerrarAlEquipar)
        {
            scMenuPersonajes.scEquipo.CerrarInventario();
            Invoke("ActualizarInfoDelay", 0.1f);
            return;
        }

        // Con la ventana abierta la fila puede reutilizarse: la actualizacion corre en MenuPersonajes, que sigue activo.
        scMenuPersonajes.StartCoroutine(ActualizarInfoTrasEquipar(scMenuPersonajes));
        scMenuPersonajes.scEquipo.RefrescarInventarioSiAbierto();
    }

    private static IEnumerator ActualizarInfoTrasEquipar(MenuPersonajes menu)
    {
        yield return new WaitForSeconds(0.1f);
        menu.ActualizarInfo();
        menu.ActualizarListaHabilidades();
    }

    public void ClickearItem()
    {
       TooltipItems.Instance.HideTooltip();
    // Si no hay clases configuradas o hay -1, el item lo pueden usar todas las clases.
    if (!itemRepresentado.PuedeUsarClase(scMenuPersonajes.pSel.IDClase)) { return; }

       if (itemRepresentado.GetComponent<Arma>() != null)
      {
        if (!scMenuPersonajes.EquiparArmaDesdeInventario((Arma)itemRepresentado)) { return; }
        RuntimeAnalytics.TrackDesign("characters", "equip", RuntimeAnalytics.ItemToken(itemRepresentado));
        FinalizarEquipado();
        return;
      }

         if(itemRepresentado.GetComponent<Armadura>() != null)
        {
          if (!scMenuPersonajes.EquiparArmaduraDesdeInventario((Armadura)itemRepresentado)) { return; }
          RuntimeAnalytics.TrackDesign("characters", "equip", RuntimeAnalytics.ItemToken(itemRepresentado));
          FinalizarEquipado();
          return;
        }

         if(itemRepresentado.GetComponent<Accesorio>() != null)
        {
          if (!scMenuPersonajes.EquiparAccesorioDesdeInventario((Accesorio)itemRepresentado)) { return; }
          RuntimeAnalytics.TrackDesign("characters", "equip", RuntimeAnalytics.ItemToken(itemRepresentado));
          FinalizarEquipado();
          return;
        }

         if (itemRepresentado is Cons_UnguentoCicatrices unguento) // Uso en campania: quita 1 Cicatriz al seleccionado
        {
          if (!unguento.AplicarEnCampania(scMenuPersonajes.pSel)) { return; }
          scMenuPersonajes.scEquipo.listInventario.Remove(unguento.gameObject);
          Destroy(unguento.gameObject);
          RuntimeAnalytics.TrackDesign("characters", "use_scar_salve", RuntimeAnalytics.ItemToken(itemRepresentado));
          FinalizarEquipado();
          return;
        }

         if(itemRepresentado.GetComponent<Consumible>() != null)
        {
          if (!scMenuPersonajes.EquiparConsumibleDesdeInventario((Consumible)itemRepresentado)) { return; }
          RuntimeAnalytics.TrackDesign("characters", "equip", RuntimeAnalytics.ItemToken(itemRepresentado));
          FinalizarEquipado();
          return;
        }

      





    }
    void ActualizarInfoDelay()
    {
        scMenuPersonajes.ActualizarInfo();
        scMenuPersonajes.ActualizarListaHabilidades();
        
    }
    public void HoverItem(int n)
    {
    if (n == 1)
    {
      Vector3 pos = EntradaPuntero.Posicion;
      RectTransform origen = transform as RectTransform;
      MenuSequitos menuSequitos = GetComponentInParent<MenuSequitos>();
      if (menuSequitos != null)
      {
        origen = menuSequitos.transform.Find("ImageFondo") as RectTransform ?? menuSequitos.transform as RectTransform;
      }
      else
      {
        InventarioVentana inventario = GetComponentInParent<InventarioVentana>();
        HerreriaVentana herreria = GetComponentInParent<HerreriaVentana>();
        if (inventario != null) { origen = inventario.transform as RectTransform; }
        else if (herreria != null) { origen = herreria.transform as RectTransform; }
      }

      Personaje duenoEquipado = null;
      Item itemEquipado = mostrarComparacionAlPasarMouse && scMenuPersonajes != null
        ? scMenuPersonajes.ObtenerItemEquipadoQueReemplazaria(itemRepresentado, out duenoEquipado)
        : null;
      string total = ItemTooltipFormatter.ConstruirTooltip(itemRepresentado, true, null, itemEquipado);
      if (!string.IsNullOrEmpty(detalleAdicionalTooltip)) { total += "\n\n" + detalleAdicionalTooltip; }
      if (itemEquipado != null)
      {
        string totalEquipado = ItemTooltipFormatter.ConstruirTooltip(itemEquipado);
        TooltipItems.Instance.ShowTooltipComparado(total, totalEquipado, pos, itemRepresentado, itemEquipado, duenoEquipado, origen);
      }
      else
      {
        TooltipItems.Instance.ShowTooltip(total, pos, itemRepresentado, escalaTooltipHabilidad, origen);
      }

        }
        if(n == 0)
        {

         TooltipItems.Instance.HideTooltip();

            

        }
       
    }



}
