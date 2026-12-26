<script setup lang="ts">
import { ref, onMounted, watch } from 'vue'
import { useData } from 'vitepress'

const props = defineProps<{
  code: string
}>()

const { isDark } = useData()
const svg = ref('')
const error = ref('')

async function renderDiagram() {
  try {
    const mermaid = (await import('mermaid')).default
    const dark = isDark.value
    mermaid.initialize({
      startOnLoad: false,
      securityLevel: 'loose',
      theme: 'base',
      flowchart: {
        useMaxWidth: false,
        htmlLabels: true,
        nodeSpacing: 36,
        rankSpacing: 38,
        padding: 14
      },
      themeVariables: dark
        ? {
            fontSize: '15px',
            fontFamily: 'inherit',
            primaryColor: '#132a23',
            primaryTextColor: '#ecfdf5',
            primaryBorderColor: '#10b981',
            lineColor: '#34d399',
            secondaryColor: '#1e293b',
            tertiaryColor: '#18181b',
            background: 'transparent',
            mainBkg: '#132a23',
            nodeBorder: '#10b981',
            edgeLabelBackground: '#1b1b1f'
          }
        : {
            fontSize: '15px',
            fontFamily: 'inherit',
            primaryColor: '#ecfdf5',
            primaryTextColor: '#064e3b',
            primaryBorderColor: '#059669',
            lineColor: '#059669',
            secondaryColor: '#f0fdf4',
            tertiaryColor: '#ffffff',
            background: 'transparent',
            mainBkg: '#ecfdf5',
            nodeBorder: '#059669',
            edgeLabelBackground: '#ffffff'
          }
    })
    const id = 'mermaid-' + Math.random().toString(36).slice(2, 10)
    const { svg: rendered } = await mermaid.render(id, decodeURIComponent(props.code))
    svg.value = rendered
    error.value = ''
  } catch (e: any) {
    error.value = e?.message || 'Failed to render diagram'
  }
}

onMounted(renderDiagram)
watch(isDark, renderDiagram)
</script>

<template>
  <div class="mermaid-wrapper">
    <div v-if="svg" class="mermaid-svg" v-html="svg" />
    <pre v-else-if="error" class="mermaid-error">{{ error }}</pre>
  </div>
</template>

<style scoped>
.mermaid-wrapper {
  display: flex;
  justify-content: center;
  margin: 1.5rem 0;
  padding: 1.25rem;
  border-radius: 12px;
  background: var(--vp-c-bg-soft);
  border: 1px solid var(--vp-c-divider);
  overflow: hidden;
}
.mermaid-svg {
  width: 100%;
  display: flex;
  justify-content: center;
}
.mermaid-svg :deep(svg) {
  max-width: 100%;
  height: auto;
}
.mermaid-svg :deep(p) {
  margin: 0 !important;
  line-height: 1.35 !important;
}
.mermaid-svg :deep(.nodeLabel) {
  line-height: 1.35 !important;
}
.mermaid-svg :deep(foreignObject) {
  overflow: visible;
}
.mermaid-svg :deep(foreignObject > div) {
  display: flex !important;
  align-items: center;
  justify-content: center;
  height: 100%;
  width: 100%;
}
.mermaid-error {
  color: var(--vp-c-danger-1);
  font-size: 0.85rem;
}
</style>
