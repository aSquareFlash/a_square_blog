import { CommonModule, DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BlogApiService } from '../../blog-api.service';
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
  private readonly api = inject(BlogApiService);
  private readonly blogData = inject(BlogDataService);

  protected readonly username = this.auth.username;
  protected readonly role = this.auth.role;
  protected readonly loading = this.blogData.loading;
  protected readonly error = this.blogData.error;
  protected readonly actionError = signal('');
  protected readonly deletingPostId = signal('');
  protected readonly canModeratePosts = () => this.auth.canModeratePosts();
  protected readonly myPosts = computed(() =>
    this.blogData
      .posts()
      .filter((post) => this.canModeratePosts() || post.author.trim().toLowerCase() === this.username().trim().toLowerCase())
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

  protected deletePost(postId?: string): void {
    if (!postId || !this.canModeratePosts() || !confirm('Delete this post permanently?')) {
      return;
    }

    this.actionError.set('');
    this.deletingPostId.set(postId);
    this.api.deletePost(postId).subscribe({
      next: () => {
        this.blogData.refresh();
        this.deletingPostId.set('');
      },
      error: (error: HttpErrorResponse) => {
        this.actionError.set(`Delete failed. API returned ${error.status}.`);
        this.deletingPostId.set('');
      }
    });
  }

  protected isBangla(language?: string): boolean {
    return language === 'Bangla';
  }
}
