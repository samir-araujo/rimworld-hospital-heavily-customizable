import { h } from 'vue'
import DefaultTheme from 'vitepress/theme'
import Mermaid from './Mermaid.vue'
import HomeForkNotice from './HomeForkNotice.vue'
import ModuleTag from './ModuleTag.vue'
import SidebarBanner from './SidebarBanner.vue'
import './custom.css'

export default {
  extends: DefaultTheme,
  Layout() {
    return h(DefaultTheme.Layout, null, {
      'home-hero-actions-after': () => h(HomeForkNotice),
      'sidebar-nav-before': () => h(SidebarBanner)
    })
  },
  enhanceApp({ app }: { app: any }) {
    app.component('Mermaid', Mermaid)
    app.component('ModuleTag', ModuleTag)
  }
}
