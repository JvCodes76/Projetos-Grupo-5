using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

/// <summary>
/// "Voltar" pelo Cancelar da UI (Esc no teclado, B/○ no gamepad — a ação Cancel do InputSystemUIInputModule).
/// Só o componente ativado mais recentemente responde: com um painel aberto por cima da tela, o Cancelar fecha o
/// painel, não a tela. No máximo uma ação por frame, para fechar o painel não voltar também a tela de baixo.
/// </summary>
[AddComponentMenu("UI/Kit/Back Action")]
[DisallowMultipleComponent]
public sealed class UiBackAction : MonoBehaviour
{
    [Tooltip("O que acontece ao apertar Cancelar (ex.: SettingsBack.Back, RebindingPanel.Close).")]
    [SerializeField] private UnityEvent onBack = new UnityEvent();

    private static readonly List<UiBackAction> Active = new List<UiBackAction>();
    private static int handledFrame = -1;

    public UnityEvent OnBack => onBack;

    private void OnEnable()
    {
        Active.Remove(this);
        Active.Add(this);
    }

    private void OnDisable()
    {
        Active.Remove(this);
    }

    private void Update()
    {
        if (Active.Count == 0 || Active[Active.Count - 1] != this) return;
        if (!UiTransition.IsShown(gameObject)) return; // já saindo: o Cancelar não age duas vezes
        if (handledFrame == Time.frameCount || !CancelPressed()) return;

        handledFrame = Time.frameCount;
        onBack.Invoke();
    }

    private static bool CancelPressed()
    {
        // Sem ?. : EventSystem é UnityEngine.Object e o operador ignoraria a checagem de objeto destruído.
        EventSystem eventSystem = EventSystem.current;
        var module = eventSystem != null ? eventSystem.currentInputModule as InputSystemUIInputModule : null;
        InputAction cancel = module != null && module.cancel != null ? module.cancel.action : null;
        if (cancel != null && cancel.enabled) return cancel.WasPressedThisFrame();

        Keyboard keyboard = Keyboard.current;
        Gamepad pad = Gamepad.current;
        return (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ||
               (pad != null && pad.buttonEast.wasPressedThisFrame);
    }
}
