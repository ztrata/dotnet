import { router, usePage } from '@inertiajs/react';
import { KeyRound } from 'lucide-react';
import { Fragment } from 'react';
import { ItemGroup, ItemSeparator } from '@/components/ui/item';
import {
  Panel,
  PanelBody,
  PanelDescription,
  PanelFooter,
  PanelHeader,
  PanelTitle,
} from '@/components/panel';
import { Empty, EmptyDescription, EmptyMedia, EmptyTitle } from '@/components/ui/empty';
import { Field, FieldError } from '@/components/ui/field';
import { PasskeyItem } from './passkey-item';
import { PasskeyRegistration } from './passkey-registration';
import type { Passkey } from '@/types/auth';

export type ManagePasskeysProps = {
  passkeys: Passkey[];
};

export function ManagePasskeys({ passkeys }: ManagePasskeysProps) {
  const { errors } = usePage().props;
  const error = errors.passkey ?? errors[''];

  const handleDelete = (id: number, onError: () => void) => {
    router.delete(`/settings/passkeys/${id}`, {
      preserveScroll: true,
      onError,
    });
  };

  const handleRegisterSuccess = () => {
    router.reload();
  };

  return (
    <Panel aria-labelledby="security-passkeys">
      <PanelHeader>
        <PanelTitle id="security-passkeys">Passkeys</PanelTitle>
        <PanelDescription>Manage your passkeys for passwordless sign-in.</PanelDescription>
      </PanelHeader>

      <PanelBody>
        {passkeys.length > 0 ? (
          <ItemGroup>
            {passkeys.map((passkey, index) => (
              <Fragment key={passkey.id}>
                {index > 0 && <ItemSeparator />}
                <PasskeyItem passkey={passkey} onDelete={handleDelete} />
              </Fragment>
            ))}
          </ItemGroup>
        ) : (
          <Empty>
            <EmptyMedia><KeyRound aria-hidden="true" /></EmptyMedia>
            <div className="space-y-1">
              <EmptyTitle>No passkeys yet</EmptyTitle>
              <EmptyDescription>Add a passkey to sign in without a password.</EmptyDescription>
            </div>
          </Empty>
        )}
        {error && (
          <Field invalid className="px-4 py-3">
            <FieldError>{error}</FieldError>
          </Field>
        )}
      </PanelBody>

      <PanelFooter>
        <PasskeyRegistration onSuccess={handleRegisterSuccess} />
      </PanelFooter>
    </Panel>
  );
}
