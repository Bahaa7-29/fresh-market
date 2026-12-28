import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ApiService } from '../../services/api.service';
import { CartService } from '../../services/cart.service';
import { extractErrorMessage } from '../../utils/error-helper';

@Component({
  selector: 'app-products',
  imports: [FormsModule, RouterLink],
  templateUrl: './products.html',
  styleUrl: './products.css'
})
export class Products implements OnInit {
  private api = inject(ApiService);
  private route = inject(ActivatedRoute);
          cart = inject(CartService);

  readonly MAX_PRICE_LIMIT = 500;

  products: any[] = [];
  categories: any[] = [];
  feedbackMessage = '';
  isError = false;

  filters = {
    search: '',
    categoryId: '',
    minPrice: '',
    maxPrice: '',
    availableOnly: false,
    sortBy: 'name_asc'
  };

  ngOnInit() {
    this.api.getCategories().subscribe({
      next: (res) => (this.categories = res),
      error: (err) => this.showToast(extractErrorMessage(err), true)
    });

    this.route.queryParams.subscribe((params) => {
      if (params['categoryId'] !== undefined) {
        this.filters.categoryId = params['categoryId'];
      }
      if (params['search'] !== undefined) {
        this.filters.search = params['search'];
      }
      if (params['availableOnly'] !== undefined) {
        this.filters.availableOnly = params['availableOnly'] === 'true';
      }
      this.loadProducts();
    });
  }

  selectCategory(id: string | number) {
    this.filters.categoryId = id ? String(id) : '';
    this.loadProducts();
  }

  blockInvalidKeys(event: KeyboardEvent) {
    if (['-', '+', '.', ',', 'e', 'E'].includes(event.key)) {
      event.preventDefault();
    }
  }

  onPriceChange(field: 'minPrice' | 'maxPrice') {
    const raw = this.filters[field];
    if (raw === '' || raw === null || raw === undefined) {
      this.loadProducts();
      return;
    }

    let val = Math.floor(Number(raw));
    if (Number.isNaN(val) || val < 0) val = 0;
    if (val > this.MAX_PRICE_LIMIT) val = this.MAX_PRICE_LIMIT;

    this.filters[field] = String(val);

    const minVal = this.filters.minPrice !== '' ? Number(this.filters.minPrice) : null;
    const maxVal = this.filters.maxPrice !== '' ? Number(this.filters.maxPrice) : null;

    if (minVal !== null && maxVal !== null && maxVal < minVal) {
      this.filters.maxPrice = String(minVal);
    }

    this.loadProducts();
  }

  loadProducts() {
    this.api.getProducts(this.filters).subscribe({
      next: (res) => (this.products = res),
      error: (err) => this.showToast(extractErrorMessage(err), true)
    });
  }

  resetFilters() {
    this.filters = {
      search: '',
      categoryId: '',
      minPrice: '',
      maxPrice: '',
      availableOnly: false,
      sortBy: 'name_asc'
    };
    this.loadProducts();
  }
  getRemaining(product: any): number {
    return this.cart.getRemainingStock(product.productId, product.availableQuantity);
  }

  addToCart(product: any) {
    const result = this.cart.addToCart(product, 1);
    this.showToast(result.message, !result.success);
  }

  private showToast(msg: string, error = false) {
    this.feedbackMessage = msg;
    this.isError = error;
    setTimeout(() => (this.feedbackMessage = ''), 2500);
  }
}