import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { CartService, CartItem } from '../../services/cart.service';
import { ApiService } from '../../services/api.service';
import { AuthService } from '../../services/auth.service';
import { extractErrorMessage } from '../../utils/error-helper';

@Component({
  selector: 'app-cart',
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './cart.html',
  styleUrl: './cart.css'
})
export class Cart implements OnInit {
  cart = inject(CartService);
  private api = inject(ApiService);
  private auth = inject(AuthService);

  customerName = '';
  phoneNumber = '';
  deliveryAddress = '';

  errorMessage = '';
  submitting = false;
  confirmedOrder: any = null;

  ngOnInit(): void {
    // تعبئة اسم الزبون تلقائياً إذا كان مسجل دخول
    const user = this.auth.getUser();
    if (user?.fullName) {
      this.customerName = user.fullName;
    }
  }

  updateQty(item: CartItem, newQty: number) {
    const res = this.cart.updateQuantity(item.productId, newQty);
    this.errorMessage = res.success ? '' : (res.message || '');
  }

  removeItem(productId: number) {
    this.cart.removeItem(productId);
    this.errorMessage = '';
  }

  placeOrder() {
    this.errorMessage = '';

    const name = this.customerName.trim();
    const phone = this.phoneNumber.trim();
    const address = this.deliveryAddress.trim();

    if (!name || !phone || !address) {
      this.errorMessage = 'Please fill in all delivery details.';
      return;
    }

    if (!/^[0-9+\s-]{7,15}$/.test(phone)) {
      this.errorMessage = 'Please enter a valid phone number.';
      return;
    }

    const items = this.cart.getItems();
    if (items.length === 0) {
      this.errorMessage = 'Your cart is empty.';
      return;
    }

    this.submitting = true;
    const payload = {
      customerName: name,
      phoneNumber: phone,
      deliveryAddress: address,
      items: items.map((i) => ({ productId: i.productId, quantity: i.quantity }))
    };

    this.api.checkout(payload).subscribe({
      next: (res) => {
        this.confirmedOrder = res;
        this.cart.clearCart();
        this.submitting = false;
      },
      error: (err) => {
        this.errorMessage = extractErrorMessage(err, 'Failed to place order. Please check stock availability.');
        this.submitting = false;
      }
    });
  }
}