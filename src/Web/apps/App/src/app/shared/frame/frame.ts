import { Component } from '@angular/core';

/** What every screen of the app sits in. */
@Component({
  selector: 'app-frame',
  styleUrl: './frame.css',
  template: '<main><ng-content /></main>',
})
export class Frame {}
