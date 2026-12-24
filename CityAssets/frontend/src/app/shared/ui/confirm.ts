import { Component, ElementRef, Injectable, inject, signal, viewChild, effect } from '@angular/core';

export interface Question { title: string; body: string; action: string; danger?: boolean; }

/** `if (await confirm.ask({...}))` before anything that cannot be undone. */
@Injectable({ providedIn: 'root' })
export class Confirm {
  readonly question = signal<Question | null>(null);
  private resolve?: (answer: boolean) => void;

  ask(question: Question): Promise<boolean> {
    this.answer(false);
    this.question.set(question);
    return new Promise(resolve => (this.resolve = resolve));
  }

  answer(value: boolean): void {
    this.resolve?.(value);
    this.resolve = undefined;
    this.question.set(null);
  }
}

@Component({
  standalone: true,
  selector: 'app-confirm-dialog',
  template: `
    <dialog #dialog class="dialog" aria-labelledby="confirm-title" aria-describedby="confirm-body" (close)="confirm.answer(false)">
      @if (confirm.question(); as q) {
        <h2 id="confirm-title">{{ q.title }}</h2>
        <p id="confirm-body">{{ q.body }}</p>
        <div class="actions">
          <button type="button" autofocus (click)="confirm.answer(false)">Go back</button>
          <button type="button" [class]="q.danger ? 'danger solid' : 'primary'" (click)="confirm.answer(true)">{{ q.action }}</button>
        </div>
      }
    </dialog>`,
})
export class ConfirmDialogComponent {
  readonly confirm = inject(Confirm);
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  constructor() {
    effect(() => {
      const element = this.dialog().nativeElement;
      if (this.confirm.question()) { if (!element.open) element.showModal(); }
      else if (element.open) element.close();
    });
  }
}
