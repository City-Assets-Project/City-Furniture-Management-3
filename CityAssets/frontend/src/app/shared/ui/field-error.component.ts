import { Component, input } from '@angular/core';
import { AbstractControl } from '@angular/forms';

/** What is wrong with a field, shown after the user leaves it or tries to save. */
@Component({
  standalone: true,
  selector: 'app-field-error',
  template: `@if (control().touched && message(); as text) { <span class="field-error" role="alert">{{ text }}</span> }`,
})
export class FieldErrorComponent {
  readonly control = input.required<AbstractControl>();
  /** Shown when the value does not match the field's pattern. */
  readonly pattern = input('Check the format of this field.');

  message(): string {
    const errors = this.control().errors;
    if (!errors) return '';
    if (errors['required']) return 'This field is required.';
    if (errors['email']) return 'Enter a full email address, for example name@city.gov.';
    if (errors['minlength']) return `Use at least ${errors['minlength'].requiredLength} characters.`;
    if (errors['maxlength']) return `Use at most ${errors['maxlength'].requiredLength} characters.`;
    if (errors['min']) return `The lowest value is ${errors['min'].min}.`;
    if (errors['max']) return `The highest value is ${errors['max'].max}.`;
    if (errors['pattern']) return this.pattern();
    return typeof errors['message'] === 'string' ? errors['message'] : 'Check this field.';
  }
}
