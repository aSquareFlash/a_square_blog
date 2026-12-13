import { Routes } from '@angular/router';
import { authGuard } from './auth.guard';
import { roleGuard } from './role.guard';
import { CreatePostComponent } from './pages/create-post/create-post.component';
import { HomeComponent } from './pages/home/home.component';
import { LoginComponent } from './pages/login/login.component';
import { MyPostsComponent } from './pages/my-posts/my-posts.component';
import { PostDetailsComponent } from './pages/post-details/post-details.component';
import { SignupComponent } from './pages/signup/signup.component';
import { AiPageComponent } from './pages/sections/ai-page.component';
import { CarPageComponent } from './pages/sections/car-page.component';
import { EconomyPageComponent } from './pages/sections/economy-page.component';
import { GeographyPageComponent } from './pages/sections/geography-page.component';
import { PoliticsPageComponent } from './pages/sections/politics-page.component';
import { SoftwareDevelopmentPageComponent } from './pages/sections/software-development-page.component';
import { SportsPageComponent } from './pages/sections/sports-page.component';
import { TechPageComponent } from './pages/sections/tech-page.component';

export const routes: Routes = [
  { path: '', component: HomeComponent },
  { path: 'login', component: LoginComponent },
  { path: 'signup', component: SignupComponent },
  { path: 'create', component: CreatePostComponent, canActivate: [authGuard, roleGuard], data: { roles: ['Admin', 'Editor'] } },
  { path: 'edit/:slug', component: CreatePostComponent, canActivate: [authGuard, roleGuard], data: { roles: ['Admin', 'Editor'] } },
  { path: 'me', component: MyPostsComponent, canActivate: [authGuard] },
  { path: 'post/:slug', component: PostDetailsComponent },
  { path: 'tech', component: TechPageComponent },
  { path: 'ai', component: AiPageComponent },
  { path: 'software-development', component: SoftwareDevelopmentPageComponent },
  { path: 'car', component: CarPageComponent },
  { path: 'sports', component: SportsPageComponent },
  { path: 'geography', component: GeographyPageComponent },
  { path: 'politics', component: PoliticsPageComponent },
  { path: 'economy', component: EconomyPageComponent },
  { path: '**', redirectTo: '' }
];
