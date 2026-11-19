using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;

/// <summary>
/// Legenda de comandos ("[ENTER] CONFIRMAR  [ESC] VOLTAR") no canto inferior direito. Troca sozinha o texto das teclas
/// entre teclado e gamepad conforme o último dispositivo usado; entrada sem texto para o dispositivo atual some (ex.:
/// "1 2 3" só existe no teclado). No gamepad, {sul} e {leste} viram A/B (Xbox e genéricos) ou X/O (PlayStation).
/// A detecção é compartilhada por todas as legendas e roda uma vez por frame.
/// </summary>
[AddComponentMenu("UI/Kit/Prompt Bar")]
[DisallowMultipleComponent]
public sealed class UiPromptBar : MonoBehaviour
{
    public const string South = "{sul}";
    public const string East = "{leste}";

    [Serializable]
    public sealed class Entry
    {
        [Tooltip("Objeto da entrada (chip + verbo); desligado quando não há tecla para o dispositivo atual.")]
        public GameObject root;

        [Tooltip("Texto dentro do chip da tecla.")]
        public TMP_Text key;

        [Tooltip("Tecla no teclado (vazio = some no teclado).")]
        public string keyboard;

        [Tooltip("Botão no gamepad (vazio = some no gamepad). Aceita {sul} e {leste}.")]
        public string gamepad;
    }

    private enum Device
    {
        Keyboard,
        Gamepad,
        PlayStation,
    }

    [SerializeField] private Entry[] entries = new Entry[0];

    private static Device current = Device.Keyboard;
    private static bool initialized;
    private static int checkedFrame = -1;

    private bool applied;
    private Device appliedDevice;

    /// <summary>Configura por código (usado pelo construtor de telas).</summary>
    public void SetEntries(Entry[] items)
    {
        entries = items ?? new Entry[0];
        applied = false;
    }

    private void OnEnable()
    {
        applied = false;
        Detect();
        Apply();
    }

    private void Update()
    {
        Detect();
        if (!applied || appliedDevice != current) Apply();
    }

    private static void Detect()
    {
        if (checkedFrame == Time.frameCount) return;
        checkedFrame = Time.frameCount;

        if (!initialized)
        {
            initialized = true;
            if (Gamepad.current != null && Keyboard.current == null) current = PadKind(Gamepad.current);
        }

        Gamepad pad = Gamepad.current;
        if (pad != null && PadActive(pad))
        {
            current = PadKind(pad);
            return;
        }

        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        if ((keyboard != null && keyboard.anyKey.wasPressedThisFrame) ||
            (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.delta.ReadValue().sqrMagnitude > 9f)))
        {
            current = Device.Keyboard;
        }
    }

    private static bool PadActive(Gamepad pad)
    {
        return pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame ||
               pad.buttonNorth.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame ||
               pad.startButton.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame ||
               pad.dpad.ReadValue().sqrMagnitude > 0.25f || pad.leftStick.ReadValue().sqrMagnitude > 0.25f;
    }

    private static Device PadKind(Gamepad pad)
    {
        return pad is DualShockGamepad ? Device.PlayStation : Device.Gamepad;
    }

    private void Apply()
    {
        applied = true;
        appliedDevice = current;

        foreach (Entry entry in entries)
        {
            if (entry == null) continue;
            string text = current == Device.Keyboard ? entry.keyboard : Glyphs(entry.gamepad, current);
            bool visible = !string.IsNullOrEmpty(text);
            if (entry.root != null) entry.root.SetActive(visible);
            if (visible && entry.key != null) entry.key.text = text;
        }
    }

    private static string Glyphs(string text, Device device)
    {
        if (string.IsNullOrEmpty(text)) return text;
        bool ps = device == Device.PlayStation;
        return text.Replace(South, ps ? "X" : "A").Replace(East, ps ? "O" : "B");
    }
}
