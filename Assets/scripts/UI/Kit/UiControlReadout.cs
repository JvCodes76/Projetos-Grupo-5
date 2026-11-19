using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Leitura de um controle de opção em texto: slider vira "80%" e espelha o valor numa barra segmentada
/// (<see cref="UiSlant"/> com segments); toggle vira "LIGADO"/"DESLIGADO" com a cor do texto acompanhando o
/// preenchimento. Assim o valor nunca depende só de cor ou de posição (designGuideline.md §8).
/// </summary>
[AddComponentMenu("UI/Kit/Control Readout")]
[DisallowMultipleComponent]
public sealed class UiControlReadout : MonoBehaviour
{
    [Tooltip("Slider ou Toggle lido.")]
    [SerializeField] private Selectable control;

    [Tooltip("Texto do valor.")]
    [SerializeField] private TMP_Text text;

    [Tooltip("Slider: barra que espelha o valor (fill = valor normalizado).")]
    [SerializeField] private UiSlant bar;

    [Header("Toggle")]
    [SerializeField] private string onText = "LIGADO";
    [SerializeField] private string offText = "DESLIGADO";
    [SerializeField] private Color onTextColor = Color.black;
    [SerializeField] private Color offTextColor = Color.white;

    private Slider slider;
    private Toggle toggle;

    /// <summary>Configura por código (usado pelo construtor de telas).</summary>
    public void Bind(Selectable target, TMP_Text valueText, UiSlant mirrorBar, Color textOn, Color textOff)
    {
        control = target;
        text = valueText;
        bar = mirrorBar;
        onTextColor = textOn;
        offTextColor = textOff;
    }

    private void OnEnable()
    {
        slider = control as Slider;
        toggle = control as Toggle;
        if (slider != null) slider.onValueChanged.AddListener(HandleSlider);
        if (toggle != null) toggle.onValueChanged.AddListener(HandleToggle);
        Refresh();
    }

    private void OnDisable()
    {
        if (slider != null) slider.onValueChanged.RemoveListener(HandleSlider);
        if (toggle != null) toggle.onValueChanged.RemoveListener(HandleToggle);
    }

    private void HandleSlider(float _) => Refresh();

    private void HandleToggle(bool _) => Refresh();

    private void Refresh()
    {
        if (slider != null)
        {
            float value = slider.normalizedValue;
            if (bar != null) bar.Fill = value;
            if (text != null) text.text = Mathf.RoundToInt(value * 100f) + "%";
        }
        else if (toggle != null && text != null)
        {
            text.text = toggle.isOn ? onText : offText;
            text.color = toggle.isOn ? onTextColor : offTextColor;
        }
    }
}
