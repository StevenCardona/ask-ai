import { describe, expect, it } from 'vitest'
import { concatSamples, downsample, encodeWav, rms } from '../utils/wav'

describe('rms', () => {
  it('is 0 for silence and the amplitude for a square wave', () => {
    expect(rms(new Float32Array(100))).toBe(0)
    expect(rms(Float32Array.from({ length: 100 }, (_value, index) => (index % 2 === 0 ? 0.5 : -0.5)))).toBeCloseTo(0.5)
  })
})

describe('concatSamples', () => {
  it('joins frames in order', () => {
    expect(Array.from(concatSamples([Float32Array.of(1, 2), Float32Array.of(3)]))).toEqual([1, 2, 3])
  })
})

describe('downsample', () => {
  it('goes from 48 kHz to 16 kHz averaging each group of three samples', () => {
    const output = downsample(Float32Array.of(0.3, 0.3, 0.3, -0.6, -0.6, -0.6), 48000, 16000)

    expect(output).toHaveLength(2)
    expect(output[0]).toBeCloseTo(0.3)
    expect(output[1]).toBeCloseTo(-0.6)
  })

  it('keeps the samples when the rate is already low enough', () => {
    const samples = Float32Array.of(0.1, 0.2)
    expect(downsample(samples, 16000, 16000)).toBe(samples)
  })
})

describe('encodeWav', () => {
  it('writes a mono 16 kHz PCM 16-bit WAV header and clamped samples', async () => {
    const blob = encodeWav(Float32Array.of(0, 1, -1, 2), 16000)
    const view = new DataView(await blob.arrayBuffer())
    const text = (offset: number, length: number) => {
      return String.fromCharCode(...new Uint8Array(view.buffer, offset, length))
    }

    expect(blob.type).toBe('audio/wav')
    expect(blob.size).toBe(44 + 4 * 2)
    expect(text(0, 4)).toBe('RIFF')
    expect(text(8, 4)).toBe('WAVE')
    expect(view.getUint16(20, true)).toBe(1) // PCM
    expect(view.getUint16(22, true)).toBe(1) // mono
    expect(view.getUint32(24, true)).toBe(16000)
    expect(view.getUint16(34, true)).toBe(16) // bits
    expect(view.getUint32(40, true)).toBe(8) // data size
    expect(view.getInt16(44, true)).toBe(0)
    expect(view.getInt16(46, true)).toBe(32767)
    expect(view.getInt16(48, true)).toBe(-32768)
    expect(view.getInt16(50, true)).toBe(32767) // 2 is clamped to 1
  })
})
