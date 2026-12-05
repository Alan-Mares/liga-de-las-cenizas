using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Lectura de controles para un luchador: teclado o mando.
// Funciona sin archivo .inputactions: usa la API de Gamepad del Input System
// si el paquete está instalado, y el Input legacy para el teclado.
// Si no hay mando conectado, usa solo teclado. Si hay mando, el mando manda.
//
// Mapeo de mando (Xbox / PlayStation / Switch Pro, todos usan los mismos botones en Input System):
// - Moverse: stick izquierdo o cruceta (D-Pad)
// - Saltar: A / Cruz (buttonSouth)
// - Ataque ligero: X / Cuadrado (buttonWest)
// - Súper de Equipo: Y / Triángulo (buttonNorth)
// - Asistencia: B / Círculo (buttonEast)
//
// Jugador 1 usa el primer mando (Gamepad.all[0]), Jugador 2 el segundo (Gamepad.all[1]).
// Si solo hay un mando, el Jugador 2 usa teclado.
public class FighterInput
{
    public bool isPlayerOne;

    // Para detectar "pulsado una vez" en botones del mando
    private bool prevJump;
    private bool prevLight;
    private bool prevSuper;
    private bool prevAssist;

    public FighterInput(bool playerOne)
    {
        isPlayerOne = playerOne;
    }

    public float GetMove()
    {
        // 1. Mando, si hay uno asignado a este jugador
        float padMove = GetPadMove();
        if (Mathf.Abs(padMove) > 0.15f)
            return Mathf.Clamp(padMove, -1f, 1f);

        // 2. Teclado (Input legacy, el que ya usa FighterController)
        float keyMove = isPlayerOne
            ? Input.GetAxisRaw("Horizontal")
            : Input.GetAxisRaw("Horizontal_P2");
        return keyMove;
    }

    public bool GetJumpDown()
    {
        bool down = GetPadButtonDown(PadButton.Jump) ||
            Input.GetButtonDown(isPlayerOne ? "Jump" : "Jump_P2");
        return down;
    }

    public bool GetLightDown()
    {
        return GetPadButtonDown(PadButton.Light) ||
            Input.GetButtonDown(isPlayerOne ? "Fire1" : "Fire1_P2");
    }

    public bool GetSuperDown()
    {
        return GetPadButtonDown(PadButton.Super) ||
            Input.GetButtonDown(isPlayerOne ? "Fire2" : "Fire2_P2");
    }

    public bool GetAssistDown()
    {
        // Asistencia no tenía tecla en el Input legacy, se le asigna
        // Fire3 en teclado si existe, y B / Círculo en mando.
        bool key = false;
        try { key = Input.GetButtonDown("Fire3"); } catch { key = false; }
        return GetPadButtonDown(PadButton.Assist) || key;
    }

    // --- Mando ---

    private enum PadButton { Jump, Light, Super, Assist }

    private float GetPadMove()
    {
#if ENABLE_INPUT_SYSTEM
        var pad = GetPad();
        if (pad == null) return 0f;

        float stick = pad.leftStick.x.ReadValue();
        if (Mathf.Abs(stick) > 0.15f) return stick;

        // Cruceta: izquierda -1, derecha +1
        float dpad = 0f;
        if (pad.dpad.left.isPressed) dpad -= 1f;
        if (pad.dpad.right.isPressed) dpad += 1f;
        return dpad;
#else
        return 0f;
#endif
    }

    private bool GetPadButtonDown(PadButton button)
    {
#if ENABLE_INPUT_SYSTEM
        var pad = GetPad();
        if (pad == null) return false;

        bool pressed = false;
        bool prev = false;
        switch (button)
        {
            case PadButton.Jump:
                pressed = pad.buttonSouth.isPressed;
                prev = prevJump; prevJump = pressed;
                break;
            case PadButton.Light:
                pressed = pad.buttonWest.isPressed;
                prev = prevLight; prevLight = pressed;
                break;
            case PadButton.Super:
                pressed = pad.buttonNorth.isPressed;
                prev = prevSuper; prevSuper = pressed;
                break;
            case PadButton.Assist:
                pressed = pad.buttonEast.isPressed;
                prev = prevAssist; prevAssist = pressed;
                break;
        }
        // Solo true en el frame en que se presiona, no mientras se mantiene
        return pressed && !prev;
#else
        return false;
#endif
    }

#if ENABLE_INPUT_SYSTEM
    private Gamepad GetPad()
    {
        if (Gamepad.all.Count == 0) return null;
        int index = isPlayerOne ? 0 : 1;
        if (index >= Gamepad.all.Count) return null;
        return Gamepad.all[index];
    }
#endif

    public static bool IsGamepadConnected(bool playerOne)
    {
#if ENABLE_INPUT_SYSTEM
        int index = playerOne ? 0 : 1;
        return Gamepad.all.Count > index;
#else
        return false;
#endif
    }
}
