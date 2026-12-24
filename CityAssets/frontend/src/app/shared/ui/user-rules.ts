import { Validators } from '@angular/forms';

/** The same rules as ValidationRules.cs in the API. */
export const PHONE_RULES = [Validators.required, Validators.pattern(/^\+?[0-9 ]{7,20}$/)];
export const PHONE_HINT = 'Use 7 to 20 digits, for example +962791234567.';
export const PASSWORD_RULES = [Validators.required, Validators.minLength(8), Validators.maxLength(100), Validators.pattern(/^(?=.*[A-Za-z])(?=.*\d).+$/)];
export const PASSWORD_HINT = 'At least 8 characters, with a letter and a digit.';
