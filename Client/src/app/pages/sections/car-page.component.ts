import { Component } from '@angular/core';
import { SectionFeedComponent } from './shared/section-feed.component';

@Component({
  selector: 'app-car-page',
  imports: [SectionFeedComponent],
  template: '<app-section-feed category="Car" title="Car" description="Mobility, EV, road culture, and car market stories live here." />'
})
export class CarPageComponent {}
