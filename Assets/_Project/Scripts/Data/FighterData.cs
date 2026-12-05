using UnityEngine;

[CreateAssetMenu(fileName = "NewFighter", menuName = "LigaDeLasCenizas/Fighter")]
public class FighterData : ScriptableObject
{
    public string fighterId; // Ej: "Kael"
    public string displayName;
    public int maxHealth = 1000;
    public int fuerza = 10;   // Daño base
    public int tecnica = 10;  // Velocidad / daño de especiales
    public int aguante = 10;  // Defensa
    public RuntimeAnimatorController animatorController;
    public GameObject prefab;
}
