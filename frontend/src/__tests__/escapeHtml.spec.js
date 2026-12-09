import { describe, it, expect } from 'vitest'
import { escapeHtml } from '../utils/escapeHtml'

describe('escapeHtml', () => {
  it('escapa etiquetas HTML peligrosas', () => {
    expect(escapeHtml('<script>alert("xss")</script>')).toBe(
      '&lt;script&gt;alert(&quot;xss&quot;)&lt;/script&gt;'
    )
  })
})
