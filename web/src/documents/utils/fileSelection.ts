export function isPdfFile(file: File): boolean {
  return file.name.toLowerCase().endsWith('.pdf') || file.type === 'application/pdf'
}

export interface SelectionResult {
  files: File[]
  ignoredFileNames: string[]
}

/** Adds the new files to the selection: PDFs only, one file per name (the upload events are keyed by name). */
export function addToSelection(currentFiles: File[], incomingFiles: File[]): SelectionResult {
  const newPdfFiles = incomingFiles.filter((incomingFile) => {
    return isPdfFile(incomingFile) && !currentFiles.some((currentFile) => currentFile.name === incomingFile.name)
  })
  const ignoredFileNames = incomingFiles.filter((incomingFile) => !isPdfFile(incomingFile)).map((file) => file.name)
  return { files: [...currentFiles, ...newPdfFiles], ignoredFileNames }
}
