---
pageClass: faq-page
---

# FAQ e Solução de Problemas

<div class="quick-box">
<strong>Em 15 segundos:</strong><br>
• Respostas diretas para as dúvidas mais comuns sobre chegadas, camas, cobrança, resgates, saves e Full Overhaul.<br>
• Ainda precisa de ajuda? <a href="https://github.com/samir-araujo/rimworld-hospital-heavily-customizable/issues/new/choose">Abra uma Issue no GitHub</a> ou poste nas Discussões da Oficina Steam.
</div>

## Chegadas e Camas

### Por que nenhum paciente está chegando no meu hospital?
Confira estes 5 pontos na ordem:
1. **As camas estão marcadas como `Para Hospital`?** Só ser cama médica não basta — clique na cama e ative `Para Hospital`.
2. **O hospital está aberto agora?** Abra a aba `Pacientes` e verifique o `Horário de Funcionamento` e os filtros de casos aceitos (ferimentos, doenças, cirurgias).
3. **Existem facções amigáveis ou neutras?** Se todas as facções regulares forem hostis, ative `Permitir facções neutras ocultas` nas Configurações do Mod (libera refugiados e antigos).
4. **Só tem 1 a 3 camas?** Por padrão, a frequência usa `camasLivres / 20`. Desmarque `Escalar frequência com camas livres` nas Configurações do Mod para usar 100% da velocidade mesmo numa clínica pequena.
5. **Ainda em dúvida?** Ative `Ativar log de debug` nas Configurações do Mod e abra o log do RimWorld (`Ctrl + F12` ou Dev Mode) — toda chegada cancelada imprime o motivo exato.

### Posso começar um hospital com apenas 1 ou 2 camas?
**Sim!** O hospital funciona desde o Dia 1 com apenas **1 cama hospitalar**. Desativar `Escalar frequência com camas livres` deixa clínicas pequenas bem mais movimentadas no início.

### Por que alguém resgatado ou paciente entrou na minha colônia sem perguntar?
Verifique se `Exigir permissão antes de entrar na colônia (global)` está marcado em `Opções → Configurações de Mods → Hospital (Heavily Customizable)` (vem `ON` por padrão). Com ele ativo, qualquer tentativa de entrada automática (pacientes, guardas da guarnição, aliados, resgates vanilla ou mods — exceto recrutamento de prisioneiros/escravos e Console Dev) abre uma carta interativa de **Aceitar / Recusar** em vez de adicionar a pessoa silenciosamente.

### Por que os pacientes saíam da cama para sentar na Sala de Espera?
Isso foi corrigido! Pacientes descansando em camas hospitalares permanecem na cama, e pacientes na Sala de Espera (`HospitalWaitingSpot`) vão automaticamente para uma cama assim que uma vaga abre. Garanta que está na versão mais recente do mod.

### Por que pacientes curados ficavam presos dentro do hospital durante o Inverno Vulcânico?
Em versões anteriores, o evento `VolcanicWinter` era tratado como perigo imediato no mapa (junto com `ToxicFallout`, invasões e animais caçadores), bloqueando chegadas normais e impedindo pacientes curados de irem embora por semanas. Isso foi corrigido: `VolcanicWinter` não bloqueia mais chegadas nem altas, e pacientes dispensados manualmente sempre saem do mapa imediatamente.

### Como definir um número exato nos sliders de configuração (ex.: `200` em vez de `190` / `210`)?
Todos os sliders em `Opções → Configurações de Mods → Hospital (Heavily Customizable)` (e no Programa de Caridade) agora possuem botões **`[-]` / `[+]`** (`Clique` = passo padrão, `Shift + Clique` = ×10, `Ctrl + Clique` = ajuste fino de `1` unidade / `1%`) e uma **caixa de texto numérica** onde você pode digitar qualquer valor exato.

---

## Full Overhaul e Saves

### É seguro adicionar o mod ou ligar o Full Overhaul no meio de um save?
**Sim.** Todos os módulos de overhaul são opcionais e seguros para saves existentes. Você pode ativar um preset ou ligar/desligar módulos individuais a qualquer momento.

### Posso usar junto com o mod Hospital original do Adamas?
**Não.** Este mod é um fork completo que substitui o `Adamas.Hospital`. Desative o original antes de ativar o `Hospital (Heavily Customizable)`.

### Preciso da DLC Biotech para Transfusão de Sangue ou Maternidade?
**Não.** Sem Biotech:
- Transfusões de Sangue usam automaticamente `Hospital_BloodBag` no lugar de `HemogenPack`.
- A especialização Maternidade e Fertilidade aplica bônus alternativos de bem-estar e recuperação.

---

## Economia e Cobrança

### Meus pacientes estão pagando pouca prata — como deixar uma colônia 100% hospital viável?
- Teste o preset `Constante & Lucrativo` (Simple Mode) ou `Santuário Aconchegante` (Full Overhaul).
- Nas Configurações do Mod, aumente `Multiplicador de prata em cuidados comuns`, adicione uma `Taxa base de consulta`, defina uma `Diária por cama` ou suba a `Margem sobre suprimentos`.

### O que acontece se a chance de presente passar de `100%`?
Valores acima de `100%` garantem múltiplos presentes! Por exemplo, `250%` garante **2 presentes** mais **`50%` de chance de um 3º**.

<div class="search-keywords">
Palavras-chave: faq, ajuda, problemas, nao chega paciente, pacientes nao vem, camas, paciente entrou na colonia, sala de espera, meio do save, biotech obrigatorio, pouca prata, presentes acima de 100
</div>
