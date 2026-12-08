import { Component, Input, Output, EventEmitter } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TextContentComponent } from '../text-content/text-content.component';

@Component({
  selector: 'app-filter-tag',
  standalone: true,
  imports: [CommonModule, TextContentComponent],
  template: `
    <span class="filter-tag" (click)="onClick.emit()">
      <app-text-content [value]="label"></app-text-content>: <app-text-content [value]="value"></app-text-content>
      <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
        <line x1="18" y1="6" x2="6" y2="18"/>
      </svg>
    </span>
  `,
  styles: [`
    .filter-tag {
      display: inline-flex;
      align-items: center;
      gap: 4px;
      padding: 4px 8px;
      background: var(--color-primary-light);
      color: var(--color-primary);
      border-radius: var(--radius-full);
      font-size: var(--text-sm);
      cursor: pointer;
      transition: background var(--transition-fast);
    }
    .filter-tag:hover {
      background: var(--color-primary);
      color: white;
    }
    .filter-tag svg {
      flex-shrink: 0;
    }
  `]
})
export class FilterTagComponent {
  @Input() label = '';
  @Input() value = '';
  @Output() onClick = new EventEmitter<void>();
}