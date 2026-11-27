using TMPro;
using UnityEngine;

/// <summary>
/// Tema da UI: fontes, cores, escala de texto, forma e movimento usados pelo construtor de telas (Tools → UI →
/// Reconstruir tudo). Para mudar a cara do jogo todo, edite o asset Assets/UI/UiTheme e reconstrua; nenhuma tela guarda
/// cor, fonte ou tamanho "na mão". As regras de uso de cada token estão no designGuideline.md (raiz do projeto).
///
/// Linguagem visual: pop impresso sobre neon. Tipografia pesada em caixa alta, blocos chapados cortados em diagonal,
/// sombras duras deslocadas, retícula e raios só no fundo. Contraste alto primeiro; a cor entra para apontar o que
/// importa.
/// </summary>
[CreateAssetMenu(menuName = "Roguelike/UI Theme", fileName = "UiTheme")]
public sealed class UiTheme : ScriptableObject
{
    /// <summary>Versão dos valores padrão. O construtor migra assets antigos uma vez (ver UiBuilder.EnsureTheme).</summary>
    public const int CurrentVersion = 3;

    [HideInInspector] public int version;

    [Header("Fontes")]
    [Tooltip("Títulos, itens de menu, números e botões: pesada e condensada.")]
    public TMP_FontAsset displayFont;

    [Tooltip("Gritos curtos (nota, VITÓRIA!, carimbos, fita). Sem o glifo, o construtor usa a displayFont.")]
    public TMP_FontAsset punchFont;

    [Tooltip("Textos corridos, rótulos de painel e legenda de comandos.")]
    public TMP_FontAsset bodyFont;

    [Tooltip("Nome do jogo na tela de título (e só lá).")]
    public TMP_FontAsset logoFont;

    [Tooltip("displayFont com sombra dura deslocada (gerada pelo construtor). Para display sobre arte ou retícula.")]
    public Material displayShadowMaterial;

    [Tooltip("displayFont só em contorno (gerada pelo construtor). Para a palavra-fantasma e os ecos de título.")]
    public Material displayOutlineMaterial;

    [Tooltip("logoFont com face sólida, sem contorno nem brilho (gerada pelo construtor; o material original da fonte fica intacto).")]
    public Material logoMaterial;

    [Header("Cores")]
    [Tooltip("Preto da UI: placas e texto sobre claro.")]
    public Color ink = new Color32(0x0C, 0x0A, 0x1A, 0xFF);

    [Tooltip("Branco de impressão: faixas de manchete, estilhaço de seleção e texto sobre escuro.")]
    public Color paper = new Color32(0xF6, 0xF2, 0xEA, 0xFF);

    [Tooltip("Chão das telas cheias: cunha do menu, janelas.")]
    public Color ground = new Color32(0x1E, 0x0E, 0x4A, 0xFF);

    [Tooltip("Retícula, raios e palavra-fantasma sobre o chão.")]
    public Color groundLight = new Color32(0x3D, 0x1A, 0x94, 0xFF);

    [Tooltip("Destaque principal: seleção, sombras duras, alerta. Texto em cima: ink.")]
    public Color accent = new Color32(0xFF, 0x2E, 0x88, 0xFF);

    [Tooltip("Destaque secundário: informação, progresso, valores ligados. Texto em cima: ink.")]
    public Color accentAlt = new Color32(0x19, 0xE3, 0xFF, 0xFF);

    [Tooltip("Metas e vitória: a única coisa \"dourada\" da tela. Texto em cima: ink.")]
    public Color highlight = new Color32(0xFF, 0xE6, 0x00, 0xFF);

    [Tooltip("Véu atrás das telas que cobrem o jogo: translúcido, a fase continua aparecendo por trás.")]
    public Color dim = new Color32(0x1E, 0x0E, 0x4A, 0xB8);

    [Header("Tipografia (px na referência 1920×1080)")]
    [Tooltip("Dado-herói: tempo no resultado, título de fim de run.")]
    public float sizeHero = 200f;

    [Tooltip("Título de tela.")]
    public float sizeTitle = 120f;

    [Tooltip("Itens de menu em cascata, cronômetro do HUD.")]
    public float sizeItem = 92f;

    [Tooltip("Rótulos de opção, botões, nome de carta.")]
    public float sizeHeading = 60f;

    [Tooltip("Chips, etiquetas, fase no HUD.")]
    public float sizeLabel = 38f;

    [Tooltip("Descrições.")]
    public float sizeBody = 30f;

    [Tooltip("Legenda de comandos, dicas.")]
    public float sizeCaption = 24f;

    [Tooltip("Piso absoluto: nenhum texto (nem com auto-size) fica abaixo disto.")]
    public float sizeMin = 22f;

    [Header("Forma")]
    [Tooltip("Inclinação dos blocos: avanço horizontal do topo como fração da altura (0,25 ≈ 14°). Também é a inclinação do itálico da displayFont.")]
    [Range(0f, 0.6f)] public float slant = 0.25f;

    [Tooltip("Rotação padrão das manchetes e itens (graus; positivo sobe para a direita). Nunca passe de 8°.")]
    [Range(-8f, 8f)] public float tilt = 4f;

    [Tooltip("Deslocamento padrão da sombra dura (px).")]
    public Vector2 shadowOffset = new Vector2(10f, -10f);

    [Header("Espaço")]
    [Tooltip("Margem lateral da zona segura (px). Texto e controles ficam dentro; só decoração sangra.")]
    public float safeX = 96f;

    [Tooltip("Margem de topo/base da zona segura (px).")]
    public float safeY = 54f;

    [Tooltip("Avanço de uma linha para a próxima numa lista em cascata (px).")]
    public Vector2 cascadeStep = new Vector2(40f, -112f);

    [Header("Movimento")]
    [Tooltip("Duração da entrada de cada elemento (s).")]
    [Range(0.1f, 0.4f)] public float enterDuration = 0.28f;

    [Tooltip("Atraso entre elementos vizinhos de uma cascata (s).")]
    [Range(0f, 0.15f)] public float stagger = 0.07f;

    [Tooltip("Duração da saída de uma tela (s). Mais curta que a entrada: quem sai não segura o jogador.")]
    [Range(0.05f, 0.4f)] public float exitDuration = 0.18f;

    /// <summary>
    /// Leva um asset de versão anterior para a atual: da 1 restaura tudo; da 2 só troca o véu (que ficou translúcido),
    /// preservando o resto do que tiver sido ajustado no asset.
    /// </summary>
    public void Migrate()
    {
        if (version < 2)
        {
            ResetTokens();
            return;
        }

        var defaults = CreateInstance<UiTheme>();
        if (version < 3) dim = defaults.dim;
        DestroyImmediate(defaults);
        version = CurrentVersion;
    }

    /// <summary>Restaura os valores padrão desta versão do guideline (usado na migração de assets antigos).</summary>
    public void ResetTokens()
    {
        var defaults = CreateInstance<UiTheme>();
        ink = defaults.ink;
        paper = defaults.paper;
        ground = defaults.ground;
        groundLight = defaults.groundLight;
        accent = defaults.accent;
        accentAlt = defaults.accentAlt;
        highlight = defaults.highlight;
        dim = defaults.dim;
        sizeHero = defaults.sizeHero;
        sizeTitle = defaults.sizeTitle;
        sizeItem = defaults.sizeItem;
        sizeHeading = defaults.sizeHeading;
        sizeLabel = defaults.sizeLabel;
        sizeBody = defaults.sizeBody;
        sizeCaption = defaults.sizeCaption;
        sizeMin = defaults.sizeMin;
        slant = defaults.slant;
        tilt = defaults.tilt;
        shadowOffset = defaults.shadowOffset;
        safeX = defaults.safeX;
        safeY = defaults.safeY;
        cascadeStep = defaults.cascadeStep;
        enterDuration = defaults.enterDuration;
        stagger = defaults.stagger;
        exitDuration = defaults.exitDuration;
        version = CurrentVersion;
        DestroyImmediate(defaults);
    }
}
