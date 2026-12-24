import { Pipe, PipeTransform } from '@angular/core';

/** API names as words: UnderMaintenance becomes "Under maintenance". */
@Pipe({ standalone: true, name: 'label' })
export class LabelPipe implements PipeTransform {
  transform(value: string | null | undefined): string {
    const words = (value ?? '').replace(/([a-z])([A-Z])/g, '$1 $2').toLowerCase();
    return words.charAt(0).toUpperCase() + words.slice(1);
  }
}
