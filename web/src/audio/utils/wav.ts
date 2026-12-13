/** Sample rate the API recommends (api-reference §4.6). */
export const targetSampleRate = 16000

/** Root mean square of a frame (0 = silence, ~1 = full scale): the "level" of the sound. */
export function rms(samples: Float32Array): number {
  if (samples.length === 0) {
    return 0
  }
  let sumOfSquares = 0
  for (const sample of samples) {
    sumOfSquares += sample * sample
  }
  return Math.sqrt(sumOfSquares / samples.length)
}

/** Joins the captured frames into one buffer. */
export function concatSamples(frames: Float32Array[]): Float32Array {
  const totalLength = frames.reduce((sum, frame) => sum + frame.length, 0)
  const joined = new Float32Array(totalLength)
  let offset = 0
  for (const frame of frames) {
    joined.set(frame, offset)
    offset += frame.length
  }
  return joined
}

/** Lowers the sample rate by averaging the samples that fall into each output sample. */
export function downsample(samples: Float32Array, fromRate: number, toRate: number): Float32Array {
  if (toRate >= fromRate) {
    return samples
  }
  const ratio = fromRate / toRate
  const output = new Float32Array(Math.floor(samples.length / ratio))
  for (let outputIndex = 0; outputIndex < output.length; outputIndex++) {
    const start = Math.floor(outputIndex * ratio)
    const end = Math.min(Math.floor((outputIndex + 1) * ratio), samples.length)
    let sum = 0
    for (let inputIndex = start; inputIndex < end; inputIndex++) {
      sum += samples[inputIndex]
    }
    output[outputIndex] = sum / Math.max(1, end - start)
  }
  return output
}

/** WAV file (RIFF, PCM 16-bit, mono) from samples in -1..1. */
export function encodeWav(samples: Float32Array, sampleRate: number): Blob {
  const bytesPerSample = 2
  const dataSize = samples.length * bytesPerSample
  const buffer = new ArrayBuffer(44 + dataSize)
  const view = new DataView(buffer)
  const writeText = (offset: number, text: string) => {
    for (let index = 0; index < text.length; index++) {
      view.setUint8(offset + index, text.charCodeAt(index))
    }
  }

  writeText(0, 'RIFF')
  view.setUint32(4, 36 + dataSize, true)
  writeText(8, 'WAVE')
  writeText(12, 'fmt ')
  view.setUint32(16, 16, true) // fmt chunk size
  view.setUint16(20, 1, true) // PCM
  view.setUint16(22, 1, true) // mono
  view.setUint32(24, sampleRate, true)
  view.setUint32(28, sampleRate * bytesPerSample, true) // byte rate
  view.setUint16(32, bytesPerSample, true) // block align
  view.setUint16(34, 16, true) // bits per sample
  writeText(36, 'data')
  view.setUint32(40, dataSize, true)

  samples.forEach((sample, index) => {
    const clamped = Math.max(-1, Math.min(1, sample))
    view.setInt16(44 + index * bytesPerSample, clamped < 0 ? clamped * 0x8000 : clamped * 0x7fff, true)
  })

  return new Blob([buffer], { type: 'audio/wav' })
}
