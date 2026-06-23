import { Component } from '@angular/core';
import { SectionFeedComponent } from './shared/section-feed.component';

@Component({
  selector: 'app-tech-page',
  imports: [SectionFeedComponent],
  template: '<app-section-feed category="Tech" title="Tech" description="AI, software, hardware, startup, and modern digital product stories live here." />'
})
export class TechPageComponent {}
