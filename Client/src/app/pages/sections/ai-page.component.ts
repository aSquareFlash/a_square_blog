import { Component } from '@angular/core';
import { SectionFeedComponent } from './shared/section-feed.component';

@Component({
  selector: 'app-ai-page',
  imports: [SectionFeedComponent],
  template: '<app-section-feed category="AI" title="AI" description="Artificial intelligence, machine learning, LLMs, autonomous agents, and applied research stories live here." />'
})
export class AiPageComponent {}
