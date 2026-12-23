import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Button } from '@haversack/ui';
import { pageLinks, pageParams } from '../../rules/page.rules';

@Component({
  imports: [Button, RouterLink],
  selector: 'app-page-links',
  styleUrl: './page-links.css',
  templateUrl: './page-links.html',
})
export class PageLinks {
  readonly page = input.required<number>();
  readonly totalPages = input.required<number>();

  protected readonly links = computed(() => pageLinks(this.page(), this.totalPages()));
  protected readonly pageParams = pageParams;
}
