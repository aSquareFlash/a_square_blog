import { Component } from '@angular/core';
import { SectionFeedComponent } from './shared/section-feed.component';

@Component({
  selector: 'app-politics-page',
  imports: [SectionFeedComponent],
  template: '<app-section-feed category="Politics" title="Politics" description="Policy, power, campaigns, and public affairs stories live here." />'
})
export class PoliticsPageComponent {}
