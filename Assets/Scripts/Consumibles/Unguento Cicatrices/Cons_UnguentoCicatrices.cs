using UnityEngine;

// Unguento de los Curanderos: se usa en campania, desde el inventario, sobre el personaje seleccionado.
// Le quita 1 Cicatriz. No se equipa ni se usa en batalla.
public class Cons_UnguentoCicatrices : Consumible
{
    void Awake()
    {
        sNombreItem = BitacoraTextos.T("Ungüento Cicatrizante", "Scar Salve", "Unguento Cicatrizante", "祛疤药膏");
        itemDescripcion = BitacoraTextos.T(
            "Uso en campaña: haz click en el inventario con un personaje seleccionado para quitarle 1 Cicatriz. No se lleva a la batalla.",
            "Campaign use: click it in the inventory with a character selected to remove 1 Scar from them. Not taken into battle.",
            "Uso na campanha: clique no inventário com um personagem selecionado para remover 1 Cicatriz dele. Não é levado para a batalha.",
            "战役中使用：选中一名角色后在物品栏中点击它，可移除该角色的1道伤疤。不能带入战斗。");
    }

    public override void UsarConsumible(Unidad unidad)
    {
        // Sin efecto en batalla.
    }

    // Devuelve true si se consumio.
    public bool AplicarEnCampania(Personaje pers)
    {
        if (pers == null || pers.Camp_Muerto || pers.Camp_Cicatrices <= 0)
        {
            if (CampaignManager.Instance != null && pers != null && !pers.Camp_Muerto)
            {
                CampaignManager.Instance.EscribirLog("-" + pers.sNombre + BitacoraTextos.T(
                    " no tiene Cicatrices.", " has no Scars.", " não tem Cicatrizes.", " 身上没有伤疤。"));
            }
            return false;
        }

        pers.Camp_Cicatrices--;
        CampaignManager.Instance?.EscribirLog("-" + pers.sNombre + BitacoraTextos.T(
            " usa un Ungüento Cicatrizante. Cicatrices: ",
            " uses a Scar Salve. Scars: ",
            " usa um Unguento Cicatrizante. Cicatrizes: ",
            " 使用了祛疤药膏。伤疤：") + pers.Camp_Cicatrices);
        return true;
    }
}
