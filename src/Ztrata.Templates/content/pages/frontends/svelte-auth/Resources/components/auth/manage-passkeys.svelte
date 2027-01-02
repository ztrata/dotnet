<script lang="ts">
  import { Form, router } from '@inertiajs/svelte';
  import { onMount } from 'svelte';
  import { Button, buttonVariants } from '@/components/ui/button';
  import { Dialog, DialogClose, DialogContent, DialogDescription, DialogTitle, DialogTrigger } from '@/components/ui/dialog';
  import { passkeyErrorMessage, registerPasskey, supportsPasskeys } from '@/lib/passkeys';
  import AccountField from './account-field.svelte';
  import AccountPanel from './account-panel.svelte';
  import FormError from './form-error.svelte';

  type Passkey = { id: number; name: string; lastUsedAt: string | null };
  let { passkeys }: { passkeys: Passkey[] } = $props();
  let supported = $state(false);
  let adding = $state(false);
  let processing = $state(false);
  let error = $state<string>();
  onMount(() => { supported = supportsPasskeys(); });
  const dateFormat = new Intl.DateTimeFormat(undefined, { dateStyle: 'medium' });

  async function add(event: SubmitEvent) {
    event.preventDefault();
    if (processing || !(event.currentTarget instanceof HTMLFormElement)) return;
    const name = String(new FormData(event.currentTarget).get('name') ?? '').trim();
    if (!name) {
      error = 'Enter a name for this passkey.';
      return;
    }

    processing = true;
    error = undefined;
    try {
      await registerPasskey(name);
      adding = false;
      router.reload({ only: ['passkeys'] });
    } catch (failure) {
      error = passkeyErrorMessage(failure);
    } finally {
      processing = false;
    }
  }
</script>

<AccountPanel title="Passkeys" description="Manage your passkeys for passwordless sign-in.">
  {#if passkeys.length}
    <ul class="divide-y divide-border">
      {#each passkeys as passkey (passkey.id)}
        <li class="flex flex-wrap items-center justify-between gap-3 py-3">
          <div>
            <p class="text-sm font-medium">{passkey.name}</p>
            <p class="text-xs text-muted-foreground">{passkey.lastUsedAt ? `Last used ${dateFormat.format(new Date(passkey.lastUsedAt))}` : 'Never used'}</p>
          </div>
          <Dialog>
            <DialogTrigger class={buttonVariants({ variant: 'outline' })}>Remove <span class="sr-only">{passkey.name}</span></DialogTrigger>
            <DialogContent>
              <DialogTitle>Remove passkey?</DialogTitle>
              <DialogDescription>“{passkey.name}” will no longer sign you in.</DialogDescription>
              <Form action={`/settings/passkeys/${passkey.id}`} method="delete" options={{ preserveScroll: true }} class="space-y-3">
                {#snippet children({ errors, processing })}
                  <FormError error={errors.passkey ?? errors['']} />
                  <div class="flex justify-end gap-2">
                    <DialogClose class={buttonVariants({ variant: 'outline' })}>Cancel</DialogClose>
                    <Button type="submit" variant="destructive" disabled={processing}>Remove passkey</Button>
                  </div>
                {/snippet}
              </Form>
            </DialogContent>
          </Dialog>
        </li>
      {/each}
    </ul>
  {:else}
    <p class="text-sm text-muted-foreground">You haven’t added any passkeys.</p>
  {/if}

  {#if supported}
    <Dialog open={adding} onOpenChange={({ open }) => { if (!processing) { adding = open; error = undefined; } }}>
      <DialogTrigger class={buttonVariants({ variant: 'outline' })}>Add passkey</DialogTrigger>
      <DialogContent showCloseButton={!processing}>
        <DialogTitle>Add passkey</DialogTitle>
        <DialogDescription>Give this passkey a name so you can identify it later.</DialogDescription>
        <form onsubmit={add} class="space-y-3">
          <AccountField label="Passkey name" name="name" maxlength={100} required readonly={processing} {error} />
          <div class="flex justify-end gap-2">
            <DialogClose class={buttonVariants({ variant: 'outline' })} disabled={processing}>Cancel</DialogClose>
            <Button type="submit" disabled={processing}>{processing ? 'Registering…' : 'Register'}</Button>
          </div>
        </form>
      </DialogContent>
    </Dialog>
  {:else}
    <p class="text-sm text-muted-foreground">Passkey registration requires a compatible browser.</p>
  {/if}
</AccountPanel>
