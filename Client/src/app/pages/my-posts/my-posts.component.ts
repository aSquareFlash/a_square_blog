import { CommonModule, DatePipe } from '@angular/common';
import { Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../services/auth.service';
import { BlogDataService } from '../../services/blog-data.service';

@Component({
  selector: 'app-my-posts-page',
  imports: [CommonModule, DatePipe, RouterLink],
  templateUrl: './my-posts.component.html',
  styleUrl: './my-posts.component.css'
})
export class MyPostsComponent {
  private readonly auth = inject(AuthService);
  private readonly blogData = inject(BlogDataService);

  protected readonly username = this.auth.username;
  protected readonly loading = this.blogData.loading;
  protected readonly error = this.blogData.error;
  protected readonly myPosts = computed(() =>
    this.blogData
      .posts()
      .filter((post) => post.author.trim().toLowerCase() === this.username().trim().toLowerCase())
      .slice()
      .sort((left, right) => new Date(right.publishedAtUtc).getTime() - new Date(left.publishedAtUtc).getTime())
  );

  constructor() {
    if (!this.blogData.posts().length && !this.blogData.loading()) {
      this.blogData.load();
    }
  }

  protected postLink(slug: string): string {
    return `/post/${slug}`;
  }

  protected editLink(slug: string): string {
    return `/edit/${slug}`;
  }

  protected isBangla(language?: string): boolean {
    return language === 'Bangla';
  }
}
