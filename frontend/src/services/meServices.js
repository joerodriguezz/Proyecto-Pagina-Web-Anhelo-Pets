import { get, put } from '../api/api'

// Todo filtrado en el backend por el usuario del token.
export const getMyAdoptions = () => get('/api/me/adoptions')
export const getMyDonations = () => get('/api/me/donations')

export const updateMyProfile = async (profile) => {
    const { data } = await put('/api/me/profile', profile)
    return data
}
