import { describe, expect, it } from 'vitest'
import { addToSelection, isPdfFile } from '../utils/fileSelection'

function file(name: string, type = ''): File {
  return new File(['%PDF-'], name, { type })
}

describe('isPdfFile', () => {
  it('accepts the .pdf extension in any case or the PDF type', () => {
    expect(isPdfFile(file('a.PDF'))).toBe(true)
    expect(isPdfFile(file('scan', 'application/pdf'))).toBe(true)
    expect(isPdfFile(file('notas.txt', 'text/plain'))).toBe(false)
  })
})

describe('addToSelection', () => {
  it('keeps PDFs, reports the rest and skips names already selected', () => {
    const current = [file('a.pdf')]

    const result = addToSelection(current, [file('a.pdf'), file('b.pdf'), file('notas.txt')])

    expect(result.files.map((selected) => selected.name)).toEqual(['a.pdf', 'b.pdf'])
    expect(result.ignoredFileNames).toEqual(['notas.txt'])
  })
})
