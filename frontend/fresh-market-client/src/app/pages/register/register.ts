import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../services/auth.service';

@Component({
  selector: 'app-register',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './register.html',
  styleUrl: './register.css'
})
export class Register implements OnInit {
  private auth = inject(AuthService);
  private router = inject(Router);

  fullName = '';
  username = '';
  email = '';
  password = '';
  confirmPassword = '';

  showPassword = false;
  showConfirmPassword = false;

  errorMessage = '';
  fieldErrors: Record<string, string> = {};
  isLoading = false;

  private readonly usernameRegex = /^[a-zA-Z0-9._-]{3,30}$/;
  private readonly emailRegex = /^[^@\s<>'";]+@[^@\s<>'";]+\.[^@\s<>'";]+$/;
  private readonly passwordRegex = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&#._-])[A-Za-z\d@$!%*?&#._-]{8,64}$/;
  private readonly dangerousCharsRegex = /[<>'"`;]|--/;

  ngOnInit(): void {
    if (this.auth.isLoggedIn()) {
      this.router.navigate([this.auth.isAdmin() ? '/admin' : '/'], { replaceUrl: true });
    }
  }

  clearFieldError(field: string): void {
    delete this.fieldErrors[field];
  }

  onSubmit(): void {
    this.errorMessage = '';
    this.fieldErrors = {};

    const cleanName = this.fullName.trim();
    const cleanUsername = this.username.trim();
    const cleanEmail = this.email.trim();

    if (cleanName.length < 3 || this.dangerousCharsRegex.test(cleanName)) {
      this.fieldErrors['fullName'] = 'Full name must be at least 3 characters without special script symbols.';
    }

    if (!this.usernameRegex.test(cleanUsername)) {
      this.fieldErrors['username'] = 'Username must be 3-30 characters (letters, numbers, ., _, - only).';
    }

    if (!this.emailRegex.test(cleanEmail)) {
      this.fieldErrors['email'] = 'Please enter a valid email address.';
    }

    if (!this.passwordRegex.test(this.password)) {
      this.fieldErrors['password'] = 'Password must be 8+ chars with uppercase, lowercase, number, and symbol (@$!%*?&#._-).';
    }

    if (this.password !== this.confirmPassword) {
      this.fieldErrors['confirmPassword'] = 'Passwords do not match.';
    }

    const firstErrorKey = Object.keys(this.fieldErrors)[0];
    if (firstErrorKey) {
      setTimeout(() => {
        document.getElementById(`register-${firstErrorKey}`)?.scrollIntoView({ behavior: 'smooth', block: 'center' });
      }, 50);
      return;
    }

    this.isLoading = true;
    this.auth.register({
      fullName: cleanName,
      username: cleanUsername,
      email: cleanEmail,
      password: this.password
    }).subscribe({
      next: () => {
        this.isLoading = false;
        this.router.navigate(['/'], { replaceUrl: true });
      },
      error: (err) => {
        this.isLoading = false;
        this.errorMessage = err?.error?.message || 'Registration failed. Please try again.';
        window.scrollTo({ top: 0, behavior: 'smooth' });
      }
    });
  }
}