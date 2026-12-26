<script setup lang="ts">
import { computed, ref } from 'vue'
import { useData, withBase } from 'vitepress'

const props = defineProps<{
  id: string
}>()

const { lang } = useData()
const isPt = computed(() => lang.value === 'pt-BR')

interface ModuleDef {
  icon: string
  colorClass: string
  anchor: string
  labelEn: string
  labelPt: string
  pathEn: string
  pathPt: string
}

const MODULES: Record<string, ModuleDef> = {
  simple: {
    icon: '🩺',
    colorClass: 'tag-core',
    anchor: 'simple-mode',
    labelEn: 'Simple Mode (Always Active)',
    labelPt: 'Simple Mode (Sempre Ativo)',
    pathEn: 'Active by default — tune in Options → Mod Settings → Hospital (Heavily Customizable)',
    pathPt: 'Ativo por padrão — ajuste em Opções → Configurações de Mods → Hospital (Heavily Customizable)'
  },
  chaos: {
    icon: '🔥',
    colorClass: 'tag-chaos',
    anchor: 'chaos-mode',
    labelEn: 'Chaos Mode',
    labelPt: 'Modo Caos',
    pathEn: 'Enable in Options → Mod Settings → Hospital → Chaos Mode → Enable Chaos Mode',
    pathPt: 'Ative em Opções → Configurações de Mods → Hospital → Modo Caos → Ativar Modo Caos'
  },
  reputation: {
    icon: '⭐',
    colorClass: 'tag-rep',
    anchor: 'reputation-and-prestige',
    labelEn: 'Reputation & Prestige',
    labelPt: 'Reputação e Prestígio',
    pathEn: 'Enable in Options → Mod Settings → Hospital → Overhaul Modules → Reputation & Prestige',
    pathPt: 'Ative em Opções → Configurações de Mods → Hospital → Módulos de Overhaul → Reputação e Prestígio'
  },
  alignment: {
    icon: '⚖️',
    colorClass: 'tag-event',
    anchor: 'hospital-alignment',
    labelEn: 'Hospital Alignment',
    labelPt: 'Alinhamento do Hospital',
    pathEn: 'Requires Reputation & Prestige → then enable Hospital Alignment in Overhaul Modules',
    pathPt: 'Requer Reputação e Prestígio → depois ative Alinhamento do Hospital em Módulos de Overhaul'
  },
  specializations: {
    icon: '🧬',
    colorClass: 'tag-academy',
    anchor: 'specialization-tree',
    labelEn: 'Hospital Specialization Tree',
    labelPt: 'Árvore de Especializações',
    pathEn: 'Requires Reputation & Prestige → then enable Hospital Specialization Tree in Overhaul Modules',
    pathPt: 'Requer Reputação e Prestígio → depois ative Árvore de Especializações em Módulos de Overhaul'
  },
  wards: {
    icon: '🛏️',
    colorClass: 'tag-ward',
    anchor: 'room-tiers-and-wards',
    labelEn: 'Room Tiers, VIP Suites & Wards',
    labelPt: 'Níveis de Quarto, Suítes VIP e Alas',
    pathEn: 'Enable in Options → Mod Settings → Hospital → Overhaul Modules → Room Tiers, VIP Suites & Wards',
    pathPt: 'Ative em Opções → Configurações de Mods → Hospital → Módulos de Overhaul → Níveis de Quarto, Suítes VIP e Alas'
  },
  blood: {
    icon: '🩸',
    colorClass: 'tag-blood',
    anchor: 'blood-transfusions',
    labelEn: 'Blood Transfusion System',
    labelPt: 'Sistema de Transfusão de Sangue',
    pathEn: 'Enable in Options → Mod Settings → Hospital → Overhaul Modules → Blood Transfusion System',
    pathPt: 'Ative em Opções → Configurações de Mods → Hospital → Módulos de Overhaul → Sistema de Transfusão de Sangue'
  },
  events: {
    icon: '🎲',
    colorClass: 'tag-event',
    anchor: 'reputation-and-rescue-events',
    labelEn: 'Reputation & Rescue Events',
    labelPt: 'Eventos de Reputação e Resgate',
    pathEn: 'Enable in Options → Mod Settings → Hospital → Overhaul Modules → Reputation & Rescue Events',
    pathPt: 'Ative em Opções → Configurações de Mods → Hospital → Módulos de Overhaul → Eventos de Reputação e Resgate'
  },
  charters: {
    icon: '📜',
    colorClass: 'tag-rep',
    anchor: 'hospital-charters',
    labelEn: 'Hospital Charters',
    labelPt: 'Cartas do Hospital',
    pathEn: 'Enable in Options → Mod Settings → Hospital → Overhaul Modules → Hospital Charters',
    pathPt: 'Ative em Opções → Configurações de Mods → Hospital → Módulos de Overhaul → Cartas do Hospital'
  },
  defense: {
    icon: '🛡️',
    colorClass: 'tag-core',
    anchor: 'allied-defense',
    labelEn: 'Allied Defense',
    labelPt: 'Defesa Aliada',
    pathEn: 'Enable in Options → Mod Settings → Hospital → Overhaul Modules → Allied Defense',
    pathPt: 'Ative em Opções → Configurações de Mods → Hospital → Módulos de Overhaul → Defesa Aliada'
  },
  academy: {
    icon: '🎓',
    colorClass: 'tag-academy',
    anchor: 'medical-academy',
    labelEn: 'Medical Academy',
    labelPt: 'Academia Médica',
    pathEn: 'Enable in Options → Mod Settings → Hospital → Overhaul Modules → Medical Academy',
    pathPt: 'Ative em Opções → Configurações de Mods → Hospital → Módulos de Overhaul → Academia Médica'
  },
  contracts: {
    icon: '🤝',
    colorClass: 'tag-rep',
    anchor: 'faction-contracts',
    labelEn: 'Faction Medical Contracts',
    labelPt: 'Contratos com Facções',
    pathEn: 'Enable in Options → Mod Settings → Hospital → Overhaul Modules → Faction Medical Contracts',
    pathPt: 'Ative em Opções → Configurações de Mods → Hospital → Módulos de Overhaul → Contratos com Facções'
  }
}

const mod = computed(() => MODULES[props.id] || MODULES.simple)
const label = computed(() => (isPt.value ? mod.value.labelPt : mod.value.labelEn))
const tooltip = computed(() => (isPt.value ? mod.value.pathPt : mod.value.pathEn))
const clickHint = computed(() =>
  isPt.value ? 'Clique para ver todos os módulos' : 'Click to view all modules'
)
const href = computed(() =>
  withBase(`${isPt.value ? '/pt-br/modules' : '/modules'}#${mod.value.anchor}`)
)

const tagEl = ref<HTMLElement | null>(null)
const visible = ref(false)
const posStyle = ref<Record<string, string>>({})

function showTooltip() {
  if (!tagEl.value || typeof window === 'undefined') return
  const rect = tagEl.value.getBoundingClientRect()
  const maxTooltipWidth = 320
  const center = rect.left + rect.width / 2
  const clampedLeft = Math.max(
    12 + maxTooltipWidth / 2,
    Math.min(window.innerWidth - 12 - maxTooltipWidth / 2, center)
  )
  posStyle.value = {
    left: `${clampedLeft}px`,
    bottom: `${window.innerHeight - rect.top + 8}px`
  }
  visible.value = true
}

function hideTooltip() {
  visible.value = false
}
</script>

<template>
  <a
    ref="tagEl"
    :href="href"
    class="mod-tag mod-tag-link"
    :class="mod.colorClass"
    @mouseenter="showTooltip"
    @mouseleave="hideTooltip"
    @focus="showTooltip"
    @blur="hideTooltip"
  >
    <span>{{ mod.icon }} {{ label }}</span>
  </a>

  <Teleport to="body">
    <div
      v-if="visible"
      class="mod-tag-floating-tooltip"
      role="tooltip"
      :style="posStyle"
    >
      <strong>{{ isPt ? 'Como ativar:' : 'How to enable:' }}</strong>
      <span>{{ tooltip }}</span>
      <em>{{ clickHint }}</em>
    </div>
  </Teleport>
</template>

<style scoped>
.mod-tag-link {
  position: relative;
  text-decoration: none !important;
  cursor: pointer;
  transition: filter 0.15s ease;
}

.mod-tag-link:hover {
  filter: brightness(1.12);
}
</style>

<style>
.mod-tag-floating-tooltip {
  position: fixed;
  transform: translateX(-50%);
  width: max-content;
  max-width: 320px;
  padding: 0.65rem 0.85rem;
  border-radius: 10px;
  background: var(--vp-c-bg-elv, #1b1b1f);
  color: var(--vp-c-text-1);
  border: 1px solid var(--vp-c-divider);
  box-shadow: 0 12px 32px rgba(0, 0, 0, 0.45);
  font-size: 0.78rem;
  font-weight: 400;
  line-height: 1.4;
  white-space: normal;
  text-align: left;
  pointer-events: none;
  z-index: 9999;
  display: flex;
  flex-direction: column;
  gap: 0.2rem;
}

.mod-tag-floating-tooltip strong {
  color: var(--vp-c-brand-1);
  font-weight: 700;
}

.mod-tag-floating-tooltip em {
  font-style: normal;
  font-size: 0.72rem;
  color: var(--vp-c-text-3);
  margin-top: 0.15rem;
}
</style>
