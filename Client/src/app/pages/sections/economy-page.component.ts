import { Component } from '@angular/core';
import { SectionFeedComponent } from './shared/section-feed.component';

@Component({
  selector: 'app-economy-page',
  imports: [SectionFeedComponent],
  template: '<app-section-feed category="Economy" title="Economy" description="Business, inflation, markets, and economic signals live here." />'
})
export class EconomyPageComponent {}
