
using Dapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;

namespace KhataDiary.Factories;

public sealed class SqliteInitializer
{
    private readonly string _cs;
    private readonly IConfiguration _config;

    public SqliteInitializer(
        IConfiguration config,
        IWebHostEnvironment env)
    {
        _config = config;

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
            // 3. INITIAL PERMISSION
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

            // =====================================
            // 4. INITIAL ADMIN ROLE
            // =====================================

            await conn.ExecuteAsync(new CommandDefinition(
                """
                INSERT OR IGNORE INTO roles
                    (name, description, company_id, is_system)
                VALUES
                    (@Name, @Description, 1);
                """,
                new
                {
                    Name = "Administrator",
                    Description = "System administrator role."
                },
                tx,
                cancellationToken: ct));

            // =====================================
            // 5. INITIAL ADMIN ACCOUNT
            // =====================================

            var adminExists = await conn.ExecuteScalarAsync<bool>(
                new CommandDefinition(
                    """
                    SELECT EXISTS(
                        SELECT 1
                        FROM users
                        WHERE username = 'admin'
                    );
                    """,
                    transaction: tx,
                    cancellationToken: ct));

            if (!adminExists)
            {
                var password = "Admin1@_@";

                if (string.IsNullOrWhiteSpace(password))
                {
                    throw new InvalidOperationException(
                        "BootstrapAdmin:Password must be configured " +
                        "when the initial admin account does not exist.");
                }

                // Use ASP.NET Core's password hashing.
                var hasher = new PasswordHasher<object>();
                var hash = hasher.HashPassword(new object(), password);

                await conn.ExecuteAsync(new CommandDefinition(
                    """
                    INSERT OR IGNORE INTO users
                    (
                        username,
                        password_hash,
                        is_active,
                        must_change_password
                    )
                    VALUES
                    (
                        'admin',
                        @PasswordHash,
                        1,
                        1
                    );
                    """,
                    new { PasswordHash = hash },
                    tx,
                    cancellationToken: ct));
            }

            // =====================================
            // 6. ASSIGN ADMIN ROLE
            // =====================================

            await conn.ExecuteAsync(new CommandDefinition(
                """
                INSERT OR IGNORE INTO user_roles
                    (user_id, role_id)
                SELECT u.id, r.id
                FROM users u
                CROSS JOIN roles r
                WHERE u.username = 'admin'
                  AND r.name = 'Administrator';
                """,
                transaction: tx,
                cancellationToken: ct));

            // =====================================
            // 7. GRANT ADMIN PERMISSION
            // =====================================

            await conn.ExecuteAsync(new CommandDefinition(
                """
                INSERT OR IGNORE INTO role_permissions
                    (role_id, permission_id)
                SELECT r.id, p.id
                FROM roles r
                CROSS JOIN permissions p
                WHERE r.name = 'Administrator'
                  AND p.code = 'permission_management';
                """,
                transaction: tx,
                cancellationToken: ct));

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    private sealed class ColumnInfo
    {
        public string Name { get; set; } = "";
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

        CREATE TABLE company_settings (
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

        CREATE TABLE number_sequences (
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

        CREATE TABLE fiscal_years (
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

        
        """;
}