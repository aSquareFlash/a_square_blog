import { CommonModule, DatePipe } from '@angular/common';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { switchMap } from 'rxjs';
import { BlogPost, PostMetric } from '../../models';
import { BlogApiService } from '../../blog-api.service';

@Component({
  selector: 'app-post-details',
  imports: [CommonModule, DatePipe, RouterLink],
  templateUrl: './post-details.component.html',
  styleUrl: './post-details.component.css'
})
export class PostDetailsComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(BlogApiService);
  private readonly destroyRef = inject(DestroyRef);
  private readTimer: ReturnType<typeof setTimeout> | null = null;

  protected readonly loading = signal(true);
  protected readonly error = signal('');
  protected readonly post = signal<BlogPost | null>(null);

  constructor() {
    this.route.paramMap
      .pipe(
        switchMap((params) => {
          if (this.readTimer) {
            clearTimeout(this.readTimer);
            this.readTimer = null;
          }

          this.loading.set(true);
          this.error.set('');
          this.post.set(null);
          return this.api.getPost(params.get('slug') ?? '');
        }),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe({
        next: (post) => {
          this.post.set(post);
          this.trackView(post.slug);
          this.scheduleReadTracking(post.slug);
          this.loading.set(false);
        },
        error: () => {
          this.error.set('Post পাওয়া যায়নি। আবার try করুন।');
          this.loading.set(false);
        }
      });

    this.destroyRef.onDestroy(() => {
      if (this.readTimer) {
        clearTimeout(this.readTimer);
      }
    });
  }

  protected getLangCode(language?: string): string {
    return language === 'Bangla' ? 'bn' : 'en';
  }

  protected isBangla(language?: string): boolean {
    return language === 'Bangla';
  }

  protected categoryLink(category: string): string {
    return `/${category.trim().toLowerCase().replace(/\s+/g, '-')}`;
  }

  private trackView(slug: string): void {
    this.api.trackView(slug)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (metrics) => this.applyMetrics(metrics)
      });
  }

  private scheduleReadTracking(slug: string): void {
    this.readTimer = setTimeout(() => {
      this.api.trackRead(slug)
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe({
          next: (metrics) => this.applyMetrics(metrics)
        });
    }, 8000);
  }

  private applyMetrics(metrics: PostMetric): void {
    this.post.update((currentPost) => {
      if (!currentPost) {
        return currentPost;
      }

      return {
        ...currentPost,
        viewCount: metrics.views,
        readCount: metrics.reads
      };
    });
  }
}
