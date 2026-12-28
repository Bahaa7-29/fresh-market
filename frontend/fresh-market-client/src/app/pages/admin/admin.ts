import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../services/api.service';
import { AuthService } from '../../services/auth.service';
import { extractErrorMessage } from '../../utils/error-helper';

type AdminTab = 'dashboard' | 'products' | 'categories' | 'units' | 'batches' | 'orders';

@Component({
  selector: 'app-admin',
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './admin.html',
  styleUrl: './admin.css'
})
export class Admin implements OnInit {
  private api = inject(ApiService);
  auth = inject(AuthService);

  activeTab: AdminTab = 'dashboard';
  message = '';
  isError = false;
  private feedbackTimer: any;

  summary: any = null;
  products: any[] = [];
  categories: any[] = [];
  units: any[] = [];
  batches: any[] = [];
  orders: any[] = [];

  productForm: any = this.emptyProductForm();
  editingProductId: number | null = null;

  categoryForm = { categoryName: '', description: '', imageUrl: '' };
  unitForm = { unitName: '', unitSymbol: '' };
  batchForm = { productId: '', quantity: 10, expirationDate: '' };

  private readonly tabMeta: Record<AdminTab, { title: string; subtitle: string }> = {
    dashboard: {
      title: 'Store Overview',
      subtitle: 'Live metrics, category revenue, and stock health at a glance.'
    },
    products: {
      title: 'Products Catalog',
      subtitle: 'Add, update, or organize items displayed in your storefront.'
    },
    batches: {
      title: 'Inventory & Expiry',
      subtitle: 'Manage incoming stock batches and monitor expiration dates.'
    },
    orders: {
      title: 'Customer Orders',
      subtitle: 'Track incoming orders and update fulfillment status.'
    },
    categories: {
      title: 'Categories',
      subtitle: 'Structure your market aisles and product groupings.'
    },
    units: {
      title: 'Measurement Units',
      subtitle: 'Define pricing units such as kg, piece, pack, or liter.'
    }
  };

  ngOnInit() {
    this.loadAll();
  }

  get currentHeader() {
    return this.tabMeta[this.activeTab];
  }

  setTab(tab: AdminTab) {
    this.activeTab = tab;
  }

  loadAll() {
    const onError = (err: unknown) => this.showFeedback(extractErrorMessage(err), true);

    this.api.getDashboardSummary().subscribe({ next: (res) => (this.summary = res), error: onError });
    this.api.getProducts().subscribe({ next: (res) => (this.products = res), error: onError });
    this.api.getCategories().subscribe({ next: (res) => (this.categories = res), error: onError });
    this.api.getUnits().subscribe({ next: (res) => (this.units = res), error: onError });
    this.api.getBatches().subscribe({ next: (res) => (this.batches = res), error: onError });
    this.api.getOrders().subscribe({ next: (res) => (this.orders = res), error: onError });
  }

  showFeedback(msg: string, error = false) {
    this.message = msg;
    this.isError = error;
    // بنلغي التايمر القديم عشان لو صار أكثر من خطأ ورا بعض ما يختفي التنبيه بسرعة
    clearTimeout(this.feedbackTimer);
    this.feedbackTimer = setTimeout(() => (this.message = ''), 3500);
  }

  getMaxRevenue(): number {
    if (!this.summary?.revenueByCategory?.length) return 1;
    return Math.max(...this.summary.revenueByCategory.map((r: any) => r.revenue), 1);
  }

  emptyProductForm() {
    return {
      productName: '',
      description: '',
      price: 0,
      imageUrl: '',
      categoryId: '',
      unitId: '',
      minStockLevel: 10,
      isFeatured: 0
    };
  }

  editProduct(p: any) {
    this.editingProductId = p.productId;
    this.productForm = {
      productName: p.productName,
      description: p.description || '',
      price: p.price,
      imageUrl: p.imageUrl || '',
      categoryId: p.categoryId,
      unitId: p.unitId,
      minStockLevel: p.minStockLevel,
      isFeatured: p.isFeatured ? 1 : 0
    };
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  cancelEditProduct() {
    this.editingProductId = null;
    this.productForm = this.emptyProductForm();
  }

  saveProduct() {
    const payload = {
      ...this.productForm,
      price: Number(this.productForm.price),
      categoryId: Number(this.productForm.categoryId),
      unitId: Number(this.productForm.unitId),
      minStockLevel: Number(this.productForm.minStockLevel),
      isFeatured: this.productForm.isFeatured ? 1 : 0
    };

    const req = this.editingProductId
      ? this.api.updateProduct(this.editingProductId, payload)
      : this.api.createProduct(payload);

    req.subscribe({
      next: () => {
        this.showFeedback(this.editingProductId ? 'Product updated.' : 'Product created.');
        this.cancelEditProduct();
        this.loadAll();
      },
      error: (err) => this.showFeedback(extractErrorMessage(err), true)
    });
  }

  deleteProduct(id: number) {
    if (!confirm('Delete this product?')) return;
    this.api.deleteProduct(id).subscribe({
      next: () => {
        this.showFeedback('Product deleted.');
        this.loadAll();
      },
      error: (err) => this.showFeedback(extractErrorMessage(err), true)
    });
  }

  addCategory() {
    this.api.createCategory(this.categoryForm).subscribe({
      next: () => {
        this.showFeedback('Category added.');
        this.categoryForm = { categoryName: '', description: '', imageUrl: '' };
        this.loadAll();
      },
      error: (err) => this.showFeedback(extractErrorMessage(err), true)
    });
  }

  deleteCategory(id: number) {
    if (!confirm('Delete this category?')) return;
    this.api.deleteCategory(id).subscribe({
      next: () => {
        this.showFeedback('Category deleted.');
        this.loadAll();
      },
      error: (err) => this.showFeedback(extractErrorMessage(err, 'Cannot delete category with products.'), true)
    });
  }

  addUnit() {
    this.api.createUnit(this.unitForm).subscribe({
      next: () => {
        this.showFeedback('Unit added.');
        this.unitForm = { unitName: '', unitSymbol: '' };
        this.loadAll();
      },
      error: (err) => this.showFeedback(extractErrorMessage(err), true)
    });
  }

  deleteUnit(id: number) {
    if (!confirm('Delete this unit?')) return;
    this.api.deleteUnit(id).subscribe({
      next: () => {
        this.showFeedback('Unit deleted.');
        this.loadAll();
      },
      error: (err) => this.showFeedback(extractErrorMessage(err), true)
    });
  }

  addBatch() {
    const payload = {
      productId: Number(this.batchForm.productId),
      quantity: Number(this.batchForm.quantity),
      expirationDate: this.batchForm.expirationDate || null
    };
    this.api.createBatch(payload).subscribe({
      next: () => {
        this.showFeedback('Stock batch added.');
        this.batchForm = { productId: '', quantity: 10, expirationDate: '' };
        this.loadAll();
      },
      error: (err) => this.showFeedback(extractErrorMessage(err), true)
    });
  }

  deleteBatch(id: number) {
    if (!confirm('Delete this batch?')) return;
    this.api.deleteBatch(id).subscribe({
      next: () => {
        this.showFeedback('Batch deleted.');
        this.loadAll();
      },
      error: (err) => this.showFeedback(extractErrorMessage(err), true)
    });
  }

  updateStatus(orderId: number, status: string) {
    this.api.updateOrderStatus(orderId, status).subscribe({
      next: () => {
        this.showFeedback('Order status updated.');
        this.loadAll();
      },
      error: (err) => this.showFeedback(extractErrorMessage(err), true)
    });
  }
}