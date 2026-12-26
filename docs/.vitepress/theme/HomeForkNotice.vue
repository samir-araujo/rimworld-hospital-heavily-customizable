<script setup lang="ts">
import { computed } from 'vue'
import { useData } from 'vitepress'

const { lang } = useData()
const isPt = computed(() => lang.value === 'pt-BR')
</script>

<template>
  <div class="fork-notice">
    <div class="fork-notice-header">
      <template v-if="isPt">
        <strong>Fork do clássico <a href="https://steamcommunity.com/sharedfiles/filedetails/?id=2992224079" target="_blank" rel="noopener">Hospital</a> do Adamas</strong> — dois jeitos de jogar no mesmo mod:
      </template>
      <template v-else>
        <strong>Fork of Adamas's classic <a href="https://steamcommunity.com/sharedfiles/filedetails/?id=2992224079" target="_blank" rel="noopener">Hospital</a> mod</strong> — two ways to play in one mod:
      </template>
    </div>

    <div class="fork-notice-grid">
      <div class="fork-pill">
        <span class="fork-pill-icon">🩺</span>
        <div>
          <strong v-if="isPt">Exatamente como o original (Simple Mode)</strong>
          <strong v-else>Exactly like the original (Simple Mode)</strong>
          <p v-if="isPt">Ativo por padrão. Mantém a experiência fiel que o Adamas criou, com correções e sliders opcionais.</p>
          <p v-else>Active by default. Keeps Adamas's classic gameplay intact, with bug fixes and optional tuning sliders.</p>
        </div>
      </div>

      <div class="fork-pill fork-pill-accent">
        <span class="fork-pill-icon">🏥</span>
        <div>
          <strong v-if="isPt">Nossa versão completa (Full Overhaul)</strong>
          <strong v-else>Our full expansion (Full Overhaul)</strong>
          <p v-if="isPt">Opcional em 1 clique nas configurações: Reputação, Especializações, VIPs, Transfusões, 25 Eventos, Cartas, Academia e Contratos.</p>
          <p v-else>Optional 1-click toggle in Mod Settings: Reputation, Specializations, VIPs, Blood Transfusions, 25 Events, Charters, Academy &amp; Contracts.</p>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
.fork-notice {
  margin: 1.75rem auto 0;
  max-width: 820px;
  padding: 1rem 1.2rem;
  border-radius: 14px;
  background: var(--vp-c-bg-soft);
  border: 1px solid var(--vp-c-divider);
  text-align: left;
}

.fork-notice-header {
  font-size: 0.95rem;
  color: var(--vp-c-text-1);
  margin-bottom: 0.85rem;
  text-align: center;
}

.fork-notice-header a {
  color: var(--vp-c-brand-1);
  font-weight: 600;
  text-decoration: underline;
  text-underline-offset: 3px;
}

.fork-notice-grid {
  display: grid;
  grid-template-columns: 1fr;
  gap: 0.75rem;
}

@media (min-width: 720px) {
  .fork-notice-grid {
    grid-template-columns: 1fr 1fr;
  }
}

.fork-pill {
  display: flex;
  align-items: flex-start;
  gap: 0.7rem;
  padding: 0.75rem 0.9rem;
  border-radius: 10px;
  background: var(--vp-c-bg);
  border: 1px solid var(--vp-c-divider);
}

.fork-pill-accent {
  border-color: rgba(16, 185, 129, 0.45);
  background: var(--vp-c-brand-soft);
}

.fork-pill-icon {
  font-size: 1.35rem;
  line-height: 1.2;
  flex-shrink: 0;
}

.fork-pill strong {
  display: block;
  font-size: 0.9rem;
  color: var(--vp-c-text-1);
  margin-bottom: 0.2rem;
}

.fork-pill p {
  margin: 0;
  font-size: 0.84rem;
  line-height: 1.45;
  color: var(--vp-c-text-2);
}
</style>
