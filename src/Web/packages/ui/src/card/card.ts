import { Component } from '@angular/core';

/** Dresses the element that says what it holds: an article, a section or an item of a list. */
@Component({
  selector: '[uiCard]',
  template: '<ng-content />',
  styleUrl: './card.css',
})
export class Card {}
