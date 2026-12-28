import { Component, OnInit, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../services/api.service';
import { CartService } from '../../services/cart.service';

@Component({
  selector: 'app-home',
  imports: [RouterLink],
  templateUrl: './home.html',
  styleUrl: './home.css'
})
export class Home implements OnInit {
  private api = inject(ApiService);
  cart = inject(CartService);

  categories: any[] = [];
  featuredProducts: any[] = [];
  feedbackMessage = '';
  isError = false;

  ngOnInit() {
    this.api.getCategories().subscribe((res) => (this.categories = res));
    this.api.getProducts({ featuredOnly: true }).subscribe((res) => (this.featuredProducts = res));
  }

  getRemaining(product: any): number {
    return this.cart.getRemainingStock(product.productId, product.availableQuantity);
  }

  addToCart(product: any) {
    const result = this.cart.addToCart(product, 1);
    this.feedbackMessage = result.message;
    this.isError = !result.success;
    setTimeout(() => (this.feedbackMessage = ''), 2500);
  }
}