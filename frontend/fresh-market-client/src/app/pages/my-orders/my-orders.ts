import { Component, OnInit, inject } from '@angular/core';
import { DatePipe, DecimalPipe, LowerCasePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../services/api.service';
import { extractErrorMessage } from '../../utils/error-helper';

@Component({
  selector: 'app-my-orders',
  standalone: true,
  imports: [DatePipe, DecimalPipe, LowerCasePipe, RouterLink],
  templateUrl: './my-orders.html',
  styleUrl: './my-orders.css'
})
export class MyOrders implements OnInit {
  private api = inject(ApiService);

  orders: any[] = [];
  isLoading = true;
  errorMessage = '';
  successMessage = '';
  cancellingId: number | null = null;

  ngOnInit(): void {
    this.loadOrders();
  }

  loadOrders(): void {
    this.api.getMyOrders().subscribe({
      next: (data) => {
        this.orders = data;
        this.isLoading = false;
      },
      error: (err) => {
        this.errorMessage = extractErrorMessage(err, 'Could not load your orders.');
        this.isLoading = false;
      }
    });
  }

  cancelOrder(order: any): void {
    if (order.status !== 'Pending' || this.cancellingId) return;

    this.errorMessage = '';
    this.successMessage = '';
    this.cancellingId = order.orderId;

    this.api.cancelOrder(order.orderId).subscribe({
      next: () => {
        order.status = 'Cancelled';
        this.cancellingId = null;
        this.successMessage = `Order ${order.orderNumber} has been cancelled and stock restored.`;
        setTimeout(() => (this.successMessage = ''), 3500);
      },
      error: (err) => {
        this.cancellingId = null;
        this.errorMessage = extractErrorMessage(err, 'Could not cancel this order.');
      }
    });
  }
}