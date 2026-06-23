import { Component } from '@angular/core';
import { SectionFeedComponent } from './shared/section-feed.component';

@Component({
  selector: 'app-geography-page',
  imports: [SectionFeedComponent],
  template: '<app-section-feed category="Geography" title="Geography" description="Places, maps, regions, and world geography stories live here." />'
})
export class GeographyPageComponent {}
