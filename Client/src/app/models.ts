export type AuthRole = 'Admin' | 'Editor' | 'Viewer';

export interface BlogPost {
  id?: string;
  title: string;
  slug: string;
  category: string;
  language: 'English' | 'Bangla' | string;
  excerpt: string;
  content: string;
  author: string;
  coverImageUrl: string;
  readingTime: string;
  isFeatured: boolean;
  isTrending: boolean;
  viewCount: number;
  readCount: number;
  publishedAtUtc: string;
}

export interface CreateBlogPostRequest {
  title: string;
  slug: string;
  category: string;
  language: 'English' | 'Bangla' | string;
  excerpt: string;
  content: string;
  author: string;
  coverImageUrl: string;
  readingTime: string;
  isFeatured: boolean;
  isTrending: boolean;
}

export interface CategorySummary {
  category: string;
  count: number;
  highlightPost?: BlogPost;
  topPosts: BlogPost[];
}

export interface HomeResponse {
  heroPost?: BlogPost;
  featuredPosts: BlogPost[];
  trendingPosts: BlogPost[];
  categories: CategorySummary[];
  totalPosts: number;
  totalViews: number;
  totalReads: number;
}

export interface PostMetric {
  id: number;
  postId: string;
  views: number;
  reads: number;
}

export interface AuthUser {
  id: string;
  username: string;
  email: string;
  fullName: string;
  role: AuthRole;
  createdAtUtc: string;
}

export interface AuthSession {
  token: string;
  user: AuthUser;
}

export interface LoginRequest {
  usernameOrEmail: string;
  password: string;
}

export interface RegisterUserRequest {
  username: string;
  email: string;
  fullName: string;
  password: string;
  role: AuthRole;
}

export interface UploadSignatureResponse {
  cloudName: string;
  apiKey: string;
  timestamp: number;
  folder: string;
  signature: string;
}
