using UnityEngine;

// Lectura de controles para un luchador: teclado o mando.
// Usa SOLO el Input legacy de Unity, sin paquete Input System,
// para no depender de su versión. Funciona en Unity 6.
//
// Mando (Xbox / PlayStation / Switch Pro, por cable o Bluetooth):
// - Moverse: stick izquierdo o cruceta (D-Pad)
// - Saltar: A / Cruz (botón 0)
// - Ataque ligero: X / Cuadrado (botón 2)
// - Súper de Equipo: Y / Triángulo (botón 3)
// - Asistencia: B / Círculo (botón 1)
//
// Jugador 1 usa el primer mando (Joystick1), Jugador 2 el segundo (Joystick2).
// Si solo hay un mando, el Jugador 2 usa teclado.
// Si no hay mando, los dos usan teclado como antes.
//
// Nombres de ejes del mando en Project Settings > Input Manager (Unity ya los trae):
// - Joystick1 Axis 1 / Joystick2 Axis 1: stick horizontal
// - Joystick1 Axis 5 / Joystick2 Axis 5: cruceta horizontal (en algunos mandos)
public class FighterInput
{
    public bool isPlayerOne;

    // Doble toque A/D (o stick/cruceta): se detecta el instante
    // en que la dirección se presiona, no mientras se sostiene.
    private int prevPadSign;
    private int lastTapFrame = -1;
    private int lastTapDirection;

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

        // 2. Teclado
        // P1: WASD (A izquierda, D derecha), en lugar de las flechas.
        // P2: flechas izquierda/derecha.
        if (isPlayerOne)
        {
            float move = 0f;
            if (Input.GetKey(KeyCode.A)) move -= 1f;
            if (Input.GetKey(KeyCode.D)) move += 1f;
            return move;
        }
        float p2Move = 0f;
        if (Input.GetKey(KeyCode.LeftArrow)) p2Move -= 1f;
        if (Input.GetKey(KeyCode.RightArrow)) p2Move += 1f;
        if (Mathf.Abs(p2Move) > 0f) return p2Move;
        try { return Input.GetAxisRaw("Horizontal_P2"); } catch { return 0f; }
    }

    // Devuelve true solo en el frame en que A/D (o la dirección
    // del mando) se presiona. direction vale -1 izquierda, 1 derecha.
    // FighterController lo llama una vez por frame y ahí decide si
    // fue doble toque hacia el rival (correr) o hacia atrás (dash).
    public bool GetMoveTapDown(out int direction)
    {
        if (lastTapFrame == Time.frameCount)
        {
            direction = lastTapDirection;
            return direction != 0;
        }
        lastTapFrame = Time.frameCount;
        lastTapDirection = 0;

        bool leftDown = isPlayerOne
            ? Input.GetKeyDown(KeyCode.A)
            : Input.GetKeyDown(KeyCode.LeftArrow);
        bool rightDown = isPlayerOne
            ? Input.GetKeyDown(KeyCode.D)
            : Input.GetKeyDown(KeyCode.RightArrow);
        if (leftDown && !rightDown) lastTapDirection = -1;
        else if (rightDown && !leftDown) lastTapDirection = 1;

        // Mando: el toque es cruzar el umbral desde el centro.
        // Se exige soltar (volver cerca del centro) entre toques,
        // para que sostener el stick no cuente como doble toque.
        float padMove = GetPadMove();
        int padSign = padMove > 0.55f ? 1 : padMove < -0.55f ? -1 : 0;
        if (padSign != 0 && prevPadSign == 0 && lastTapDirection == 0)
            lastTapDirection = padSign;
        prevPadSign = Mathf.Abs(padMove) > 0.35f ? padSign : 0;

        direction = lastTapDirection;
        return direction != 0;
    }

    // Input.GetButtonDown tira ArgumentException si el eje no existe
    // en el Input Manager (pasa con Jump_P2, Fire1_P2, Fire2_P2).
    // Sin este guard, la consola se llena de errores cada frame.
    static bool SafeGetButtonDown(string axisName)
    {
        try { return Input.GetButtonDown(axisName); }
        catch { return false; }
    }

    public bool GetJumpDown()
    {
        if (GetPadButtonDown(PadButton.Jump)) return true;
        // Solo W en P1 (sin Espacio) y solo flecha arriba en P2.
        // Antes Espacio y el eje Jump también saltaban.
        if (isPlayerOne)
            return Input.GetKeyDown(KeyCode.W);
        return Input.GetKeyDown(KeyCode.UpArrow);
    }

    public bool GetAdvanceDown()
    {
        // P1: I (Advance Strike, como en KOF XV). P2: Control derecho.
        if (isPlayerOne)
            return Input.GetKeyDown(KeyCode.I);
        return Input.GetKeyDown(KeyCode.RightControl);
    }

    public bool GetKickDown()
    {
        if (GetPadButtonDown(PadButton.Light)) return false; // en mando, J/U es el mismo botón
        // P1: U (patada). P2: Shift derecho.
        if (isPlayerOne)
            return Input.GetKeyDown(KeyCode.U);
        return Input.GetKeyDown(KeyCode.RightShift);
    }

    public bool GetLightDown()
    {
        if (GetPadButtonDown(PadButton.Light)) return true;
        // P1: J (ataque ligero). P2: tecla 1 del teclado numérico / Fire1_P2.
        if (isPlayerOne)
            return Input.GetKeyDown(KeyCode.J) || SafeGetButtonDown("Fire1");
        return SafeGetButtonDown("Fire1_P2");
    }

    public bool GetSuperDown()
    {
        if (GetPadButtonDown(PadButton.Super)) return true;
        // P1: P (poder). K ya no es el súper: K activa el apoyo (L).
        if (isPlayerOne)
            return Input.GetKeyDown(KeyCode.P) || SafeGetButtonDown("Fire2");
        return SafeGetButtonDown("Fire2_P2");
    }

    // K: activar apoyo. Con 3 barras de súper, convierte esas
    // barras en una carga de asistencia para usar con L.
    public bool GetActivateAssistDown()
    {
        if (isPlayerOne)
            return Input.GetKeyDown(KeyCode.K);
        return false;
    }

    public bool GetAssistDown()
    {
        bool key = false;
        try { key = Input.GetButtonDown("Fire3"); } catch { key = false; }
        // P1: L (Asistencia).
        if (isPlayerOne && Input.GetKeyDown(KeyCode.L)) key = true;
        return GetPadButtonDown(PadButton.Assist) || key;
    }

    public bool GetCrouch()
    {
        // P1: S para agacharse. P2: flecha abajo.
        // En mando no hay agacharse por ahora.
        if (isPlayerOne) return Input.GetKey(KeyCode.S);
        return Input.GetKey(KeyCode.DownArrow);
    }

    // --- Mando (Input legacy) ---

    private enum PadButton { Jump, Light, Super, Assist }

    private string JoystickPrefix()
    {
        return isPlayerOne ? "Joystick1" : "Joystick2";
    }

    private KeyCode ButtonCode(PadButton button)
    {
        // Botón 0 = A / Cruz, 1 = B / Círculo, 2 = X / Cuadrado, 3 = Y / Triángulo
        int n = button == PadButton.Jump ? 0
            : button == PadButton.Assist ? 1
            : button == PadButton.Light ? 2 : 3;
        string name = JoystickPrefix() + "Button" + n;
        return (KeyCode)System.Enum.Parse(typeof(KeyCode), name);
    }

    private bool GetPadButtonDown(PadButton button)
    {
        if (!IsPadConnected()) return false;
        return Input.GetKeyDown(ButtonCode(button));
    }

    private float GetPadMove()
    {
        if (!IsPadConnected()) return 0f;

        // Stick izquierdo: eje 1
        float stick = 0f;
        try { stick = Input.GetAxisRaw(JoystickPrefix() + " Axis 1"); } catch { stick = 0f; }
        if (Mathf.Abs(stick) > 0.15f) return stick;

        // Cruceta: en muchos mandos es el eje 5 o 6, si no está, los botones 5/6 del D-Pad
        float dpad = 0f;
        try { dpad = Input.GetAxisRaw(JoystickPrefix() + " Axis 5"); } catch { dpad = 0f; }
        if (Mathf.Abs(dpad) > 0.15f) return dpad;

        // Cruceta por botones (D-Pad izquierda/derecha = botones 5 y 6 en Xbox)
        if (Input.GetKey((KeyCode)System.Enum.Parse(typeof(KeyCode), JoystickPrefix() + "Button5"))) dpad -= 1f;
        if (Input.GetKey((KeyCode)System.Enum.Parse(typeof(KeyCode), JoystickPrefix() + "Button6"))) dpad += 1f;
        return dpad;
    }

    private bool IsPadConnected()
    {
        // Input.GetJoystickNames devuelve un nombre por mando conectado
        string[] names = Input.GetJoystickNames();
        int index = isPlayerOne ? 0 : 1;
        return names.Length > index && !string.IsNullOrEmpty(names[index]);
    }

    public static bool IsGamepadConnected(bool playerOne)
    {
        string[] names = Input.GetJoystickNames();
        int index = playerOne ? 0 : 1;
        return names.Length > index && !string.IsNullOrEmpty(names[index]);
    }
}
