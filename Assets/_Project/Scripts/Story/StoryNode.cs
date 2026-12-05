using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Node_001", menuName = "LigaDeLasCenizas/StoryNode")]
public class StoryNode : ScriptableObject
{
    public string nodeId; // Ej: "Intro_01"
    [TextArea(3, 6)] public string dialogueText;
    public string speakerId; // Ej: "Kael", "Mira", "Narrador"
    public Sprite speakerPortrait;

    public List<StoryChoice> choices = new List<StoryChoice>();
}

[System.Serializable]
public class StoryChoice
{
    [TextArea(1, 2)] public string buttonText; // Lo que ve el jugador
    public string nextNodeId; // A qué nodo salta
    public string flagToSet; // Ej: "Perdono_A_Mira"
    public string requiredFlag; // Solo aparece si ya tienes este flag, dejar vacío si siempre aparece
    public string perkToUnlock; // Ej: "Vinculo_Kael_Mira_Nivel1"
    public string requiredPerk; // Opcional, para bloquear opciones
}
