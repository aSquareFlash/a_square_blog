import { Injectable, computed, signal } from '@angular/core';
import { forkJoin } from 'rxjs';
import { BlogApiService } from '../blog-api.service';
import { BlogPost, CategorySummary, HomeResponse } from '../models';

@Injectable({ providedIn: 'root' })
export class BlogDataService {
  readonly home = signal<HomeResponse | null>(null);
  readonly posts = signal<BlogPost[]>([]);
  readonly loading = signal(false);
  readonly error = signal('');

  readonly hero = computed(() => this.home()?.heroPost);
  readonly featured = computed(() => this.home()?.featuredPosts ?? []);
  readonly trending = computed(() => this.home()?.trendingPosts ?? []);
  readonly categorySummaries = computed<CategorySummary[]>(() => this.home()?.categories ?? []);

  constructor(private readonly api: BlogApiService) {}

  load(): void {
    this.loading.set(true);
    this.error.set('');

    forkJoin({
      home: this.api.getHome(),
      posts: this.api.getPosts()
    }).subscribe({
      next: ({ home, posts }) => {
        this.home.set(home);
        this.posts.set(posts);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('API connection failed. Backend start kore abar try korun.');
        this.loading.set(false);
      }
    });
  }

  refresh(): void {
    this.load();
  }

  postsByCategory(category: string): BlogPost[] {
    return this.posts().filter((post) => post.category === category);
  }
}
