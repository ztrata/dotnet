export type Appearance = 'system' | 'light' | 'dark';

export function getAppearance(): Appearance {
  const stored = localStorage.getItem('appearance');
  return stored === 'light' || stored === 'dark' ? stored : 'system';
}

function applyAppearance(appearance: Appearance, prefersDark: boolean) {
  const dark = appearance === 'dark' || (appearance === 'system' && prefersDark);
  document.documentElement.classList.toggle('dark', dark);
  document.documentElement.style.colorScheme = dark ? 'dark' : 'light';
}

export function setAppearance(appearance: Appearance) {
  localStorage.setItem('appearance', appearance);
  applyAppearance(appearance, window.matchMedia('(prefers-color-scheme: dark)').matches);
}

export function initializeAppearance() {
  const media = window.matchMedia('(prefers-color-scheme: dark)');
  applyAppearance(getAppearance(), media.matches);
  media.addEventListener('change', (event) => applyAppearance(getAppearance(), event.matches));
}
