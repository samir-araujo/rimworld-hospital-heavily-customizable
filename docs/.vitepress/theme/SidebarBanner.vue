<script setup lang="ts">
import { computed } from 'vue'
import { useData, withBase } from 'vitepress'

const { lang } = useData()
const homeHref = computed(() =>
  withBase(lang.value === 'pt-BR' ? '/pt-br/' : '/')
)
const bannerSrc = withBase('/preview.png')
</script>

<template>
  <a :href="homeHref" class="sidebar-banner" title="Hospital (Heavily Customizable)">
    <img :src="bannerSrc" alt="Hospital (Heavily Customizable)" />
  </a>
</template>

<style scoped>
.sidebar-banner {
  display: block;
  margin: 0.75rem 0 1rem 0;
  border-radius: 10px;
  overflow: hidden;
  border: 1px solid rgba(16, 185, 129, 0.35);
  box-shadow: 0 6px 18px rgba(0, 0, 0, 0.25);
}

.sidebar-banner img {
  display: block;
  width: 100%;
  height: auto;
}
</style>
