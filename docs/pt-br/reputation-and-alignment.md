# Reputação, Prestígio e Alinhamento

<div class="module-tags">
  <span class="module-tags-label">Módulos:</span>
  <ModuleTag id="reputation" />
  <ModuleTag id="alignment" />
</div>

<div class="quick-box">
<strong>Em 15 segundos:</strong><br>
• <strong>O que faz:</strong> Acompanha XP do Hospital → Estrelas (0★–5★) → 5 Tiers de Prestígio, além do Alinhamento ético (Altruísta, Corporativo ou Clandestino).<br>
• <strong>Como ativar:</strong> Marque <code>Reputação e Prestígio</code> e <code>Alinhamento do Hospital</code> nas Configurações do Mod (ou use qualquer Preset de Full Overhaul).<br>
• <strong>Dica rápida:</strong> Abra a aba <code>Visão Geral e Reputação</code> na janela de Pacientes para ver o extrato recente, os pilares de desempenho e os bônus ativos.
</div>

## Progressão de Prestígio

Cada paciente curado, quarto de alta qualidade, cirurgia bem-sucedida ou evento resolvido gera **XP do Hospital** (ajustável pelo `Multiplicador de XP de Reputação` de `25%` a `500%`). Mortes e falhas cirúrgicas reduzem o XP.

- **XP sem teto por paciente:** O ganho de XP **não** tem limite fixo por paciente. Além do XP base de cura/cirurgia, avaliação e quarto, realizar **múltiplas cirurgias** no mesmo paciente concede `+10` XP por cirurgia adicional, **biônicos e implantes** de alto valor concedem `+1` XP a cada `100` de valor cirúrgico base acima de `250`, pacientes **VIP** concedem `+5` XP e internações **Psiquiátricas / Rehab** concedem `+6` XP — recompensando clínicas cirúrgicas e de biônicos tanto quanto prontos-socorros de alto volume.

```mermaid
flowchart TD
    T0["Tier 0 — Posto Médico (0★ → 5★)"] --> T1["Tier 1 — Clínica Local (0★ → 5★)"]
    T1 --> T2["Tier 2 — Hospital Regional (0★ → 5★)"]
    T2 --> T3["Tier 3 — Centro de Trauma (0★ → 5★)"]
    T3 --> T4["Tier 4 — Santuário Médico Mundial (0★ → 5★)"]
```

### O que Cada Tier Desbloqueia

| Tier | Nome | Bônus Passivos | Marcos |
| :--- | :--- | :--- | :--- |
| **0** | Posto Médico | Pagamentos base | Tier inicial (funciona com qualquer quantidade de camas) |
| **1** | Clínica Local | `+5%` prata, boa vontade e presentes | +1 Ponto de Especialização |
| **2** | Hospital Regional | `+10%` prata, boa vontade e presentes | +1 Ponto • Reforços Aliados chegam de cápsula (drop-pod) |
| **3** | Centro de Trauma | `+15%` prata, boa vontade e presentes | +1 Ponto • Eventos avançados e VIPs |
| **4** | Santuário Médico Mundial | `+20%` prata, boa vontade e presentes | +1 Ponto (+1 Ponto de Maestria ao atingir `5★`, totalizando 5 pontos) |

---

## Alinhamento do Hospital

<div class="module-tags">
  <span class="module-tags-label">Requer:</span>
  <ModuleTag id="reputation" />
  <ModuleTag id="alignment" />
</div>

Seu hospital começa como **Equilibrado** e assume um Alinhamento assim que qualquer eixo atinge **`25` pontos** (vence a maior pontuação):

| Alinhamento | Como Alcançar (Valores Exatos) | Identidade e Bônus |
| :--- | :--- | :--- |
| <span class="align-badge align-altruistic">💙 Altruísta</span> | <ul class="cell-list"><li>Ativar <code>Atendimento de Caridade</code> (<code>+10</code> pts/paciente)</li><li>Tratar pacientes sem facção (<code>+5</code> pts)</li><li>Cobrar barato: conta final <code>≤ 120</code> prata com <code>Taxa base de consulta</code> = <code>0</code> (<code>+2.5</code> pts)</li><li>Escolhas humanitárias e de resgate em eventos</li></ul> | <ul class="cell-list"><li>Bônus de boa vontade com facções</li><li>Mais presentes de agradecimento</li><li>XP extra de Reputação em cuidados solidários</li></ul> |
| <span class="align-badge align-corporate">💰 Corporativo</span> | <ul class="cell-list"><li>Cobrar valores altos: conta final <code>≥ 500</code> prata, OU <code>Taxa base de consulta</code> <code>≥ 200</code>, OU <code>Diária por cama</code> <code>≥ 100</code> (<code>+4.5</code> pts comum / <code>+7</code> pts cirurgia)</li><li>Cirurgias pagas entre <code>250–499</code> prata (<code>+3</code> pts)</li><li>Foco em pacientes VIP e cobranças premium</li></ul> | <ul class="cell-list"><li>Pagamentos em prata mais fortes</li><li>Maior apelo para clientes VIP</li></ul> |
| <span class="align-badge align-clandestine">🎭 Clandestino</span> | <ul class="cell-list"><li>Capturar um paciente internado (<code>+15</code> pts, <code>-8</code> Altruísta)</li><li>Mortes de pacientes sob cuidado (<code>+12</code> pts, <code>-4</code> Altruísta)</li><li>Falhas cirúrgicas (<code>+6</code> pts)</li><li>Abrigar fugitivos misteriosos e escolhas sombrias em eventos</li></ul> | <ul class="cell-list"><li>Recompensas altas no mercado paralelo</li><li>Oportunidades clandestinas lucrativas</li><li>Maior risco e escrutínio</li></ul> |

### Política de Atendimento de Caridade

Disponível nas **Políticas do Hospital** (com Reputação ativa):
- Zera a conta em prata dos pacientes em troca de **bônus de boa vontade**, **XP extra de Reputação**, pontos para **Altruísta** e **maior chance de presentes**.

::: info Em Breve no Living Hospital (Fase 1)
O Alinhamento vai evoluir para um sistema **Híbrido (Principal + Secundário)** — como *Hospital Filantrópico Privado* ou *Clínica de Fachada* — com tags ao vivo em cada política e uma **Cota de Caridade configurável** para atender um número definido de pacientes de graça sem abrir mão de toda a receita.
:::

<div class="search-keywords">
Palavras-chave: reputacao, prestigio, estrelas, xp, tiers, posto medico, clinica local, hospital regional, centro de trauma, santuario medico mundial, alinhamento, altruista, corporativo, clandestino, caridade
</div>
