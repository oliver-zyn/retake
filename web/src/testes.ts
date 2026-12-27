import '@testing-library/jest-dom/vitest';
import { cleanup } from '@testing-library/react';
import { afterEach } from 'vitest';

window.scrollTo = () => {};

// O jsdom não abre <dialog>: aqui só o que a tela usa, abrir, fechar e devolver o foco a quem abriu.
const quemAbriu = new WeakMap<HTMLDialogElement, Element | null>();
HTMLDialogElement.prototype.showModal = function () {
  quemAbriu.set(this, document.activeElement);
  this.open = true;
  this.querySelector<HTMLElement>('button, a, input')?.focus();
};
HTMLDialogElement.prototype.close = function () {
  if (!this.open) return;
  this.open = false;
  (quemAbriu.get(this) as HTMLElement | null)?.focus();
  this.dispatchEvent(new Event('close'));
};

afterEach(() => {
  cleanup();
  localStorage.clear();
  sessionStorage.clear();
  history.replaceState(null, '', '/');
});
