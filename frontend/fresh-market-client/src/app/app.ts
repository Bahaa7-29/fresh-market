import { Component, HostListener, inject } from '@angular/core';
import { Router, RouterOutlet, RouterLink, RouterLinkActive } from '@angular/router';
import { CartService } from './services/cart.service';
import { AuthService } from './services/auth.service';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './app.html',
  styleUrl: './app.css'
})
export class App {
  cart = inject(CartService);
  auth = inject(AuthService);
  private router = inject(Router);

  isAdminRoute(): boolean {
    return this.router.url.startsWith('/admin');
  }

  @HostListener('window:pageshow', ['$event'])
  onPageShow(event: PageTransitionEvent): void {
    const url = this.router.url;
    if (event.persisted || url.startsWith('/admin') || url.startsWith('/my-orders')) {
      if (url.startsWith('/admin') && !this.auth.isAdmin()) {
        this.router.navigate(['/login'], { replaceUrl: true });
      } else if (url.startsWith('/my-orders') && !this.auth.isLoggedIn()) {
        this.router.navigate(['/login'], { replaceUrl: true });
      }
    }
  }
}