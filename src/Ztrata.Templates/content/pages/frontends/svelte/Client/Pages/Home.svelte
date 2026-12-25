<script>
  let { message } = $props()
</script>

<svelte:head>
  <title>ZtrataApp</title>
</svelte:head>

<main>
  <h1>{message}</h1>
  <p>Edit <code>Client/Pages/Home.svelte</code> to change this page.</p>
</main>

<style>
  main {
    font-family: system-ui, sans-serif;
    margin: 20vh auto;
    text-align: center;
  }
</style>
