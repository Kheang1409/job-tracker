import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-text-content',
  standalone: true,
  imports: [CommonModule],
  template: `<span [textContent]="value"></span>`
})
export class TextContentComponent {
  @Input() value: string | number | null | undefined = '';
}