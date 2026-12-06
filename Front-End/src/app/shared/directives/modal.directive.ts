import {
  AfterViewInit,
  Directive,
  ElementRef,
  EventEmitter,
  HostBinding,
  Input,
  OnDestroy,
  Output,
  inject
} from '@angular/core';

const FOCUSABLE_SELECTOR = [
  'a[href]',
  'area[href]',
  'button:not([disabled])',
  'input:not([disabled]):not([type="hidden"])',
  'select:not([disabled])',
  'textarea:not([disabled])',
  'iframe',
  'object',
  'embed',
  '[contenteditable]',
  '[tabindex]:not([tabindex="-1"])'
].join(',');

/**
 * Adds accessible dialog semantics to a modal panel.
 *
 * Sets `role="dialog"` / `aria-modal="true"`, labels the dialog through
 * `appModalTitle`, moves focus inside on open, traps Tab/Shift+Tab while open,
 * closes on Escape (via the `closed` output) and restores focus to the
 * previously focused element when the panel is destroyed.
 */
@Directive({
  selector: '[appModal]',
  standalone: true,
  host: {
    role: 'dialog',
    'aria-modal': 'true',
    tabindex: '-1'
  }
})
export class ModalDirective implements AfterViewInit, OnDestroy {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  /** Accessible name announced for the dialog. */
  @Input() appModalTitle = '';

  /** Emits when the user presses Escape. */
  @Output() readonly closed = new EventEmitter<void>();

  @HostBinding('attr.aria-label')
  get ariaLabel(): string | null {
    return this.appModalTitle.trim() || null;
  }

  private previouslyFocused: HTMLElement | null = null;

  private readonly handleKeydown = (event: KeyboardEvent): void => {
    if (event.key === 'Escape') {
      event.preventDefault();
      this.closed.emit();
      return;
    }

    if (event.key !== 'Tab') return;

    const focusable = this.focusableElements();
    if (focusable.length === 0) {
      event.preventDefault();
      this.host.nativeElement.focus();
      return;
    }

    const first = focusable[0];
    const last = focusable[focusable.length - 1];
    const active = this.host.nativeElement.ownerDocument.activeElement;

    if (event.shiftKey) {
      if (active === first || !this.host.nativeElement.contains(active)) {
        event.preventDefault();
        last.focus();
      }
      return;
    }

    if (active === last || !this.host.nativeElement.contains(active)) {
      event.preventDefault();
      first.focus();
    }
  };

  ngAfterViewInit(): void {
    const element = this.host.nativeElement;
    const document = element.ownerDocument;
    this.previouslyFocused =
      document.activeElement instanceof HTMLElement ? document.activeElement : null;

    element.addEventListener('keydown', this.handleKeydown);

    const [first] = this.focusableElements();
    (first ?? element).focus();
  }

  ngOnDestroy(): void {
    this.host.nativeElement.removeEventListener('keydown', this.handleKeydown);

    const previous = this.previouslyFocused;
    if (previous && previous.isConnected) {
      previous.focus();
    }
  }

  private focusableElements(): HTMLElement[] {
    return Array.from(
      this.host.nativeElement.querySelectorAll<HTMLElement>(FOCUSABLE_SELECTOR)
    ).filter(
      (element) =>
        !element.hasAttribute('disabled') && element.getAttribute('aria-hidden') !== 'true'
    );
  }
}
