import { Head } from '@inertiajs/react'

export default function Home({ message }) {
  return (
    <main style={{ fontFamily: 'system-ui, sans-serif', margin: '20vh auto', textAlign: 'center' }}>
      <Head title="ZtrataApp" />
      <h1>{message}</h1>
      <p>Edit <code>Client/Pages/Home.jsx</code> to change this page.</p>
    </main>
  )
}
