
using Dapper;
using Microsoft.Data.Sqlite;

namespace KhataDiary.Factories;

public sealed class SqliteInitializer
{
    private readonly string _cs;

    public SqliteInitializer(
        IConfiguration config,
        IWebHostEnvironment env)
    {
        var dbPath = Path.Combine(
            env.ContentRootPath,
            "Data",
            "khata.db");

        // Create the directory if it doesn't exist.
        Directory.CreateDirectory(
            Path.GetDirectoryName(dbPath)!);

        // Build the connection string using the absolute path.
        var connectionString = config.GetConnectionString("Default")
            ?? throw new InvalidOperationException(
                "SQLite connection string is missing.");

        var builder = new SqliteConnectionStringBuilder(connectionString)
        {
            DataSource = dbPath
        };

        _cs = builder.ToString();
    }

    public async Task InitializeAsync(
        CancellationToken ct = default)
    {
        await using var conn = new SqliteConnection(_cs);
        await conn.OpenAsync(ct);

        // =====================================
        // 1. DATABASE CONFIGURATION
        // =====================================

        // WAL is a database-level setting.
        await conn.ExecuteScalarAsync<string>(
            new CommandDefinition(
                "PRAGMA journal_mode = WAL;",
                cancellationToken: ct));

        // These settings apply to this connection.
        await conn.ExecuteAsync(
            new CommandDefinition(
                "PRAGMA foreign_keys = ON;",
                cancellationToken: ct));

        await conn.ExecuteAsync(
            new CommandDefinition(
                "PRAGMA busy_timeout = 5000;",
                cancellationToken: ct));

        // =====================================
        // 2. SCHEMA INITIALIZATION
        // =====================================

        using var tx = conn.BeginTransaction();

        try
        {
            await conn.ExecuteAsync(new CommandDefinition(
                SchemaSql,
                transaction: tx,
                cancellationToken: ct));

            
            // =====================================
            // 3. MASTER PERMISSIONS
            // =====================================

            await conn.ExecuteAsync(new CommandDefinition(
                """
                INSERT OR IGNORE INTO permissions
                    (code, name, description)
                VALUES
                    (@Code, @Name, @Description);
                """,
                new
                {
                    Code = "permission_management",
                    Name = "Permission Management",
                    Description = "Manage users, roles and system permissions."
                },
                tx,
                cancellationToken: ct));

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    private const string SchemaSql = """
        -- =====================================
        -- 1. COMPANY
        -- =====================================
        CREATE TABLE IF NOT EXISTS companies (
            id TEXT PRIMARY KEY,
            company_code TEXT NOT NULL UNIQUE,

            name TEXT NOT NULL,
            legal_name TEXT,
            address TEXT,
            phone TEXT,
            email TEXT,
            registration_type TEXT NOT NULL,
            pan_number TEXT,

            is_active INTEGER NOT NULL DEFAULT 1,

            created_at TEXT NOT NULL,
            updated_at TEXT
        );

        -- =====================================
        -- 2. USERS
        -- =====================================
        CREATE TABLE IF NOT EXISTS users (
            id INTEGER PRIMARY KEY AUTOINCREMENT,

            username TEXT NOT NULL,
            email TEXT,
            company_id TEXT NOT NULL,

            password_hash TEXT NOT NULL,

            is_active INTEGER NOT NULL DEFAULT 1
                CHECK (is_active IN (0, 1)),

            must_change_password INTEGER NOT NULL DEFAULT 1
                CHECK (must_change_password IN (0, 1)),

            authz_version INTEGER NOT NULL DEFAULT 1,

            created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
            updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
            deleted_at TEXT NULL,

            FOREIGN KEY (company_id) REFERENCES companies(id),
            CHECK (deleted_at IS NULL OR is_active = 0)
        );

        -- Same username allowed in different companies; unique among ACTIVE users in the same company
        CREATE UNIQUE INDEX IF NOT EXISTS idx_users_company_username_active
        ON users(company_id, username)
        WHERE is_active = 1;

        -- Same email allowed in different companies; unique among ACTIVE users in the same company
        CREATE UNIQUE INDEX IF NOT EXISTS idx_users_company_email_active
        ON users(company_id, email)
        WHERE is_active = 1 AND email IS NOT NULL;

        -- =====================================
        -- 3. ROLES
        -- =====================================
        CREATE TABLE IF NOT EXISTS roles (
            id INTEGER PRIMARY KEY AUTOINCREMENT,

            name TEXT NOT NULL,
            description TEXT,
            company_id TEXT NOT NULL,

            is_system INTEGER NOT NULL DEFAULT 0
                CHECK (is_system IN (0, 1)),

            is_active INTEGER NOT NULL DEFAULT 1
                CHECK (is_active IN (0, 1)),

            created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
            updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
            deleted_at TEXT NULL,

            FOREIGN KEY (company_id) REFERENCES companies(id),
            CHECK (deleted_at IS NULL OR is_active = 0)
        );

        CREATE UNIQUE INDEX IF NOT EXISTS idx_roles_company_name_active
        ON roles(company_id, name)
        WHERE is_active = 1;


        -- =====================================
        -- 4. PERMISSIONS
        -- =====================================

        CREATE TABLE IF NOT EXISTS permissions (
            id INTEGER PRIMARY KEY AUTOINCREMENT,

            code TEXT NOT NULL,
            name TEXT NOT NULL,
            description TEXT,

            is_active INTEGER NOT NULL DEFAULT 1
                CHECK (is_active IN (0, 1)),

            created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
            updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,

            deleted_at TEXT NULL,

            CHECK (deleted_at IS NULL OR is_active = 0)
        );

        CREATE UNIQUE INDEX IF NOT EXISTS idx_permissions_code_active
        ON permissions(code)
        WHERE is_active = 1;


        -- =====================================
        -- 5. USER ROLES
        -- =====================================

        CREATE TABLE IF NOT EXISTS user_roles (
            user_id INTEGER NOT NULL
                REFERENCES users(id) ON DELETE CASCADE,

            role_id INTEGER NOT NULL
                REFERENCES roles(id) ON DELETE CASCADE,

            assigned_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,

            PRIMARY KEY (user_id, role_id)
        );

        CREATE INDEX IF NOT EXISTS idx_user_roles_role
        ON user_roles(role_id);


        -- =====================================
        -- 6. ROLE PERMISSIONS
        -- =====================================

        CREATE TABLE IF NOT EXISTS role_permissions (
            role_id INTEGER NOT NULL
                REFERENCES roles(id) ON DELETE CASCADE,

            permission_id INTEGER NOT NULL
                REFERENCES permissions(id) ON DELETE CASCADE,

            PRIMARY KEY (role_id, permission_id)
        );

        CREATE INDEX IF NOT EXISTS idx_role_permissions_permission
        ON role_permissions(permission_id);


        -- =====================================
        -- 7. USER SESSIONS
        -- =====================================

        CREATE TABLE IF NOT EXISTS user_sessions (
            id INTEGER PRIMARY KEY AUTOINCREMENT,

            user_id INTEGER NOT NULL
                REFERENCES users(id) ON DELETE CASCADE,

            token_hash TEXT NOT NULL UNIQUE,

            authz_version INTEGER NOT NULL,

            expires_at TEXT NOT NULL,
            last_used_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,

            created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
        );

        CREATE INDEX IF NOT EXISTS idx_user_sessions_user
        ON user_sessions(user_id);

        CREATE INDEX IF NOT EXISTS idx_user_sessions_expiry
        ON user_sessions(expires_at);


        -- =====================================
        -- 8. COMPANY SETTINGS
        -- =====================================

        CREATE TABLE IF NOT EXISTS company_settings (
            id TEXT PRIMARY KEY,
            company_id TEXT NOT NULL UNIQUE,

            account_code_mode TEXT NOT NULL DEFAULT 'Auto',

            currency_code TEXT NOT NULL DEFAULT 'NPR',

            created_at TEXT NOT NULL,
            updated_at TEXT,

            FOREIGN KEY (company_id)
                REFERENCES companies(id)
        );

        -- =====================================
        -- 9. NUMBER SEQUENCES
        -- =====================================

        CREATE TABLE IF NOT EXISTS number_sequences (
            id TEXT PRIMARY KEY,

            company_id TEXT NOT NULL,

            sequence_type TEXT NOT NULL,

            prefix TEXT,
            next_number INTEGER NOT NULL DEFAULT 1,
            number_length INTEGER NOT NULL DEFAULT 4,

            created_at TEXT NOT NULL,
            updated_at TEXT,

            UNIQUE (company_id, sequence_type),

            FOREIGN KEY (company_id)
                REFERENCES companies(id)
        );

        -- =====================================
        -- 10. FISCAL YEARS
        -- =====================================

        CREATE TABLE IF NOT EXISTS fiscal_years (
            id TEXT PRIMARY KEY,
            company_id TEXT NOT NULL,
            year_code TEXT NOT NULL,
            start_date_index INTEGER NOT NULL DEFAULT 0, -- In Nepali Calendar
            end_date_index INTEGER NOT NULL DEFAULT 0, -- In Nepali Calendar
            is_closed INTEGER NOT NULL DEFAULT 0,
            is_current INTEGER NOT NULL DEFAULT 0,
            created_at TEXT NOT NULL,
            updated_at TEXT,

            FOREIGN KEY (company_id)
                REFERENCES companies(id)
        );

        -- =====================================
        -- 11. CHART OF ACCOUNTS
        -- =====================================

        CREATE TABLE IF NOT EXISTS chart_of_accounts (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            company_id TEXT NOT NULL,

            name TEXT NOT NULL,
            code TEXT NULL,

            level_type TEXT NOT NULL
                CHECK (level_type IN ('AccountHead', 'SubHeading', 'AccountType', 'Group', 'Ledger')),

            description TEXT NULL,

            is_active INTEGER NOT NULL DEFAULT 1
                CHECK (is_active IN (0, 1)),

            is_system INTEGER NOT NULL DEFAULT 0
                CHECK (is_system IN (0, 1)),

            default_opening_on TEXT NULL
                CHECK (
                    (level_type = 'Ledger' AND default_opening_on IN ('Debit', 'Credit'))
                    OR (level_type <> 'Ledger' AND default_opening_on IS NULL)
                ),

            parent_id INTEGER NULL,

            path_by_id TEXT NOT NULL DEFAULT '',
            path_by_name TEXT NOT NULL DEFAULT '',

            created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
            updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
            deleted_at TEXT NULL,

            FOREIGN KEY (company_id) REFERENCES companies(id),
            FOREIGN KEY (parent_id) REFERENCES chart_of_accounts(id),
            CHECK (
                (level_type = 'AccountHead' AND parent_id IS NULL)
                OR (level_type <> 'AccountHead' AND parent_id IS NOT NULL)
            ),
            CHECK (deleted_at IS NULL OR is_active = 0)
        );

        -- Unique account name per company and level type among active records
        -- (allows structural node and ledger to share a name, e.g. AccountType 'Purchase' and Ledger 'Purchase')
        CREATE UNIQUE INDEX IF NOT EXISTS idx_chart_of_accounts_company_name_active
        ON chart_of_accounts(company_id, level_type, name COLLATE NOCASE)
        WHERE is_active = 1;

        -- Unique non-null account code per company among active records
        CREATE UNIQUE INDEX IF NOT EXISTS idx_chart_of_accounts_company_code_active
        ON chart_of_accounts(company_id, code COLLATE NOCASE)
        WHERE is_active = 1 AND code IS NOT NULL;

        -- Required lookup and hierarchy indexes
        CREATE INDEX IF NOT EXISTS idx_chart_of_accounts_name
        ON chart_of_accounts(company_id, name);

        CREATE INDEX IF NOT EXISTS idx_chart_of_accounts_code
        ON chart_of_accounts(company_id, code);

        CREATE INDEX IF NOT EXISTS idx_chart_of_accounts_level_type
        ON chart_of_accounts(company_id, level_type);

        CREATE INDEX IF NOT EXISTS idx_chart_of_accounts_path_by_id
        ON chart_of_accounts(company_id, path_by_id);

        CREATE INDEX IF NOT EXISTS idx_chart_of_accounts_path_by_name
        ON chart_of_accounts(company_id, path_by_name);

        CREATE INDEX IF NOT EXISTS idx_chart_of_accounts_parent_id
        ON chart_of_accounts(company_id, parent_id);
        """;
}