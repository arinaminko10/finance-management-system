# 💰 Personal Finance Management System

> Full-stack web application for personal finance tracking and budget planning with role-based access control

![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core_8.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![Vue.js](https://img.shields.io/badge/Vue.js_3-4FC08D?style=for-the-badge&logo=vue.js&logoColor=white)
![MSSQL](https://img.shields.io/badge/Microsoft_SQL_Server-CC2927?style=for-the-badge&logo=microsoft-sql-server&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-2496ED?style=for-the-badge&logo=docker&logoColor=white)

## 📋 About The Project

**Personal Finance Management System** is a comprehensive full-stack web application designed for tracking personal finances, managing budgets, and analyzing spending patterns. Built with modern technologies, it features role-based access control, real-time data visualization, and secure authentication.

### ✨ Key Features

**📊 Financial Management**
- Account management (bank accounts, cash, cards)
- Transaction tracking (income/expenses)
- Budget planning and monitoring
- Category-based expense organization

**👥 Role-Based Access Control**
- **Admin**: Full system access, user management, system-wide statistics
- **Manager**: View all data, edit own data, read-only for others
- **User**: Personal data access only

**📈 Analytics & Reporting**
- Interactive charts and visualizations (Chart.js)
- Budget vs actual spending comparison
- Category-wise expense breakdown
- Financial trends and insights

**🔐 Security**
- JWT-based authentication
- BCrypt password hashing
- Role-based authorization
- Secure API endpoints

## 🛠️ Tech Stack

### Backend
- **Framework**: ASP.NET Core 8.0
- **ORM**: Entity Framework Core 8
- **Database**: Microsoft SQL Server
- **Authentication**: JWT Bearer Tokens
- **Password Hashing**: BCrypt
- **Architecture**: Repository Pattern, DTO Pattern

### Frontend
- **Framework**: Vue.js 3 (Composition API)
- **Build Tool**: Vite
- **State Management**: Pinia
- **HTTP Client**: Axios
- **Charts**: Chart.js
- **Routing**: Vue Router

### DevOps
- **Containerization**: Docker (MSSQL)
- **API Documentation**: RESTful standards

## 🏗️ Architecture

```
finance-app/
├── backend/
│   └── FinanceApp.API/
│       ├── Controllers/          # API endpoints
│       ├── Models/              # Database entities
│       ├── DTOs/                # Data Transfer Objects
│       ├── Repositories/        # Data access layer
│       ├── Services/            # Business logic
│       ├── Data/                # DbContext & migrations
│       └── Attributes/          # Custom attributes
│
├── frontend/
│   └── src/
│       ├── views/               # Page components
│       ├── components/          # Reusable components
│       ├── stores/              # Pinia stores
│       ├── router/              # Vue Router config
│       ├── api/                 # API clients
│       └── utils/               # Helper functions
│
└── README.md
```

## 📊 Database Schema

### Core Tables

| Table | Description |
|-------|-------------|
| `Users` | User accounts with roles |
| `Accounts` | Financial accounts (bank, cash, etc.) |
| `Transactions` | Income/expense records |
| `Categories` | Transaction categories |
| `Budgets` | Budget plans and limits |

### Features
- **Soft Delete**: All entities support soft deletion
- **Audit Trail**: CreatedBy, CreatedAt, UpdatedBy, UpdatedAt, DeletedBy, DeletedAt
- **Foreign Keys**: Proper relational integrity
- **Indexes**: Optimized query performance

## 🚀 Getting Started

### Prerequisites
- .NET 8.0 SDK
- Node.js 18+ and npm
- Docker Desktop
- SQL Server (or Docker)

### Installation

**1. Clone the repository**
```bash
git clone https://github.com/yourusername/finance-management-system.git
cd finance-management-system
```

**2. Start the database**
```bash
docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=YourPassword123!" \
   -p 1433:1433 --name finance-mssql \
   -d mcr.microsoft.com/mssql/server:2022-latest
```

**3. Setup Backend**
```bash
cd backend/FinanceApp.API
dotnet restore
dotnet ef database update
dotnet run
```
Backend will run on `http://localhost:5207`

**4. Setup Frontend**
```bash
cd frontend
npm install
npm run dev
```
Frontend will run on `http://localhost:5173`

### Default Test Users

| Role | Email | Password |
|------|-------|----------|
| Admin | admin@financeapp.com | Admin123! |
| Manager | manager@financeapp.com | Manager123! |
| User | user@example.com | User123! |

## 💻 API Endpoints

### Authentication
```
POST   /api/auth/register      # User registration
POST   /api/auth/login         # User login
GET    /api/auth/me            # Current user info
GET    /api/auth/users         # List users (Admin/Manager)
```

### Accounts
```
GET    /api/accounts           # List accounts
GET    /api/accounts/{id}      # Get account
POST   /api/accounts           # Create account
PUT    /api/accounts/{id}      # Update account
DELETE /api/accounts/{id}      # Delete account (soft)
```

### Transactions
```
GET    /api/transactions       # List transactions
GET    /api/transactions/{id}  # Get transaction
POST   /api/transactions       # Create transaction
PUT    /api/transactions/{id}  # Update transaction
DELETE /api/transactions/{id}  # Delete transaction (soft)
```

### Budgets
```
GET    /api/budgets            # List budgets
GET    /api/budgets/{id}       # Get budget
POST   /api/budgets            # Create budget
PUT    /api/budgets/{id}       # Update budget
DELETE /api/budgets/{id}       # Delete budget (soft)
```

### Categories & Reports
```
GET    /api/categories         # List categories
GET    /api/reports            # Financial reports
```

## 🎯 Key Implementation Details

### Repository Pattern
Clean separation of data access logic:
```csharp
public interface ITransactionRepository
{
    Task<IEnumerable<Transaction>> GetAllAsync(int userId);
    Task<Transaction> GetByIdAsync(int id, int userId);
    Task<Transaction> CreateAsync(Transaction transaction);
    Task UpdateAsync(Transaction transaction);
    Task DeleteAsync(int id, int userId);
}
```

### DTO Pattern
Type-safe data transfer:
```csharp
public class TransactionDto
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public string Description { get; set; }
    public DateTime Date { get; set; }
    // ... other properties
}
```

### JWT Authentication
Secure token-based auth:
```csharp
var token = _tokenService.GenerateToken(user);
// Tokens include user ID, email, and role claims
```

### Vue.js State Management
Centralized state with Pinia:
```javascript
export const useAuthStore = defineStore('auth', {
  state: () => ({ user: null, token: null }),
  actions: { async login(credentials) { ... } }
})
```

## 📈 Features Implemented

- [x] User authentication & authorization
- [x] CRUD operations for all entities
- [x] Role-based access control
- [x] Soft delete functionality
- [x] Audit trail for all changes
- [x] Real-time data visualization
- [x] Responsive UI design
- [x] Form validation
- [x] Error handling
- [x] RESTful API design
- [x] Database migrations
- [x] Seed data for testing

## 🔮 Future Enhancements

- [ ] Email notifications
- [ ] Export to PDF/Excel
- [ ] Recurring transactions
- [ ] Multi-currency support
- [ ] Mobile app (React Native)
- [ ] Advanced analytics with ML
- [ ] Bill reminders
- [ ] Receipt scanning (OCR)

## 📚 Learning Outcomes

This project demonstrates:
- Full-stack web development
- RESTful API design
- Modern frontend architecture (SPA)
- Database design and optimization
- Authentication & authorization
- State management patterns
- Responsive UI/UX design
- Docker containerization
- Git version control

## 📝 Project Timeline

- **Duration**: 1 month (December 2024 - January 2025)
- **Type**: Coursework project
- **Status**: ✅ Completed

## 🎓 Academic Context

Developed as a coursework project at **MADI** (Moscow Automobile and Road Construction University) for the Information Technology and Computer Science program.

## 👤 Author

**Arina Minko**
- Email: arinaminko10@gmail.com
- GitHub: [@yourusername](https://github.com/yourusername)
- LinkedIn: [Your LinkedIn](https://linkedin.com/in/yourprofile)
- University: MADI, Computer Science and Engineering

## 📄 License

This project is part of academic coursework. All rights reserved.

---

⭐ **If you find this project useful, please consider giving it a star!**

## 🙏 Acknowledgments

- MADI faculty for project guidance
- ASP.NET Core documentation
- Vue.js community resources
- Chart.js for visualization library
