import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../services/auth.service';
import { extractErrorMessage } from '../../utils/error-helper';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './login.html',
  styleUrl: './login.css'
})
export class Login implements OnInit {
  private auth = inject(AuthService);
  private router = inject(Router);

  username = '';
  password = '';
  showPassword = false;
  errorMessage = '';
  isLoading = false;

  private readonly usernameRegex = /^[a-zA-Z0-9._-]{3,30}$/;

  ngOnInit(): void {
    if (this.auth.isLoggedIn()) {
      this.router.navigate([this.auth.isAdmin() ? '/admin' : '/'], { replaceUrl: true });
    }
  }

  onSubmit(): void {
    this.errorMessage = '';

    const cleanUsername = this.username.trim();
    if (!this.usernameRegex.test(cleanUsername)) {
      this.errorMessage = 'Username must be 3-30 characters (letters, numbers, ., _, - only).';
      return;
    }

    if (!this.password) {
      this.errorMessage = 'Please enter your password.';
      return;
    }

    this.isLoading = true;
    this.auth.login(cleanUsername, this.password).subscribe({
      next: (res) => {
        this.isLoading = false;
        const target = res.role === 'Admin' ? '/admin' : '/';
        this.router.navigate([target], { replaceUrl: true });
      },
      error: (err) => {
        this.isLoading = false;
        this.errorMessage = extractErrorMessage(err, 'Invalid username or password.');
      }
    });
  }
}