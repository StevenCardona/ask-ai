import { httpClient } from '@/shared/api/httpClient'
import type { Transcription } from '../models/dictation'

/** Voice dictation endpoint, any role (api-reference §4.6). Audio is processed in memory and never stored. */
export const audioApi = {
  /** One phrase (WAV) → its text; `previousText` keeps the new phrase consistent with what is already written. */
  transcribe(wav: Blob, previousText: string): Promise<Transcription> {
    const formData = new FormData()
    formData.append('audio', wav, 'phrase.wav')
    formData.append('previousText', previousText)
    return httpClient.post<Transcription>('/audio/transcribe', formData)
  },
}
