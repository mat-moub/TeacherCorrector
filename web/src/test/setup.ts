import '@testing-library/jest-dom/vitest'
import { cleanup } from '@testing-library/react'
import { afterEach, vi } from 'vitest'

afterEach(() => { cleanup(); vi.unstubAllGlobals(); sessionStorage.clear() })
// jsdom has neither dialogs, nor object URLs, nor scrolling.
Object.defineProperty(HTMLDialogElement.prototype, 'showModal', { value: function (this: HTMLDialogElement) { this.setAttribute('open', '') }, configurable: true })
Object.defineProperty(HTMLDialogElement.prototype, 'close', { value: function (this: HTMLDialogElement) { this.removeAttribute('open') }, configurable: true })
Object.defineProperty(URL, 'createObjectURL', { value: () => 'blob:photo', configurable: true })
Object.defineProperty(URL, 'revokeObjectURL', { value: () => undefined, configurable: true })
Object.defineProperty(Element.prototype, 'scrollTo', { value: () => undefined, configurable: true })
Object.defineProperty(Element.prototype, 'scrollIntoView', { value: () => undefined, configurable: true })
