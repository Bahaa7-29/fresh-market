import { Injectable } from '@angular/core';

export interface CartItem {
  productId: number;
  productName: string;
  price: number;
  unitSymbol: string;
  imageUrl: string;
  quantity: number;
  availableQuantity: number;
}

@Injectable({ providedIn: 'root' })
export class CartService {
  private storageKey = 'fresh-market-cart';
  private items: CartItem[] = [];

  constructor() {
    const saved = localStorage.getItem(this.storageKey);
    if (saved) {
      this.items = JSON.parse(saved);
    }
  }

  private save() {
    localStorage.setItem(this.storageKey, JSON.stringify(this.items));
  }

  getItems(): CartItem[] {
    return this.items;
  }

  getItemQuantity(productId: number): number {
    return this.items.find((i) => i.productId === productId)?.quantity ?? 0;
  }

  getRemainingStock(productId: number, totalAvailable: number): number {
    return Math.max(0, totalAvailable - this.getItemQuantity(productId));
  }

  getTotalCount(): number {
    return this.items.reduce((sum, item) => sum + item.quantity, 0);
  }

  getTotalAmount(): number {
    return this.items.reduce((sum, item) => sum + item.price * item.quantity, 0);
  }

  addToCart(product: any, quantity: number): { success: boolean; message: string } {
    const existing = this.items.find((i) => i.productId === product.productId);
    const newQty = existing ? existing.quantity + quantity : quantity;

    if (newQty > product.availableQuantity) {
      const remaining = this.getRemainingStock(product.productId, product.availableQuantity);
      return {
        success: false,
        message: remaining > 0
          ? `Only ${remaining} ${product.unitSymbol} left to add.`
          : `You already added all available stock (${product.availableQuantity}).`
      };
    }

    if (existing) {
      existing.quantity = newQty;
    } else {
      this.items.push({
        productId: product.productId,
        productName: product.productName,
        price: product.price,
        unitSymbol: product.unitSymbol,
        imageUrl: product.imageUrl,
        quantity,
        availableQuantity: product.availableQuantity
      });
    }

    this.save();
    return { success: true, message: 'Product added to cart.' };
  }

  updateQuantity(productId: number, quantity: number): { success: boolean; message?: string } {
    const item = this.items.find((i) => i.productId === productId);
    if (!item) return { success: false };

    if (quantity <= 0) {
      this.removeItem(productId);
      return { success: true };
    }

    if (quantity > item.availableQuantity) {
      return {
        success: false,
        message: `Only ${item.availableQuantity} ${item.unitSymbol} available in stock.`
      };
    }

    item.quantity = quantity;
    this.save();
    return { success: true };
  }

  removeItem(productId: number) {
    this.items = this.items.filter((i) => i.productId !== productId);
    this.save();
  }

  clearCart() {
    this.items = [];
    this.save();
  }
}