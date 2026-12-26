import { defineConfig } from 'vitepress'

const repoUrl = 'https://github.com/samir-araujo/rimworld-hospital-heavily-customizable'
const workshopUrl = 'https://steamcommunity.com/sharedfiles/filedetails/?id=3860973353'

export default defineConfig({
  base: '/rimworld-hospital-heavily-customizable/',
  title: 'Hospital (Heavily Customizable)',
  description: 'Official bilingual wiki for Hospital (Heavily Customizable) — RimWorld 1.6 & 1.7 mod',
  lastUpdated: true,
  cleanUrls: true,
  markdown: {
    config: (md) => {
      const defaultFence = md.renderer.rules.fence!
      md.renderer.rules.fence = (tokens, idx, options, env, self) => {
        const token = tokens[idx]
        if (token.info.trim() === 'mermaid') {
          return `<Mermaid code="${encodeURIComponent(token.content)}" />`
        }
        return defaultFence(tokens, idx, options, env, self)
      }
    }
  },
    head: [
      ['meta', { name: 'theme-color', content: '#10b981' }],
      ['meta', { property: 'og:type', content: 'website' }],
      ['meta', { property: 'og:title', content: 'Hospital (Heavily Customizable) — Official Wiki' }],
      ['meta', { property: 'og:description', content: 'Turn your RimWorld colony into the world\'s hospital. Simple Mode & Full Overhaul guide.' }]
    ],

    themeConfig: {
      socialLinks: [
        { icon: 'github', link: repoUrl }
      ],

      // Built-in local fuzzy search (zero cost, works out of the box).
      // Post-publish: can be upgraded to Algolia DocSearch Open Source (eligible under GNU GPL v3)
      // by switching provider to 'algolia' and adding appId, apiKey, and indexName.
      search: {
        provider: 'local',
        options: {
          detailedView: true,
          miniSearch: {
            searchOptions: {
              fuzzy: 0.2,
              prefix: true,
              boost: {
                title: 4,
                text: 2,
                titles: 1.5
              }
            }
          },
          locales: {
            'pt-br': {
              translations: {
                button: {
                  buttonText: 'Pesquisar',
                  buttonAriaLabel: 'Pesquisar na Wiki'
                },
                modal: {
                  displayDetails: 'Mostrar lista detalhada',
                  resetButtonTitle: 'Limpar busca',
                  backButtonTitle: 'Fechar busca',
                  noResultsText: 'Nenhum resultado encontrado para',
                  footer: {
                    selectText: 'selecionar',
                    selectKeyAriaLabel: 'enter',
                    navigateText: 'navegar',
                    navigateUpKeyAriaLabel: 'seta para cima',
                    navigateDownKeyAriaLabel: 'seta para baixo',
                    closeText: 'fechar',
                    closeKeyAriaLabel: 'escape'
                  }
                }
              }
            }
          }
        }
      },

      footer: {
        message: 'Released under the GNU GPL v3.0 License. Fork of Adamas\'s Hospital.',
        copyright: 'Hospital (Heavily Customizable) — RimWorld 1.6 & 1.7'
      }
    },

    locales: {
      root: {
        label: 'English',
        lang: 'en-US',
        title: 'Hospital (Heavily Customizable)',
        description: 'Official wiki for Hospital (Heavily Customizable) — RimWorld 1.6 & 1.7',
        themeConfig: {
          nav: [
            { text: 'Getting Started', link: '/getting-started' },
            { text: 'Modules', link: '/modules' },
            { text: 'Full Overhaul', link: '/reputation-and-alignment' },
            { text: 'FAQ', link: '/faq' },
            { text: 'Steam Workshop', link: workshopUrl },
            { text: 'Report Issue', link: `${repoUrl}/issues/new/choose` }
          ],
          sidebar: [
            {
              text: 'Start Here',
              items: [
                { text: 'Overview & Playstyles', link: '/' },
                { text: 'Getting Started & Presets', link: '/getting-started' },
                { text: 'All Modules Directory', link: '/modules' },
                { text: 'Simple Mode, Economy & Chaos', link: '/simple-mode' }
              ]
            },
            {
              text: 'Full Overhaul Systems',
              items: [
                { text: 'Reputation, Prestige & Alignment', link: '/reputation-and-alignment' },
                { text: 'Specialization Tree', link: '/specializations' },
                { text: 'Wards, VIP Suites & Blood Transfusions', link: '/wards-and-blood' },
                { text: 'Events, Charters & Allied Defense', link: '/events-and-charters' },
                { text: 'Medical Academy & Faction Contracts', link: '/academy-and-contracts' }
              ]
            },
            {
              text: 'Reference & Community',
              items: [
                { text: 'Compatibility & Debug Tools', link: '/compatibility-and-debug' },
                { text: 'FAQ & Troubleshooting', link: '/faq' },
                { text: 'Upcoming: Living Hospital', link: '/roadmap' }
              ]
            }
          ],
          editLink: {
            pattern: `${repoUrl}/edit/master/docs/:path`,
            text: 'Suggest an edit on GitHub'
          }
        }
      },

      'pt-br': {
        label: 'Português (BR)',
        lang: 'pt-BR',
        link: '/pt-br/',
        title: 'Hospital (Heavily Customizable)',
        description: 'Wiki oficial do mod Hospital (Heavily Customizable) para RimWorld 1.6 e 1.7',
        themeConfig: {
          nav: [
            { text: 'Primeiros Passos', link: '/pt-br/getting-started' },
            { text: 'Módulos', link: '/pt-br/modules' },
            { text: 'Full Overhaul', link: '/pt-br/reputation-and-alignment' },
            { text: 'FAQ', link: '/pt-br/faq' },
            { text: 'Oficina Steam', link: workshopUrl },
            { text: 'Reportar Problema', link: `${repoUrl}/issues/new/choose` }
          ],
          sidebar: [
            {
              text: 'Comece Aqui',
              items: [
                { text: 'Visão Geral e Perfis', link: '/pt-br/' },
                { text: 'Primeiros Passos e Presets', link: '/pt-br/getting-started' },
                { text: 'Catálogo de Módulos', link: '/pt-br/modules' },
                { text: 'Simple Mode, Economia e Caos', link: '/pt-br/simple-mode' }
              ]
            },
            {
              text: 'Sistemas do Full Overhaul',
              items: [
                { text: 'Reputação, Prestígio e Alinhamento', link: '/pt-br/reputation-and-alignment' },
                { text: 'Árvore de Especializações', link: '/pt-br/specializations' },
                { text: 'Alas, Suítes VIP e Transfusão de Sangue', link: '/pt-br/wards-and-blood' },
                { text: 'Eventos, Cartas e Defesa Aliada', link: '/pt-br/events-and-charters' },
                { text: 'Academia Médica e Contratos', link: '/pt-br/academy-and-contracts' }
              ]
            },
            {
              text: 'Referência e Comunidade',
              items: [
                { text: 'Compatibilidade e Ferramentas Debug', link: '/pt-br/compatibility-and-debug' },
                { text: 'FAQ e Solução de Problemas', link: '/pt-br/faq' },
                { text: 'Em Breve: Living Hospital', link: '/pt-br/roadmap' }
              ]
            }
          ],
          outline: {
            label: 'Nesta página'
          },
          docFooter: {
            prev: 'Página anterior',
            next: 'Próxima página'
          },
          lastUpdated: {
            text: 'Atualizado em'
          },
          returnToTopLabel: 'Voltar ao topo',
          sidebarMenuLabel: 'Menu',
          darkModeSwitchLabel: 'Tema',
          editLink: {
            pattern: `${repoUrl}/edit/master/docs/:path`,
            text: 'Sugerir edição no GitHub'
          }
        }
      }
    }
  })
