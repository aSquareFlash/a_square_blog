import { CommonModule } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { BlogApiService } from '../../blog-api.service';
import { BlogPost, CreateBlogPostRequest } from '../../models';
import { AuthService } from '../../services/auth.service';
import { BlogDataService } from '../../services/blog-data.service';

@Component({
  selector: 'app-create-post-page',
  imports: [CommonModule, FormsModule],
  templateUrl: './create-post.component.html',
  styleUrl: './create-post.component.css'
})
export class CreatePostComponent {
  private readonly api = inject(BlogApiService);
  private readonly blogData = inject(BlogDataService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly auth = inject(AuthService);

  protected readonly submitting = signal(false);
  protected readonly uploadingImage = signal(false);
  protected readonly error = signal('');
  protected readonly message = signal('');
  protected readonly categoryTabs = ['Tech', 'AI', 'Software Development', 'Car', 'Sports', 'Geography', 'Politics', 'Economy'];
  protected readonly draft: CreateBlogPostRequest = this.createEmptyDraft();
  protected readonly isEditMode = signal(false);
  protected readonly editingPost = signal<BlogPost | null>(null);
  protected readonly pageTitle = signal('Write a new post');
  protected readonly pageCopy = signal('Editors can publish posts here. Admins can also use it for moderation edits.');

  constructor() {
    const username = this.auth.username();
    if (username) {
      this.draft.author = username;
    }

    const slug = this.route.snapshot.paramMap.get('slug');
    if (slug) {
      this.isEditMode.set(true);
      this.pageTitle.set(this.auth.canModeratePosts() ? 'Moderate post' : 'Edit your post');
      this.pageCopy.set(this.auth.canModeratePosts() ? 'Admin role can update any published post.' : 'Editors can update only their own published posts.');
      this.loadPost(slug);
    }
  }

  protected submitPost(): void {
    this.error.set('');
    this.message.set('');

    const payload: CreateBlogPostRequest = {
      ...this.draft,
      title: this.draft.title.trim(),
      slug: this.slugify(this.draft.title),
      category: this.draft.category.trim(),
      language: this.draft.language.trim(),
      excerpt: this.draft.excerpt.trim(),
      content: this.draft.content.trim(),
      author: this.draft.author.trim(),
      coverImageUrl: this.draft.coverImageUrl.trim(),
      readingTime: this.calculateReadingTime(this.draft.content)
    };

    const existingPost = this.editingPost();
    if (existingPost) {
      payload.slug = existingPost.slug;
    }

    if (!payload.title || !payload.excerpt || !payload.content || !payload.author || !payload.coverImageUrl) {
      this.error.set('Please fill in all required fields before publishing.');
      return;
    }

    this.submitting.set(true);

    if (existingPost?.id) {
      this.api.updatePost(existingPost.id, payload).subscribe({
        next: () => {
          this.blogData.refresh();
          this.message.set('Post updated successfully.');
          this.submitting.set(false);
          this.router.navigate(['/me']);
        },
        error: (error: HttpErrorResponse) => {
          this.error.set(this.buildErrorMessage(error, true));
          this.submitting.set(false);
        }
      });
      return;
    }

    this.api.createPost(payload).subscribe({
      next: () => {
        this.blogData.refresh();
        this.message.set('Post created successfully.');
        this.submitting.set(false);
        this.resetDraft();
        this.router.navigate(['/me']);
      },
      error: (error: HttpErrorResponse) => {
        this.error.set(this.buildErrorMessage(error));
        this.submitting.set(false);
      }
    });
  }

  protected readonly isAuthorLocked = (): boolean => !!this.auth.username();

  protected async onCoverImageSelected(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement | null;
    const file = input?.files?.[0];
    if (!file) {
      return;
    }

    this.error.set('');
    this.uploadingImage.set(true);

    try {
      const signature = await firstValueFrom(this.api.getUploadSignature());
      const formData = new FormData();
      formData.append('file', file);
      formData.append('api_key', signature.apiKey);
      formData.append('timestamp', String(signature.timestamp));
      formData.append('folder', signature.folder);
      formData.append('signature', signature.signature);

      const response = await fetch(`https://api.cloudinary.com/v1_1/${signature.cloudName}/image/upload`, {
        method: 'POST',
        body: formData
      });
      const result = await response.json() as { secure_url?: string; error?: { message?: string } };

      if (!response.ok || !result.secure_url) {
        throw new Error(result.error?.message || 'Cloudinary image upload failed.');
      }

      this.draft.coverImageUrl = result.secure_url;
    } catch (error) {
      if (error instanceof HttpErrorResponse) {
        this.error.set(this.buildErrorMessage(error));
      } else if (error instanceof Error) {
        this.error.set(error.message);
      } else {
        this.error.set('Image upload failed.');
      }
    } finally {
      this.uploadingImage.set(false);
      if (input) {
        input.value = '';
      }
    }
  }

  protected clearCoverImage(): void {
    this.draft.coverImageUrl = '';
  }

  private loadPost(slug: string): void {
    this.api.getPost(slug).subscribe({
      next: (post) => {
        if (!this.canManagePost(post)) {
          this.error.set('You can only edit your own posts.');
          this.router.navigate(['/me']);
          return;
        }

        this.editingPost.set(post);
        Object.assign(this.draft, {
          title: post.title,
          slug: post.slug,
          category: post.category,
          language: post.language,
          excerpt: post.excerpt,
          content: post.content,
          author: post.author,
          coverImageUrl: post.coverImageUrl,
          readingTime: post.readingTime,
          isFeatured: post.isFeatured,
          isTrending: post.isTrending
        });
      },
      error: () => {
        this.error.set('Post load kora jayni. Please try again.');
      }
    });
  }

  private canManagePost(post: BlogPost): boolean {
    return this.auth.canModeratePosts()
      || post.author.trim().toLowerCase() === this.auth.username().trim().toLowerCase();
  }

  private buildErrorMessage(error: HttpErrorResponse, isEdit = false): string {
    const apiError = error.error;

    if (typeof apiError === 'string' && apiError.trim()) {
      return apiError;
    }

    if (apiError?.errors) {
      const firstKey = Object.keys(apiError.errors)[0];
      const firstMessage = firstKey ? apiError.errors[firstKey]?.[0] : '';
      if (firstMessage) {
        return firstMessage;
      }
    }

    if (error.status === 0) {
      return 'API connection failed. Please verify backend is running and proxy is configured correctly.';
    }

    return isEdit ? `Post could not be updated. API returned ${error.status}.` : `Post could not be created. API returned ${error.status}.`;
  }

  private createEmptyDraft(): CreateBlogPostRequest {
    return {
      title: '',
      slug: '',
      category: 'Tech',
      language: 'English',
      excerpt: '',
      content: '',
      author: '',
      coverImageUrl: '',
      readingTime: '',
      isFeatured: false,
      isTrending: false
    };
  }

  private resetDraft(): void {
    Object.assign(this.draft, this.createEmptyDraft());
    const username = this.auth.username();
    if (username) {
      this.draft.author = username;
    }
  }

  private slugify(value: string): string {
    return value.toLowerCase().trim().replace(/[^a-z0-9\s-]/g, '').replace(/\s+/g, '-').replace(/-+/g, '-');
  }

  private calculateReadingTime(content: string): string {
    const words = content.trim().split(/\s+/).filter(Boolean).length;
    return `${Math.max(1, Math.ceil(words / 180))} min read`;
  }
}
