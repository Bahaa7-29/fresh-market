import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ApiService } from '../../services/api.service';
import { CartService } from '../../services/cart.service';

@Component({
  selector: 'app-product-details',
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './product-details.html',
  styleUrl: './product-details.css'
})
export class ProductDetails implements OnInit {
  private route = inject(ActivatedRoute);
  private api = inject(ApiService);
  cart = inject(CartService);

  product: any = null;
  quantity = 1;
  feedbackMessage = '';
  isError = false;
  loading = true;

  ngOnInit() {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    if (id) {
      this.api.getProductById(id).subscribe({
        next: (res) => {
          this.product = res;
          this.loading = false;
        },
        error: () => {
          this.loading = false;
        }
      });
    }
  }

  get remainingStock(): number {
    if (!this.product) return 0;
    return this.cart.getRemainingStock(this.product.productId, this.product.availableQuantity);
  }

  addToCart() {
    if (!this.product || this.quantity < 1) return;
    const result = this.cart.addToCart(this.product, this.quantity);
    this.feedbackMessage = result.message;
    this.isError = !result.success;

    if (result.success) {
      this.quantity = this.remainingStock > 0 ? 1 : 0;
    }

    setTimeout(() => (this.feedbackMessage = ''), 2500);
  }
}