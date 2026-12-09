import { describe, it, expect } from 'vitest'
import { splitPhoneWithCode } from '../data/paises'

describe('splitPhoneWithCode', () => {
  it('separa código de país y número limpio', () => {
    const res = splitPhoneWithCode('+506 8840-3334')
    expect(res.code?.code).toBe('+506')
    expect(res.number).toBe('88403334')
  })

  it('maneja valores vacíos o sin código sin lanzar error', () => {
    expect(splitPhoneWithCode('')).toEqual({ code: null, number: '' })
    expect(splitPhoneWithCode('88887777')).toEqual({ code: null, number: '88887777' })
  })
})
