import { Form } from '@inertiajs/react';
import { ShieldCheck } from 'lucide-react';
import { useState } from 'react';
import { Panel, PanelBody, PanelDescription, PanelFooter, PanelHeader, PanelTitle } from '@/components/panel';
import { Button } from '@/components/ui/button';
import { Empty, EmptyContent, EmptyDescription, EmptyHeader, EmptyMedia, EmptyTitle } from '@/components/ui/empty';
import { FieldError } from '@/components/ui/field';
import { TwoFactorRecoveryCodes } from './two-factor-recovery-codes';
import { TwoFactorSetupModal } from './two-factor-setup-modal';

export function ManageTwoFactor({ enabled }: { enabled: boolean }) {
  const [showSetup, setShowSetup] = useState(false);

  return (
    <Panel aria-labelledby="security-two-factor">
      <PanelHeader>
        <PanelTitle id="security-two-factor">Two-factor authentication</PanelTitle>
        {enabled && (
          <PanelDescription>Password sign-in requires an authenticator code or a recovery code.</PanelDescription>
        )}
      </PanelHeader>
      <PanelBody>
        {enabled ? (
          <TwoFactorRecoveryCodes />
        ) : (
          <Empty>
            <EmptyHeader>
              <EmptyMedia variant="icon">
                <ShieldCheck aria-hidden="true" />
              </EmptyMedia>
              <EmptyTitle>Two-factor authentication is off</EmptyTitle>
              <EmptyDescription>Add a code from an authenticator app to password sign-in.</EmptyDescription>
            </EmptyHeader>
            <EmptyContent>
              <Form
                action="/settings/two-factor"
                method="post"
                options={{ preserveScroll: true }}
                onSuccess={() => setShowSetup(true)}
                className="flex flex-col items-center gap-2"
              >
                {({ errors, processing }) => (
                  <>
                    <Button type="submit" disabled={processing}>Set up 2FA</Button>
                    <FieldError>{errors.twoFactor ?? errors['']}</FieldError>
                  </>
                )}
              </Form>
            </EmptyContent>
          </Empty>
        )}
      </PanelBody>
      {enabled && (
        <Form action="/settings/two-factor" method="delete" options={{ preserveScroll: true }}>
          {({ errors, processing }) => (
            <PanelFooter className="flex-wrap items-center">
              <FieldError className="mr-auto">{errors.twoFactor ?? errors['']}</FieldError>
              <Button type="submit" variant="destructive" disabled={processing}>Disable 2FA</Button>
            </PanelFooter>
          )}
        </Form>
      )}
      {showSetup && !enabled && <TwoFactorSetupModal onClose={() => setShowSetup(false)} />}
    </Panel>
  );
}
