import { CommonModule } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from './services/auth.service';

@Component({
  selector: 'app-root',
  imports: [CommonModule, RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './app.html',
  styleUrl: './app.css'
})
export class App {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly sectionLinks = [
    { label: 'Tech', path: '/tech' },
    { label: 'AI', path: '/ai' },
    { label: 'Software Development', path: '/software-development' },
    { label: 'Car', path: '/car' },
    { label: 'Sports', path: '/sports' },
    { label: 'Geography', path: '/geography' },
    { label: 'Politics', path: '/politics' },
    { label: 'Economy', path: '/economy' }
  ];

  protected readonly isLoggedIn = this.auth.isLoggedIn;
  protected readonly username = this.auth.username;
  protected readonly role = this.auth.role;
  protected readonly canWritePosts = () => this.auth.canWritePosts();
  protected readonly sidebarOpen = signal(false);
  protected readonly personalPageLink = '/me';

  protected toggleSidebar(): void {
    this.sidebarOpen.update((isOpen) => !isOpen);
  }

  protected logout(): void {
    this.auth.logout();
    this.router.navigate(['/login']);
  }
}
