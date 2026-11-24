import {
  createRouter,
  createWebHistory
} from 'vue-router'

import HomeView from '../views/HomeView.vue'
import { isLoggedIn, clearToken } from '../utils/tokenStorage'
import { getCurrentUser } from '../services/authServices'


const routes = [

  {
    path: '/',
    name: 'home',
    component: HomeView
  },

  {
    path: '/mascotas',
    name: 'mascotas',
    component: () =>
      import('../views/MascotasView.vue')
  },

  {
    path: '/adoptar/:id',
    name: 'adoptar',
    component: () =>
      import('../views/AdoptarView.vue')
  },

  {
    path: '/rescates',
    name: 'rescates',
    component: () =>
      import('../views/RescatesView.vue')
  },

  {
    path: '/voluntarios',
    name: 'voluntarios',
    component: () =>
      import('../views/VoluntariosView.vue')
  },

  {
    path: '/nosotros',
    name: 'nosotros',
    component: () =>
      import('../views/NosotrosView.vue')
  },

  {
    path: '/login',
    name: 'login',
    component: () =>
      import('../views/LoginView.vue')
  },

  {
    path: '/registro',
    name: 'registro',
    component: () =>
      import('../views/RegistroView.vue')
  },

  {
    path: '/donar',
    name: 'donar',
    component: () =>
      import('../views/DonarView.vue')
  },

  /* ADMIN */

  {
    path: '/admin',
    component: () =>
      import('../views/admin/AdminLayout.vue'),

    children: [

      {
        path: '',
        name: 'admin-dashboard',
        component: () =>
          import('../views/admin/DashboardView.vue')
      },

      {
        path: 'mascotas',
        name: 'admin-mascotas',
        component: () =>
          import('../views/admin/MascotasAdminView.vue')
      },

      {
        path: 'adopciones',
        name: 'admin-adopciones',
        component: () =>
          import('../views/admin/AdopcionesAdminView.vue')
      },

      {
        path: 'rescates',
        name: 'admin-rescates',
        component: () =>
          import('../views/admin/RescatesAdminView.vue')
      },

      {
        path: 'salud',
        name: 'admin-salud',
        component: () =>
          import('../views/admin/SaludAdminView.vue')
      },

      {
        path: 'usuarios',
        name: 'admin-usuarios',
        component: () =>
          import('../views/admin/UsuariosAdminView.vue')
      },

      {
        path: 'donaciones',
        name: 'admin-donaciones',
        component: () =>
          import('../views/admin/DonacionesAdminView.vue')
      },

      

{
  path: 'voluntarios',
  name: 'admin-voluntarios',
  component: () =>
    import('../views/admin/VoluntariosAdminView.vue')
},

{
  path: 'auditoria',
  name: 'admin-auditoria',
  component: () =>
    import('../views/admin/Auditoria.vue')
}



]

    
  }

]

const router = createRouter({

  history: createWebHistory(),

  routes,

  scrollBehavior(to, from, savedPosition) {
    // Enlaces con ancla (p. ej. /#faq desde el footer): bajar a esa sección,
    // dejando espacio para la barra de navegación fija.
    if (to.hash) return { el: to.hash, top: 90, behavior: 'smooth' }
    // Botones atrás/adelante del navegador: volver a donde estaba.
    if (savedPosition) return savedPosition
    return { top: 0 }
  }

})

const DYNAMIC_IMPORT_RELOAD_KEY =
  'anhelo_dynamic_import_reload'

function isDynamicImportError(error) {
  const message = String(
    error?.message || error || ''
  )

  return (
    message.includes(
      'Failed to fetch dynamically imported module'
    ) ||
    message.includes(
      'Importing a module script failed'
    ) ||
    message.includes(
      'error loading dynamically imported module'
    )
  )
}

router.onError((error, to) => {
  if (!isDynamicImportError(error)) return

  if (
    sessionStorage.getItem(
      DYNAMIC_IMPORT_RELOAD_KEY
    ) === '1'
  ) {
    sessionStorage.removeItem(
      DYNAMIC_IMPORT_RELOAD_KEY
    )
    return
  }

  sessionStorage.setItem(
    DYNAMIC_IMPORT_RELOAD_KEY,
    '1'
  )

  window.location.assign(
    to.fullPath || window.location.pathname
  )
})

router.afterEach(() => {
  sessionStorage.removeItem(
    DYNAMIC_IMPORT_RELOAD_KEY
  )
})

/* ─────────────────────────────
   PROTEGER RUTAS
───────────────────────────── */

const rutasProtegidas = ['/perfil', '/mis-adopciones']

router.beforeEach(async (to, from, next) => {
  const requiresAuth = to.path.startsWith('/adoptar') || rutasProtegidas.includes(to.path)
  const requiresAdmin = to.path.startsWith('/admin')

  if (!requiresAuth && !requiresAdmin) {
    return next()
  }

  if (!isLoggedIn()) {
    return next('/login')
  }

  try {
    const user = await getCurrentUser()
    if (requiresAdmin && !user.roles?.includes('Admin')) {
      return next('/')
    }
    next()
  } catch {
    clearToken()
    next('/login')
  }
})

export default router

