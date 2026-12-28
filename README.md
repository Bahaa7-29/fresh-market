# Fresh Market

An ordering and inventory website for a grocery store, built end to end with Angular, ASP.NET Core and Oracle Database. It was the final project of the full stack track at Galaxy Organization for Technology, in collaboration with the Jordan River Foundation (December 2026).

![Home page](docs/screenshots/home.png)

## Features

**Customers**
- Browse and filter products by name, category, price and availability
- Order for delivery with an account or as a guest, paying cash on delivery
- Track an order by its number
- With an account: see past orders and cancel the ones still pending

**Store owner**
- Dashboard with sales, order counts, low-stock alerts and expiry warnings
- Manage products, categories, units, stock batches and order status

**How stock works**
- Each delivery is stored as a batch with its own expiry date
- Orders take from the batch that expires first (FEFO), and expired batches are never sold
- Cancelling an order returns its items to stock

**Accounts**
- JWT sign-in with customer and admin roles
- Passwords hashed with PBKDF2 and a random salt
- Signing out revokes the token on the server
- Sign-in, sign-up and order tracking are rate limited

## Screenshots

| Products | Cart |
| --- | --- |
| ![Products](docs/screenshots/products.png) | ![Cart](docs/screenshots/cart.png) |

| Admin overview | Inventory |
| --- | --- |
| ![Admin overview](docs/screenshots/admin-overview.png) | ![Inventory](docs/screenshots/admin-inventory.png) |

## Tech stack

- **Front end:** Angular 21, TypeScript, CSS
- **Back end:** ASP.NET Core Web API (.NET 10), Entity Framework Core
- **Database:** Oracle, with a PL/SQL package

## Project structure

```text
fresh-market/
├── backend/     ASP.NET Core Web API
├── database/    schema, sample data and stored procedures
├── docs/        ERD and screenshots
└── frontend/    Angular client
```

## Run it locally

You need the .NET 10 SDK, Node.js and an Oracle database.

1. Run `database/01-schema-and-seed.sql`, then `database/02-stored-procedures.sql`.
2. Set your secrets and start the API:

   ```bash
   cd backend/fresh-market-api/fresh-market-api
   dotnet user-secrets init
   dotnet user-secrets set "ConnectionStrings:OracleConnection" "User Id=fresh_market;Password=<your password>;Data Source=localhost:1521/XEPDB1;"
   dotnet user-secrets set "Jwt:Key" "<random value, 32+ characters>"
   dotnet user-secrets set "Seed:AdminPassword" "<admin password>"
   dotnet run --launch-profile https
   ```

3. Start the client, then open `http://localhost:4200`:

   ```bash
   cd frontend/fresh-market-client
   npm install
   npm start
   ```

The `admin` account is created on first start, using `Seed:AdminPassword`.

To try the store as a customer, sign in with username `demo` and password `Demo@1234`. This account exists only when the API runs in development mode.
