import { CommonModule, DatePipe } from '@angular/common';
import { Component, DestroyRef, computed, effect, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BlogPost } from '../../models';
import { BlogDataService } from '../../services/blog-data.service';

@Component({
  selector: 'app-home-page',
  imports: [CommonModule, DatePipe, RouterLink],
  templateUrl: './home.component.html',
  styleUrl: './home.component.css'
})
export class HomeComponent {
  private readonly blogData = inject(BlogDataService);
  private readonly destroyRef = inject(DestroyRef);
  private rotationTimer: ReturnType<typeof setInterval> | null = null;

  protected readonly loading = this.blogData.loading;
  protected readonly error = this.blogData.error;
  protected readonly home = this.blogData.home;
  protected readonly featured = this.blogData.featured;
  protected readonly trending = this.blogData.trending;
  protected readonly categorySummaries = this.blogData.categorySummaries;
  protected readonly selectedCategory = signal('All');
  protected readonly latestPosts = computed(() => {
    const posts = this.blogData.posts();
    const category = this.selectedCategory();
    
    const filtered = category === 'All' 
      ? posts 
      : posts.filter(p => p.category.toLowerCase() === category.toLowerCase());
      
    return filtered.slice(0, 10);
  });
  protected readonly currentHeroIndex = signal(0);
  protected readonly rotatingHeroPosts = computed(() => this.getLatestSectionPosts());
  protected readonly hero = computed(() => {
    const posts = this.rotatingHeroPosts();
    if (!posts.length) {
      return this.blogData.hero();
    }

    return posts[this.currentHeroIndex() % posts.length];
  });

  constructor() {
    if (!this.blogData.home() && !this.blogData.loading()) {
      this.blogData.load();
    }

    effect(() => {
      const posts = this.rotatingHeroPosts();

      if (!posts.length) {
        this.stopRotation();
        this.currentHeroIndex.set(0);
        return;
      }

      if (this.currentHeroIndex() >= posts.length) {
        this.currentHeroIndex.set(0);
      }

      this.startRotation(posts.length);
    });

    this.destroyRef.onDestroy(() => this.stopRotation());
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

  protected postLink(slug: string): string {
    return `/post/${slug}`;
  }

  protected previewText(post: BlogPost): string {
    return post.excerpt?.trim() || post.content;
  }

  protected showHeroPost(index: number): void {
    this.currentHeroIndex.set(index);
    this.startRotation(this.rotatingHeroPosts().length);
  }

  protected previousHeroPost(): void {
    const posts = this.rotatingHeroPosts();
    if (!posts.length) {
      return;
    }

    this.currentHeroIndex.update((index) => (index - 1 + posts.length) % posts.length);
    this.startRotation(posts.length);
  }

  protected nextHeroPost(): void {
    const posts = this.rotatingHeroPosts();
    if (!posts.length) {
      return;
    }

    this.currentHeroIndex.update((index) => (index + 1) % posts.length);
    this.startRotation(posts.length);
  }

  protected setCategory(category: string): void {
    this.selectedCategory.set(category);
  }

  private getLatestSectionPosts(): BlogPost[] {
    return this.categorySummaries()
      .map((item) =>
        this.blogData
          .postsByCategory(item.category)
          .slice()
          .sort((left, right) => new Date(right.publishedAtUtc).getTime() - new Date(left.publishedAtUtc).getTime())[0]
      )
      .filter((post): post is BlogPost => !!post);
  }

  private startRotation(totalPosts: number): void {
    if (totalPosts <= 1) {
      this.stopRotation();
      return;
    }

    this.stopRotation();
    this.rotationTimer = setInterval(() => {
      this.currentHeroIndex.update((index) => (index + 1) % totalPosts);
    }, 4000);
  }

  private stopRotation(): void {
    if (this.rotationTimer) {
      clearInterval(this.rotationTimer);
      this.rotationTimer = null;
    }
  }
}
