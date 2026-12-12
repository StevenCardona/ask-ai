import type { ByteStream } from './httpClient'
export interface ServerSentEvent {
  name: string
  data: unknown
}

/**
 * Reads a `text/event-stream` body (api-reference §6, from `httpClient.stream`) and calls `onEvent` for every
 * `event:` / `data:` block.
 * `data` is parsed as JSON. Resolves when the server closes the stream.
 */
export async function readServerSentEvents(
  body: ByteStream,
  onEvent: (serverSentEvent: ServerSentEvent) => void,
): Promise<void> {
  const reader = body.pipeThrough(new TextDecoderStream()).getReader()
  let buffer = ''
  let eventName = 'message'
  let dataLines: string[] = []

  const dispatch = () => {
    if (dataLines.length > 0) {
      onEvent({ name: eventName, data: JSON.parse(dataLines.join('\n')) })
    }
    eventName = 'message'
    dataLines = []
  }

  const handleLine = (line: string) => {
    if (line === '') {
      dispatch()
    } else if (line.startsWith('event:')) {
      eventName = line.slice('event:'.length).trim()
    } else if (line.startsWith('data:')) {
      dataLines.push(line.slice('data:'.length).trimStart())
    }
  }

  for (;;) {
    const { value, done } = await reader.read()
    if (done) {
      break
    }
    buffer += value
    const lines = buffer.split(/\r?\n/)
    buffer = lines.pop() ?? ''
    for (const line of lines) {
      handleLine(line)
    }
  }

  if (buffer.length > 0) {
    handleLine(buffer)
  }
  dispatch()
}
