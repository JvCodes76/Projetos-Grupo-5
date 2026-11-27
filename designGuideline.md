# Design Guideline — UI do Cyber Delivery

Este documento define como toda tela nova (e toda mudança numa tela existente) deve ser feita para manter o padrão
visual do jogo. Ele vale para menus, HUD, telas da run, painéis de opção e qualquer UI futura (pausa, loja, galeria...).

**Fonte da verdade:** o asset `Assets/UI/UiTheme.asset` (cores, fontes, tamanhos, forma, movimento) e o construtor
`Assets/scripts/Editor/UI/UiBuilder*.cs`. Nenhuma tela é montada à mão no Editor: ela é descrita em código no
construtor e gerada por **Tools → UI → Reconstruir tudo**. Mudou o tema? Reconstrua; todas as telas acompanham.

---

## 1. Direção visual

**Pop impresso sobre neon.** A arte do jogo é uma cidade cyberpunk em pixel art (magenta, ciano, amarelo sobre azul
noite). A UI é a camada "impressa" por cima: tipografia gigante, blocos chapados cortados em diagonal, sombras duras
deslocadas como impressão fora de registro, retícula (halftone), raios de quadrinho e fita de isolamento.

O que tiramos de cada referência:

| Referência | O que entra no jogo | O que **não** entra |
|---|---|---|
| Persona 3 Reload (menu) | Itens de menu como **palavras grandes em cascata diagonal**, sem caixa; o item selecionado ganha um **estilhaço** claro atrás e inverte a cor; legenda de comandos no canto inferior direito; palavra gigante vertical na borda | Fundo aquático, retratos do grupo |
| Metaphor: ReFantazio (menu) | **Camadas de tipo**: a mesma palavra repetida em contorno, maior e deslocada, atrás do título | Fontes serifadas, colagem pintada atrás do texto |
| Spider-Verse (tela de personagem / gacha) | **Retícula**, **estrela de quadrinho** como carimbo da nota, **fita de isolamento**, botões inclinados com sombra dura, número gigante como herói da tela | Grafite manuscrito, texto inglês |
| Pôster pop (créditos amarelo/roxo) | **Raios** saindo de um ponto focal, **duotone** chapado, palavra empilhada e girada | Fundo amarelo de tela cheia (cansa e briga com o jogo) |

Resumo em uma frase para quem for criar uma tela: *palavra grande, fora do eixo, chapada, com sombra dura e
textura só no fundo.*

---

## 2. Princípios

1. **A tipografia é a interface.** O título e os itens são o elemento gráfico principal. Caixas existem para dar
   contraste ao texto, não para enfeitar.
2. **Um eixo por tela.** Tudo que é "manchete" numa tela compartilha a mesma inclinação (o `tilt`). Nada fica torto
   por acaso: ou está no eixo da tela, ou está reto.
3. **Contraste antes de cor.** Toda informação é legível em escala de cinza. A cor aponta o que importa; nunca é o
   único sinal (ver §8).
4. **Seleção é um evento.** O item em foco inverte as cores, cresce, avança e ganha o estilhaço. Dá para saber qual
   item está selecionado olhando de longe, de relance, em qualquer fundo.
5. **Barulho na moldura, calma no dado.** Retícula, raios, fita e palavra-fantasma ficam nas camadas de fundo e nas
   bordas. Atrás de texto pequeno (corpo, legenda, números de HUD) só cor chapada.
6. **HUD silencioso, menu barulhento.** Durante a fase a UI some do caminho: sem textura, sem movimento contínuo.
   Fora da fase (menus, resultado, upgrades) a UI pode gritar.
7. **Controle primeiro.** Toda tela funciona só com gamepad e só com teclado. O mouse é um atalho, não o caminho.

---

## 3. Tokens

Todos os valores abaixo vivem no `UiTheme`. No código do construtor use sempre `Theme.<token>`; **nunca escreva uma
cor, fonte ou tamanho de fonte literal**.

### 3.1 Cores

| Token | Hex | Papel | Texto em cima |
|---|---|---|---|
| `ink` | `#0C0A1A` | Blocos de base, placas, sombra de texto | `paper`, `accent`, `accentAlt`, `highlight` |
| `paper` | `#F6F2EA` | Faixas de manchete, estilhaço de seleção, placa selecionada | `ink` |
| `ground` | `#1E0E4A` | Chão das telas cheias (cunha do menu, janelas) | `paper`, `accentAlt` |
| `groundLight` | `#3D1A94` | Retícula, raios e palavra-fantasma sobre o `ground` | — (decoração) |
| `accent` | `#FF2E88` | Seleção, sombra dura de destaque, alerta | `ink` (ver exceção) |
| `accentAlt` | `#19E3FF` | Informação, progresso, valores "ligado" | `ink` |
| `highlight` | `#FFE600` | Metas, vitória, a única coisa "dourada" da tela | `ink` |
| `dim` | `ground` a 72 % | Véu atrás das telas que cobrem o jogo. **Translúcido**: a fase continua aparecendo por trás | — |

Regras de cor:

- **Proporção 60/30/10:** ~60 % `ground`/`ink`, ~30 % `paper`, ~10 % destaques. Se a tela parece um arco-íris,
  tem destaque demais.
- **No máximo dois destaques "altos" por tela** (`accent` + um entre `accentAlt` e `highlight`). O `highlight` marca
  uma coisa só: a meta, a vitória, a nota.
- **Texto sobre `accent`, `accentAlt` ou `highlight` é sempre `ink`.** Exceção única: texto de exibição ≥ 96 px
  pode ser `paper` sobre `accent` se tiver a sombra dura `ink` (material *Display Shadow*) — contraste 3,1:1, o
  mínimo para texto grande.
- Contrastes de referência (WCAG): `paper`/`ink` 17:1 · `paper`/`ground` 15,5:1 · `ink`/`accentAlt` 12,5:1 ·
  `ink`/`highlight` 15:1 · `ink`/`accent` 5,6:1 · `accent`/`ground` 4,9:1.
- Sem degradê. O único "degradê" permitido é a rampa de tamanho da retícula.
- **O véu não esconde a fase.** Telas que cobrem o jogo usam o `dim` translúcido; raios a 35 % e retícula a 60 % por
  cima dele. Quem precisa de calma para texto pequeno ganha uma placa própria (`ground` a 85 %), não um véu opaco.
  Contraste vem da placa atrás do texto, nunca de apagar o jogo inteiro.
- Cores de raridade vêm dos assets de raridade (`RarityDefinition.Color`) e só aparecem nas cartas.

### 3.2 Tipografia

| Papel | Fonte | Uso |
|---|---|---|
| `displayFont` | Anton | Títulos, itens de menu, números, botões. Em **itálico** (inclinação = `slant`) nos itens em cascata e títulos |
| `punchFont` | Bangers | Gritos de no máximo duas palavras: letra da nota, "VITÓRIA!", carimbos, texto da fita. Se faltar glifo (acentos), o construtor cai para a Anton sozinho |
| `bodyFont` | Oswald Bold | Descrições, rótulos de painel, legenda de comandos |
| `logoFont` | ModernCosmo | **Só** o nome do jogo, sempre com o material `logoMaterial` (face sólida; o material original da fonte é contorno verde com brilho, fora da paleta) |

Escala (px na referência 1920×1080; o `CanvasScaler` escala o resto):

| Token | px | Uso típico |
|---|---|---|
| `sizeHero` | 200 | Tempo no resultado, título de fim de run |
| `sizeTitle` | 120 | Título de tela |
| `sizeItem` | 92 | Itens de menu em cascata, cronômetro do HUD |
| `sizeHeading` | 60 | Rótulos de opção, botões, nome de carta |
| `sizeLabel` | 38 | Chips, etiquetas, fase no HUD |
| `sizeBody` | 30 | Descrições |
| `sizeCaption` | 24 | Legenda de comandos, dicas, seed |

Regras de texto:

- **Mínimo absoluto: 22 px** (auto-size incluso). Nada menor que isso aparece em tela.
- **Caixa alta** em tudo que é display e em botões. Escreva a string já em caixa alta no código
  (`"CONFIGURAÇÕES"`), não dependa só do estilo do TMP: testes e leitores de tela leem o texto cru.
- Corpo (descrições) em caixa normal.
- **Números que mudam** (cronômetro, contadores) usam `<mspace>` (`digitWidthEm`) para não tremer.
- Tempo sempre no formato `00:00.0` (`TimeFormat.Format`).
- Texto de exibição sobre arte ou retícula usa o material *Display Shadow* (sombra dura `ink`).
- Texto longo e variável (nomes de fase, de upgrade) tem `AutoSize` com mínimo explícito ≥ 22 px.

### 3.3 Forma

| Token | Valor | Regra |
|---|---|---|
| `slant` | 0,25 (≈ 14°) | Inclinação de todo bloco (`UiSlant`). Cartas usam 0,3× e janelas 0,1× |
| `tilt` | 4° | Rotação padrão das manchetes e itens. Faixas-herói usam 1,5×; HUD usa 0,5×. **Nunca passe de 8°** |
| `shadowOffset` | (10, −10) | Sombra dura padrão. Chips: 0,6×. Blocos-herói: 1,6×. Sempre para baixo e à direita |

- **Sem cantos arredondados, sem sombra borrada, sem glow.** A profundidade vem da sombra dura deslocada.
- Blocos de fundo (faixas, cunhas) **sangram para fora da tela**; nunca terminam a poucos px da borda.
- Toda peça é desenhada em código (`UiSlant`, `UiShard`, `UiHalftone`, `UiBurst`, `UiTape`): nítida em qualquer
  resolução, sem sprite.

### 3.4 Espaço

- Referência **1920×1080**, `CanvasScaler` em *Scale With Screen Size*, *match* 0,5 (o `ConfigureCanvas` faz isso).
- **Zona segura:** texto e controles ficam a pelo menos **96 px das laterais e 54 px do topo/base**
  (`safeX`, `safeY`). Só decoração sangra.
- **Cascata:** cada linha de uma lista avança `(+40, −112)` px em relação à anterior (`cascadeStep`).
- Âncoras: elementos de canto ancoram no canto (o HUD não usa centro + deslocamento para chegar à borda).

### 3.5 Movimento

| Token | Valor | Uso |
|---|---|---|
| `enterDuration` | 0,28 s | Entrada de cada elemento (`UiEnter`), com *overshoot* 1,4 |
| `stagger` | 0,07 s | Atraso entre elementos vizinhos de uma cascata |
| `exitDuration` | 0,18 s | Saída da tela inteira (`UiTransition`): todos os elementos juntos, acelerando |
| Fade de abertura | 0,12 s | O conjunto (véu e texturas inclusos) aparece do transparente |
| Seleção | ≈ 0,15 s | `UiSlantButton` (*sharpness* 16) |
| Deriva | ≤ 12 px, ≤ 0,15 Hz | `UiDrift`, só em decoração |

- **Toda tela tem entrada e saída.** O objeto que liga e desliga a tela tem `UiTransition`, e quem mostra ou
  esconde usa `UiTransition.SetVisible(painel, bool)` (ou `Show`/`Hide`), **nunca `SetActive`**. Mostrar liga e
  toca as entradas; esconder toca as saídas, trava a interação e só desliga no fim.
- A **saída** é mais curta que a entrada, sem cascata e sem *overshoot*: cada elemento acelera de volta para o lado
  de onde veio (só parte do caminho) enquanto some. Durante a saída a tela não aceita clique nem Cancelar.
- **Troca de cena espera a saída**: menu e configurações só carregam a próxima cena no fim da saída
  (`UiTransition.Hide(próximoPasso)`). Se o próximo passo falhar (a run não começou), a tela volta com `Show`.
- A tela inteira termina de entrar em **≤ 0,7 s**. Ninguém espera animação para poder apertar um botão.
- Elementos entram **do lado em que estão ancorados** (o que está à esquerda vem da esquerda).
- **Tempo real** sempre (`Time.unscaledDeltaTime`): telas de resultado aparecem com o jogo pausado.
- **HUD:** só entra uma vez no início da fase e pulsa no alerta de tempo. Nada se move em loop no HUD.
- **Reduzir movimento** (Configurações → Acessibilidade → Movimento da UI) é respeitado por todo o kit: entradas
  viram só *fade* curto, a deriva para, a seleção fica só com cor e uma escala pequena, o pulso do HUD desliga.
  Componente novo com animação **precisa** checar `UiMotion.Reduced`.

---

## 4. Peças do kit (`Assets/scripts/UI/Kit`)

| Componente | O que é | Quando usar |
|---|---|---|
| `UiTheme` | ScriptableObject com todos os tokens | Sempre (via construtor) |
| `UiSlant` | Paralelogramo/trapézio com sombra dura opcional; `fill` para barras e `segments` para barras segmentadas | Placas, faixas, chips, barras de progresso |
| `UiShard` | Polígono serrilhado (estilhaço) com segunda camada deslocada | Destaque do item selecionado em listas de palavras |
| `UiHalftone` | Grade de pontos com rampa de tamanho | Textura de fundo em telas cheias e em cantos de carta |
| `UiBurst` | Estrela de quadrinho (`Star`) ou raios (`Rays`) | Carimbo da nota; raios atrás do ponto focal |
| `UiTape` | Fita de isolamento: faixa com listras diagonais e vãos para texto | No máximo uma por tela, só em telas de desfecho |
| `UiSlantButton` | "Pele" de seleção de qualquer `Selectable` | Todo botão, slider, toggle e carta |
| `UiEnter` | Entrada de um elemento ao ativar; `PlayExit` faz a volta (chamado pela `UiTransition`) | Todo elemento de primeiro nível de uma tela |
| `UiTransition` | Entrada e saída da tela inteira; `SetVisible`/`IsShown` para as views | O objeto que a view liga e desliga (Panel, raiz do menu, painel de opções, moldura do minimapa) |
| `UiDrift` | Balanço contínuo e discreto | Só decoração de fundo de menu |
| `UiPromptBar` | Legenda de comandos que troca teclado ↔ gamepad pelo último dispositivo usado | Toda tela com interação |
| `UiBackAction` | Cancelar (Esc / B) chama uma ação; só o painel mais recente responde | Toda tela/painel que pode voltar |
| `UiControlReadout` | Mostra o valor de slider ("80%") e toggle ("LIGADO") em texto e espelha o slider numa barra segmentada | Linhas de opção |
| `UiMotion` | `UiMotion.Reduced` (lê a opção de acessibilidade) | Qualquer animação nova |

Peças do construtor (`UiBuilder.cs`), que combinam as de cima — **use estas em vez de recriar**:

| Peça | Resultado |
|---|---|
| `ResetPanel(view, dimmed)` | Esvazia o `Panel` da view, põe o véu `dim` (camada 1) e a `UiTransition` |
| `Transition(root)` | `UiTransition` com a duração de saída do tema, para telas que não passam pelo `ResetPanel` |
| `Backdrop(panel, raysFocus, halftoneCorner)` | Retícula a partir de um canto + (opcional) raios saindo de um ponto. Camada 2 de uma tela que cobre o jogo |
| `Halftone(...)` / `Rays(...)` | As duas texturas avulsas, quando o `Backdrop` não serve |
| `Wedge(parent, width)` | Cunha de `ground` com filete `accent` e retícula na esquerda dos menus |
| `GhostWord(parent, word, anchor, position, size, vertical)` | Palavra gigante em contorno, a 10 % de opacidade |
| `TitleBlock(parent, text)` | Título de tela: barra `accent` sangrando da esquerda + título itálico + eco em contorno atrás |
| `TypeItem(parent, name, text, position, delay, size)` | Item de menu em cascata (palavra + estilhaço). Padrão de toda lista de navegação |
| `SkinTypeItem(root, ...)` | O mesmo visual num botão que já existe na cena (mantém o `onClick` dele) |
| `OptionRow` + `SkinSlider` / `SkinToggle` | Linha de opção: rótulo em cascata + controle à direita com o valor em texto |
| `PlateButton(root, label, size, out text)` | Botão de placa (ação de confirmação: CONTINUAR, VOLTAR AO MENU) |
| `Chip(parent, name, text, plate, ink, height, size)` | Etiqueta pequena (ALVO, LIMITE, NOTA, MAPA). Devolve o texto; a placa é o pai |
| `Stamp(parent, name, color, size)` | Estrela de quadrinho com sombra dura (a letra vai por cima) |
| `Tape(parent, text, band, stripes, ink, position, width, height, angle)` | Fita com o texto repetido nos vãos |
| `Echo(text, color, offset)` | Cópia deslocada de um texto como sombra colorida (efeito fora de registro) |
| `OptionsPanel<T>(...)` | Painel de opções em runtime (véu, janela, título, legenda, Esc fecha) |
| `PromptBar(parent, PromptConfirm, PromptBack, ...)` | Legenda de comandos no canto inferior direito |
| `BackAction(host, action)` | Liga Esc / B a uma ação persistente enquanto `host` estiver ativo |
| `Cascade(index, origin)` / `Stagger(index)` | Posição e atraso da linha `index` de uma lista |

---

## 5. Camadas de uma tela

Toda tela segue a mesma pilha, de trás para frente. Pular camadas é permitido; trocar a ordem, não.

```
6  Legenda de comandos (PromptBar)           canto inferior direito, sempre por cima
5  Seleção (estilhaço, placa clara)           só no item em foco
4  Conteúdo (títulos, itens, números, cartas) dentro da zona segura
3  Estrutura (cunha, faixas, placas)          pode sangrar
2  Textura (retícula, raios, fita, fantasma)  nunca atrás de texto pequeno
1  Véu / chão (dim ou ground)                 bloqueia cliques no que está atrás
0  Jogo ou arte de fundo
```

---

## 6. Padrões de tela

Cinco padrões cobrem todas as telas atuais. Tela nova começa escolhendo um deles.

### 6.1 Menu em cascata (Menu principal, Configurações, futura Pausa)

```
┌──────────────────────────────────────────────────────────┐
│C ╲ CYBER                                                 │
│Y  ╲  DELIVERY                         (arte do jogo)     │
│B   ╲                                                     │
│E  ▓▓NOVO JOGO▓▓ ← selecionado: estilhaço + tinta         │
│R      CONFIGURAÇÕES                                      │
│         SAIR    ╲                                        │
│                  ╲                    [ENTER] CONFIRMAR  │
└──────────────────────────────────────────────────────────┘
```

- Cunha `ground` na esquerda (≈ 45–60 % da largura) com filete `accent`, retícula `groundLight` subindo da base.
- Palavra-fantasma vertical na borda esquerda.
- Itens com `TypeItem`, cascata com `cascadeStep`, entrada em escada (`stagger`).
- O primeiro item é o `firstSelectedGameObject` do EventSystem.
- Linhas de opção (slider, toggle) usam o mesmo `TypeItem` como rótulo; o controle fica à direita do rótulo.

### 6.2 Manchete + carimbo (Resultado da fase)

- Véu `dim`, raios `groundLight` saindo do carimbo, retícula num canto.
- Faixa `paper` atravessando a tela no eixo `tilt × 1,5`, com o dado-herói (tempo) em `sizeHero` `ink`.
- Chips de contexto (ALVO em `highlight`, LIMITE em `ink`) sob o dado.
- Carimbo (`Stamp`) girado contra o eixo da faixa, entra "batendo" (escala 2,4 → 1).
- Ação de avançar: `PlateButton` no canto inferior direito, acima da legenda.

### 6.3 Escolha em cartas (Upgrades)

- Véu `dim`, retícula num canto, `TitleBlock` no topo esquerdo.
- Cartas lado a lado (máx. 3), entrada em cascata de baixo para cima.
- Carta: placa `ink` com sombra na cor da raridade, faixa de raridade no topo, retícula da raridade no canto,
  número da tecla gigante e apagado ao fundo, nome em display, descrição em corpo.
- Selecionada: sobe, cresce, ganha moldura `paper` e barra `accent` na base.
- Atalhos numéricos (1, 2, 3) aparecem na legenda só para teclado.

### 6.4 Desfecho (Fim de run)

- Véu `dim`, raios, **fita** cruzando atrás da manchete; o corpo (texto pequeno) sobre uma placa `ground` a 85 %.
- Faixa `ink` com o título no tom do desfecho (vitória `highlight`, derrota `accent`) e o motivo numa placa `paper`.
- Corpo em duas colunas: resumo e fases à esquerda; upgrades à direita.

### 6.5 HUD (durante a fase)

```
┌──────────────────────────────────────────────────────────┐
│▓FASE 1 · 1/3▓      ▓▓ 00:08.4 / 00:20.0 ▓▓     ┌──────┐  │
│▒PULO DUPLO · DASH▒  ▮▮▮▮▮▮▮▮▯▯▯▯▯▯▯ [ALVO 00:12]│ mapa │  │
│                                                └──────┘  │
│                       (jogo livre)                       │
└──────────────────────────────────────────────────────────┘
```

- Só a faixa de cima é usada; o resto da tela é do jogo. Fase à esquerda, cronômetro no centro, minimapa à direita
  (prefab `Minimap` das fases, com moldura `ink`, sombra `accent` e etiqueta MAPA).
- Sem retícula, sem raios, sem deriva. Placas chapadas com texto `paper`.
- Alerta de tempo (≤ 5 s): a placa do cronômetro vira `accent`, o texto vira `ink`, a barra vira `accent` e o
  bloco pulsa. A troca é de **luminância** (escuro → claro), não só de matiz.

### 6.6 Painel de opções (Controles, Acessibilidade)

- Véu `dim` em tela cheia; janela `ground` com sombra `accent`; título como etiqueta `accent`.
- Linhas montadas em runtime pelo `MenuUi` com o `MenuStyle` configurado pelo construtor.
- Células: placa `ink`; selecionada vira placa `paper` com texto `ink`.
- **Voltar** (botão e Esc/B) devolve a seleção ao botão que abriu o painel.

---

## 7. Navegação e entrada

- **Todo `Selectable` tem uma pele `UiSlantButton`** e `Transition = None`. Não use o *Color Tint* da Unity.
- **Mouse em cima = selecionado.** Só existe um cursor na tela; clicar e apertar Enter/A fazem a mesma coisa.
- **Primeiro selecionado:** toda tela define o item inicial (EventSystem `firstSelectedGameObject` nas cenas, ou
  `SetSelectedGameObject` na view ao abrir). Nenhuma tela abre sem foco.
- **Navegação automática** da Unity resolve listas em cascata e cartas em linha. Se a tela tiver grade irregular,
  configure `Navigation.Explicit` — teste cada direção, sem becos sem saída.
- **Cancelar = voltar.** Esc / B (ação *Cancel* do `InputSystemUIInputModule`) sempre volta um nível, via
  `UiBackAction`. Telas de decisão obrigatória (resultado, upgrade, fim de run) não têm voltar.
- **Legenda de comandos** em toda tela interativa, no canto inferior direito, com o verbo da ação
  ("CONFIRMAR", "VOLTAR", "ESCOLHER"). Ela troca sozinha entre teclado e gamepad pelo último dispositivo usado.
- Ao fechar um painel, a seleção volta para quem o abriu.

---

## 8. Acessibilidade (obrigatório)

- **Nunca só cor.** Nota = letra + cor; raridade = nome + cor; alerta = luminância + pulso + cor; toggle = texto
  "LIGADO/DESLIGADO" + preenchimento.
- **Tamanho mínimo 22 px**, contraste mínimo 4,5:1 para texto até 60 px e 3:1 acima disso (ver §3.1).
- **Reduzir movimento** (§3.5) e **reduzir flashes** (já existente) são respeitados por toda tela nova.
- Nada pisca mais de 3 vezes por segundo.
- Alvos de clique ≥ 44 px de altura na referência (linhas de opção ≈ 70 px; células dos painéis ≈ 47 px).
- Todo texto de HUD fica sobre placa chapada (nunca direto sobre o jogo).

---

## 9. Texto da interface

- Português do Brasil, verbos no infinitivo nos botões: **CONTINUAR**, **VOLTAR AO MENU**, **RESTAURAR PADRÃO**.
- Uma palavra quando der; no máximo três em botão.
- Sem pontuação em botão e item de menu. Exclamação só no grito de vitória.
- Separador de dados: ` · ` (ponto médio com espaços). Multiplicador: `×2`. Porcentagem: `80%` nos sliders
  (as opções antigas de acessibilidade mantêm `50 %` por compatibilidade com os testes).

---

## 10. Como criar uma tela nova

1. **Escolha o padrão** da §6 e desenhe a pilha de camadas (§5) num rascunho.
2. **A view (lógica)** fica em `Assets/scripts/UI/...`: só ouve e emite eventos do Event Bus, mostra e esconde o
   filho `Panel` com `UiTransition.SetVisible(panel, bool)` (no `Awake`, o `SetActive(false)` inicial pode ser
   direto) e expõe campos `[SerializeField]` para os textos e gráficos que muda. Para saber se a tela está aberta,
   `UiTransition.IsShown(panel)` (uma tela saindo não conta). A view **não** cria visual e não guarda cor do tema
   "na mão" (cores que ela troca são campos preenchidos pelo construtor).
3. **O visual** é um método `BuildXxx(view)` num `UiBuilder.<Area>.cs`, usando as peças da §4:

```csharp
// Exemplo: uma tela de pausa (padrão 6.1 dentro de uma tela que cobre o jogo).
private static void BuildPause(PauseView view)
{
    RectTransform panel = ResetPanel(view, true);
    Backdrop(panel, null, BottomLeft);
    GhostWord(panel, "PAUSA", MidLeft, new Vector2(70f, 0f), 260f, true);
    TitleBlock(panel, "PAUSA");

    var origin = new Vector2(Theme.safeX + 40f, 150f);
    Button resume = TypeItem(panel, "ResumeItem", "CONTINUAR", Cascade(0, origin), Stagger(0));
    Button settings = TypeItem(panel, "SettingsItem", "CONFIGURAÇÕES", Cascade(1, origin), Stagger(1));
    Button quit = TypeItem(panel, "QuitItem", "SAIR DA RUN", Cascade(2, origin), Stagger(2));

    PromptBar(panel, PromptConfirm, PromptBack);
    BackAction(panel.gameObject, view.Resume);   // método público da view

    SetRef(view, "resumeButton", resume);
    // ... a view seleciona `resume` ao abrir (EventSystem.SetSelectedGameObject)
}
```

4. Registre a tela em `RebuildAll` (e em `UiPreview.CaptureAll` para gerar a prévia).
5. Rode **Tools → UI → Reconstruir tudo** e depois **Tools → UI → Capturar prévias**; confira os JPGs em
   `Temp/UiPreview` contra o checklist abaixo.
6. Teste com **só teclado**, **só gamepad** e com **Reduzir movimento** ligado.

Linha de comando, com o Editor fechado (o Unity apaga a pasta `Temp` ao sair, então passe outra pasta em
`-previewDir`):

```bash
"C:/Program Files/Unity/Hub/Editor/6000.1.7f1/Editor/Unity.exe" -batchmode -projectPath . -executeMethod UiPreview.RebuildAndCapture -previewDir Logs/UiPreview -quit -logFile Logs/ui-build.log
```

**Contratos que os testes usam** (não renomeie sem atualizar `SettingsMenuTests`): os botões CONTROLES,
ACESSIBILIDADE, VOLTAR e RESTAURAR PADRÃO têm exatamente esses textos; os painéis se chamam `RebindingPanel` e
`FeedbackOptionsPanel` e têm a janela em `Janela/Fundo`; cada linha do painel é um `HorizontalLayoutGroup` com o
rótulo como primeiro filho; o texto de um botão é o primeiro `TMP_Text` dentro dele.

---

## 11. Checklist de revisão

- [ ] Nenhuma cor, fonte ou tamanho literal no construtor: tudo vem de `Theme`.
- [ ] Texto e controles dentro da zona segura (96 × 54 px); só decoração sangra.
- [ ] Um eixo de inclinação por tela; nada passa de 8°.
- [ ] Texto sobre `accent`/`accentAlt`/`highlight` é `ink` (salvo a exceção de display ≥ 96 px).
- [ ] Nenhum texto abaixo de 22 px, inclusive com auto-size.
- [ ] Textura (retícula, raios, fita) não fica atrás de texto pequeno; HUD sem textura.
- [ ] Toda informação tem um sinal além da cor.
- [ ] Todo `Selectable` tem `UiSlantButton` e `Transition = None`; a tela abre com foco.
- [ ] Esc/B volta (quando a tela permite voltar) e devolve a seleção a quem abriu.
- [ ] Legenda de comandos presente e correta nos dois dispositivos.
- [ ] Entrada completa em ≤ 0,7 s; com Reduzir movimento, só *fade*.
- [ ] A tela abre **e fecha** animada (`UiTransition`); nenhuma tela some com `SetActive(false)`.
- [ ] O véu deixa a fase visível; texto pequeno tem placa própria.
- [ ] Prévia capturada e conferida.

---

## 12. Não faça

- Botão da Unity com sprite padrão e *Color Tint*.
- Cantos arredondados, sombra borrada, glow, degradê, bisel.
- Fundo amarelo ou magenta de tela cheia.
- Mais de uma fita por tela, ou fita no HUD.
- Logo do jogo fora da tela de título.
- Animação contínua no HUD, parallax em menu, tremor na UI.
- Texto `paper` sobre `accentAlt` ou `highlight`.
- Montar ou ajustar tela à mão no Editor: a próxima reconstrução apaga.
- Ligar ou desligar uma tela com `SetActive` (ela aparece ou some sem animação).
- Véu opaco sobre a fase.
