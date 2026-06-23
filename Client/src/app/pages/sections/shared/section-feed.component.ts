import { CommonModule, DatePipe } from '@angular/common';
import { Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BlogPost } from '../../../models';
import { BlogDataService } from '../../../services/blog-data.service';

@Component({
  selector: 'app-section-feed',
  imports: [CommonModule, DatePipe, RouterLink],
  templateUrl: './section-feed.component.html',
  styleUrl: './section-feed.component.css'
})
export class SectionFeedComponent {
  private readonly blogData = inject(BlogDataService);

  readonly category = input.required<string>();
  readonly title = input.required<string>();
  readonly description = input.required<string>();

  protected readonly loading = this.blogData.loading;
  protected readonly error = this.blogData.error;
  protected readonly posts = computed(() => this.blogData.postsByCategory(this.category()));
  protected readonly featuredPost = computed(() => this.posts().find((post) => post.isFeatured) ?? this.posts()[0]);
  protected readonly trendingPosts = computed(() => this.posts().filter((post) => post.isTrending).slice(0, 4));

  constructor() {
    if (!this.blogData.home() && !this.blogData.loading()) {
      this.blogData.load();
    }
  }

  protected getLangCode(language?: string): string {
    return language === 'Bangla' ? 'bn' : 'en';
  }

  protected isBangla(language?: string): boolean {
    return language === 'Bangla';
  }

  protected postLink(slug: string): string {
    return `/post/${slug}`;
  }

  protected previewText(post: BlogPost): string {
    return post.excerpt?.trim() || post.content;
  }
}
