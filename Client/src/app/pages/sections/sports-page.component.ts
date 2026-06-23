import { Component } from '@angular/core';
import { SectionFeedComponent } from './shared/section-feed.component';

@Component({
  selector: 'app-sports-page',
  imports: [SectionFeedComponent],
  template: '<app-section-feed category="Sports" title="Sports" description="Match analysis, leagues, form, and competition stories live here." />'
})
export class SportsPageComponent {}
