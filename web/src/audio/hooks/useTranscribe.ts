import { useMutation } from '@tanstack/react-query'
import { audioApi } from '../apis/audioApi'

interface TranscribeVariables {
  wav: Blob
  previousText: string
}

/** A mutation, so a `401` ends the session like any other call. */
export function useTranscribe() {
  return useMutation({
    mutationFn: ({ wav, previousText }: TranscribeVariables) => {
      return audioApi.transcribe(wav, previousText)
    },
  })
}
