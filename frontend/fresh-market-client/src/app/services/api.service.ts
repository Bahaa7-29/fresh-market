import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpHeaders, HttpParams } from '@angular/common/http';
import { AuthService } from './auth.service';

@Injectable({ providedIn: 'root' })
export class ApiService {
  private http = inject(HttpClient);
  private auth = inject(AuthService);
  private baseUrl = 'https://localhost:7297/api';

  // نبعث التوكن بس إذا موجود عشان الزوار بالـ Checkout ما ينبعث معهم Header فاضي
  private getAuthHeaders(): HttpHeaders {
    const token = this.auth.getToken();
    return token
      ? new HttpHeaders({ Authorization: `Bearer ${token}` })
      : new HttpHeaders();
  }

  // --- Categories ---
  getCategories() {
    return this.http.get<any[]>(`${this.baseUrl}/categories`);
  }
  createCategory(data: any) {
    return this.http.post(`${this.baseUrl}/categories`, data, { headers: this.getAuthHeaders() });
  }
  updateCategory(id: number, data: any) {
    return this.http.put(`${this.baseUrl}/categories/${id}`, data, { headers: this.getAuthHeaders() });
  }
  deleteCategory(id: number) {
    return this.http.delete(`${this.baseUrl}/categories/${id}`, { headers: this.getAuthHeaders() });
  }

  // --- Units ---
  getUnits() {
    return this.http.get<any[]>(`${this.baseUrl}/units`);
  }
  createUnit(data: any) {
    return this.http.post(`${this.baseUrl}/units`, data, { headers: this.getAuthHeaders() });
  }
  updateUnit(id: number, data: any) {
    return this.http.put(`${this.baseUrl}/units/${id}`, data, { headers: this.getAuthHeaders() });
  }
  deleteUnit(id: number) {
    return this.http.delete(`${this.baseUrl}/units/${id}`, { headers: this.getAuthHeaders() });
  }

  // --- Products ---
  getProducts(filters?: any) {
    let params = new HttpParams();
    if (filters) {
      Object.keys(filters).forEach((key) => {
        if (filters[key] !== null && filters[key] !== undefined && filters[key] !== '') {
          params = params.set(key, filters[key]);
        }
      });
    }
    return this.http.get<any[]>(`${this.baseUrl}/products`, { params });
  }
  getProductById(id: number) {
    return this.http.get<any>(`${this.baseUrl}/products/${id}`);
  }
  createProduct(data: any) {
    return this.http.post(`${this.baseUrl}/products`, data, { headers: this.getAuthHeaders() });
  }
  updateProduct(id: number, data: any) {
    return this.http.put(`${this.baseUrl}/products/${id}`, data, { headers: this.getAuthHeaders() });
  }
  deleteProduct(id: number) {
    return this.http.delete(`${this.baseUrl}/products/${id}`, { headers: this.getAuthHeaders() });
  }

  // --- Batches (Inventory & Expiration) ---
  getBatches() {
    return this.http.get<any[]>(`${this.baseUrl}/batches`, { headers: this.getAuthHeaders() });
  }
  createBatch(data: any) {
    return this.http.post(`${this.baseUrl}/batches`, data, { headers: this.getAuthHeaders() });
  }
  updateBatch(id: number, data: any) {
    return this.http.put(`${this.baseUrl}/batches/${id}`, data, { headers: this.getAuthHeaders() });
  }
  deleteBatch(id: number) {
    return this.http.delete(`${this.baseUrl}/batches/${id}`, { headers: this.getAuthHeaders() });
  }

  // --- Orders & Checkout ---
  checkout(data: any) {
    return this.http.post<any>(`${this.baseUrl}/orders/checkout`, data, { headers: this.getAuthHeaders() });
  }
  getOrderById(id: number) {
    return this.http.get<any>(`${this.baseUrl}/orders/${id}`);
  }
  getOrders() {
    return this.http.get<any[]>(`${this.baseUrl}/orders`, { headers: this.getAuthHeaders() });
  }
  getMyOrders() {
    return this.http.get<any[]>(`${this.baseUrl}/orders/my-orders`, { headers: this.getAuthHeaders() });
  }
  cancelOrder(id: number) {
    return this.http.put<any>(`${this.baseUrl}/orders/${id}/cancel`, {}, { headers: this.getAuthHeaders() });
  }
  trackOrder(orderNumber: string) {
    return this.http.get<any>(`${this.baseUrl}/orders/track/${encodeURIComponent(orderNumber)}`);
  }
  updateOrderStatus(id: number, status: string) {
    return this.http.put(`${this.baseUrl}/orders/${id}/status`, { status }, { headers: this.getAuthHeaders() });
  }

  // --- Dashboard ---
  getDashboardSummary() {
    return this.http.get<any>(`${this.baseUrl}/dashboard/summary`, { headers: this.getAuthHeaders() });
  }
}
