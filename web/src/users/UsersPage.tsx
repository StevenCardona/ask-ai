import { UserPlus } from 'lucide-react'
import { es } from '@/i18n/es'
import { ApiError } from '@/shared/api/apiError'
import { Alert } from '@/shared/components/Alert'
import { Button } from '@/shared/components/Button'
import { ConfirmDialog } from '@/shared/components/ConfirmDialog'
import { PageHeader } from '@/shared/components/PageHeader'
import { Spinner } from '@/shared/components/Spinner'
import { UserFormDialog } from './components/UserFormDialog'
import { UserRow } from './components/UsersTable/UserRow'
import { UsersTable } from './components/UsersTable/UsersTable'
import { useUserManagement } from './hooks/useUserManagement'
import { useUsers } from './hooks/useUsers'

/** `/admin/users` (smart): portal users list and the create / edit / activate / delete actions. */
export function UsersPage() {
  const usersQuery = useUsers()
  const management = useUserManagement()

  return (
    <div className="mx-auto flex w-full max-w-6xl flex-col gap-8 px-page-x py-8">
      <PageHeader
        title={es.users.title}
        subtitle={es.users.subtitle}
        actions={
          <Button icon={UserPlus} onClick={management.openCreate}>
            {es.users.newUser}
          </Button>
        }
      />

      {usersQuery.isPending ? (
        <div className="flex justify-center py-10">
          <Spinner size={28} />
        </div>
      ) : usersQuery.isError ? (
        <Alert>{usersQuery.error instanceof ApiError ? usersQuery.error.detail : es.errors.generic}</Alert>
      ) : usersQuery.data.length === 0 ? (
        <p className="rounded-lg border border-outline-subtle bg-surface/40 p-8 text-center text-caption text-on-surface-muted">
          {es.users.empty}
        </p>
      ) : (
        <UsersTable>
          {usersQuery.data.map((user) => (
            <UserRow
              key={user.id}
              user={user}
              onEdit={() => {
                management.openEdit(user)
              }}
              onToggleStatus={() => {
                management.toggleStatus(user)
              }}
              onDelete={() => {
                management.startDelete(user)
              }}
            />
          ))}
        </UsersTable>
      )}

      <UserFormDialog
        target={management.formTarget}
        isSaving={management.isSaving}
        serverErrors={management.serverErrors}
        formError={management.formError}
        onSubmit={management.submitForm}
        onCancel={management.closeForm}
      />
      <ConfirmDialog
        open={management.userToDeactivate !== null}
        title={es.users.deactivateTitle}
        message={management.userToDeactivate ? es.users.deactivateMessage(management.userToDeactivate.fullName) : ''}
        confirmLabel={es.users.deactivateConfirm}
        loading={management.isChangingStatus}
        onConfirm={management.confirmDeactivate}
        onCancel={management.cancelDeactivate}
      />
      <ConfirmDialog
        open={management.userToDelete !== null}
        title={es.users.deleteTitle}
        message={management.userToDelete ? es.users.deleteMessage(management.userToDelete.fullName) : ''}
        confirmLabel={es.users.deleteConfirm}
        loading={management.isDeleting}
        onConfirm={management.confirmDelete}
        onCancel={management.cancelDelete}
      />
    </div>
  )
}
