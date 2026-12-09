import { defineStore } from 'pinia'
import { ref, computed } from 'vue'
import { login as apiLogin, register as apiRegister, logout as apiLogout, getCurrentUser, uploadProfilePhoto, deleteProfilePhoto } from '../services/authServices'
import { isLoggedIn } from '../utils/tokenStorage'
import { updateMyProfile } from '../services/meServices'

export const useAuthStore = defineStore('auth', () => {
  const user = ref(null)
  const isReady = ref(false)

  async function init() {
    if (!isLoggedIn()) {
      user.value = null
      isReady.value = true
      return
    }

    try {
      user.value = await getCurrentUser()
    } catch {
      user.value = null
      apiLogout()
    } finally {
      isReady.value = true
    }
  }

  async function login(credentials) {
    const data = await apiLogin(credentials)
    user.value = data
    return data
  }

  async function register(userData) {
    const data = await apiRegister(userData)
    user.value = data
    return data
  }

  function logout() {
    apiLogout()
    user.value = null
  }

  async function updatePhoto(file) {
    const data = await uploadProfilePhoto(file)
    user.value = data
    return data
  }

  async function updateProfile(profile) {
    const data = await updateMyProfile(profile)
    user.value = data
    return data
  }

  async function removePhoto() {
    const data = await deleteProfilePhoto()
    user.value = data
    return data
  }

  const isAdmin = computed(() => user.value?.roles?.includes('Admin') ?? false)
  const isVolunteer = computed(() => user.value?.roles?.includes('Voluntario') ?? false)

  return { user, isReady, init, login, register, logout, updatePhoto, removePhoto, updateProfile, isAdmin, isVolunteer }
})
