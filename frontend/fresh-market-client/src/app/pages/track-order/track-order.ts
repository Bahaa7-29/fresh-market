import { Component, OnInit, inject } from '@angular/core';
import { DatePipe, DecimalPipe, LowerCasePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ApiService } from '../../services/api.service';
import { AuthService } from '../../services/auth.service';
import { extractErrorMessage } from '../../utils/error-helper';

@Component({
  selector: 'app-track-order',
  standalone: true,
  imports: [DatePipe, DecimalPipe, LowerCasePipe, FormsModule, RouterLink],
  templateUrl: './track-order.html',
  styleUrl: './track-order.css'
})
export class TrackOrder implements OnInit {
  private api = inject(ApiService);
  private route = inject(ActivatedRoute);
  auth = inject(AuthService);

  orderNumberInput = '';
  order: any = null;
  isLoading = false;
  isCancelling = false;
  errorMessage = '';
  successMessage = '';

  ngOnInit(): void {
    this.route.queryParams.subscribe((params) => {
      if (params['orderNumber']) {
        this.orderNumberInput = params['orderNumber'];
        this.searchOrder();
      }
    });
  }

  searchOrder(): void {
    const clean = this.orderNumberInput.trim();
    if (!clean) {
      this.errorMessage = 'Please enter your order number (e.g. ORD-20261207-1234).';
      return;
    }

    this.errorMessage = '';
    this.successMessage = '';
    this.order = null;
    this.isLoading = true;

    this.api.trackOrder(clean).subscribe({
      next: (res) => {
        this.order = res;
        this.isLoading = false;
      },
      error: (err) => {
        this.isLoading = false;
        this.errorMessage = extractErrorMessage(err, 'Order not found. Please check the number.');
      }
    });
  }

  cancelTrackedOrder(): void {
    if (!this.order || this.order.status !== 'Pending' || this.isCancelling) return;

    this.errorMessage = '';
    this.isCancelling = true;

    this.api.cancelOrder(this.order.orderId).subscribe({
      next: () => {
        this.order.status = 'Cancelled';
        this.isCancelling = false;
        this.successMessage = 'Your order has been cancelled and items were returned to stock.';
      },
      error: (err) => {
        this.isCancelling = false;
        this.errorMessage = extractErrorMessage(err, 'Only signed-in order owners can cancel pending orders.');
      }
    });
  }
}