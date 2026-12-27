# Alas, Suítes VIP e Transfusão de Sangue

<div class="module-tags">
  <span class="module-tags-label">Módulos:</span>
  <ModuleTag id="wards" />
  <ModuleTag id="blood" />
</div>

<div class="quick-box">
<strong>Em 15 segundos:</strong><br>
• <strong>O que faz:</strong> Adiciona classes de cama (Comum, Privada, Suíte VIP), alas especializadas (UTI, Rehab, Sala de Espera) e Transfusão de Sangue em 4 cenários.<br>
• <strong>Como ativar:</strong> Ligue <em>Níveis de Quarto, Suítes VIP e Alas</em> e/ou <em>Sistema de Transfusão de Sangue</em> nas Configurações do Mod.<br>
• <strong>Dica rápida:</strong> Clique em qualquer cama hospitalar para mudar a Classe ou Ala — as cores dos lençóis mudam automaticamente para facilitar a leitura visual.
</div>

## Níveis de Quarto e Classes de Cama

<div class="module-tags">
  <span class="module-tags-label">Requer:</span>
  <ModuleTag id="wards" />
</div>

O mod avalia automaticamente a privacidade e qualidade do quarto de cada cama e exibe um **checklist `✓` / `✗`** + **diagnóstico automático de gargalo** (*Espaço, Beleza, Riqueza, Limpeza ou Privacidade*) no painel de inspeção da cama:
- **Básico** — enfermaria compartilhada ou quarto simples
- **Confortável** — sala limpa com `40+` de Impressionabilidade
- **Luxo VIP** — quarto privado (`1` cama) com `65+` de Impressionabilidade e piso limpo (`≥ -0.2`)

### Inspetor Visual de Qualidade de Quartos & Camada Visual Panorâmica
- **Mapa de Qualidade Hospitalar (botão no canto inferior direito):** Colore o piso de todas as salas hospitalares (**Azul** = Básico, **Verde** = Confortável, **Dourado** = Pronto para VIP, **Laranja/Vermelho** = Alerta em cama Privada/VIP abaixo do padrão) e mostra um cartão flutuante com checklist e gargalo ao passar o mouse.
- **Alerta Discreto (`!`) na Cama:** Sinaliza camas Privadas ou VIP que perderam o padrão por sujeira, cama extra ou baixa beleza.
- **Aba `Quartos & Salas`:** Na janela principal do Hospital, lista todas as salas, métricas, status (`✓` / `⚠`) e botão **Focar** para pular a câmera direto ao quarto.
- **Badges & Bolhas Animadas (`Camada Visual Panorâmica`):** Exibe ícones compactos de caso e estágio nos pacientes, badges de papel na equipe/guarnição e bolhas animadas de satisfação (com intervalo configurável de `0s–30s` e botão rápido no canto inferior direito do mapa).

### Classes de Cama e Políticas Alimentares

| Classe de Cama | Melhor Para | Comportamento Especial |
| :--- | :--- | :--- |
| **Enfermaria Comum** | Pacientes comuns e acidentes em massa | Cor de lençol padrão; usa política alimentar de Enfermaria Comum |
| **Quarto Privado** | Recuperação confortável | Cor distinta; usa política alimentar de Quarto Privado |
| **Suíte VIP** | **Pacientes VIP** | Cor distinta; VIPs dão **`+75%` prata e avaliação** quando satisfeitos (e penalizam se ficarem em enfermaria básica compartilhada) |
| **Alojamento da Guarnição** *(Defesa Aliada)* | Guardas aliados estacionados | Lençóis verde-oliva; guardas dormem exclusivamente aqui |

---

## Alas Especializadas

| Ala / Estrutura | Função | Mecânicas Principais |
| :--- | :--- | :--- |
| **UTI / Isolamento** | Sangramento grave e doenças perigosas | **`+20%` ganho de imunidade** em salas limpas; priorizada automaticamente para casos críticos |
| **Ala Psiquiátrica / Rehab** | Internação de vários dias | Estadias prolongadas cobradas por dia |
| **Sala de Espera (`HospitalWaitingSpot`)** | Fila e superlotação | Pacientes na fila vão para perto do ponto e se distribuem nas cadeiras livres. Quem já está descansando em cama nunca é tirado de lá, e quem está esperando vai para a cama assim que uma vaga abre |

### Exemplo de Planta de Clínica

```mermaid
flowchart TB
    Entrance["Entrada Principal"] --> Wait["Sala de Espera\n(HospitalWaitingSpot + Cadeiras)"]
    Wait --> ICU["UTI / Isolamento\nPiso Estéril +\nMonitor Vital"]
    Wait --> Ward["Enfermaria Comum\nCamas\nCompartilhadas"]
    Wait --> VIP["Ala VIP\nSuítes Privadas\nde Luxo"]
    Ward --> Rehab["Ala Psiquiátrica / Rehab"]
```

---

## Sistema de Transfusão de Sangue

<div class="module-tags">
  <span class="module-tags-label">Requer:</span>
  <ModuleTag id="blood" />
</div>

Funciona perfeitamente com ou sem a **DLC Biotech**:
- **Com Biotech ativa:** Usa `HemogenPack` nativamente.
- **Sem Biotech:** Usa automaticamente `Hospital_BloodBag` (`-35%` Perda de Sangue por bolsa).

### 4 Cenários de Estabilização
1. **Transfusão Automática no Leito:** Médicos aplicam transfusão automaticamente quando a Perda de Sangue ultrapassa o limite configurável (`15% – 80%`, padrão `35%`).
2. **Transfusão na Fila de Espera:** Mesmo pacientes aguardando vaga são estabilizados se o sangramento cruzar o limite.
3. **Transfusão em Campo + Resgate:** Clique direito com um médico em qualquer sobrevivente caído no mapa para aplicar sangue no local e resgatá-lo.
4. **Transfusão em Combate (Recrutado):** Médicos recrutados podem fazer transfusão no meio da batalha (usando primeiro bolsas do próprio inventário).

### Banco de Sangue
- Agende a operação voluntária **`Coletar bolsa de sangue`** em colonos saudáveis para manter seu estoque sempre cheio.

---

## Equipe 24h, Recepção, Espera Especializada e Máquina de Vendas

<div class="module-tags">
  <span class="module-tags-label">Módulos:</span>
  <ModuleTag id="wards" />
</div>

Ative <code>Ativar Escala de Equipe 24h (5 Papéis)</code> e <code>Ativar Fluxo Clínico, Recepção &amp; Eventos da Espera</code> nas Configurações do Mod (ou clique em qualquer **Preset de Overhaul**). Todas as estruturas novas são **100% opcionais** e fazem fallback limpo quando não construídas.

### Escala de Equipe 24h (Aba `Equipe (24h)`)
- Pinte blocos de 24 horas usando 5 pincéis de papel (**Médico**, **Enfermeiro**, **Atendente**, **Limpeza & Manutenção**, **Segurança**), independente do horário de admissão (`openingHours`).
- **Modo Flexível vs. Estrito** (global ou por colono): *Flexível* prioriza o papel no hospital e faz tarefas da colônia quando ocioso; *Estrito* mantém o colono focado exclusivamente no papel do hospital durante todo o turno.

### Recepção, Fluxo Clínico e Salas de Espera Especializadas
- **Mesa de Recepção (`Hospital_ReceptionDesk`):** Pacientes recém-chegados (não críticos) fazem check-in com um Atendente e ganham bônus inicial de confiança/avaliação (com auto-check-in limpo caso ninguém atenda).
- **Fluxo Clínico em Estágios:** Pacientes estabilizados na UTI ou pós-cirúrgicos liberam automaticamente camas críticas e migram para quartos de recuperação (Enfermaria/Privado/VIP) quando disponíveis.
- **Salas de Espera Especializadas (`HospitalWaitingSpot`):** Clique em **Configurar Sala de Espera** para definir nome personalizado, filtros de perfil (*Comum / VIP / Caridade / Acompanhantes*), filtros de caso (*Ferimentos / Doença / Cirurgia / Rehab*) e transbordo automático. Misturar pacientes contagiosos (`Doença`) na espera geral gera risco configurável de contágio (`WaitingRoomContagionChance`), e pacientes esperando podem passar mal e vomitar (`WaitingRoomVomitBaseChance`, escalado por tipo de caso).

### Máquina de Vendas, Serviço de Quarto VIP e Atratividade VIP
- **Máquina de Vendas (`Hospital_VendingMachine`):** Vende lanches/bebidas para pacientes não-VIP na espera e acumula prata no cofre interno. Atendentes reabastecem e coletam o caixa. Preço configurável (*Custo/Barato* `[+Altruísta]`, *Justo*, *Superfaturado* `[+Corporativo]`), sprite dinâmico Cheia/Vazia e 3 ícones de estado (*Sem produtos*, *Cofre cheio*, *Ambos*).
- **Serviço de Quarto VIP:** Atendentes/Enfermeiros levam refeições finas/luxuosas diretamente às Suítes VIP, gerando satisfação e receita extra.
- **Beleza do Hospital & Atratividade VIP:** Exibida ao vivo na aba `Quartos & Salas`. Sem Suíte VIP marcada, a chance normal de chegada VIP é estritamente `0%`; com Suíte VIP, escala com Prestígio, Luxo da Suíte, Beleza dos Quartos/Corredores e Segurança ativa.

---

## Cadeira de Rodas, Acompanhantes, Ala Psiquiátrica e Farmácia

<div class="module-tags">
  <span class="module-tags-label">Módulos:</span>
  <ModuleTag id="wards" />
  <ModuleTag id="blood" />
</div>

Ative <code>Ativar Cadeiras de Rodas do Hospital</code>, <code>Ativar Acompanhantes e Familiares</code>, <code>Ativar Ala Psiquiátrica e Contenção</code> e <code>Ativar Farmácia do Hospital</code> nas Configurações do Mod (ou clique em qualquer **Preset de Overhaul**). Todos os prédios são **100% opcionais** e seguem a regra de **Zero Obrigação**.

### Cadeira de Rodas Hospitalar (`Hospital_Wheelchair`)
- Cadeira clínica `1×1` estacionável perto da recepção ou corredores.
- Enfermeiros e Médicos a usam automaticamente para transferir pacientes lentos ou caídos entre alas **exclusivamente em pisos internos do hospital** (nunca em terra/areia externa) e a devolvem ao ponto de estacionamento após acomodar o paciente na cama.

### Acompanhantes e Familiares
- Pacientes recém-chegados podem trazer um acompanhante com vínculo real (`PawnRelationDef`), controlado por <code>CompanionArrivalChance</code>.
- **Acompanhante VIP:** Fica 24h na Suíte VIP com lanches cortesia no quarto e passeios ocasionais pelos corredores.
- **Acompanhante Comum:** Aguarda em Salas de Espera que aceitam acompanhantes, compra lanches na Máquina de Vendas, faz passeios curtos pelos corredores avaliando beleza e limpeza (com bolhas de reação!) e visita o quarto durante o **Horário de Visitas** configurável (<code>VisitingHoursStart</code>–<code>VisitingHoursEnd</code>).
- **Surto de Luto em Caso de Óbito:** Se o paciente morrer e o acompanhante for ente querido, o risco modulado pelo Alinhamento (maior em *Corporativo/Clandestino*, menor em *Altruísta*) pode disparar um surto contido de forma **não-letal** pela equipe de **Segurança**.

### Cama de Contenção & Ala Psiquiátrica (`Hospital_RestraintBed`)
- Cama médica reforçada `1×2` compatível com as classes **Comum / Privado / VIP**. Utilizável em pacientes de desintoxicação, surtos psiquiátricos e opcionalmente nos **próprios colonos** durante surtos mentais (<code>AllowRestrainColonists</code>).
- **3 Estados de Contenção:** *Solto em Surto* (Segurança contém sem letalidade e leva à cama) → *Contido Agitado* (integridade das amarras decai conforme <code>RestraintWearRateMultiplier</code>; Enfermeiros checam e reapertam; amarras desgastadas geram risco de fuga) → *Sedado / Calmo* (sob efeito da **Seringa Calmante** sem vício por <code>CalmingShotDurationHours</code>, travando o desgaste das amarras).
- **Zero Obrigação:** Pacientes de desintoxicação que exigem contenção só chegam quando há pelo menos uma `Hospital_RestraintBed` construída.

### Bancada Farmacêutica (`Hospital_PharmacyBench`)
- Estação estéril `3×1` operada por **Médicos e Enfermeiros** para suprimento interno ou venda excedente:
  - **Seringa Calmante (`Hospital_CalmingShot`):** Sedativo clínico sem risco de vício para a ala psiquiátrica.
  - **Bolsa de Sangue Enriquecida (`Hospital_EnrichedBloodBag`):** Transfusão superior (`-60%` Perda de Sangue por bolsa, priorizada automaticamente).
  - **Soro de Imunidade (`Hospital_ImmunitySerum`):** Concede `+28%` de velocidade de ganho de imunidade por 2 dias (aplicado automaticamente com <code>AutoAdministerImmunitySerum</code>).
  - **Kit Cirúrgico Hospitalar (`Hospital_SurgicalKit`):** Medicina cirúrgica de alta potência (`1.45`) para operações ou venda lucrativa.
  - **Refino de Remédios:** Refina Medicina Herbal → Industrial e Industrial → Mundo Brilhante.

<div class="search-keywords">
Palavras-chave: vip, suite vip, atratividade vip, beleza, nivel de quarto, classe de cama, uti, isolamento, rehab, psiquiatrica, cama de contencao, amarras, seringa calmante, desintoxicacao, cadeira de rodas, acompanhantes, familiares, horario de visitas, farmacia, bancada farmaceutica, sangue enriquecido, soro de imunidade, kit cirurgico, sala de espera, espera especializada, contagio, vomito, recepcao, maquina de vendas, cofre, servico vip, equipe 24h, escala, turnos, limpeza, atendente, enfermeiro, seguranca, transfusao de sangue, hemogen, bolsa de sangue, perda de sangue, biotech
</div>
