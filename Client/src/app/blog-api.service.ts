import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { BlogPost, CreateBlogPostRequest, HomeResponse, PostMetric, UploadSignatureResponse } from './models';

@Injectable({ providedIn: 'root' })
export class BlogApiService {
  private readonly http = inject(HttpClient);

  getHome(): Observable<HomeResponse> {
    return this.http.get<HomeResponse>('/api/home');
  }

  getPosts(category?: string): Observable<BlogPost[]> {
    if (!category || category === 'All') {
      return this.http.get<BlogPost[]>('/api/posts');
    }

    return this.http.get<BlogPost[]>(`/api/posts?category=${encodeURIComponent(category)}`);
  }

  getPost(slug: string): Observable<BlogPost> {
    return this.http.get<BlogPost>(`/api/posts/${encodeURIComponent(slug)}`);
  }

  getPostMetric(slug: string): Observable<PostMetric> {
    return this.http.get<PostMetric>(`/api/posts/${encodeURIComponent(slug)}/metrics`);
  }

  trackView(slug: string): Observable<PostMetric> {
    return this.http.post<PostMetric>(`/api/posts/${encodeURIComponent(slug)}/track-view`, {});
  }

  trackRead(slug: string): Observable<PostMetric> {
    return this.http.post<PostMetric>(`/api/posts/${encodeURIComponent(slug)}/track-read`, {});
  }

  createPost(payload: CreateBlogPostRequest): Observable<BlogPost> {
    return this.http.post<BlogPost>('/api/posts', payload);
  }

  updatePost(id: string, payload: CreateBlogPostRequest): Observable<void> {
    return this.http.put<void>(`/api/posts/${encodeURIComponent(id)}`, payload);
  }

  deletePost(id: string): Observable<void> {
    return this.http.delete<void>(`/api/posts/${encodeURIComponent(id)}`);
  }

  getUploadSignature(): Observable<UploadSignatureResponse> {
    return this.http.post<UploadSignatureResponse>('/api/upload/signature', {});
  }
}
