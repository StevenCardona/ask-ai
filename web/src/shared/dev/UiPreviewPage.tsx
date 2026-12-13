import { Mic, Plus, Search, Send, Trash2 } from 'lucide-react'
import { useState, type ReactNode } from 'react'
import { es } from '@/i18n/es'
import { Badge } from '@/shared/components/Badge'
import { Button } from '@/shared/components/Button'
import { ConfirmDialog } from '@/shared/components/ConfirmDialog'
import { LoadingDots } from '@/shared/components/LoadingDots'
import { Logo } from '@/shared/components/Logo'
import { ProgressBar } from '@/shared/components/ProgressBar'
import { Spinner } from '@/shared/components/Spinner'
import { TextField } from '@/shared/components/TextField'
import { useToast } from '@/shared/hooks/useToast'

/** Development only (`/dev/ui`): every base component, to compare with docs/design/design-system.png. */
export function UiPreviewPage() {
  const showToast = useToast()
  const [isDialogOpen, setIsDialogOpen] = useState(false)

  return (
    <section className="mx-auto flex w-full max-w-4xl flex-col gap-10 px-page-x py-8">
      <h1 className="text-h1 text-on-background">{es.uiPreview.title}</h1>

      <PreviewGroup title={es.uiPreview.buttons}>
        <Button icon={Send}>{es.uiPreview.send}</Button>
        <Button variant="secondary">{es.common.cancel}</Button>
        <Button icon={Plus}>{es.uiPreview.uploadPdf}</Button>
        <Button variant="destructive" icon={Trash2}>
          {es.uiPreview.delete}
        </Button>
        <Button loading>{es.uiPreview.send}</Button>
        <Button variant="icon" icon={Mic} aria-label={es.uiPreview.dictate} />
      </PreviewGroup>

      <PreviewGroup title={es.uiPreview.fields}>
        <TextField
          label={es.uiPreview.searchLabel}
          hideLabel
          icon={Search}
          placeholder={es.uiPreview.searchPlaceholder}
          className="w-72"
        />
        <TextField label={es.uiPreview.emailLabel} type="email" error={es.uiPreview.emailError} className="w-72" />
      </PreviewGroup>

      <PreviewGroup title={es.uiPreview.badges}>
        <Badge tone="success">{es.uiPreview.processed}</Badge>
        <Badge tone="processing">{es.uiPreview.processing}</Badge>
        <Badge tone="warning">{es.uiPreview.willRetry}</Badge>
        <Badge tone="error">{es.uiPreview.failed}</Badge>
        <Badge tone="neutral">{es.uiPreview.ocr}</Badge>
      </PreviewGroup>

      <PreviewGroup title={es.uiPreview.loadingStates}>
        <LoadingDots label={es.uiPreview.thinking} />
        <Spinner />
        <div className="w-72">
          <ProgressBar value={0.6} label={es.uiPreview.processing} />
        </div>
      </PreviewGroup>

      <PreviewGroup title={es.uiPreview.feedback}>
        <Button
          variant="secondary"
          onClick={() => {
            showToast({ tone: 'success', message: es.uiPreview.successToast })
          }}
        >
          {es.uiPreview.showSuccessToast}
        </Button>
        <Button
          variant="secondary"
          onClick={() => {
            showToast({ tone: 'error', message: es.errors.generic })
          }}
        >
          {es.uiPreview.showErrorToast}
        </Button>
        <Button
          variant="secondary"
          onClick={() => {
            setIsDialogOpen(true)
          }}
        >
          {es.uiPreview.openDialog}
        </Button>
      </PreviewGroup>

      <PreviewGroup title={es.uiPreview.logos}>
        <Logo height={48} />
        <Logo variant="mark" height={48} />
      </PreviewGroup>

      <ConfirmDialog
        open={isDialogOpen}
        title={es.uiPreview.dialogTitle}
        message={es.uiPreview.dialogMessage}
        confirmLabel={es.uiPreview.delete}
        onConfirm={() => {
          setIsDialogOpen(false)
        }}
        onCancel={() => {
          setIsDialogOpen(false)
        }}
      />
    </section>
  )
}

function PreviewGroup({ title, children }: { title: string; children: ReactNode }) {
  return (
    <div className="flex flex-col gap-4">
      <h2 className="text-h3 text-on-background">{title}</h2>
      <div className="flex flex-wrap items-center gap-4 rounded-xl border border-outline-subtle bg-surface/40 p-6">
        {children}
      </div>
    </div>
  )
}
