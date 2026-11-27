# Levantamento de habilidades e conflitos

Data: 27/11/2026 · Branch: `refactor/roguelike` · O levantamento não alterou código nem assets. Depois dele, **C1 e C7 foram corrigidos** (marcados abaixo); as descrições desses dois itens registram o comportamento anterior.

## Como ler

| Marca | Significado |
|---|---|
| **[SIM]** | Reproduzido no Unity Editor com o `PlayerMotor` / `PlayerStats` e os assets reais, em mundo AABB montado em memória. Nada foi salvo. Não foi testado jogando nas fases. |
| **[COD]** | Concluído pela leitura do código, sem reprodução. |

Classificação: **Bug provável** (o comportamento contradiz a descrição ou a própria regra do motor), **Design** (o código faz isso de propósito ou de forma coerente, mas vale uma decisão) e **Documentação**.

> **Alcance numa run normal:** o `RunConfig` tem 3 fases e a última leva direto à vitória, então o jogador faz **no máximo 2 escolhas de upgrade por run**. Na prática só existem combinações de 1 ou 2 upgrades. As que pedem 3 ou mais estão na seção 5. Os cheats do ModMenu podem forçar outras combinações.

---

## 1. Inventário

### 1.1 Kit base (sem upgrades)

Correr, pular (altura variável, meia gravidade no ápice), coyote time (0,1 s), buffer de pulo (0,1 s), queda rápida segurando para baixo, correção de quina, retenção de velocidade em parede e "voltar ao spawn" segurando Restart (0,3 s).

### 1.2 Habilidades ativas e desbloqueios (8 upgrades)

| Upgrade | Raridade | Libera | Como funciona | Recarga / limite |
|---|---|---|---|---|
| Pulo Duplo | Épico | `MaxAirJumps +1` | Pulo no ar com 85% da altura; substitui a velocidade vertical | Chão, wall jump, respawn |
| Wall Jump | Épico | flag `WallJump` | Desliza (2,5 u/s) segurando contra a parede; pula a até 0,3 u dela, com vx fixa de 14 e trava de input de 0,16 s se houver direção. Recarrega os pulos aéreos | Sem limite |
| Dash | Épico | `MaxDashes +1` | 8 direções, 27 u/s por 0,15 s, freeze de 0,05 s, cooldown de 0,2 s | Chão (0,1 s após o início) ou respawn |
| Gancho | Épico | flag `GrapplingHook` | Mira livre, puxa a 20 u/s e lança a 34 u/s. Pulo ou dash cancelam | 2 usos por fase |
| Sobrecarga (requer Dash) | Épico | `MaxDashes +1` | Segunda carga; `DashRefillDelay` passa de 0,1 s para 0,45 s | Igual ao Dash |
| Lançador de Teia | Lendário | flag `WebSwing`, alcance ×1,25 (11,25 u) | Toque puxa como o gancho; segurar ao prender faz pêndulo (máx. 4 s; cima/baixo ajusta a corda). Soltar lança com momento ×1,15, mais 3 u/s se estiver subindo | 5 usos por fase |
| Asa-Delta | Lendário | flag `Glide` | Segurar pulo caindo limita a queda a 3,5 u/s | Sem limite |
| Inversor de Gravidade | Lendário | flag `GravityFlip` | Botão próprio (V / LB): inverte por 1,2 s; apertar de novo encerra | 2 usos por fase; respawn não recarrega |

### 1.3 Modificadores passivos (12 upgrades)

| Upgrade | Raridade | Stacks | Efeito | Base → teto/piso |
|---|---|---|---|---|
| Velocidade leve | Comum | 3 | `MaxSpeed ×1,08` | 10 → 13 |
| Pulo leve | Comum | 3 | `JumpHeight ×1,08` | 3,5 → 4,2 |
| Molas no Calcanhar | Comum | 2 | `JumpHorizontalBoost +1` | 4 → 6 |
| Sola Aderente | Comum | 1 | `TurnRate ×1,4`, `BrakeRate ×1,4` | 1 → faixa 0,3–2 |
| Velocidade grande | Raro | 2 | `MaxSpeed ×1,2` | 10 → 13 |
| Pulo grande | Raro | 2 | `JumpHeight ×1,2` | 3,5 → 4,2 |
| Bota de Chumbo | Raro | 1 | `FallSpeed ×1,3`, `AirControl ×0,85` | 1 → 1,5 |
| Embalo | Raro | 2 | `OverspeedDecay ×0,7` | 40 → piso 20 |
| Relógio de Bolso | Raro | 3 | `TimeLimitBonus +5 s` | sem teto |
| Tênis de Rodinha | Épico | 1 | Velocidade ×1,15, aceleração ×1,25, virada ×0,5, frenagem ×0,4 | aceleração 100 → 130 |
| Pé de Pato | Épico | 1 | `AirControl ×1,4`, `JumpHeight ×0,9` | 1 → 1,5 |
| Gancho Elástico (requer Gancho **ou** Teia) | Épico | 1 | Lançamento ×1,4 (47,6, o teto exato), cooldown ×1,3 (0,65 s) | 34 → 47,6 |

Pesos de raridade, do pior ao melhor desempenho: Comum 70→25, Raro 25→40, Épico 5→25, Lendário 0→10.

### 1.4 Controles

| Ação | Teclado / mouse | Gamepad |
|---|---|---|
| Mover / vertical | WASD, setas | analógico esquerdo, D-pad |
| Pulo (também planar) | Espaço, C | A / ✕ |
| Dash | X, Shift esquerdo | X / □, RB |
| Gancho / teia | G, Z, botão esquerdo do mouse | B / ○, RT |
| Inverter gravidade | V | LB |
| Voltar ao spawn | R | Select |

Não há duas ações no mesmo controle por padrão. Ver C13 e C14.

---

## 2. Conflitos de mecânica

### C1. Wall jump ignora a gravidade invertida · [SIM] · ✅ Corrigido
**Correção:** `WallJump()` agora chama `FlipJumpVertical()` durante a inversão: vai para baixo, sem hold, e mantém o impulso para longe da parede. Teste: `WallTests.WallJump_WithGravityFlipped_GoesDownWithoutHold`.

**Combinação:** Wall Jump + Inversor.
Os pulos do chão, coyote, aéreo e de cancelamento do gancho são espelhados por `FlipJumpVertical()`. `WallJump()` não chama essa função. Na simulação, o wall jump durante a inversão manteve a velocidade para **cima** (+10,99 u/s, com 12 ticks de hold), enquanto o pulo aéreo foi para baixo (−9,60 u/s). O mesmo botão vai para lados opostos conforme haja parede por perto.
Onde: `PlayerMotor.Walls.cs` (`WallJump`) e `PlayerMotor.Normal.cs` (`FlipJumpVertical`).

### C2. Sem deslize na parede com a gravidade invertida · [SIM] parcial · Design
**Combinação:** Wall Jump + Inversor.
`UpdateWallSlide` exige `Velocity.y <= 0`, e na inversão o jogador "cai" para cima. Empurrando a parede, a velocidade chegou a +17 u/s sem entrar em deslize. **[COD]** Depois de um pulo invertido (vy negativa), a condição pode ser satisfeita e o deslize rodar no mesmo tick que a gravidade invertida, porque o ramo da inversão não verifica `WallSlideSide`.

### C3. Aperto do Inversor é perdido durante o dash · [SIM] · Bug provável
**Combinação:** Dash + Inversor.
`TryGravityFlip` só roda no estado Normal e o botão não tem buffer, ao contrário de pulo, dash e gancho. Apertar durante o dash, ou no mesmo tick que ele, não faz nada (a carga continua em 2). **[COD]** O mesmo vale durante o puxão e o balanço, então a inversão também não pode ser encerrada nesses estados.

### C4. Tempo da inversão corre durante dash e gancho · [SIM] dash, [COD] gancho · Design
O contador caiu de 62 para 52 ticks durante um dash. Como dash e puxão não aplicam gravidade, esse tempo da carga é desperdiçado.

### C5. Pulo e inversão no mesmo tick, no chão · [SIM] · Bug provável, caso de borda
A inversão ativa primeiro, mas `Grounded` ainda é verdadeiro. O pulo do chão é consumido já espelhado, contra o piso, e a velocidade termina o tick em 0. **[COD]** O coyote também continua armado logo após inverter no chão, e usá-lo empurra o jogador para baixo.

### C6. O "teto" não conta como chão · [SIM] · Design
Encostado no teto com a gravidade invertida, `Grounded` é falso e o pulo aéreo gasto não recarrega. **[COD]** Dash e coyote seguem a mesma regra. A descrição ("cair para cima") não diz isso.

### C7. Pulo em buffer cancela o gancho assim que ele prende · [SIM] · ✅ Corrigido
**Correção:** o buffer de pulo é descartado no momento em que a ponta prende. Só um aperto feito já preso cancela (RF-33). Um pulo apertado durante a viagem, com recurso para sair, continua saindo na hora. Teste: `GrappleTests.JumpPressedBeforeAttach_DoesNotCancelThePull`.

**Combinação:** Gancho ou Teia + pulo.
Um pulo apertado no ar, sem recurso para executá-lo, pouco antes de a ponta chegar, fica no buffer. No primeiro tick preso, `GrappleUpdate` o consome como cancelamento. Na simulação, o puxão não aconteceu, **1 dos 2 usos foi gasto** e o jogador ganhou um pulo vertical com força de pulo do chão (10,99 u/s).
Esse pulo é concedido sem gastar pulo aéreo (regra RF-33), então também funciona como um pulo extra.

### C8. Preso ao gancho, o cancelamento vence o wall jump · [COD] · Design
**Combinação:** Gancho + Wall Jump.
No estado Grapple, o pulo sempre vira `GrappleCancel`, mesmo encostado na parede. Não há impulso para longe dela nem recarga de pulos aéreos pelo wall jump. Como a âncora quase sempre é uma parede, a situação deve ser comum.

### C9. Asa-Delta disputa o botão de pulo · [COD] · Design
**Combinação:** Asa-Delta + Pulo Duplo ou Wall Jump.
- Quem continua segurando o pulo desde a subida passa a planar sozinho ao começar a cair.
- Quem soltou e aperta de novo para planar **gasta o pulo aéreo primeiro**, porque ele tem prioridade. Perto de uma parede, sai um wall jump.
- Com o pulo aéreo já gasto, o aperto para planar expira no buffer e dispara o feedback de "ação negada", mesmo com o planeio funcionando.
- Planando contra a parede, o deslize assume.

### C10. Asa-Delta anula a Bota de Chumbo durante o planeio · [SIM] · Design
O limite do planeio (3,5 u/s) não é multiplicado por `FallSpeed`. Com ou sem a bota, o planeio ficou em −3,5; a queda normal passou de −17 para −22,1. Planar também vence a queda rápida (para baixo). **[COD]** Ao sair do planeio, o limite de queda volta aos poucos (35 u/s², cerca de 0,4 s).

Interação menor **[SIM]**: como esse limite também vale para a subida invertida, ativar o Inversor logo após planar percorreu 6,0 u em 0,5 s, contra 6,9 u sem planeio.

### C11. Teia torna o Gancho quase redundante · [COD] · Design
As duas flags são uma ferramenta só, com usos somados (2 + 5 = 7) e o mesmo botão. A Teia já puxa com um toque, e o +25% de alcance dela vale para todos os disparos. Pegar o Gancho depois da Teia dá apenas **+2 usos**, num upgrade Épico. Com a Teia, os usos do "gancho" também permitem balançar.

### C12. Disparo do gancho perdido ao usar dash · [COD] · Design
O dash cancela o gancho inclusive durante a viagem da ponta. O uso já foi descontado no disparo e não volta.

### C13. Rebinding aceita teclas duplicadas · [COD] · Bug provável
Não encontrei verificação de conflito em `RebindService` nem no restante de `Assets/scripts/Input`. É possível colocar, por exemplo, Dash e Inversor na mesma tecla. Nesse caso o C3 faz a inversão nunca disparar quando houver dash disponível.

### C14. Gancho no B/○ com mira no analógico direito · [COD] · Design (ergonomia)
No gamepad, segurar B para balançar e mirar com o analógico direito usam o mesmo polegar. O RT é a alternativa já mapeada.

---

## 3. Conflitos entre modificadores

### M1. Um único "Pulo grande" já bate no teto · [SIM] · Bug provável de balanceamento · prioridade alta
3,5 × 1,2 = 4,2, exatamente o teto. Depois dele, o **segundo stack e os três "Pulo leve" não fazem nada**, mas continuam sendo oferecidos, porque o gerador só olha stacks, pré-requisitos e habilidades exigidas. Numa run de 2 escolhas, isso pode desperdiçar uma delas.

### M2. Teto de velocidade desperdiça stacks · [SIM] · Balanceamento
- Um "Velocidade grande" leva a 12; o segundo leva só a 13, em vez de 14,4.
- Com dois deles, velocidade já está no teto: um Tênis de Rodinha adicional (3ª escolha) só somaria aceleração e a penalidade de virada e frenagem.
- Com um "grande" mais o Tênis (alcançável), o resultado seria 13,8, cortado para 13 (calculado, [COD]).

### M3. Pé de Pato quase anula o Embalo · [SIM] · Bug provável · prioridade alta
No ar, o freio da sobrevelocidade é `OverspeedDecay × AirMultBase × AirControl`. Mais controle no ar também faz **perder o embalo mais rápido**.

| Combinação | Perda de embalo no ar (u/s²) |
|---|---|
| Base | 26 |
| Embalo | 18,2 |
| Embalo + Pé de Pato | 25,48 (quase igual à base) |
| Só Pé de Pato | 36,4 (40% pior que a base, sem aviso na descrição) |
| Embalo + Bota de Chumbo | 15,47 (a penalidade da bota vira vantagem) |

O Embalo só age enquanto a direção do movimento é mantida. Ele também vale para o excesso de velocidade do wall jump (14 contra máximo de 10 a 13).

### M4. Tênis de Rodinha + Sola Aderente · [SIM] · Design
Virada fica em 0,70 e frenagem em 0,56. A Sola compensa parte da penalidade, que é o ponto principal do Tênis. Pode ser sinergia intencional.

### M5. "Controle no ar" não afeta o balanço da teia · [COD] · Design
Pé de Pato e Bota de Chumbo usam `AirMult`; o balanço usa a constante `WebSwingAccel`. Eles só atuam no balanço quando o corpo está no chão com a corda frouxa.

### M6. Molas no Calcanhar não vale para todo pulo · [COD] · Documentação
O bônus vale para pulo do chão, coyote e cancelamento de gancho. Não vale para pulo aéreo nem wall jump, e a descrição diz "ao pular com direção". Dois stacks chegam exatamente ao teto (6), sem desperdício.

---

## 4. Descrições, interface, dados e cobertura

| # | Achado | Evidência | Tipo |
|---|---|---|---|
| D1 | **Gancho Elástico** promete que "gancho e teia lançam 40% mais rápido", mas o lançamento do **balanço** ignora o stat: 23,84 u/s com 34 ou com 47,6. O puxão por toque muda normalmente (34 → 47,6). Quem balança só recebe o cooldown maior. | [SIM] | Bug provável, prioridade alta |
| D2 | **Embalo** diz "demora 30% mais para se perder". Com freio ×0,7, a duração é **+43%**. O 2º stack bate no piso (19,6 → 20), total de +100%. | [SIM] valores | Documentação |
| D3 | O **Inversor não aparece no HUD** e não achei nenhuma view que leia `GravityFlipsLeft`. O jogador não vê as 2 cargas. Só o sprite invertido indica o estado. A Asa-Delta também não aparece na lista de habilidades. | [COD] busca no código | Bug provável de UI |
| D4 | `DashRefillOnWallJump` e `AirJumpRefillOnGrapple` estão implementadas no motor, e o PRD lista **Recarga na Parede** e **Âncora**, mas não há asset de upgrade para elas. `WallGrab` é reservada e sem uso. | [COD] | Conteúdo pendente ou doc desatualizada |
| D5 | `UpgradeOfferRequest` tem `RerollIndex`, `Avoid` e `HasLaterOffer`, e `UpgradeDefinition` tem `RequiresLaterOffer`, mas o gerador **não usa nenhum**. Os comentários descrevem como se funcionassem (e citam `RunState.OfferCount`, que não vi no `RunState`). Nenhum dos upgrades lidos depende disso hoje. | [COD] | Documentação / código incompleto |
| D6 | `MovementProfile_Default.asset` usa **gravidade 50**; o padrão no código é 110. O `MotorHarness` cria por padrão um perfil com os valores do código. Os testes de fases carregam o asset real. Os testes de motor com perfil padrão não exercitam a física do jogo. | [SIM] valor do asset, [COD] testes | Risco de teste |
| D7 | Não achei testes de **Asa-Delta** nem de **Inversor**. A Teia tem testes em `GrappleTests`. O `DataValidationTests` confere a estrutura de apenas 7 dos 20 upgrades. | [COD] | Cobertura |

---

## 5. Conflitos que a run atual não alcança

Exigem 3 ou mais escolhas. Passam a importar se a run ganhar mais fases.

- **Dois "Pulo grande" anulam a penalidade do Pé de Pato** [SIM]: 3,5 × 1,44 × 0,9 = 4,54, cortado para 4,2. O teto é aplicado no fim e absorve a penalidade. Com um só, ela funciona (3,78).
- Três "Pulo leve": o terceiro é parcialmente cortado (4,41 → 4,2) [SIM].
- Dois "Velocidade grande" + Tênis: o bônus de velocidade do Tênis some [SIM].

---

## 6. Prioridade sugerida

| Ordem | Item | Por quê |
|---|---|---|
| ✅ | C1: wall jump na gravidade invertida | Corrigido |
| ✅ | C7: buffer cancela o gancho | Corrigido |
| 3 | M1: teto do pulo | Pode desperdiçar uma das 2 escolhas da run |
| 4 | D1: Gancho Elástico no balanço | A carta promete algo que não acontece |
| 5 | D3: cargas do Inversor no HUD | Recurso limitado e invisível |
| 6 | M3: Pé de Pato × Embalo | Dois upgrades se cancelam sem aviso |
| 7 | C3 e C13: aperto perdido e teclas duplicadas | Input ignorado |

Antes de corrigir, a equipe precisa decidir se C8, C9, C10 e C11 são intencionais.

---

## 7. Escopo e limites

- **Analisado:** os 20 assets de upgrade, o `PlayerMotor` (normal, dash, parede, gancho, colisão, ciclo de vida), a resolução de stats, a geração de ofertas, o fluxo da run, o input, o HUD e as views do jogador.
- **Não feito:** jogar as fases, rodar os testes de fases e de PlayMode (após as correções, os 575 testes EditMode passaram), avaliar se as fases continuam vencíveis ou podem ser puladas com cada habilidade, analisar câmera e áudio com as habilidades novas e a interação com inimigos (inclusive drones como alvo de gancho).
- **Mudanças em paralelo:** durante o levantamento, apareceram no working tree alterações que não foram feitas por ele (`ModMenu.cs`, `DevCheats.cs`, `PlayerController.cs`, `LevelTimer.cs`, `RunManager.cs`, `RunConfig.cs`). Pelo trecho revisado (todos menos `ModMenu.cs`), são recursos de depuração. `DevCheats` força habilidades e cargas por cima dos stats da run. Como o HUD lê os stats da run, **[COD]** habilidades forçadas não devem aparecer na lista dele. A análise dos demais arquivos reflete o estado lido durante a sessão.
