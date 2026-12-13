import { useState, type FormEvent } from 'react'
import { es } from '@/i18n/es'
import { Alert } from '@/shared/components/Alert'
import { Button } from '@/shared/components/Button'
import { Dialog } from '@/shared/components/Dialog'
import { PasswordField } from '@/shared/components/PasswordField'
import { TextField } from '@/shared/components/TextField'
import { maxUserEmailChars, maxUserNameChars, maxUserPhoneChars, minPasswordLength } from '@/shared/constants/limits'
import type { PortalUser, UserFormErrors, UserFormValues } from '../models/user'
import { validateUserForm } from '../utils/userForm'

interface UserFormDialogProps {
  /** `null` = closed; `{ user: null }` = create; `{ user }` = edit. */
  target: { user: PortalUser | null } | null
  isSaving: boolean
  /** Errors the API returned, already placed under their field. */
  serverErrors: UserFormErrors
  /** API error that belongs to no field. */
  formError: string | null
  onSubmit: (values: UserFormValues) => void
  onCancel: () => void
}

/** Create or edit a portal user. The form starts again every time it opens. */
export function UserFormDialog({ target, isSaving, serverErrors, formError, onSubmit, onCancel }: UserFormDialogProps) {
  const title = target?.user ? es.users.editTitle : es.users.createTitle
  return (
    <Dialog open={target !== null} title={title} onClose={onCancel}>
      {target ? (
        <UserForm
          key={target.user?.id ?? 'new'}
          user={target.user}
          isSaving={isSaving}
          serverErrors={serverErrors}
          formError={formError}
          onSubmit={onSubmit}
          onCancel={onCancel}
        />
      ) : null}
    </Dialog>
  )
}

interface UserFormProps extends Omit<UserFormDialogProps, 'target'> {
  user: PortalUser | null
}

function UserForm({ user, isSaving, serverErrors, formError, onSubmit, onCancel }: UserFormProps) {
  const mode = user ? 'edit' : 'create'
  const [values, setValues] = useState<UserFormValues>({
    fullName: user?.fullName ?? '',
    email: user?.email ?? '',
    phoneNumber: user?.phoneNumber ?? '',
    password: '',
  })
  const [clientErrors, setClientErrors] = useState<UserFormErrors>({})
  const errorFor = (field: keyof UserFormValues) => {
    return clientErrors[field] ?? serverErrors[field]
  }

  function setField(field: keyof UserFormValues, value: string) {
    setValues((currentValues) => ({ ...currentValues, [field]: value }))
  }

  function handleSubmit(submitEvent: FormEvent<HTMLFormElement>) {
    submitEvent.preventDefault()
    const errors = validateUserForm(values, mode)
    setClientErrors(errors)
    if (Object.keys(errors).length === 0) {
      onSubmit(values)
    }
  }

  return (
    <form onSubmit={handleSubmit} noValidate className="mt-4 flex flex-col gap-4">
      <TextField
        label={es.users.fields.fullName}
        value={values.fullName}
        maxLength={maxUserNameChars}
        autoComplete="off"
        autoFocus
        error={errorFor('fullName')}
        onChange={(changeEvent) => {
          setField('fullName', changeEvent.target.value)
        }}
      />
      <TextField
        label={es.users.fields.email}
        type="email"
        value={values.email}
        maxLength={maxUserEmailChars}
        autoComplete="off"
        error={errorFor('email')}
        onChange={(changeEvent) => {
          setField('email', changeEvent.target.value)
        }}
      />
      <TextField
        label={es.users.fields.phoneNumber}
        type="tel"
        value={values.phoneNumber}
        maxLength={maxUserPhoneChars}
        autoComplete="off"
        error={errorFor('phoneNumber')}
        onChange={(changeEvent) => {
          setField('phoneNumber', changeEvent.target.value)
        }}
      />
      <div className="flex flex-col gap-1">
        <PasswordField
          label={mode === 'edit' ? es.users.fields.newPassword : es.users.fields.password}
          value={values.password}
          autoComplete="new-password"
          error={errorFor('password')}
          onChange={(changeEvent) => {
            setField('password', changeEvent.target.value)
          }}
        />
        {errorFor('password') ? null : (
          <p className="text-label text-on-surface-muted">
            {mode === 'edit' ? es.users.passwordEditHint : es.users.passwordHint(minPasswordLength)}
          </p>
        )}
      </div>
      {formError ? <Alert>{formError}</Alert> : null}
      <div className="flex justify-end gap-3">
        <Button variant="secondary" onClick={onCancel} disabled={isSaving}>
          {es.common.cancel}
        </Button>
        <Button type="submit" loading={isSaving}>
          {mode === 'edit' ? es.users.save : es.users.create}
        </Button>
      </div>
    </form>
  )
}
