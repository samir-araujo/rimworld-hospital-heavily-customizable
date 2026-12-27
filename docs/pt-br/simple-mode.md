# Simple Mode, Economia e Modo Caos

<div class="module-tags">
  <span class="module-tags-label">Módulos:</span>
  <ModuleTag id="simple" />
  <ModuleTag id="chaos" />
</div>

<div class="quick-box">
<strong>Em 15 segundos:</strong><br>
• <strong>O que faz:</strong> Controle total sobre frequência de chegada, tamanho dos grupos, multiplicadores de prata, presentes de agradecimento e Modo Caos.<br>
• <strong>Onde configurar:</strong> <code>Opções → Configurações de Mods → Hospital (Heavily Customizable)</code> (todos os sliders têm botões <code>[-]</code>/<code>[+]</code> — <code>Shift</code> ×10, <code>Ctrl</code> ajuste fino — e caixa para digitar o número exato).<br>
• <strong>Dica rápida:</strong> Quer receber pacientes rápido mesmo com só 2–3 camas? Desmarque <code>Escalar frequência com camas livres</code>.
</div>

## Chegada de Pacientes

| Configuração | Faixa (Padrão) | O que Controla |
| :--- | :--- | :--- |
| **Exigir permissão antes de entrar na colônia (global)** | `ON` / `OFF` (`ON`) | Intercepta globalmente qualquer entrada automática na colônia (pacientes, guardas da guarnição, resgatados, aliados ou mods — exceto recrutamento de prisioneiros/escravos e Console Dev) e abre uma carta interativa de `Aceitar / Recusar` para que ninguém entre sem perguntar. |
| **Impedir chegadas incapacitadas** | `ON` / `OFF` (`ON`) | Evita que pacientes já cheguem caídos na borda do mapa. |
| **Frequência de chegada de pacientes** | `10% – 2000%` (`100%`) | Multiplicador global da frequência de novos pacientes. |
| **Média de pacientes por chegada** | `1.0 – 10.0` (`1.0`) | Média (distribuição normal) por onda, limitada à capacidade livre. Cada paciente tem seu próprio Lord e vai embora sozinho quando curado. |
| **Escalar frequência com camas livres** | `ON` / `OFF` (`ON`) | Mantém a fórmula clássica `camasLivres / 20`. Desative para usar 100% da frequência sempre que houver pelo menos 1 vaga. |
| **Permitir facções neutras ocultas** | `ON` / `OFF` (`OFF`) | Permite que facções humanas neutras ocultas (refugiados, antigos) enviem pacientes mesmo se todas as facções principais forem hostis. |
| **Intervalo de Acidente em Massa** | `1 – 30 dias` (`7`) | Intervalo entre checagens de eventos de Acidente em Massa (quando ativados nas Políticas). |
| **Aceitar apenas cirurgias realizáveis** | `ON` / `OFF` (`ON`) | Valida se a colônia possui os órgãos, implantes e insumos necessários disponíveis e permitidos no mapa (descontando ingredientes já comprometidos por outros pacientes pendentes) antes de aceitar um paciente de cirurgia. |
| **Espera máxima sem ingredientes para cirurgia** | `0 – 240 h` (`48 h`) | Tempo máximo no jogo que um paciente de cirurgia aguarda quando faltam órgãos/ingredientes antes de desistir, cancelar a operação pendente e ir embora do mapa (`0` = desativado). |

---

## Economia e Cobrança

Cada tratamento, refeição e cirurgia é contabilizado por paciente (`Bill` para cuidados comuns e `SurgeryBill` para cirurgias) e pago em prata na alta (pagamentos altos são divididos automaticamente em pilhas válidas de `500` de prata).

| Configuração | Faixa (Padrão) | Efeito |
| :--- | :--- | :--- |
| **Multiplicador global de prata** | `0% – 5000%` (`100%`) | Multiplica a conta final inteira. |
| **Multiplicador de prata em cirurgias** | `0% – 5000%` (`100%`) | Multiplicador extra exclusivo para cirurgias. |
| **Multiplicador de prata em cuidados comuns** | `0% – 5000%` (`100%`) | Multiplicador extra para curativos, doenças e alimentação. |
| **Margem sobre suprimentos** | `0% – 1000%` (`0%`) | Aplica margem sobre remédios, refeições e materiais cirúrgicos gastos. |
| **Taxa base de consulta** | `0 – 10000` (`0`) | Taxa fixa adicionada à conta de todo paciente curado. |
| **Diária por cama** | `0 – 10000` (`0`) | Valor diário cobrado proporcionalmente ao tempo internado. |
| **Chance de presente de agradecimento** | `0% – 500%` (`0%`) | Chance do paciente deixar presentes na saída (remédios, refeições finas, ouro, jade, componentes, plastiaço, neutroamina, tecidos). Acima de `100%` garante múltiplos presentes (ex.: `250%` = 2 garantidos + `50%` de chance de um 3º). |

---

## Modo Caos

<div class="module-tags">
  <span class="module-tags-label">Requer:</span>
  <ModuleTag id="chaos" />
</div>

Ative o **Modo Caos** quando quiser um pronto-socorro sob pressão constante, com camas lotadas e médicos no limite.

| Configuração | Faixa (Padrão) | Efeito |
| :--- | :--- | :--- |
| **Capacidade de superlotação (Overbooking)** | `0% – 1000%` (`50%`) | Permite que pacientes extras cheguem e aguardem na Sala de Espera além do total de camas. |
| **Bônus de pagamento no Caos** | `0% – 500%` (`50%`) | Porcentagem extra de prata enquanto o Modo Caos estiver ativo. |
| **Bônus de boa vontade no Caos** | `0% – 500%` (`50%`) | Boa vontade extra com facções quando pacientes saem satisfeitos. |
| **Penalidade de boa vontade no Caos** | `0% – 500%` (`50%`) | Penalidade mais pesada em mortes ou falhas cirúrgicas. |
| **Exaustão médica no Caos** | `0% – 500%` (`50%`) | Dreno extra de descanso dos médicos após cada tratamento ou cirurgia. |

---

## Ajustes de Dificuldade

Também é possível ajustar `Multiplicador de ganho de boa vontade`, `Penalidade de boa vontade por morte` (`10`), `Penalidade por falha cirúrgica` (`1`), `Severidade de doenças` e `Severidade de ferimentos`.

<div class="search-keywords">
Palavras-chave: prata, dinheiro, economia, cobranca, frequencia de chegada, modo caos, overbooking, superlotacao, cansaco medico, presentes, taxa de consulta, diaria, faccoes ocultas
</div>
