# Multi-Tenant Identity Server with BFF

Enterprise-grade multi-tenant authentication system using Duende IdentityServer 7.3.2, ASP.NET Core 8.0 BFF, and React 18.

## 🚀 Quick Start (First Time Setup)

### Prerequisites
- .NET 8.0 SDK ([Download](https://dotnet.microsoft.com/download/dotnet/8.0))
- SQL Server Express ([Download](https://www.microsoft.com/en-us/sql-server/sql-server-downloads))
- Node.js 18+ ([Download](https://nodejs.org/))
- Git

### 1️⃣ Clone Repository
```bash
git clone <your-repo-url>
cd DuendeIdentityServerDemo
```

### 2️⃣ Database Setup

#### Create Database
1. Open **SQL Server Management Studio (SSMS)**
2. Connect to `localhost\SQLEXPRESS`
3. Create new database: `DuendeIdentityServerDb`

#### Update Connection String

**IdentityServer:**
```bash
cd IdentityServer
copy appsettings.Development.json.example appsettings.Development.json
```

Edit `appsettings.Development.json` and update:
```json
"ConnectionStrings": {
  "DefaultConnection": "Server=YOUR_MACHINE\\SQLEXPRESS;Database=DuendeIdentityServerDb;..."
}
```

**BffServer:**
```bash
cd ../BffServer
copy appsettings.Development.json.example appsettings.Development.json
```

Update connection string same as above.

#### Run Migrations
```bash
cd ../IdentityServer
dotnet ef database update

cd ../BffServer
dotnet ef database update
```

### 3️⃣ Configure React App
```bash
cd ../react-client
copy .env.example .env
npm install
```

Edit `.env` if your ports are different (usually not needed).

### 4️⃣ Configure Hosts File

**Windows:** `C:\Windows\System32\drivers\etc\hosts`

Add these lines:
```
127.0.0.1 tenant1.localhost
127.0.0.1 tenant2.localhost
127.0.0.1 tenant8.localhost
127.0.0.1 admin.localhost
```

### 5️⃣ Start All Services

**Terminal 1 - IdentityServer:**
```bash
cd IdentityServer
dotnet run
```

**Terminal 2 - BFF Server:**
```bash
cd BffServer
dotnet run
```

**Terminal 3 - React App:**
```bash
cd react-client
npm start
```

### 6️⃣ Test the Application

Open in browser:
- Admin Portal: https://admin.localhost:3000
- Tenant 1: https://tenant1.localhost:3000
- Tenant 8: https://tenant8.localhost:3000

Default login: `admin` / `Admin123!`

---

## 🔧 Configuration Reference

### Changing Ports

If ports 7140, 5001, or 3000 are already in use:

**IdentityServer (appsettings.json):**
```json
"AppSettings": {
  "IdentityServerUrl": "https://localhost:YOUR_PORT"
}
```

Also update `launchSettings.json`:
```json
"applicationUrl": "https://localhost:YOUR_PORT"
```

**BffServer (appsettings.json):**
```json
"AppSettings": {
  "Port": YOUR_BFF_PORT,
  "IdentityServerUrl": "https://localhost:YOUR_IDENTITY_PORT"
}
```

**React (.env):**
```env
REACT_APP_IDENTITY_SERVER_URL=https://localhost:YOUR_IDENTITY_PORT
REACT_APP_BFF_SERVER_URL=https://localhost:YOUR_BFF_PORT
```

Then run: `npm start`

### Remote Database Connection

If connecting to a remote SQL Server:

**appsettings.Development.json:**
```json
"ConnectionStrings": {
  "DefaultConnection": "Server=REMOTE_IP,1433;Database=DuendeIdentityServerDb;User Id=remote_user;Password=YourPassword;TrustServerCertificate=True;Encrypt=False"
}
```

---

## 🏗️ Project Structure
```
DuendeIdentityServerDemo/
├── IdentityServer/          # OAuth/OIDC provider (port 7140)
│   ├── Controllers/         # Admin API, Account management
│   ├── Models/             # AppSettings, ViewModels
│   ├── Services/           # Tenant management
│   └── appsettings.json    # Configuration
├── BffServer/              # Backend-for-Frontend (port 5001)
│   ├── Program.cs          # BFF middleware, auth
│   └── appsettings.json    # Configuration
└── react-client/           # React frontend (port 3000)
    ├── src/
    │   ├── config.js       # Environment configuration
    │   └── App.js          # Main component
    └── .env                # Environment variables
```

---

## 🐛 Troubleshooting

### "Cannot connect to database"
- Verify SQL Server is running: `services.msc` → Find "SQL Server (SQLEXPRESS)"
- Check connection string in `appsettings.Development.json`
- Run migrations: `dotnet ef database update`

### "CORS policy error"
- Check `AppSettings.BaseDomain` matches your hosts file
- Verify React app URL in IdentityServer's `appsettings.json`

### "Port already in use"
- Update all three places: `appsettings.json`, `launchSettings.json`, `.env`
- Restart all services

---

## 📚 Documentation

- [Duende IdentityServer Docs](https://docs.duendesoftware.com/)
- [ASP.NET Core BFF Pattern](https://docs.duendesoftware.com/identityserver/v7/bff/)
- Architecture Diagram: `docs/architecture.md`

---

## 👥 Team Development

### First Time on New Machine
1. Follow "Quick Start" section above
2. Copy `.example` files and customize
3. Update hosts file with tenant subdomains
4. Run migrations

### Daily Development
```bash
# Start all services (PowerShell)
.\start-all.ps1

# Or manually in 3 terminals:
dotnet run --project IdentityServer
dotnet run --project BffServer
cd react-client && npm start
```

---

## 🔐 Security Notes

- Never commit `appsettings.Development.json` or `.env` files
- Use User Secrets for sensitive data in production
- Change default passwords before deployment
- Enable HTTPS in production

---

## 📝 License

[Your License Here]