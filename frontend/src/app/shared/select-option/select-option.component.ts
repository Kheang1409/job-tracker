import { Component, Input, Output, EventEmitter } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TextContentDirective } from '../../directives/text-content.directive';

export interface SelectOption {
  value: string;
  label: string;
}

@Component({
  selector: 'app-select-option',
  standalone: true,
  imports: [CommonModule, TextContentDirective],
  template: `
    <select [value]="value" (change)="onChange($any($event.target).value)" [disabled]="disabled" [class]="className" [attr.aria-label]="ariaLabel">
      <option *ngFor="let option of options" [value]="option.value" [appTextContent]="option.label"></option>
    </select>
  `
})
export class SelectOptionComponent {
  @Input() options: SelectOption[] = [];
  @Input() value = '';
  @Input() className = 'form-select';
  @Input() disabled = false;
  @Input() ariaLabel = '';
  @Output() valueChange = new EventEmitter<string>();

  onChange(value: string): void {
    this.value = value;
    this.valueChange.emit(value);
  }
}