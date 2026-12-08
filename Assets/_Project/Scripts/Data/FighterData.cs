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
    public Sprite portrait; // Retrato para el selector (frame 0 del idle)
    public Color tint = Color.white; // Color del sprite: los 17 nuevos
    // usan la hoja de un luchador base con su propio tinte.
    public string element; // Ej: "Fuego", "Agua", "Luz", "Oscuridad"
    public Color elementColor = Color.white; // Color de su poder elemental
}
