import { Pipe, PipeTransform } from '@angular/core';

@Pipe({
  name: 'raw',
  standalone: true
})
export class RawPipe implements PipeTransform {
  transform(value: string): string {
    return value;
  }
}