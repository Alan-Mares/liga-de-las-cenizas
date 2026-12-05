using UnityEngine;

[CreateAssetMenu(fileName = "NewPerk", menuName = "LigaDeLasCenizas/Perk")]
public class PerkData : ScriptableObject
{
    public string perkId; // Ej: "Vinculo_Kael_Mira_Nivel3"
    public string nombre;
    [TextArea(2, 4)] public string descripcion;
}
