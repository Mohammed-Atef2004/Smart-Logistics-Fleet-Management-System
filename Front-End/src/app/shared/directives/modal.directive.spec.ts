import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ModalDirective } from './modal.directive';

@Component({
  standalone: true,
  imports: [ModalDirective],
  template: `
    <button type="button" id="opener">Open</button>
    @if (open()) {
      <div
        class="panel"
        appModal
        appModalTitle="Test dialog"
        (closed)="open.set(false)"
      >
        <button type="button" id="first">First</button>
        <button type="button" id="last">Last</button>
      </div>
    }
  `
})
class ModalHostComponent {
  readonly open = signal(false);
}

describe('ModalDirective', () => {
  let fixture: ReturnType<typeof TestBed.createComponent<ModalHostComponent>>;

  const root = (): HTMLElement => fixture.nativeElement as HTMLElement;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ModalHostComponent]
    }).compileComponents();

    fixture = TestBed.createComponent(ModalHostComponent);
    document.body.appendChild(fixture.nativeElement);
    fixture.detectChanges();
  });

  afterEach(() => {
    fixture.destroy();
    fixture.nativeElement.remove();
  });

  function openModal(): HTMLElement {
    root().querySelector<HTMLButtonElement>('#opener')!.focus();
    fixture.componentInstance.open.set(true);
    fixture.detectChanges();
    return root().querySelector<HTMLElement>('.panel')!;
  }

  it('exposes dialog semantics and an accessible name', () => {
    const panel = openModal();

    expect(panel.getAttribute('role')).toBe('dialog');
    expect(panel.getAttribute('aria-modal')).toBe('true');
    expect(panel.getAttribute('aria-label')).toBe('Test dialog');
    expect(panel.getAttribute('tabindex')).toBe('-1');
  });

  it('moves focus into the dialog when it opens', () => {
    openModal();

    expect(document.activeElement).toBe(root().querySelector('#first'));
  });

  it('traps Tab focus inside the dialog', () => {
    openModal();
    const first = root().querySelector<HTMLButtonElement>('#first')!;
    const last = root().querySelector<HTMLButtonElement>('#last')!;

    last.focus();
    last.dispatchEvent(new KeyboardEvent('keydown', { key: 'Tab', bubbles: true }));
    expect(document.activeElement).toBe(first);

    first.dispatchEvent(
      new KeyboardEvent('keydown', { key: 'Tab', shiftKey: true, bubbles: true })
    );
    expect(document.activeElement).toBe(last);
  });

  it('closes on Escape and restores the previous focus', () => {
    openModal();
    const panel = root().querySelector<HTMLElement>('.panel')!;

    panel.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
    fixture.detectChanges();

    expect(fixture.componentInstance.open()).toBe(false);
    expect(root().querySelector('.panel')).toBeNull();
    expect(document.activeElement).toBe(root().querySelector('#opener'));
  });
});
