import { authGuard, adminGuard } from './guards/auth.guard';
import { Register } from './pages/register/register';
import { MyOrders } from './pages/my-orders/my-orders';
import { Routes } from '@angular/router';
import { Home } from './pages/home/home';
import { Products } from './pages/products/products';
import { ProductDetails } from './pages/product-details/product-details';
import { Cart } from './pages/cart/cart';
import { Login } from './pages/login/login';
import { Admin } from './pages/admin/admin';
import { TrackOrder } from './pages/track-order/track-order';

export const routes: Routes = [
  { path: '', component: Home },
  { path: 'products', component: Products },
  { path: 'products/:id', component: ProductDetails },
  { path: 'cart', component: Cart },
  { path: 'login', component: Login },
  { path: 'admin', component: Admin, canActivate: [adminGuard] },
  { path: 'signup', component: Register },
  { path: 'my-orders', component: MyOrders, canActivate: [authGuard] },
  { path: 'track-order', component: TrackOrder },
  { path: '**', redirectTo: '' }
];