import { Component, Input, Output, EventEmitter } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TextContentComponent } from '../text-content/text-content.component';

@Component({
  selector: 'app-empty-state-button',
  standalone: true,
  imports: [CommonModule, TextContentComponent],
  template: `
    <button class="btn btn-primary" (click)="onClick.emit()">
      <span *ngIf="isLoading" class="spinner-sm"></span>
      <app-text-content [value]="text"></app-text-content>
    </button>
  `,
  styles: [`
    .spinner-sm {
      width: 16px;
      height: 16px;
      border: 2px solid transparent;
      border-top-color: currentColor;
      border-radius: 50%;
      animation: spin 1s linear infinite;
      display: inline-block;
      margin-right: 8px;
    }
    @keyframes spin {
      to { transform: rotate(360deg); }
    }
  `]
})
export class EmptyStateButtonComponent {
  @Input() text = '';
  @Input() isLoading = false;
  @Output() onClick = new EventEmitter<void>();
}