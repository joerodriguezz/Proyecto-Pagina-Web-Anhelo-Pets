import { get, post, remove } from '../api/api'
import { setToken, clearToken } from '../utils/tokenStorage'

export const login = async (credentials) => {
    const { data } = await post('/api/auth/login', credentials)
    setToken(data.token)
    return data
}

export const register = async (user) => {
    const { data } = await post('/api/auth/register', user)
    setToken(data.token)
    return data
}

export const requestRegistrationCode = (email, firstName) => {
    return post('/api/auth/register/request-code', { email, firstName })
}

// Se consulta antes de enviar el código de verificación del registro.
export const isEmailAvailable = async (email) => {
    const { data } = await post('/api/auth/email-available', { email })
    return data.available
}

export const logout = () => {
    clearToken()
}

export const getCurrentUser = async () => {
    const { data } = await get('/api/auth/me')
    setToken(data.token)
    return data
}

// El código lo genera, envía por correo y valida el backend.
export const requestPasswordResetCode = (email) => {
    return post('/api/auth/password-reset/request', { email })
}

export const verifyPasswordResetCode = (email, code) => {
    return post('/api/auth/password-reset/verify', { email, code })
}

export const resetPasswordByEmail = (email, code, newPassword) => {
    return post('/api/auth/password-reset', { email, code, newPassword })
}

export const uploadProfilePhoto = async (file) => {
    const formData = new FormData()
    formData.append('file', file)
    const { data } = await post('/api/auth/me/photo', formData)
    setToken(data.token)
    return data
}

export const deleteProfilePhoto = async () => {
    const { data } = await remove('/api/auth/me/photo')
    setToken(data.token)
    return data
}
