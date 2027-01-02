<script lang="ts">
  let { error }: { error?: string } = $props();
</script>

{#if error}
  <p role="alert" class="text-sm text-destructive-foreground">{error}</p>
{/if}
