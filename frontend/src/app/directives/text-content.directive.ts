import { Directive, Input, ElementRef, OnInit, OnChanges, SimpleChanges } from '@angular/core';

@Directive({
  selector: '[appTextContent]',
  standalone: true
})
export class TextContentDirective implements OnInit, OnChanges {
  @Input() appTextContent: string | number | null | undefined = '';

  constructor(private readonly elementRef: ElementRef<HTMLElement>) {}

  ngOnInit(): void {
    this.updateContent();
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['appTextContent']) {
      this.updateContent();
    }
  }

  private updateContent(): void {
    const value = this.appTextContent ?? '';
    this.elementRef.nativeElement.textContent = String(value);
  }
}