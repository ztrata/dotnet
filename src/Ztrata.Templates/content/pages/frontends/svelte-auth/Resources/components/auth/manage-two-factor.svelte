<script lang="ts">
  import { Form } from '@inertiajs/svelte';
  import { renderSVG } from 'uqr';
  import { Button, buttonVariants } from '@/components/ui/button';
  import { Dialog, DialogContent, DialogDescription, DialogTitle, DialogTrigger } from '@/components/ui/dialog';
  import { Spinner } from '@/components/ui/spinner';
  import { getTwoFactorData } from '@/lib/two-factor';
  import AccountPanel from './account-panel.svelte';
  import AuthenticationCode from './authentication-code.svelte';
  import FormError from './form-error.svelte';

  let { enabled }: { enabled: boolean } = $props();
  let setupOpen = $state(false);
  let setup = $state<{ key: string; uri: string } | null>();
  let code = $state<string[]>([]);
  let copied = $state(false);
  let copyFailed = $state(false);
  let recoveryOpen = $state(false);
  let recoveryCodes = $state<string[] | null>();
  let reload = $state(0);
  const recoveryUrl = '/settings/two-factor/recovery-codes';

  $effect(() => {
    if (!setupOpen || enabled) return;
    const controller = new AbortController();
    getTwoFactorData<{ key: string; uri: string }>('/settings/two-factor/setup', controller.signal)
      .then((data) => { if (!controller.signal.aborted) setup = data; })
      .catch(() => { if (!controller.signal.aborted) setup = null; });
    return () => controller.abort();
  });

  $effect(() => {
    if (!recoveryOpen || !enabled) return;
    if (reload > 0) recoveryCodes = undefined;
    const controller = new AbortController();
    getTwoFactorData<string[]>(recoveryUrl, controller.signal)
      .then((data) => { if (!controller.signal.aborted) recoveryCodes = data; })
      .catch(() => { if (!controller.signal.aborted) recoveryCodes = null; });
    return () => controller.abort();
  });

  function reloadRecoveryCodes() {
    recoveryCodes = undefined;
    reload += 1;
  }

  function openSetup(open: boolean) {
    setupOpen = open;
    if (!open) {
      setup = undefined;
      code = [];
      copied = false;
      copyFailed = false;
    }
  }

  async function copyKey() {
    if (!setup) return;
    try {
      await navigator.clipboard.writeText(setup.key);
      copied = true;
      copyFailed = false;
    } catch {
      copyFailed = true;
    }
  }
</script>

<AccountPanel title="Two-factor authentication" description="Use an authenticator app or a recovery code when signing in with a password.">
  {#if enabled}
    <Dialog open={recoveryOpen} onOpenChange={({ open }) => { recoveryOpen = open; if (!open) recoveryCodes = undefined; }}>
      <DialogTrigger class={buttonVariants({ variant: 'outline' })}>View recovery codes</DialogTrigger>
      <DialogContent>
        <DialogTitle>Recovery codes</DialogTitle>
        <DialogDescription>Save these single-use codes somewhere safe. Regenerating codes invalidates the previous set.</DialogDescription>
        {#if recoveryCodes === null}
          <FormError error="Could not load your recovery codes." />
          <Button type="button" variant="outline" onclick={reloadRecoveryCodes}>Try again</Button>
        {:else if recoveryCodes === undefined}
          <Spinner />
        {:else}
          {#if recoveryCodes.length}
            <ul class="grid gap-2 rounded-lg bg-muted p-4 font-mono text-sm sm:grid-cols-2">
              {#each recoveryCodes as recoveryCode (recoveryCode)}<li>{recoveryCode}</li>{/each}
            </ul>
          {:else}
            <p class="text-sm">You have used all your recovery codes.</p>
          {/if}
          <Form action={recoveryUrl} method="post" options={{ preserveScroll: true }} onSuccess={reloadRecoveryCodes} class="space-y-3">
            {#snippet children({ errors, processing })}
              <FormError error={errors.twoFactor ?? errors['']} />
              <Button type="submit" variant="outline" disabled={processing}>Regenerate codes</Button>
            {/snippet}
          </Form>
        {/if}
      </DialogContent>
    </Dialog>

    <Form action="/settings/two-factor" method="delete" options={{ preserveScroll: true }} class="space-y-3">
      {#snippet children({ errors, processing })}
        <FormError error={errors.twoFactor ?? errors['']} />
        <Button type="submit" variant="destructive" disabled={processing}>Disable two-factor authentication</Button>
      {/snippet}
    </Form>
  {:else}
    <Form action="/settings/two-factor" method="post" options={{ preserveScroll: true }} onSuccess={() => openSetup(true)} class="space-y-3">
      {#snippet children({ errors, processing })}
        <FormError error={errors.twoFactor ?? errors['']} />
        <Button type="submit" disabled={processing}>Set up two-factor authentication</Button>
      {/snippet}
    </Form>

    <Dialog open={setupOpen} onOpenChange={({ open }) => openSetup(open)}>
      <DialogContent>
        <DialogTitle>Set up two-factor authentication</DialogTitle>
        <DialogDescription>Scan the QR code or enter the setup key in your authenticator app, then enter its six-digit code.</DialogDescription>
        {#if setup === null}
          <FormError error="Could not load the setup key. Close this dialog and try again." />
        {:else if setup}
          <img src={`data:image/svg+xml,${encodeURIComponent(renderSVG(setup.uri, { border: 4 }))}`} alt="Authenticator setup QR code" class="mx-auto size-48 rounded-md bg-white" />
          <div class="flex items-center gap-2 rounded-lg bg-muted p-2">
            <code class="min-w-0 flex-1 text-center text-sm break-all">{setup.key}</code>
            <Button type="button" size="sm" variant="outline" onclick={copyKey}>{copied ? 'Copied' : 'Copy key'}</Button>
          </div>
          {#if copyFailed}<FormError error="Could not copy the key. You can select and copy it manually." />{/if}
          <Form action="/settings/two-factor/confirm" method="post" transform={() => ({ code: code.join('') })} options={{ preserveScroll: true }} onSuccess={() => openSetup(false)} onError={() => { code = []; }} class="space-y-3">
            {#snippet children({ errors, processing })}
              <AuthenticationCode bind:value={code} error={errors.code} disabled={processing} />
              <FormError error={errors.twoFactor ?? errors['']} />
              <Button type="submit" class="w-full" disabled={processing || !/^\d{6}$/.test(code.join(''))}>Confirm</Button>
            {/snippet}
          </Form>
        {:else}
          <Spinner />
        {/if}
      </DialogContent>
    </Dialog>
  {/if}
</AccountPanel>
