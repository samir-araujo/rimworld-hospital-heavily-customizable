# Compatibilidade e Ferramentas Debug

<div class="quick-box">
<strong>Em 15 segundos:</strong><br>
• <strong>O que faz:</strong> Lista todos os patches embutidos de compatibilidade com mods populares e as ações de Debug no Dev Mode para testes instantâneos.<br>
• <strong>Quer suporte a outro mod?</strong> <a href="https://github.com/samir-araujo/rimworld-hospital-heavily-customizable/issues/new?template=mod-compatibility.yml">Abra um Pedido de Compatibilidade</a> no GitHub.<br>
• <strong>Dica rápida:</strong> Ative <code>Ativar log de debug</code> nas Configurações do Mod se pacientes não estiverem chegando — o log do RimWorld mostra o motivo exato!
</div>

## Versões Suportadas e Dependências

- **RimWorld:** `1.6` e `1.7`
- **Obrigatório:** **Harmony** (`brrainz.harmony`)
- **Incompatível com:** `Hospital` original (`Adamas.Hospital`) — desative o original ao usar este fork.

---

## Patches Embutidos de Compatibilidade

| Mod | O que o Patch Embutido Faz |
| :--- | :--- |
| **Vanilla Trading Expanded (Banco)** | Integração bancária opcional com controles individuais para pagamentos de pacientes, contratos de facção, subvenções de Inspeção Sanitária, bolsas de intercâmbio da Academia e pagamento de workshops com saldo bancário. Configure em <code>Opções → Configurações de Mods → Hospital → Vanilla Trading Expanded (Banco)</code> (incluindo <code>Aplicar taxas bancárias do VTE</code> e <code>Exigir Terminal de Comércio energizado no mapa</code>) e escolha o banco por mapa em <code>Aba Hospital → Configurações → Banco VTE</code> (<code>Automático</code> prioriza o banco da facção pagadora ou o de menor taxa; volta para prata física caso indisponível). |
| **IV Drug Infuser** | Cobra automaticamente dos pacientes drogas, impulsos de medicina, soros e bolsas de hemogen administrados via IV Drug Infuser (sem teto de preço; respeita sua `Margem sobre suprimentos` e multiplicadores de prata). |
| **Combat Extended (CE)** | Impede que pacientes internados levantem da cama para fazer auto-tratamento tático do CE. |
| **Enemy Self Preservation** | Impede que pacientes fujam ao receber ferimentos ou doenças na chegada. |
| **Cirurgias e Implantes de Mods** *(Integrated Implants, More Injuries, Questionable Ethics Enhanced, etc.)* | Hook genérico de conclusão de procedimentos médicos garante cobrança correta para receitas e implantes customizados; validação rigorosa de ingredientes e subclasses evita pacientes presos pedindo órgãos indisponíveis. |
| **Character Editor & Prepare Carefully** | Detecta automaticamente quando a janela do Character Editor ou Prepare Carefully está aberta para que criar, editar ou adicionar colonos nesses editores nunca seja interceptado pelo bloqueio de entrada automática. |
| **RimWorld Multiplayer** | Sincronização nativa com a Multiplayer API para controles e políticas do hospital. |
| **DLC Biotech** *(Opcional)* | Integração nativa com `HemogenPack` para Transfusões de Sangue e bônus de Maternidade e Fertilidade, com fallback automático quando inativa. |

---

## Ações de Debug no Dev Mode (Categoria `Hospital`)

Ative o **Modo Desenvolvedor** nas opções do RimWorld e abra o menu **Debug Actions** (categoria `Hospital`) para testar qualquer mecânica na hora:

| Ação | O que Faz |
| :--- | :--- |
| **Build test hospital complex** | Constrói instantaneamente um complexo hospitalar amplo de `38×34` (4 alas norte, 3 suítes VIP, corredor central, Hall de Recepção com 2 Máquinas de Vendas, Espera de Isolamento e 5 Quartos da Equipe + Refeitório) |
| **Ações Debug da Fase 2** | Distribuir papéis de 24h automaticamente, alternar estados da Máquina de Vendas (estoque/cofre), disparar vômito na espera e exibir detalhamento de Beleza & Atratividade VIP |
| **Spawn patients** | Gera pacientes comuns, VIP, Rehab ou caídos sob demanda |
| **Spawn blood packs** | Gera `HemogenPack` / `Hospital_BloodBag` para testar transfusões |
| **Cure & discharge patient / ALL** | Cura e dá alta imediatamente a um paciente ou a TODOS os pacientes |
| **Full-heal colonist** | Restaura membros perdidos, ferimentos e condições de qualquer colono |
| **Adjust Reputation / Alignment / Spec Points** | Adiciona XP, ajusta alinhamento ou concede Pontos de Especialização na hora |

<div class="search-keywords">
Palavras-chave: compatibilidade, vanilla trading expanded, vte, banco, bancario, deposito, terminal de comercio, iv drug infuser, combat extended, ce, enemy self preservation, integrated implants, more injuries, multiplayer, biotech, harmony, debug, dev mode, log de debug
</div>
