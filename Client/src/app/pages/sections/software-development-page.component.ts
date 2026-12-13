import { Component } from '@angular/core';
import { SectionFeedComponent } from './shared/section-feed.component';

@Component({
  selector: 'app-software-development-page',
  imports: [SectionFeedComponent],
  template: '<app-section-feed category="Software Development" title="Software Development" description="System architecture, backend engineering, frontend craft, DevOps, and clean code stories live here." />'
})
export class SoftwareDevelopmentPageComponent {}
